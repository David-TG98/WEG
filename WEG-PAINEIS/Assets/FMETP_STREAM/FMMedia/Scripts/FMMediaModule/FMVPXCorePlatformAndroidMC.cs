using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;
using AOT;

namespace FMSolution.FMMedia
{
    public class FMVPXCorePlatformAndroidMC
    {
#if UNITY_ANDROID
        private const string libName = "libfmmedia";

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void fmvpxmc_free_memory(IntPtr inputIntPtr);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr fmvpxmc_encoder_create(int width, int height, int fps, int bitrate, int iFrameInterval, int vpxVersion);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmvpxmc_encoder_open(IntPtr encoder, IntPtr logBuffer);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void fmvpxmc_encoder_close(IntPtr encoder);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern UIntPtr fmvpxmc_encoder_encode(IntPtr encoder, IntPtr yuvData, int width, int height, float timestamp, IntPtr vpxFrame);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr fmvpxmc_decoder_create(int width, int height, int vpxVersion);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmvpxmc_decoder_open(IntPtr encoder, IntPtr logBuffer);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void fmvpxmc_decoder_close(IntPtr encoder);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern UIntPtr fmvpxmc_decoder_decode(IntPtr decoder, IntPtr encodedData, int encodedSize, IntPtr yuvBuffer, int yuvBufferSize);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern UIntPtr fmvpxmc_decoder_inputBuffer(IntPtr decoder, IntPtr encodedData, int encodedSize);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern UIntPtr fmvpxmc_decoder_outputBuffer(IntPtr decoder, IntPtr yuvBuffer, int yuvBufferSize, Int64 timeoutUS);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmvpxmc_decoder_getWidth(IntPtr decoder);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmvpxmc_decoder_getHeight(IntPtr decoder);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern Int32 fmvpxmc_decoder_getOutputWidth(IntPtr decoder);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern Int32 fmvpxmc_decoder_getOutputHeight(IntPtr decoder);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern Int32 fmvpxmc_decoder_getOutputColorFormat(IntPtr decoder);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern Int32 fmvpxmc_decoder_getOutputStride(IntPtr decoder);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmvpxmc_getSupportList(IntPtr logBuffer);

        public static string GetSupportList()
        {
            string _log = "GetSupportList Error...";
            IntPtr logBuffer = FMCoreTools.FMMarshal.AllocHGlobal(Int16.MaxValue);
            try
            {
                // Call the native function
                int _size = fmvpxmc_getSupportList(logBuffer);
                if (_size > 0)
                {
                    _log += "Supported Codecs Log:\n";
                    // Convert the log data from IntPtr to a string
                    byte[] logBytes = FMCoreTools.ConvertToByteArray(logBuffer, _size);
                    _log = System.Text.Encoding.UTF8.GetString(FMCoreTools.ConvertToByteArray(logBuffer, _size));
                }
            }
            finally { Marshal.FreeHGlobal(logBuffer); }

            Debug.Log(_log);
            return _log;
        }

        private enum vpx_codec_err
        {
            VPX_CODEC_OK = 0,                 // Operation completed without error
            VPX_CODEC_ERROR = 1,              // Unspecified error
            VPX_CODEC_MEM_ERROR = 2,          // Memory allocation error
            VPX_CODEC_ABI_MISMATCH = 3,       // ABI version mismatch
            VPX_CODEC_INCAPABLE = 4,          // The codec does not support the requested capability
            VPX_CODEC_UNSUP_BITSTREAM = 5,    // The bitstream is not supported by this decoder
            VPX_CODEC_UNSUP_FEATURE = 6,      // The requested feature is not supported
            VPX_CODEC_CORRUPT_FRAME = 7,      // The frame is corrupt
            VPX_CODEC_INVALID_PARAM = 8,      // An invalid parameter was passed to the codec
            VPX_CODEC_LIST_END = 9            // End of codec list
        }

        public class FMVPXEncoder : FMVPXCore.FMVPXEncoder
        {
            private CancellationTokenSource cancellationTokenSource_global;
            private bool stoppedOrCancelled() { return cancellationTokenSource_global.IsCancellationRequested; }
            private void InitAsyncTokenSource() { cancellationTokenSource_global = new CancellationTokenSource(); }
            private void StopAllAsync()
            {
                if (cancellationTokenSource_global != null)
                {
                    if (!cancellationTokenSource_global.IsCancellationRequested) cancellationTokenSource_global.Cancel();
                }
            }

