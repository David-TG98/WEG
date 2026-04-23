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
    public class FMAOMCorePlatformCommon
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
        public static extern int fmaom_encoder_setLogBuffer(IntPtr encoder, IntPtr logPtr, int logSize);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmaom_decoder_setLogBuffer(IntPtr decoder, IntPtr logPtr, int logSize);


        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr fmaom_encoder_create(
            int width, int height, int fps, int bitrate,
            int subsampling, int maxKeyframeInterval,
            int motionEstimationLevel, int encodingPassCount, int threadCount);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmaom_encoder_open(IntPtr encoder);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void fmaom_encoder_close(IntPtr encoder);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern UIntPtr fmaom_encoder_encode(
            IntPtr encoder, IntPtr yuvData, int width, int height, float timestamp, IntPtr av1Frame);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr fmaom_decoder_create(
            int width, int height, int threadCount);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmaom_decoder_open(IntPtr decoder);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void fmaom_decoder_close(IntPtr decoder);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmaom_decoder_decode(
            IntPtr decoder, IntPtr encodedData, int encodedSize,
            IntPtr yuvBuffer, int yuvBufferSize);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmaom_decoder_getWidth(IntPtr decoder);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmaom_decoder_getHeight(IntPtr decoder);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmaom_decoder_getSubsample(IntPtr decoder);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmaom_decoder_getBitDepth(IntPtr decoder);

        public class FMAOMEncoder : FMAOMCore.FMAOMEncoder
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
                    if (encoder != IntPtr.Zero) { fmaom_encoder_close(encoder); encoder = IntPtr.Zero; }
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
            public override bool Open(int inputWidth, int inputHeight, int inputFramerate, int inputBitrate, FMYUVCore.FMChromaSubsampling inputChromaSubsampling, int maxKeyframeInterval, int motionEstimationLevel, int encodingPassCount, int threadCount, Action<byte[]> inputCallback, UInt16 inputLabel)
            {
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
                //encoder = fmaom_encoder_create(inputWidth, inputHeight, inputFramerate, _kbps, (int)ChromaSubsampling, Mathf.Clamp(maxKeyframeInterval, 1, inputFramerate * 10), Mathf.Clamp(motionEstimationLevel, -16, 16), encodingPassCount, threadCount, (int)vpxVersion);
                encoder = fmaom_encoder_create(inputWidth, inputHeight, inputFramerate, _kbps,
                    (int)ChromaSubsampling, Mathf.Clamp(maxKeyframeInterval, 1, inputFramerate * 10),
                    motionEstimationLevel, encodingPassCount, threadCount);

                if (logPtr == IntPtr.Zero) logPtr = FMCoreTools.FMMarshal.AllocHGlobal(logSize);
                fmaom_encoder_setLogBuffer(encoder, logPtr, logSize);

                int _result = fmaom_encoder_open(encoder);
                //Debug.Log("LOG: " + GetLogString());

                if (encoder != IntPtr.Zero && _result == 0) _success = true;
                Debug.Log($@"FMLOG: AOM Encoder Open(libaom_software) result: " + _result + " | " + inputWidth + " x " + inputHeight + " | bitrate(kbps): " + (_kbps) + " | thread used: " + threadCount + " | subsample" + ChromaSubsampling);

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
                    //int _startTick = Environment.TickCount;
                    global_yuvPtr = FMCoreTools.ConvertToIntPtr(inputYUV.YUVData, global_yuvPtr);
                    UIntPtr _sizeT = fmaom_encoder_encode(encoder, global_yuvPtr, Width, Height, inputYUV.Timestamp, global_framePtr);

                    //int _deltaTick = FMCoreTools.EnvironmentTickCountDelta(Environment.TickCount, _startTick);
                    //Debug.Log("Tick: " + _deltaTick);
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
                    //Debug.Log("Tick: " + FMMediaCore.GetHex(_frame));

                    //Debug.Log("Size: " + _size + " | " + FMMediaCore.GetHex(_frame) + " | " + GetLogString());
                }
                catch { }
                Encoding = false;
                Callback(_frame);
            }
        }

        public class FMAOMDecoder : FMAOMCore.FMAOMDecoder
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
                        fmaom_decoder_close(decoder);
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
            public override bool Open(int inputWidth, int inputHeight, int threadCount, Action<FMFrameData> inputCallback, UInt16 inputLabel)
            {
                Label = inputLabel;
                CallbackAction = inputCallback;
                Width = inputWidth;
                Height = inputHeight;

                InitAsyncTokenSource();
                bool _success = false;

                decoder = fmaom_decoder_create(inputWidth, inputHeight, threadCount);
                if (logPtr == IntPtr.Zero) logPtr = FMCoreTools.FMMarshal.AllocHGlobal(logSize);
                fmaom_decoder_setLogBuffer(decoder, logPtr, logSize);

                int _result = fmaom_decoder_open(decoder);
                //Debug.Log("LOG: " + GetLogString());

                if (decoder != IntPtr.Zero && _result == 0) _success = true;
                Debug.Log($@"FMLOG: AOM Decoder Open(libaom) result: " + _result + " | " + inputWidth + " x " + inputHeight + " | thread used: " + threadCount);

                Ready = _success;
                return _success;
            }

            public override void Decode(byte[] inputframeData, bool asyncMode)
            {
                if (inputframeData == null) return;
                DecodeFrameToYUVAsync(inputframeData, asyncMode);
            }
            public async void DecodeFrameToYUVAsync(byte[] inputframeData, bool asyncMode)
            {
                if (decoder == IntPtr.Zero) return;
                AppendQueueInputFrameBuffer.Enqueue(inputframeData);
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


            void ConvertYUV16To8(byte[] src16, byte[] dst8, int width, int height)
            {
                int uvWidth = width / 2;
                int uvHeight = height / 2;

                int yPlaneSize = width * height;
                int uvPlaneSize = uvWidth * uvHeight;

                int srcOffset = 0;
                int dstOffset = 0;

                // Convert Y plane
                for (int i = 0; i < yPlaneSize; i++)
                {
                    ushort val16 = (ushort)(src16[srcOffset] | (src16[srcOffset + 1] << 8));
                    dst8[dstOffset++] = (byte)(val16 >> 8); // or (val16 + 128) >> 8
                    srcOffset += 2;
                }

                // Convert U plane
                for (int i = 0; i < uvPlaneSize; i++)
                {
                    ushort val16 = (ushort)(src16[srcOffset] | (src16[srcOffset + 1] << 8));
                    dst8[dstOffset++] = (byte)(val16 >> 8);
                    srcOffset += 2;
                }

                // Convert V plane
                for (int i = 0; i < uvPlaneSize; i++)
                {
                    ushort val16 = (ushort)(src16[srcOffset] | (src16[srcOffset + 1] << 8));
                    dst8[dstOffset++] = (byte)(val16 >> 8);
                    srcOffset += 2;
                }
            }


            public FMFrameData DecodeFrameToYUV(byte[] frameData)
            {
                //Debug.Log("AV1 frameData _size: " + frameData.Length + " | " + FMMediaCore.GetHex(frameData));

                //int _yuvBufferSize = Width * Height * 3 / 2;
                int _rgbBufferSize = Width * Height * 6; //for RGB24
                GlobalPointerAllocation(_rgbBufferSize);

                FMFrameData _frame = new FMFrameData();
                try
                {
                    global_framePtr = FMCoreTools.ConvertToIntPtr(frameData, global_framePtr);
                    _frame.YUVPtr = global_yuvPtr;
                    _frame.ProtectYUVPtr = true;

                    int _frameSize = frameData.Length;
                    if (IncludeFMSuffix) _frameSize -= 4;
                    int _size = fmaom_decoder_decode(decoder, global_framePtr, _frameSize, _frame.YUVPtr, _rgbBufferSize);

                    if (_rgbBufferSize > 0 && _size > 32)
                    {
                        _frame.YUVLayout = FMYUVCore.FMYUVLayout.Planar;
                        _frame.Width = fmaom_decoder_getWidth(decoder);
                        _frame.Height = fmaom_decoder_getHeight(decoder);
                        //_frame.YUVPtrLength = _size;

                        //_frame.ChromaSubsampling = FMYUVCore.FMChromaSubsampling.Subsampling420;
                        _frame.ChromaSubsampling = (FMYUVCore.FMChromaSubsampling)fmaom_decoder_getSubsample(decoder);
                        _frame.YUVPtrLength = _rgbBufferSize;


                        //Debug.Log("av1 _size: " + _size + " | " + _frame.ChromaSubsampling + " | " + fmaom_decoder_getBitDepth(decoder));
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