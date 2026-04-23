using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;


namespace FMSolution.FMMedia
{
    public class FMVPXCorePlatformWebGL
    {
#if !UNITY_WEBGL || UNITY_EDITOR //FM Notes: stripped in build bug, with #if UNITY_WEBGL || !UNITY_EDITOR
#else
        [DllImport("__Internal")] private static extern void fmmedia_free(int ptr);
        [DllImport("__Internal")] private static extern void FMCoreTools_WebGLRemoveScriptById (string _id);
        [DllImport("__Internal")] private static extern void FMCoreTools_WebGLAddScript_2021_2(string _innerHTML, string _src, string _id="", string _onloadFunction="");

        [DllImport("__Internal")] private static extern int fmvpx_encoder_close(int label);
        [DllImport("__Internal")] private static extern int fmvpx_encoder_encode(int label, int yuvPtr, int yuvSize, int width, int height, float timestamp, int outputPtr);

        [DllImport("__Internal")] private static extern int fmvpx_decoder_close(int label);
        [DllImport("__Internal")] private static extern int fmvpx_decoder_decode(int label, int jpegPtr, int jpegSize, int outputPtr);

        [DllImport("__Internal")] private static extern int fmvpx_decoder_getWidth(int label);
        [DllImport("__Internal")] private static extern int fmvpx_decoder_getHeight(int label);
        [DllImport("__Internal")] private static extern int fmvpx_decoder_getSubsample(int label);

        private static string initialisedJavascript = null;
        private static void initialiseFMVPXJavascript()
        {
            if (string.IsNullOrEmpty(initialisedJavascript))
            {
                FMMediaCore.LoadModuleLibfmmedia();

                initialisedJavascript += FMMediaCoreJS.fmvpxEncoderJS;
                FMCoreTools_WebGLAddScript_2021_2(FMMediaCoreJS.fmvpxEncoderJS, "");
                Debug.Log("2: " + FMMediaCoreJS.fmvpxEncoderJS);

                initialisedJavascript += FMMediaCoreJS.fmvpxDecoderJS;
                FMCoreTools_WebGLAddScript_2021_2(FMMediaCoreJS.fmvpxDecoderJS, "");
                Debug.Log("3: " + FMMediaCoreJS.fmvpxDecoderJS);


                initialisedJavascript += FMMediaCoreJS.fmvpx_core_InitJS;
                FMCoreTools_WebGLAddScript_2021_2(FMMediaCoreJS.fmvpx_core_InitJS, "");
                Debug.Log("4: " + FMMediaCoreJS.fmvpx_core_InitJS);
            }
        }

        private static void fmvpx_encoder_open(UInt16 inputLabel, int inputWidth, int inputHeight, int inputFramerate, int inputBitrate, int inputChromaSubsampling, int maxKeyframeInterval, int motionEstimationLevel, int encodingPassCount, int threadCount, int vpxVersion, ref string webID)
        {
            if (!string.IsNullOrEmpty(initialisedJavascript))
            {
                string _js = FMMediaCoreJS.fmvpxEncoderCreateJS(inputLabel, inputWidth, inputHeight, inputFramerate, inputBitrate, inputChromaSubsampling, maxKeyframeInterval, motionEstimationLevel, encodingPassCount, threadCount, vpxVersion);
                FMCoreTools_WebGLAddScript_2021_2(_js, "", webID = "fmvpx_encoder_" + FMMediaCore.GetWebID());
            }
        }
        private static void fmvpx_decoder_open(UInt16 inputLabel, int inputWidth, int inputHeight, int vpxVersion, ref string webID)
        {
            if (!string.IsNullOrEmpty(initialisedJavascript))
            {
                string _js = FMMediaCoreJS.fmvpxDecoderCreateJS(inputLabel, inputWidth, inputHeight, vpxVersion);
                FMCoreTools_WebGLAddScript_2021_2(_js, "", webID = "fmvpx_decoder_" + FMMediaCore.GetWebID());
            }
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
                    fmvpx_encoder_close(Label);
                    FMCoreTools_WebGLRemoveScriptById(webID);
                    GlobalPointerDispose();
                }
                finally
                {
                    GC.SuppressFinalize(this);
                }
            }

            public override void Release() { }
            public override void Close() { Dispose(); }

            public override bool Open(int inputWidth, int inputHeight, int inputFramerate, int inputBitrate, FMYUVCore.FMChromaSubsampling inputChromaSubsampling, int maxKeyframeInterval, int motionEstimationLevel, int encodingPassCount, int threadCount, FMMediaVPXVersion vpxVersion, Action<byte[]> inputCallback, UInt16 inputLabel)
            {
                VPXVersion = vpxVersion;
                ChromaSubsampling = inputChromaSubsampling;

                Label = inputLabel;
                CallbackAction = inputCallback;

                bool _success = false;
                try
                {
                    //Init JS library
                    InitAsyncTokenSource();
                    OpenAsync(inputWidth, inputHeight, inputFramerate, inputBitrate, inputChromaSubsampling, maxKeyframeInterval, motionEstimationLevel, encodingPassCount, threadCount, (int)vpxVersion);
                    _success = true;
                }
                catch { }
                return _success;
            }

