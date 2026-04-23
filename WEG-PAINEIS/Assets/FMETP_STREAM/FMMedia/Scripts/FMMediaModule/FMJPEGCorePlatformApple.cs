using System;
using System.Runtime.InteropServices;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;

namespace FMSolution.FMMedia
{
    public class FMJPEGCorePlatformApple
    {
        //#if (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
        //        private const string libName = "__Internal";
        //#else
        //        private const string libName = "libfmmedia";
        //#endif

#if UNITY_WEBGL && !UNITY_EDITOR
#elif (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR || (UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX)

#if (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
        private const string libName = "__Internal";
#else
        private const string libName = "libfmmedia";
#endif

        #region FMJPEG

        #region NativeFunction
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr fmjpegapplenative_encoder_create();
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int fmjpegapplenative_encoder_open(IntPtr encoderPtr);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void fmjpegapplenative_encoder_close(IntPtr encoderPtr);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern UIntPtr fmjpegapplenative_encoder_encode(IntPtr encoderPtr, IntPtr pixelPtr, int width, int height, int pixelFormat, int quality, IntPtr outputBuffer);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr fmjpegapplenative_decoder_create();
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int fmjpegapplenative_decoder_open(IntPtr decoderPtr);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void fmjpegapplenative_decoder_close(IntPtr decoderPtr);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern UIntPtr fmjpegapplenative_decoder_decode(IntPtr decoderPtr, IntPtr encodedPtr, UIntPtr encodedSize, IntPtr outputBuffer, int outputBufferSize);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern UIntPtr fmjpegapplenative_decoder_getYUVSize(IntPtr decoderPtr, IntPtr encodedPtr, UIntPtr encodedSize);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int fmjpegapplenative_decoder_getWidth(IntPtr decoderPtr);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int fmjpegapplenative_decoder_getHeight(IntPtr decoderPtr);

        #endregion

        public class FMJPEGEncoder : FMJPEGCore.FMJPEGEncoder
        {
            public override void Dispose()
            {
                if (disposed) return;
                disposed = true;
                try
                {
                    if (encoderPtr != IntPtr.Zero) { fmjpegapplenative_encoder_close(encoderPtr); encoderPtr = IntPtr.Zero; }
                    AppendQueueFMFrame.Clear();
                    GlobalPointerDispose();
                }
                finally
                {
                    GC.SuppressFinalize(this);
                }
            }

            private IntPtr encoderPtr = IntPtr.Zero;
            public override bool Open(Action<byte[]> inputCallback, UInt16 inputLabel)
            {
                Label = inputLabel;
                CallbackAction = inputCallback;

                bool _success = false;
                try
                {
                    encoderPtr = fmjpegapplenative_encoder_create();
                    int _result = fmjpegapplenative_encoder_open(encoderPtr);
                    if (encoderPtr != IntPtr.Zero && _result == 0) _success = true;
                    if (_result != 0) fmjpegapplenative_encoder_close(encoderPtr);
                    Debug.Log($@"FMLOG: JPEG Encoder(Apple) Open result: " + _result);

                }
                catch
                {
                    fmjpegapplenative_encoder_close(encoderPtr);
                }

                Ready = _success;
                return _success;
            }
            public override void Encode(byte[] inputRawData, int inputWidth, int inputHeight, int inputQuality, FMYUVCore.FMChromaSubsampling inputChromaSubsampling, FMMediaCompressionMode compressionMode, bool asyncMode)
            {
                if (inputRawData == null) return;
                EncodeYUVToJPEG(inputRawData, inputWidth, inputHeight, inputQuality, inputChromaSubsampling, compressionMode, asyncMode);
            }

            private void EncodeYUVToJPEG(byte[] inputYUV, int inputWidth, int inputHeight, int inputQuality, FMYUVCore.FMChromaSubsampling inputChromaSubsampling, FMMediaCompressionMode compressionMode, bool asyncMode)
            {
                if (encoderPtr == IntPtr.Zero) return;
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
                    if (asyncMode) { _ = Task.Run(() => { EncodeYUVToJPEGTask(GetTheLatestFMFrame()); }); }
                    else { EncodeYUVToJPEGTask(GetTheLatestFMFrame()); }
                    //Encoding = false;
                }
            }