            public override void Dispose()
            {
                if (disposed) return;
                disposed = true;
                try
                {
                    StopAllAsync();
                    if (encoder != IntPtr.Zero) { fmvpxmc_encoder_close(encoder); encoder = IntPtr.Zero; }
                    AppendQueueInputYUV.Clear();
                    AppendQueueOutputFrame.Clear();
                    GlobalPointerDispose();
                }
                finally
                {
                    GC.SuppressFinalize(this);
                }
            }
            public override void Release() { }
            public override void Close() { Dispose(); }

            private IntPtr encoder = IntPtr.Zero;
            public override bool Open(int inputWidth, int inputHeight, int inputFramerate, int inputBitrate, FMYUVCore.FMChromaSubsampling inputChromaSubsampling, int maxKeyframeInterval, int motionEstimationLevel, int encodingPassCount, int threadCount, FMMediaVPXVersion vpxVersion, Action<byte[]> inputCallback, UInt16 inputLabel)
            {
                VPXVersion = vpxVersion;
                ChromaSubsampling = inputChromaSubsampling;
                //GetSupportList();

                Debug.Log(FMMediaCore.GetMediaCodecList());

                Label = inputLabel;
                CallbackAction = inputCallback;
                Width = inputWidth;
                Height = inputHeight;
                Framerate = inputFramerate;
                Bitrate = inputBitrate;
                int _kbps = Mathf.CeilToInt(((float)Bitrate) / 1000f); //for libvpx only(kbps), mediacodec unit is bps

                InitAsyncTokenSource();
                bool _success = false;

                threadCount = Mathf.Clamp(threadCount, 1, SystemInfo.processorCount / 2);
                //encoder = fmvpxmc_encoder_create(inputWidth, inputHeight, inputFramerate, _kbps, Mathf.Clamp(maxKeyframeInterval, 1, inputFramerate * 10));
                if (inputFramerate < 1) inputFramerate = 1;
                int _iFrameInterval = Mathf.CeilToInt((float)maxKeyframeInterval / (float)inputFramerate);
                encoder = fmvpxmc_encoder_create(inputWidth, inputHeight, inputFramerate, inputBitrate, _iFrameInterval, (int)vpxVersion);
                //int _result = fmvpxmc_encoder_open(encoder);

                IntPtr _logPtr = FMCoreTools.FMMarshal.AllocHGlobal(1024);
                int _result = fmvpxmc_encoder_open(encoder, _logPtr);
                byte[] _logArray = FMCoreTools.ConvertToByteArray(_logPtr, 1024);
                string _logString = System.Text.Encoding.UTF8.GetString(_logArray);
                Debug.Log("LOG: " + _logString);

                if (encoder != IntPtr.Zero && _result == 0) _success = true;
                Debug.Log($@"FMLOG: {vpxVersion} Encoder Open(NDKMediaCodec) result: " + _result + " | " + inputWidth + " x " + inputHeight + " | bitrate(kbps): " + (_kbps) + " | thread used: " + threadCount + " | iFrameInterval: " + _iFrameInterval);

                Ready = _success;
                return _success;
            }

            public override void Encode(byte[] inputRawData, bool asyncMode)
            {
                if (inputRawData == null) return;
                EncodeYUVToFrame(inputRawData, asyncMode);
            }
            public void EncodeYUVToFrame(byte[] inputYUV, bool asyncMode)
            {

                if (GetYUVCount() < 2) EnqueueYUV(inputYUV);
                if (!Encoding)
                {
                    Encoding = true;
                    if (asyncMode) { _ = Task.Run(() => { EncodeYUVToFrameTask(GetTheLatestYUV()); }); }
                    else { EncodeYUVToFrameTask(GetTheLatestYUV()); }
                    //Encoding = false;
                }
            }