            private string webID;
            private bool opened = false;
            private async void OpenAsync(int inputWidth, int inputHeight, int inputFramerate, int inputBitrate, FMYUVCore.FMChromaSubsampling inputChromaSubsampling, int maxKeyframeInterval, int motionEstimationLevel, int encodingPassCount, int threadCount, int vpxVersion)
            {
                if (opened) return;
                opened = true;

                Width = inputWidth;
                Height = inputHeight;
                Framerate = inputFramerate;
                Bitrate = inputBitrate;
                int _kbps = Mathf.CeilToInt(((float)Bitrate) / 1000f);

                initialiseFMVPXJavascript();

                while (!stoppedOrCancelled() && !FMMediaCore.IsModuleLibfmmediaDefined()) await FMCoreTools.AsyncTask.Delay(5);
                if (stoppedOrCancelled()) return;
                await FMCoreTools.AsyncTask.Yield();

                fmvpx_encoder_open(Label, inputWidth, inputHeight, inputFramerate, _kbps, (int)inputChromaSubsampling, maxKeyframeInterval, motionEstimationLevel, encodingPassCount, threadCount, vpxVersion, ref webID);
                await FMCoreTools.AsyncTask.Delay(5);
                await FMCoreTools.AsyncTask.Yield();

                Ready = true;
            }

            public override void Encode(byte[] inputRawData, bool asyncMode)
            {
                if (inputRawData == null) return;
                EncodeYUVToFrame(inputRawData, asyncMode);
            }
            private void EncodeYUVToFrame(byte[] inputYUV, bool asyncMode)
            {
                if (GetYUVCount() < 2) EnqueueYUV(inputYUV);
                if (!Encoding)
                {
                    Encoding = true;
                    EncodeYUVToFrameTask(GetTheLatestYUV());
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
                    int _size = fmvpx_encoder_encode(Label, global_yuvPtr.ToInt32(), inputYUV.YUVData.Length, Width, Height, inputYUV.Timestamp, global_framePtr.ToInt32());

                    if (IncludeFMSuffix) _size += 4;

                    if (global_framePtr != IntPtr.Zero && _size > 0) _frame = FMCoreTools.ConvertToByteArray(global_framePtr, (int)_size);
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
                finally { }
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
                    fmvpx_decoder_close(Label);
                    FMCoreTools_WebGLRemoveScriptById(webID);
                    GlobalPointerDispose();
                }
                finally
                {
                    GC.SuppressFinalize(this);
                }
            }

            public override void Release() { }
            public override void Close() { Dispose(); }

            public override bool Open(int inputWidth, int inputHeight, int threadCount, FMMediaVPXVersion vpxVersion,  Action<FMFrameData> inputCallback, UInt16 inputLabel)
            {
                VPXVersion = vpxVersion;

                Label = inputLabel;
                CallbackAction = inputCallback;
                Width = inputWidth;
                Height = inputHeight;

                bool _success = false;
                try
                {
                    //Init JS library
                    InitAsyncTokenSource();
                    OpenAsync(inputWidth, inputHeight, (int)vpxVersion);
                    _success = true;
                }
                catch { }
                return _success;
            }

            private string webID;
            private bool opened = false;
            private async void OpenAsync(int inputWidth, int inputHeight, int vpxVersion)
            {
                if (opened) return;
                opened = true;

                Width = inputWidth;
                Height = inputHeight;

                initialiseFMVPXJavascript();

                while (!stoppedOrCancelled() && !FMMediaCore.IsModuleLibfmmediaDefined()) await FMCoreTools.AsyncTask.Delay(5);
                if (stoppedOrCancelled()) return;
                await FMCoreTools.AsyncTask.Yield();

                fmvpx_decoder_open(Label, inputWidth, inputHeight, vpxVersion, ref webID);

                Ready = true;
            }

            public override void Decode(byte[] inputFrameData, bool asyncMode)
            {
                if (inputFrameData == null) return;
                DecodeFrameToYUVAsync(inputFrameData, asyncMode);
            }

            public async void DecodeFrameToYUVAsync(byte[] inputFrameData, bool asyncMode)
            {
                //if (decoder == IntPtr.Zero) return;
                AppendQueueInputFrameBuffer.Enqueue(inputFrameData);
                if (!Decoding)
                {
                    Decoding = true;
                    while (GetFrameCount() > 0 && !stoppedOrCancelled())
                    {
                        FMFrameData _frame = new FMFrameData();
                        if (AppendQueueInputFrameBuffer.TryDequeue(out byte[] _frameData)) _frame = DecodeFrameToYUVTask(_frameData);
                        Callback(_frame);
                        await FMCoreTools.AsyncTask.Delay(1);
                    }
                    Decoding = false;
                }
                await FMCoreTools.AsyncTask.Yield();
            }

            public FMFrameData DecodeFrameToYUVTask(byte[] frameData)
            {
                //int _yuvBufferSize = Width * Height * 3 / 2;
                int _rgbBufferSize = Width * Height * 3; //for RGB24
                GlobalPointerAllocation(_rgbBufferSize);

                FMFrameData _frame = new FMFrameData();
                try
                {
                    global_framePtr = FMCoreTools.ConvertToIntPtr(frameData, global_framePtr);
                    _frame.YUVPtr = global_yuvPtr;
                    _frame.ProtectYUVPtr = true;

                    int _size = fmvpx_decoder_decode(Label, global_framePtr.ToInt32(), frameData.Length, _frame.YUVPtr.ToInt32());
                    //if (_yuvBufferSize >= _size && _size > 0)
                    if (_rgbBufferSize > 0)
                    {
                        _frame.YUVLayout = FMYUVCore.FMYUVLayout.Planar;
                        _frame.Width = fmvpx_decoder_getWidth(Label);
                        _frame.Height = fmvpx_decoder_getHeight(Label);
                        //_frame.YUVPtrLength = _size;

                        _frame.ChromaSubsampling = (FMYUVCore.FMChromaSubsampling)fmvpx_decoder_getSubsample(Label);
                        _frame.YUVPtrLength = _rgbBufferSize;
                    }
                    else
                    {
                        _frame.Dispose();
                    }
                }
                catch { }
                finally { }
                return _frame;
            }
        }
        
#endif
    }
}