            private void EncodeYUVToJPEGTask(FMFrameData inputFrame)
            {
                GlobalPointerAllocation(inputFrame.YUVData.Length);
                byte[] _jpegFrame = null;
                try
                {
                    global_yuvPtr = FMCoreTools.ConvertToIntPtr(inputFrame.YUVData, global_yuvPtr);
                    UIntPtr _sizeTResult = fmjpegapplenative_encoder_encode(encoderPtr, global_yuvPtr, inputFrame.Width, inputFrame.Height, (int)0, inputFrame.Quality, global_jpegPtr);

                    ulong _size = (ulong)_sizeTResult;
                    if (global_jpegPtr != IntPtr.Zero && _size > 0) _jpegFrame = FMCoreTools.ConvertToByteArray(global_jpegPtr, (int)_size);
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
                    if (decoderPtr != IntPtr.Zero) { fmjpegapplenative_decoder_close(decoderPtr); decoderPtr = IntPtr.Zero; }
                    AppendQueueInputJPEGBuffer.Clear();
                    GlobalPointerDispose();
                }
                finally
                {
                    GC.SuppressFinalize(this);
                }
            }

            private IntPtr decoderPtr = IntPtr.Zero;
            public override bool Open(Action<FMFrameData> inputCallback, UInt16 inputLabel)
            {
                Label = inputLabel;
                CallbackAction = inputCallback;

                InitAsyncTokenSource();

                bool _success = false;
                try
                {
                    decoderPtr = fmjpegapplenative_decoder_create();
                    int _result = fmjpegapplenative_decoder_open(decoderPtr);
                    if (decoderPtr != IntPtr.Zero && _result == 0) _success = true;
                    if (_result != 0) fmjpegapplenative_decoder_close(decoderPtr);
                    Debug.Log($@"FMLOG: JPEG Decoder(Apple) Open result: " + _result);
                }
                catch
                {
                    fmjpegapplenative_decoder_close(decoderPtr);
                }

                Ready = _success;
                return _success;
            }

            public override void Decode(byte[] inputJPEGBuffer, bool asyncMode)
            {
                DecodeJPEGToYUVAsync(inputJPEGBuffer, asyncMode);
            }
            private async void DecodeJPEGToYUVAsync(byte[] inputJPEGBuffer, bool asyncMode)
            {
                if (decoderPtr == IntPtr.Zero) return;
                if (AppendQueueInputJPEGBuffer.Count < 2) AppendQueueInputJPEGBuffer.Enqueue(inputJPEGBuffer);
                if (!Decoding)
                {
                    Decoding = true;
                    FMFrameData _frame = new FMFrameData();
                    if (asyncMode) { _frame = await Task<FMFrameData>.Run(() => { return DecodeJPEGToYUV(GetTheLatestJPEG()); }); }
                    else { _frame = DecodeJPEGToYUV(GetTheLatestJPEG()); }

                    Callback(_frame);
                    Decoding = false;
                }
                await FMCoreTools.AsyncTask.Yield();
            }

            private FMFrameData DecodeJPEGToYUV(byte[] inputJPEG)
            {
                if (FMJPEGCore.TryGetJPEGSize(inputJPEG, out int _width, out int _height))
                {
                    Width = _width;
                    Height = _height;
                }

                int _rgbBufferSize = Width * Height * 4; //for RGB24
                GlobalPointerAllocation(_rgbBufferSize);
                FMFrameData _frame = new FMFrameData();
                try
                {
                    global_jpegPtr = FMCoreTools.ConvertToIntPtr(inputJPEG, global_jpegPtr);
                    UIntPtr _yuvSizeResult = fmjpegapplenative_decoder_getYUVSize(decoderPtr, global_jpegPtr, (UIntPtr)inputJPEG.Length);
                    int _yuvBufferSize = (int)((ulong)_yuvSizeResult);

                    if (_yuvBufferSize > 0)
                    {
                        _frame.YUVLayout = FMYUVCore.FMYUVLayout.None;
                        _frame.Width = fmjpegapplenative_decoder_getWidth(decoderPtr);
                        _frame.Height = fmjpegapplenative_decoder_getHeight(decoderPtr);
                        //_frame.ChromaSubsampling = (FMYUVCore.FMChromaSubsampling)fmjpegapplenative_decoder_getSubsample(decoderPtr);
                        //fmjpeg_decoder_getPad(encoderPtr);

                        _frame.ChromaSubsampling = FMYUVCore.FMChromaSubsampling.Subsampling420;
                    }

                    _frame.YUVPtr = global_yuvPtr;
                    _frame.ProtectYUVPtr = true;

                    UIntPtr _sizeT = fmjpegapplenative_decoder_decode(decoderPtr, global_jpegPtr, (UIntPtr)inputJPEG.Length, _frame.YUVPtr, _rgbBufferSize);
                    int _size = (int)((ulong)_sizeT);
                    if (_size > 16)
                    {
                        _frame.YUVPtrLength = _rgbBufferSize;//for RGB24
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
        #endregion
#endif
    }
}