            private int debugFrame = 0;
            private int frameCounter_buffer = 0;
            private int frameCounter = 0;
            public void EncodeYUVToFrameTask(FMFrameData inputYUV)
            {
                GlobalPointerAllocation(inputYUV.YUVData.Length);
                byte[] _frame = null;
                try
                {
                
                    //int _startTick = Environment.TickCount;
                    global_yuvPtr = FMCoreTools.ConvertToIntPtr(inputYUV.YUVData, global_yuvPtr);
                    UIntPtr _sizeT = fmvpxmc_encoder_encode(encoder, global_yuvPtr, Width, Height, inputYUV.Timestamp, global_framePtr);

                    //int _deltaTick = FMCoreTools.EnvironmentTickCountDelta(Environment.TickCount, _startTick);
                    //Debug.Log("Tick: " + _deltaTick + " | " + frameCounter + " | " + frameCounter_buffer);

                    int _size = (int)((ulong)_sizeT);
                    if (IncludeFMSuffix) _size += 4;

                    if (global_framePtr != IntPtr.Zero && _size > 0) _frame = FMCoreTools.ConvertToByteArray(global_framePtr, _size);
                    if (IncludeFMSuffix)
                    {
                        byte[] _Width = BitConverter.GetBytes((UInt16)Width);
                        byte[] _Height = BitConverter.GetBytes((UInt16)Height);
                        _frame[_frame.Length - 4] = _Width[0];
                        _frame[_frame.Length - 3] = _Width[1];
                        _frame[_frame.Length - 2] = _Height[0];
                        _frame[_frame.Length - 1] = _Height[1];
                    }

                    //if(_size < 10 || debugFrame < 3)
                    //{
                    //    debugFrame++;
                    //    Debug.Log("_size: " + _size + " | " + Width + " x " + Height + " | " + getTimestamp()  + " | " + FMMediaCore.GetHex(_frame));
                    //}
                    //if (FMMediaCore.GetHex(_frame).Contains("9D 01 2A"))
                    //{
                    //    Debug.Log("Keyframe? | " + FMMediaCore.GetHex(_frame));
                    //}
                    //Debug.Log("_size: " + _size);
                }
                catch { }
                Encoding = false;
                Callback(_frame);
            }
        }

        public class FMVPXDecoder : FMVPXCore.FMVPXDecoder
        {
            private CancellationTokenSource cancellationTokenSource_global;
            private bool stoppedOrCancelled() { return cancellationTokenSource_global.IsCancellationRequested; }
            private void InitAsyncTokenSource() { cancellationTokenSource_global = new CancellationTokenSource(); }
            private void StopAllAsync()
            {
                if (cancellationTokenSource_global != null)
                {
                    if (!cancellationTokenSource_global.IsCancellationRequested) cancellationTokenSource_global.Cancel();
                }
            }

            public override void Dispose()
            {
                if (disposed) return;
                disposed = true;
                try
                {
                    StopAllAsync();
                    if (decoder != IntPtr.Zero)
                    {
                        fmvpxmc_decoder_close(decoder);
                        decoder = IntPtr.Zero;
                    }

                    AppendQueueInputFrameBuffer.Clear();
                    GlobalPointerDispose();
                }
                finally
                {
                    GC.SuppressFinalize(this);
                }
            }


            public override void Release() { }
            public override void Close() { Dispose(); }


            //public override void OnDecoderCallbackIn()
            //{
            //    Debug.Log("OnDecoderCallbackIn...");
            //}

            private IntPtr decoder = IntPtr.Zero;
            public override bool Open(int inputWidth, int inputHeight, int threadCount, FMMediaVPXVersion vpxVersion, Action<FMFrameData> inputCallback, UInt16 inputLabel)
            {
                VPXVersion = vpxVersion;
                //CheckCallbackLocal();
                //FMMediaCore.CheckCallback();

                Label = inputLabel;
                CallbackAction = inputCallback;
                Width = inputWidth;
                Height = inputHeight;

                InitAsyncTokenSource();
                bool _success = false;



                //fmvpxmcasync_decoder_debug(1, 1);
                //FMMediaCore.OnFMCallbackBuffer callback = new FMMediaCore.OnFMCallbackBuffer(callback_fmvpxmcasync_decoder_debug);
                //fmvpxmcasync_decoder_debug(new FMMediaCore.OnFMCallbackBuffer(callback_fmvpxmcasync_decoder_debug));
                //return false;

                decoder = fmvpxmc_decoder_create(inputWidth, inputHeight, (int)vpxVersion);
                IntPtr _logPtr = FMCoreTools.FMMarshal.AllocHGlobal(1024);
                int _result = fmvpxmc_decoder_open(decoder, _logPtr);
                byte[] _logArray = FMCoreTools.ConvertToByteArray(_logPtr, 1024);
                string _logString = System.Text.Encoding.UTF8.GetString(_logArray);
                Debug.Log("LOG: " + _logString);

                if (decoder != IntPtr.Zero && _result == 0) _success = true;

                Debug.Log($@"FMLOG: {vpxVersion} Decoder Open(NDKMediaCodec) result: " + _result + " | " + inputWidth + " x " + inputHeight + " | thread used: " + threadCount);

                //if (_success) CheckOutputBufferAsync();

                Ready = _success;
                return _success;
            }

