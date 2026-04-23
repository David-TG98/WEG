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
    public class FMDesktopCorePlatformLinux
    {
#if UNITY_STANDALONE_LINUX || UNITY_EDITOR_LINUX || true
        private const string libName = "libfmmedia";

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern Int32 fmdesktopx11_reader_getDisplayCount();
        public static int GetMonitorCount()
        {
            //clamp it as 1, assumed that there is VM desktop available
            return (int)Mathf.Clamp(fmdesktopx11_reader_getDisplayCount(), 1, 8);
        }

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int fmdesktopx11_reader_setLogBuffer(IntPtr reader, IntPtr logPtr, int logSize);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr fmdesktopx11_reader_create(int displayIndex, int showCursor);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int fmdesktopx11_reader_open(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void fmdesktopx11_reader_close(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern UIntPtr fmdesktopx11_reader_getFrame(IntPtr reader, IntPtr frameBuffer, int frameBufferSize);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopx11_reader_getFrameOriginX(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopx11_reader_getFrameOriginY(IntPtr reader);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopx11_reader_getFrameWidth(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopx11_reader_getFrameHeight(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopx11_reader_getFrameColorFormat(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopx11_reader_getFrameStride(IntPtr reader);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern UIntPtr fmdesktopx11_reader_getCursor(IntPtr reader, IntPtr cursorBuffer, int cursorBufferSize);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopx11_reader_getCursorWidth(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopx11_reader_getCursorHeight(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopx11_reader_getCursorPositionX(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopx11_reader_getCursorPositionY(IntPtr reader);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopx11_reader_getMonitorDPIX(IntPtr reader);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        internal static extern Int32 fmdesktopx11_reader_getMonitorDPIY(IntPtr reader);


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
                    if (reader != IntPtr.Zero) { fmdesktopx11_reader_close(reader); reader = IntPtr.Zero; }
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

                if (DisplayIndex >= fmdesktopx11_reader_getDisplayCount())
                {
                    Debug.Log(DisplayIndex + "fallback to default: " + 0);
                    DisplayIndex = 0;
                }
                reader = fmdesktopx11_reader_create(DisplayIndex, ShowCursor ? 1 : 0);

                if (logPtr == IntPtr.Zero) logPtr = FMCoreTools.FMMarshal.AllocHGlobal(logSize);
                fmdesktopx11_reader_setLogBuffer(reader, logPtr, logSize);

                int _result = fmdesktopx11_reader_open(reader);
                Debug.Log("LOG: " + _result + " | " + GetLogString());

                if (reader != IntPtr.Zero && _result == 0) _success = true;

                if (_success)
                {
                    Origin.x = fmdesktopx11_reader_getFrameOriginX(reader);
                    Origin.y = fmdesktopx11_reader_getFrameOriginY(reader);

                    Width = fmdesktopx11_reader_getFrameWidth(reader);
                    Height = fmdesktopx11_reader_getFrameHeight(reader);

                    DPI.x = fmdesktopx11_reader_getMonitorDPIX(reader);
                    DPI.y = fmdesktopx11_reader_getMonitorDPIX(reader);
                }

                Debug.Log("FMDESKTOP(Linux): " + _result);
                Ready = _success;
                return _success;
            }

            public override void Capture(bool asyncMode)
            {
                CaptureFrame(asyncMode);
                //CaptureFrame(true);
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
                    int _frameSize = Width * Height * 4;
                    GlobalPointerAllocation(_frameSize); //BGRA

                    //get Frame
                    {
                        UIntPtr _sizeT = fmdesktopx11_reader_getFrame(reader, global_framePtr, _frameSize);
                        int _size = (int)((ulong)_sizeT);
                        if (_size > 16)
                        {
                            _frame.Width = Width;
                            _frame.Height = Height;
                            _frame.Stride = fmdesktopx11_reader_getFrameStride(reader);
                            int _colorFormat = fmdesktopx11_reader_getFrameColorFormat(reader);
                            //Debug.Log("Capture Result: " + _frame.Width + " | " + _frame.Height + " | " + _colorFormat + " | " + _frame.Stride + " >>> " + (_frame.Stride / 4));
                            //Debug.Log("_colorFormat: " + _colorFormat);

                            _frame.FramePtr = global_framePtr;
                            _frame.FramePtrLength = _size;
                            _frame.ProtectFramePtr = true;

                            //if (global_framePtr != IntPtr.Zero && _size_frame > 16) _frame.FrameData = FMCoreTools.ConvertToByteArray(global_framePtr, _size_frame);
                        }
                        //Debug.Log("SS: " + _size + " | " + GetLogString());
                    }
                    CursorPosition.x = fmdesktopx11_reader_getCursorPositionX(reader);
                    CursorPosition.y = fmdesktopx11_reader_getCursorPositionY(reader);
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