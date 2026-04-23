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
    public class FMVPXCorePlatformCommon
    {
#if (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
        private const string libName = "__Internal";
#elif UNITY_VISIONOS && !UNITY_EDITOR
        private const string libName = "__Internal";
#elif UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
        private const string libName = "libfmmedia";
#elif UNITY_ANDROID
        private const string libName = "libfmmedia";
#else
        private const string libName = "libfmmedia";
#endif

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmvpx_encoder_setLogBuffer(IntPtr encoder, IntPtr logPtr, int logSize);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmvpx_decoder_setLogBuffer(IntPtr decoder, IntPtr logPtr, int logSize);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr fmvpx_encoder_create(int width, int height, int fps, int bitrate, int subsampling,  int maxKeyframeInterval, int motionEstimationLevel, int encodingPassCount, int threadCount, int vpxVersion);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmvpx_encoder_open(IntPtr encoder);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void fmvpx_encoder_close(IntPtr encoder);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern UIntPtr fmvpx_encoder_encode(IntPtr encoder, IntPtr yuvData, int width, int height, float timestamp, IntPtr vpxFrame);
        //[DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        //public static extern void fmvpx_encoder_encodeAsync(IntPtr encoder, IntPtr yuvData, int width, int height, IntPtr vpxFrame, FMMediaCore.OnFMCallbackBuffer callback);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr fmvpx_decoder_create(int width, int height, int threadCount, int vpxVersion);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmvpx_decoder_open(IntPtr encoder);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void fmvpx_decoder_close(IntPtr encoder);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmvpx_decoder_decode(IntPtr decoder, IntPtr encodedData, int encodedSize, IntPtr yuvBuffer, int yuvBufferSize);
        //[DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        //public static extern void fmvpx_decoder_decodeAsync(IntPtr decoder, IntPtr encodedData, int encodedSize, IntPtr yuvBuffer, int yuvBufferSize, FMMediaCore.OnFMCallbackBuffer callback);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmvpx_decoder_getWidth(IntPtr decoder);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmvpx_decoder_getHeight(IntPtr decoder);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmvpx_decoder_getSubsample(IntPtr decoder);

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
                    if (encoder != IntPtr.Zero) { fmvpx_encoder_close(encoder); encoder = IntPtr.Zero; }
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

                Label = inputLabel;
                CallbackAction = inputCallback;
                Width = inputWidth;
                Height = inputHeight;
                Framerate = inputFramerate;
                Bitrate = inputBitrate;
                int _kbps = Mathf.CeilToInt(((float)Bitrate) / 1000f);

                InitAsyncTokenSource();
                bool _success = false;

                threadCount = Mathf.Clamp(threadCount, 1, SystemInfo.processorCount / 2);
                encoder = fmvpx_encoder_create(inputWidth, inputHeight, inputFramerate, _kbps, (int)ChromaSubsampling, Mathf.Clamp(maxKeyframeInterval, 1, inputFramerate * 10), Mathf.Clamp(motionEstimationLevel, -16, 16), encodingPassCount, threadCount, (int)vpxVersion);

                if (logPtr == IntPtr.Zero) logPtr = FMCoreTools.FMMarshal.AllocHGlobal(logSize);
                fmvpx_encoder_setLogBuffer(encoder, logPtr, logSize);

                int _result = fmvpx_encoder_open(encoder);
                Debug.Log("LOG: " + GetLogString());

                if (encoder != IntPtr.Zero && _result == 0) _success = true;
                Debug.Log($@"FMLOG: {vpxVersion} Encoder Open(libvpx_software) result: " + _result + " | " + inputWidth + " x " + inputHeight + " | bitrate(kbps): " + (_kbps) + " | thread used: " + threadCount + " | subsample" + ChromaSubsampling);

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

            public void EncodeYUVToFrameTask(FMFrameData inputYUV)
            {
                GlobalPointerAllocation(inputYUV.YUVData.Length);

                byte[] _frame = null;
                try
                {
                    global_yuvPtr = FMCoreTools.ConvertToIntPtr(inputYUV.YUVData, global_yuvPtr);
                    UIntPtr _sizeT = fmvpx_encoder_encode(encoder, global_yuvPtr, Width, Height, inputYUV.Timestamp, global_framePtr);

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
                }
                catch { }

                Callback(_frame);
                Encoding = false;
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
                        fmvpx_decoder_close(decoder);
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

            private IntPtr decoder = IntPtr.Zero;
            public override bool Open(int inputWidth, int inputHeight, int threadCount, FMMediaVPXVersion vpxVersion, Action<FMFrameData> inputCallback, UInt16 inputLabel)
            {
                VPXVersion = vpxVersion;

                Label = inputLabel;
                CallbackAction = inputCallback;
                Width = inputWidth;
                Height = inputHeight;

                InitAsyncTokenSource();
                bool _success = false;

                decoder = fmvpx_decoder_create(inputWidth, inputHeight, threadCount, (int)vpxVersion);

                if (logPtr == IntPtr.Zero) logPtr = FMCoreTools.FMMarshal.AllocHGlobal(logSize);
                fmvpx_decoder_setLogBuffer(decoder, logPtr, logSize);

                int _result = fmvpx_decoder_open(decoder);
                Debug.Log("LOG: " + GetLogString());

                if (decoder != IntPtr.Zero && _result == 0) _success = true;
                Debug.Log($@"FMLOG: {vpxVersion} Decoder Open(libvpx_software) result: " + _result + " | " + inputWidth + " x " + inputHeight + " | thread used: " + threadCount);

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
                int _rgbBufferSize = Width * Height * 6; //for RGB24
                GlobalPointerAllocation(_rgbBufferSize);

                FMFrameData _frame = new FMFrameData();
                try
                {
                    global_framePtr = FMCoreTools.ConvertToIntPtr(frameData, global_framePtr);
                    _frame.YUVPtr = global_yuvPtr;
                    _frame.ProtectYUVPtr = true;

                    int _frameDataSize = frameData.Length;
                    if (IncludeFMSuffix) _frameDataSize -= 4;
                    int _size = fmvpx_decoder_decode(decoder, global_framePtr, _frameDataSize, _frame.YUVPtr, _rgbBufferSize);

                    //Debug.Log("_size: " + _size);
                    if (_rgbBufferSize > 0 && _size > 32)
                    {
                        _frame.YUVLayout = FMYUVCore.FMYUVLayout.Planar;
                        _frame.Width = fmvpx_decoder_getWidth(decoder);
                        _frame.Height = fmvpx_decoder_getHeight(decoder);
                        //_frame.YUVPtrLength = _size;

                        //_frame.ChromaSubsampling = FMYUVCore.FMChromaSubsampling.Subsampling420;
                        _frame.ChromaSubsampling = (FMYUVCore.FMChromaSubsampling)fmvpx_decoder_getSubsample(decoder);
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
    }
}