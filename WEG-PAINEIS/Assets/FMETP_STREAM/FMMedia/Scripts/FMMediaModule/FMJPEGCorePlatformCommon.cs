using System;
using System.Runtime.InteropServices;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;

namespace FMSolution.FMMedia
{
    public class FMJPEGCorePlatformCommon
    {
        //try filter out iOS, as the libjpeg version conflict issue
        //will use apple's native jpeg encode method
        // #if !UNITY_IOS && !UNITY_EDITOR
#if UNITY_WEBGL && !UNITY_EDITOR
#elif (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
#else

//#if (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
//        private const string libName = "__Internal";
//#else
//        private const string libName = "libfmmedia";
//#endif
        private const string libName = "libfmmedia";

#region FMJPEG

#region NativeFunction
        //[DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        //private static extern void fmjpeg_free_memory(IntPtr buffer);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr fmjpeg_encoder_create();
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int fmjpeg_encoder_open(IntPtr handle);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void fmjpeg_encoder_close(IntPtr handle);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern UIntPtr fmjpeg_encoder_encode(IntPtr handle, IntPtr yuvPtr, int width, int height, int quality, int chromaSubsampling, bool enableOptimize, IntPtr jpegBuffer);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr fmjpeg_decoder_create();
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int fmjpeg_decoder_open(IntPtr handle);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void fmjpeg_decoder_close(IntPtr handle);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern UIntPtr fmjpeg_decoder_decode(IntPtr handle, IntPtr jpegPtr, UIntPtr jpegSize, IntPtr yuvBuffer, int yuvBufferSize);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern UIntPtr fmjpeg_decoder_getYUVSize(IntPtr handle, IntPtr jpegPtr, int jpegSize);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int fmjpeg_decoder_getWidth(IntPtr handle);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int fmjpeg_decoder_getHeight(IntPtr handle);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int fmjpeg_decoder_getPad(IntPtr handle);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int fmjpeg_decoder_getSubsample(IntPtr handle);
#endregion

        public class FMJPEGEncoder : FMJPEGCore.FMJPEGEncoder
        {
            public override void Dispose()
            {
                if (disposed) return;
                disposed = true;
                try
                {
                    if (tjHandle != IntPtr.Zero) { fmjpeg_encoder_close(tjHandle); tjHandle = IntPtr.Zero; }
                    AppendQueueFMFrame.Clear();
                    GlobalPointerDispose();
                }
                finally
                {
                    GC.SuppressFinalize(this);
                }
            }

            private IntPtr tjHandle = IntPtr.Zero;
            public override bool Open(Action<byte[]> inputCallback, UInt16 inputLabel)
            {
                Label = inputLabel;
                CallbackAction = inputCallback;

                bool _success = false;
                try
                {
                    tjHandle = fmjpeg_encoder_create();
                    int _result = fmjpeg_encoder_open(tjHandle);
                    if (tjHandle != IntPtr.Zero && _result == 0) _success = true;
                    if (_result != 0) fmjpeg_encoder_close(tjHandle);
                    Debug.Log($@"FMLOG: JPEG Encoder Open result: " + _result);

                }
                catch
                {
                    fmjpeg_encoder_close(tjHandle);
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
                if (tjHandle == IntPtr.Zero) return;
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
                    UIntPtr _sizeTResult = fmjpeg_encoder_encode(tjHandle, global_yuvPtr, inputFrame.Width, inputFrame.Height, inputFrame.Quality, (int)inputFrame.ChromaSubsampling, (inputFrame.CompressionMode == FMMediaCompressionMode.OptimizeForSize), global_jpegPtr);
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
                    if (tjHandle != IntPtr.Zero) { fmjpeg_decoder_close(tjHandle); tjHandle = IntPtr.Zero; }
                    AppendQueueInputJPEGBuffer.Clear();
                    GlobalPointerDispose();
                }
                finally
                {
                    GC.SuppressFinalize(this);
                }
            }

            private IntPtr tjHandle = IntPtr.Zero;
            public override bool Open(Action<FMFrameData> inputCallback, UInt16 inputLabel)
            {
                Label = inputLabel;
                CallbackAction = inputCallback;

                InitAsyncTokenSource();

                bool _success = false;
                try
                {
                    tjHandle = fmjpeg_decoder_create();
                    int _result = fmjpeg_decoder_open(tjHandle);
                    if (tjHandle != IntPtr.Zero && _result == 0) _success = true;
                    if (_result != 0) fmjpeg_decoder_close(tjHandle);
                    Debug.Log($@"FMLOG: JPEG Decoder Open result: " + _result);
                }
                catch
                {
                    fmjpeg_decoder_close(tjHandle);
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
                if (tjHandle == IntPtr.Zero) return;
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

                int _rgbBufferSize = Width * Height * 3; //for RGB24
                GlobalPointerAllocation(_rgbBufferSize);
                FMFrameData _frame = new FMFrameData();
                try
                {
                    global_jpegPtr = FMCoreTools.ConvertToIntPtr(inputJPEG, global_jpegPtr);
                    UIntPtr _yuvSizeResult = fmjpeg_decoder_getYUVSize(tjHandle, global_jpegPtr, inputJPEG.Length);
                    int _yuvBufferSize = (int)((ulong)_yuvSizeResult);

                    if (_yuvBufferSize > 0)
                    {
                        _frame.YUVLayout = FMYUVCore.FMYUVLayout.Planar;
                        _frame.Width = fmjpeg_decoder_getWidth(tjHandle);
                        _frame.Height = fmjpeg_decoder_getHeight(tjHandle);
                        _frame.ChromaSubsampling = (FMYUVCore.FMChromaSubsampling)fmjpeg_decoder_getSubsample(tjHandle);
                        //fmjpeg_decoder_getPad(tjHandle);
                    }

                    _frame.YUVPtr = global_yuvPtr;
                    _frame.ProtectYUVPtr = true;

                    UIntPtr _sizeT = fmjpeg_decoder_decode(tjHandle, global_jpegPtr, (UIntPtr)inputJPEG.Length, _frame.YUVPtr, _rgbBufferSize);
                    int _size = (int)((ulong)_sizeT);
                    if ( _size > 16)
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