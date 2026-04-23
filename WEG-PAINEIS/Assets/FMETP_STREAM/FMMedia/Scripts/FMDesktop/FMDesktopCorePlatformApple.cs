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
using FMSolution.FMMedia;

namespace FMSolution.FMDesktop
{
    public class FMDesktopCorePlatformApple
    {
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX || true
        private const string libName = "libfmmedia";

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern Int32 fmdesktopmac_reader_getDisplayCount();
        public static int GetMonitorCount()
        {
            //clamp it as 1, assumed that there is VM desktop available
            return (int)Mathf.Clamp(fmdesktopmac_reader_getDisplayCount(), 1, 8);
        }

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int fmdesktopmac_reader_setLogBuffer(IntPtr reader, IntPtr logPtr, int logSize);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr fmdesktopmac_reader_create(int displayIndex, int showCursor, int supportHiDPI, int supportNativeTexture);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int fmdesktopmac_reader_open(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void fmdesktopmac_reader_close(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern UIntPtr fmdesktopmac_reader_getFrame(IntPtr reader, IntPtr frameBuffer, int frameBufferSize);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr fmdesktopmac_reader_getFrameNativeTexturePtr(IntPtr reader);


        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopmac_reader_getFrameOriginX(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopmac_reader_getFrameOriginY(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopmac_reader_getFrameWidth(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopmac_reader_getFrameHeight(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopmac_reader_getFrameColorFormat(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopmac_reader_getFrameStride(IntPtr reader);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern UIntPtr fmdesktopmac_reader_getCursor(IntPtr reader, IntPtr cursorBuffer, int cursorBufferSize);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopmac_reader_getCursorWidth(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopmac_reader_getCursorHeight(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopmac_reader_getCursorPositionX(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopmac_reader_getCursorPositionY(IntPtr reader);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopmac_reader_getMonitorDPIX(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopmac_reader_getMonitorDPIY(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern float fmdesktopmac_reader_getFrameScaleFactor(IntPtr reader);

        public class FMDesktopReader : FMDesktopCore.FMDesktopReader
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
                    if (reader != IntPtr.Zero) { fmdesktopmac_reader_close(reader); reader = IntPtr.Zero; }
                    //AppendQueueInputYUV.Clear();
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

            private IntPtr reader = IntPtr.Zero;
            public override bool Open(int inputDisplayIndex, bool inputShowCursor, bool inputSupportHiDPI, bool inputSupportNativeTexture, Action<FMFrameData> inputCallback)
            {
                CallbackAction = inputCallback;
                DisplayIndex = inputDisplayIndex;
                ShowCursor = inputShowCursor;
                SupportHiDPI = inputSupportHiDPI;
                SupportNativeTexture = inputSupportNativeTexture;

                InitAsyncTokenSource();
                bool _success = false;

                int _displayCount = fmdesktopmac_reader_getDisplayCount();
                if (DisplayIndex >= _displayCount)
                {
                    Debug.Log(DisplayIndex + "fallback to default: " + 0 + " | " + _displayCount);
                    DisplayIndex = 0;
                }
                reader = fmdesktopmac_reader_create(DisplayIndex, ShowCursor ? 1 : 0, SupportHiDPI ? 1 : 0, SupportNativeTexture ? 1 : 0);

                if (logPtr == IntPtr.Zero) logPtr = FMCoreTools.FMMarshal.AllocHGlobal(logSize);
                fmdesktopmac_reader_setLogBuffer(reader, logPtr, logSize);

                int _result = fmdesktopmac_reader_open(reader);
                Debug.Log("LOG: " + _result + " | " + GetLogString());

                if (reader != IntPtr.Zero && _result == 0) _success = true;

                if (_success)
                {
                    Origin.x = fmdesktopmac_reader_getFrameOriginX(reader);
                    Origin.y = fmdesktopmac_reader_getFrameOriginY(reader);

                    Width = fmdesktopmac_reader_getFrameWidth(reader);
                    Height = fmdesktopmac_reader_getFrameHeight(reader);

                    DPI.x = fmdesktopmac_reader_getMonitorDPIX(reader);
                    DPI.y = fmdesktopmac_reader_getMonitorDPIX(reader);

                    FrameScaleFactor = fmdesktopmac_reader_getFrameScaleFactor(reader);
                }

                Debug.Log("FMDESKTOP(MAC): " + _result);
                Ready = _success;
                return _success;
            }

            public override void Capture(bool asyncMode)
            {
                CaptureFrame(asyncMode);
            }

            public void CaptureFrame(bool asyncMode)
            {
                if (!Ready) return;
                if (!Encoding)
                {
                    Encoding = true;
                    if (asyncMode) { _ = Task.Run(() => { CaptureFrameTask(); }); }
                    else { CaptureFrameTask(); }
                    //Encoding = false;
                }
            }
            public void CaptureFrameTask()
            {
                FMFrameData _frame = new FMFrameData();
                try
                {
                    if (SupportNativeTexture)
                    {
                        IntPtr _nativeTexturePtr = fmdesktopmac_reader_getFrameNativeTexturePtr(reader);
                        if (_nativeTexturePtr != IntPtr.Zero)
                        {
                            _frame.FramePtr = _nativeTexturePtr;
                            _frame.FramePtrLength = -1;
                        }
                    }
                    else
                    {
                        int _frameSize = Width * Height * 4;
                        GlobalPointerAllocation(_frameSize); //BGRA

                        //get Frame
                        {
                            UIntPtr _sizeT = fmdesktopmac_reader_getFrame(reader, global_framePtr, _frameSize);
                            int _size = (int)((ulong)_sizeT);
                            if (_size > 16)
                            {
                                _frame.FramePtr = global_framePtr;
                                _frame.FramePtrLength = _size;
                                //_frame.ProtectFramePtr = true;
                            }
                        }
                    }

                    if (_frame.FramePtrLength != 0)
                    {
                        Width = fmdesktopmac_reader_getFrameWidth(reader);
                        Height = fmdesktopmac_reader_getFrameHeight(reader);
                        _frame.Width = Width;
                        _frame.Height = Height;
                        _frame.Stride = fmdesktopmac_reader_getFrameStride(reader);
                        int _colorFormat = fmdesktopmac_reader_getFrameColorFormat(reader);
                        _frame.ProtectFramePtr = true;
                    }

                    CursorPosition.x = fmdesktopmac_reader_getCursorPositionX(reader);
                    CursorPosition.y = fmdesktopmac_reader_getCursorPositionY(reader);
                }
                catch { }
                finally { }
                Encoding = false;
                Callback(_frame);
            }
        }
#endif
    }
}