            public override void Decode(byte[] inputFrameData, bool asyncMode)
            {
                if (inputFrameData == null) return;
                DecodeFrameToYUVAsync(inputFrameData, asyncMode);
            }

            public async void DecodeFrameToYUVAsync(byte[] inputFrameData, bool asyncMode)
            {
                if (decoder == IntPtr.Zero) return;
                AppendQueueInputFrameBuffer.Enqueue(inputFrameData);
                if (!Decoding)
                {
                    Decoding = true;

                    int _count = GetFrameCount();
                    FMFrameData _frame = new FMFrameData();
                    if (asyncMode)
                    {
                        _frame = await Task<FMFrameData>.Run(() =>
                        {
                            while (_count > 0 && !stoppedOrCancelled())
                            {
                                _count--;
                                if (AppendQueueInputFrameBuffer.TryDequeue(out byte[] _frameData))
                                {
                                    if (_count > 0) { DecodeFrameToYUV(_frameData).Dispose(); }
                                    else { return DecodeFrameToYUV(_frameData); }
                                }
                            }
                            return null;
                        });
                    }
                    else
                    {
                        while (_count > 0 && !stoppedOrCancelled())
                        {
                            _count--;
                            if (AppendQueueInputFrameBuffer.TryDequeue(out byte[] _frameData))
                            {
                                if (_count > 0) { DecodeFrameToYUV(_frameData).Dispose(); }
                                else { _frame = DecodeFrameToYUV(_frameData); }
                            }
                            await FMCoreTools.AsyncTask.Delay(1);
                        }
                    }

                    Callback(_frame);
                    Decoding = false;
                }
                await FMCoreTools.AsyncTask.Yield();
            }

            public FMFrameData DecodeFrameToYUV(byte[] frameData)
            {
                //int _yuvBufferSize = Width * Height * 3 / 2;
                int _rgbBufferSize = Width * Height * 3; //for RGBA32
                GlobalPointerAllocation(_rgbBufferSize);

                FMFrameData _frame = new FMFrameData();
                try
                {
                    global_framePtr = FMCoreTools.ConvertToIntPtr(frameData, global_framePtr);
                    _frame.YUVPtr = global_yuvPtr;
                    _frame.ProtectYUVPtr = true;

                    int _frameDataSize = frameData.Length;
                    if (IncludeFMSuffix) _frameDataSize -= 4;
                    UIntPtr _sizeT = fmvpxmc_decoder_decode(decoder, global_framePtr, _frameDataSize, global_yuvPtr, _rgbBufferSize);
                    int _size = (int)((ulong)_sizeT);


                    //if (_yuvBufferSize >= _size && _size > 0)
                    if (_rgbBufferSize > 0)
                    {
                        _frame.YUVLayout = fmvpxmc_decoder_getOutputColorFormat(decoder) == 21 ? FMYUVCore.FMYUVLayout.SemiPlanar : FMYUVCore.FMYUVLayout.Planar;
                        _frame.Width = fmvpxmc_decoder_getOutputWidth(decoder);
                        _frame.Height = fmvpxmc_decoder_getOutputHeight(decoder);
                        //_frame.Width = Width;
                        //_frame.Height = Height;

                        _frame.Stride = fmvpxmc_decoder_getOutputStride(decoder);

                        //_frame.YUVPtrLength = _size;
                        _frame.ChromaSubsampling = FMYUVCore.FMChromaSubsampling.Subsampling420;
                        _frame.YUVPtrLength = _rgbBufferSize;
                    }
                    else
                    {
                        _frame.Dispose();
                    }
                }
                catch { _frame.Dispose(); }
                finally { }
                return _frame;
            }
        }
#endif
    }
}