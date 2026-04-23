using System;
using System.Runtime.InteropServices;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace FMSolution.FMMedia
{
    public class FMJPEGCorePlatformWebGL
    {
#if !UNITY_WEBGL || UNITY_EDITOR //FM Notes: stripped in build bug, with #if UNITY_WEBGL || !UNITY_EDITOR
#else
        #region Native Library
        [DllImport("__Internal")] private static extern void fmmedia_free(int ptr);
        [DllImport("__Internal")] private static extern void FMCoreTools_WebGLRemoveScriptById(string _id);
        [DllImport("__Internal")] private static extern void FMCoreTools_WebGLAddScript_2021_2(string _innerHTML, string _src, string _id = "", string _onloadFunction = "");
        [DllImport("__Internal")] private static extern void fmjpeg_encoder_close(int _label);
        [DllImport("__Internal")] private static extern int fmjpeg_encoder_encode(int label, int yuvPtr, int yuvSize, int width, int height, int quality, int chromaSubsampling, bool enableOptimize, int outputPtr);

        [DllImport("__Internal")] private static extern void fmjpeg_decoder_close(int label);
        //[DllImport("__Internal")] private static extern int fmjpeg_decoder_decode(int label, int jpegPtr, int jpegSize, int outputPtr);
        [DllImport("__Internal")] private static extern int fmjpeg_decoder_getYUVSize(int label, int jpegPtr, int jpegSize);
        [DllImport("__Internal")] private static extern int fmjpeg_decoder_decode(int label, int outputPtr);

        [DllImport("__Internal")] private static extern int fmjpeg_decoder_getWidth(int label);
        [DllImport("__Internal")] private static extern int fmjpeg_decoder_getHeight(int label);
        [DllImport("__Internal")] private static extern int fmjpeg_decoder_getSubsample(int label);

        private static string initialisedJavascript = null;
        private static void initialiseFMJPEGJavascript()
        {
            if (string.IsNullOrEmpty(initialisedJavascript))
            {
                FMMediaCore.LoadModuleLibfmmedia();

                initialisedJavascript += FMMediaCoreJS.fmjpegEncoderJS;
                FMCoreTools_WebGLAddScript_2021_2(FMMediaCoreJS.fmjpegEncoderJS, "");
                Debug.Log("2: " + FMMediaCoreJS.fmjpegEncoderJS);

                initialisedJavascript += FMMediaCoreJS.fmjpegDecoderJS;
                FMCoreTools_WebGLAddScript_2021_2(FMMediaCoreJS.fmjpegDecoderJS, "");
                Debug.Log("3: " + FMMediaCoreJS.fmjpegDecoderJS);


                initialisedJavascript += FMMediaCoreJS.fmjpeg_core_InitJS;
                FMCoreTools_WebGLAddScript_2021_2(FMMediaCoreJS.fmjpeg_core_InitJS, "");
                Debug.Log("4: " + FMMediaCoreJS.fmjpeg_core_InitJS);

                //Debug.Log(javascript);
            }
        }

        private static void fmjpeg_encoder_open(UInt16 inputLabel, ref string webID)
        {
            if (!string.IsNullOrEmpty(initialisedJavascript))
            {
                string _js = FMMediaCoreJS.fmjpegEncoderCreateJS(inputLabel);
                //if (!initialisedJavascript.Contains(_js))
                {
                    //initialisedJavascript += _js;
                    FMCoreTools_WebGLAddScript_2021_2(_js, "", webID = "fmjpeg_encoder_" + FMMediaCore.GetWebID());
                }
            }
        }
        private static void fmjpeg_decoder_open(UInt16 inputLabel, ref string webID)
        {
            if (!string.IsNullOrEmpty(initialisedJavascript))
            {
                string _js = FMMediaCoreJS.fmjpegDecoderCreateJS(inputLabel);
                //if (!initialisedJavascript.Contains(_js))
                {
                    //initialisedJavascript += _js;
                    FMCoreTools_WebGLAddScript_2021_2(_js, "", webID = "fmjpeg_decoder_" + FMMediaCore.GetWebID());
                }
            }
        }


        #endregion

        public class FMJPEGEncoder : FMJPEGCore.FMJPEGEncoder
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
                    fmjpeg_encoder_close(Label);
                    FMCoreTools_WebGLRemoveScriptById(webID);
                    AppendQueueFMFrame.Clear();
                    GlobalPointerDispose();
                }
                finally
                {
                    GC.SuppressFinalize(this);
                }
            }

            public override bool Open(Action<byte[]> inputCallback, UInt16 inputLabel)
            {
                Label = inputLabel;
                CallbackAction = inputCallback;
                bool _success = false;
                try
                {
                    //Init JS library
                    InitAsyncTokenSource();
                    OpenAsync();
                    _success = true;
                }
                catch { }
                return _success;
            }

            private string webID;
            private bool opened = false;
            private async void OpenAsync()
            {
                if (opened) return;
                opened = true;

                initialiseFMJPEGJavascript();

                while (!stoppedOrCancelled() && !FMMediaCore.IsModuleLibfmmediaDefined()) await FMCoreTools.AsyncTask.Delay(5);
                if (stoppedOrCancelled()) return;
                await FMCoreTools.AsyncTask.Yield();

                fmjpeg_encoder_open(Label, ref webID);

                Ready = true;
                Debug.Log("fmjpeg_encoder_open?: " + Ready);
            }

            public override void Encode(byte[] inputRawData, int inputWidth, int inputHeight, int inputQuality, FMYUVCore.FMChromaSubsampling inputChromaSubsampling, FMMediaCompressionMode compressionMode, bool asyncMode)
            {
                if (inputRawData == null) return;
                EncodeYUV2JPEG(inputRawData, inputWidth, inputHeight, inputQuality, inputChromaSubsampling, compressionMode, asyncMode);
            }

            private void EncodeYUV2JPEG(byte[] inputYUV, int inputWidth, int inputHeight, int inputQuality, FMYUVCore.FMChromaSubsampling inputChromaSubsampling, FMMediaCompressionMode compressionMode, bool asyncMode)
            {
                if (GetFMFrameCount() < 2)
                {
                    FMFrameData _frame = new FMFrameData();
                    _frame.YUVData = inputYUV;
                    _frame.Width = inputWidth;
                    _frame.Height = inputHeight;
                    _frame.Quality = inputQuality;
                    _frame.ChromaSubsampling = inputChromaSubsampling;
                    _frame.CompressionMode = compressionMode;
                    AppendQueueFMFrame.Enqueue(_frame);
                }
                if (!Encoding)
                {
                    Encoding = true;
                    EncodeYUVToJPEGAsync(GetTheLatestFMFrame());
                    //Encoding = false;
                }
            }

            private void EncodeYUVToJPEGAsync(FMFrameData inputFrame)
            {
                GlobalPointerAllocation(inputFrame.YUVData.Length);
                byte[] _jpegFrame = null;
                try
                {
                    global_yuvPtr = FMCoreTools.ConvertToIntPtr(inputFrame.YUVData, global_yuvPtr);
                    int _size = fmjpeg_encoder_encode(Label, global_yuvPtr.ToInt32(), inputFrame.YUVData.Length, inputFrame.Width, inputFrame.Height, inputFrame.Quality, (int)inputFrame.ChromaSubsampling, (inputFrame.CompressionMode == FMMediaCompressionMode.OptimizeForSize), global_jpegPtr.ToInt32());
                    if (_size > 0) _jpegFrame = FMCoreTools.ConvertToByteArray(global_jpegPtr, (int)_size);
                }
                catch { }

                Encoding = false;
                Callback(_jpegFrame);
            }
        }

        public class FMJPEGDecoder : FMJPEGCore.FMJPEGDecoder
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
                    fmjpeg_decoder_close(Label);
                    FMCoreTools_WebGLRemoveScriptById(webID);
                    GlobalPointerDispose();
                }
                finally
                {
                    GC.SuppressFinalize(this);
                }
            }

            public override bool Open(Action<FMFrameData> inputCallback, UInt16 inputLabel)
            {
                Label = inputLabel;
                CallbackAction = inputCallback;
                bool _success = false;
                try
                {
                    //Init JS library
                    InitAsyncTokenSource();
                    OpenAsync();
                    _success = true;
                }
                catch { }
                return _success;
            }

            private string webID;
            private bool opened = false;
            private async void OpenAsync()
            {
                if (opened) return;
                opened = true;

                initialiseFMJPEGJavascript();

                while (!stoppedOrCancelled() && !FMMediaCore.IsModuleLibfmmediaDefined()) await FMCoreTools.AsyncTask.Delay(5);
                if (stoppedOrCancelled()) return;
                await FMCoreTools.AsyncTask.Yield();

                fmjpeg_decoder_open(Label, ref webID);

                Ready = true;
                Debug.Log("fmjpeg_encoder_open?: " + Ready);
            }


            public override void Decode(byte[] inputJPEGBuffer, bool asyncMode)
            {
                DecodeJPEGToYUVAsync(inputJPEGBuffer, asyncMode);
            }

            private async void DecodeJPEGToYUVAsync(byte[] inputJPEGBuffer, bool asyncMode)
            {
                AppendQueueInputJPEGBuffer.Enqueue(inputJPEGBuffer);
                if (!Decoding)
                {
                    Decoding = true;
                    Callback(DecodeJPEGToYUVTask(GetTheLatestJPEG()));
                    Decoding = false;
                }
                await FMCoreTools.AsyncTask.Yield();
            }

            private FMFrameData DecodeJPEGToYUVTask(byte[] inputJPEG)
            {
                if (FMJPEGCore.TryGetJPEGSize(inputJPEG, out int _width, out int _height))
                {
                    Width = _width;
                    Height = _height;
                }

                int _rgbBufferSize = Width * Height * 3; //for RGB24
                GlobalPointerAllocation(_rgbBufferSize);
                FMFrameData _frame = new FMFrameData();
                try
                {
                    global_jpegPtr = FMCoreTools.ConvertToIntPtr(inputJPEG, global_jpegPtr);
                    int _yuvBufferSize = fmjpeg_decoder_getYUVSize(Label, global_jpegPtr.ToInt32(), inputJPEG.Length);

                    if (_yuvBufferSize > 0)
                    {
                        _frame.YUVLayout = FMYUVCore.FMYUVLayout.Planar;
                        _frame.Width = fmjpeg_decoder_getWidth(Label);
                        _frame.Height = fmjpeg_decoder_getHeight(Label);
                        _frame.ChromaSubsampling = (FMYUVCore.FMChromaSubsampling)fmjpeg_decoder_getSubsample(Label);
                        //fmjpeg_decoder_getPad(tjHandle);
                    }

                    _frame.YUVPtr = global_yuvPtr;
                    _frame.ProtectYUVPtr = true;

                    //int _size = fmjpeg_decoder_decode(Label, global_jpegPtr.ToInt32(), inputJPEG.Length, _frame.YUVPtr.ToInt32());
                    int _size = fmjpeg_decoder_decode(Label, _frame.YUVPtr.ToInt32());
                    if (_size > 16)
                    {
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