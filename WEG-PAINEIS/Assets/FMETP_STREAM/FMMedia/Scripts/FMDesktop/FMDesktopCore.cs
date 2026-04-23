using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using System.Diagnostics;

//using System.Numerics;
//using Vector3 = System.Numerics.Vector3; // Create an alias for System.Numerics.Vector3
using Debug = UnityEngine.Debug;
using System.Linq;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using System.Threading;
using AOT;
using FMSolution.FMMedia;

namespace FMSolution.FMDesktop
{
    #region enum
    public enum FMDesktopSystemOS
    {
        NULL = 0,
        WIN = 1,
        OSX = 2,
        LINUX = 3
    }
    public enum FMDesktopDisplayID
    {
        Display1 = 0,
        Display2 = 1,
        Display3 = 2,
        Display4 = 3,
        Display5 = 4,
        Display6 = 5,
        Display7 = 6,
        Display8 = 7
    }
    public enum FMDesktopRotationAngle
    {
        Degree0 = 0,
        Degree90 = 90,
        Degree180 = 180,
        Degree270 = 270
    }
    #endregion
    [Serializable]
    public class FMDesktop
    {
        public FMDesktop(int inputDisplayIndex, bool inputShowCursor, bool inputSupportHiDPI)
        {
            displayIndex = inputDisplayIndex;
        }

        [SerializeField] private int displayIndex = -1;
        [SerializeField] private bool showCursor = false;
        [SerializeField] private bool supportHiDPI = false;
        [SerializeField] private bool supportNativeTexture = false;
        [SerializeField] private Vector2 frameOrigin;
        [SerializeField] private float frameScaleFactor = 0;


        public void ShowCursor(bool inputValue)
        {
            if (showCursor != inputValue) Close();
            showCursor = inputValue;
        }
        public void SupportHiDPI(bool inputValue)
        {
            if (supportHiDPI != inputValue) Close();
            supportHiDPI = inputValue;
        }
        public void SupportNativeTexture(bool inputValue)
        {
            if (supportNativeTexture != inputValue) Close();
            supportNativeTexture = inputValue;
        }

        [SerializeField] private int frameWidth = 0;
        [SerializeField] private int frameHeight = 0;
        public int GetFrameWidth() { return frameWidth; }
        public int GetFrameHeight() { return frameHeight; }
        public Vector2 GetFrameOrigin() { return frameOrigin; }
        public float GetFrameScaleFactor() { return frameScaleFactor; }

        private FMDesktopCore.FMDesktopReader reader;
        //public void SetDisplayIndex(int inputValue) { displayIndex = inputValue; }

        private bool initialised = false;
        private bool initialising = false;
        private async void InitAsync()
        {
            if (!initialised && !initialising)
            {
                initialising = true;
                if (reader == null) reader = FMDesktopCore.CreateFMDesktopReader();
                if (reader != null) reader.Open(displayIndex, showCursor, supportHiDPI, supportNativeTexture, callback_completed);

                if (reader.Ready)
                {
                    await FMCoreTools.AsyncTask.Delay(1);
                    await FMCoreTools.AsyncTask.Yield();

                    frameOrigin = reader.Origin;
                    frameScaleFactor = reader.FrameScaleFactor;

                    reader.Capture(true);
                    initialised = true;
                }
                initialising = false;

                //if failed...reset it
                if (initialised == false)
                {
                    reader.Close();
                    reader = null;
                }
            }
        }
        public void Close()
        {
            if (reader != null) reader.Close();
            reader = null;

            DestroyTextureFrames();
            while (AppendQueueDesktopFrame.Count > 0)
            {
                if (AppendQueueDesktopFrame.TryDequeue(out FMFrameData _frame))
                {
                    _frame.Dispose();
                }
            }
            AppendQueueDesktopFrame.Clear();

            frameWidth = 0;
            frameHeight = 0;
            NeedUpdate = false;

            initialised = false;
        }

        public bool UpdateNextFrame = false;//for local test
        public void RequestUpdate(bool async)
        {
            if (!initialised)
            {
                InitAsync();
            }
            else if (reader != null && reader.Ready)
            {
                reader.Capture(async);
            }
            UpdateNextFrame = false;
        }

        private FMFrameData GetTheLatestFrame()
        {
            int _frameCount = AppendQueueDesktopFrame.Count;
            if (_frameCount > 0)
            {
                FMFrameData _frame = new FMFrameData();
                while(_frameCount > 0)
                {
                    _frameCount--;
                    if (AppendQueueDesktopFrame.TryDequeue(out _frame))
                    {
                        if (_frameCount != 0) { _frame.Dispose(); }
                    }
                }
                return _frame;
            }
            return null;
        }

        internal long _NeedUpdate = 0;
        internal bool NeedUpdate
        {
            get { return Interlocked.Read(ref _NeedUpdate) == 1; }
            set { Interlocked.Exchange(ref _NeedUpdate, Convert.ToInt64(value)); }
        }
        private ConcurrentQueue<FMFrameData> AppendQueueDesktopFrame = new ConcurrentQueue<FMFrameData>();
        private void callback_completed(FMFrameData inputFrame)
        {
            if (!initialised)
            {
                inputFrame.Dispose();
                return;
            }

            if (inputFrame.FramePtr != IntPtr.Zero && inputFrame.Width > 16 && inputFrame.Height > 16)
            {
                AppendQueueDesktopFrame.Enqueue(inputFrame);
                NeedUpdate = true;
            }

            while (AppendQueueDesktopFrame.Count > 1)
            {
                if (AppendQueueDesktopFrame.TryDequeue(out FMFrameData _frame)) { _frame.Dispose(); }
            }
        }

        [SerializeField] private Texture2D[] textureFrameArray = new Texture2D[2];
        private int textureFrameID_ready = -1;
        private int textureFrameID_current = 0;
        private int textureFrameID_last = 0;
        private void updateTextureFrameID() { textureFrameID_last = textureFrameID_current; textureFrameID_current++; if (textureFrameID_current >= textureFrameArray.Length) textureFrameID_current = 0; }
        public Texture2D GetTextureFrame() { return textureFrameArray[textureFrameID_current]; }
        public Texture2D GetTextureFrameReady() { return textureFrameArray[textureFrameID_ready]; }
        public Texture2D GetTextureFrameBuffered() { return textureFrameArray[textureFrameID_last]; }

        public Task<bool> UpdateFrameTask()
        {
            bool _foundUpdates = false;
            if (NeedUpdate)
            {
                try
                {
                    updateTextureFrameID();

                    FMFrameData _frame = GetTheLatestFrame();
                    if (_frame != null && _frame.Width > 16 && _frame.Height > 16)
                    {
                        frameWidth = _frame.Width;
                        frameHeight = _frame.Height;

                        if (_frame.FramePtrLength > 0)
                        {
                            FMDesktopCore.CheckTextureResolution(ref textureFrameArray[textureFrameID_current], _frame.Width, _frame.Height);
                            FMCoreTools.LoadRawTextureData(_frame.FramePtr, _frame.FramePtrLength, ref textureFrameArray[textureFrameID_current], false);
                            _frame.Dispose();
                        }
                        else
                        {
                            if (textureFrameArray[textureFrameID_current] == null
                                || textureFrameArray[textureFrameID_current].width != _frame.Width
                                || textureFrameArray[textureFrameID_current].height != _frame.Height)
                            {
                                textureFrameArray[textureFrameID_current] = Texture2D.CreateExternalTexture(_frame.Width, _frame.Height, TextureFormat.BGRA32, false, false, _frame.FramePtr);
                            }
                            else
                            {
                                textureFrameArray[textureFrameID_current].UpdateExternalTexture(_frame.FramePtr);
                            }
                            _frame.Dispose();
                        }
                    }
                    NeedUpdate = false;

                    //FMDesktopCore.CheckTextureResolution(ref textureFrameArray[textureFrameID_current], FrameWidth, FrameHeight);
                    //FrameData.LoadRawTextureData(ref textureFrameArray[textureFrameID_current]);
                    textureFrameID_ready = textureFrameID_current;
                    _foundUpdates = true;
                }
                catch
                {
                    if (textureFrameID_ready == textureFrameID_current) textureFrameID_ready = -1;
                    if (textureFrameArray[textureFrameID_current] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(textureFrameArray[textureFrameID_current]);
                        textureFrameArray[textureFrameID_current] = null; // Prevents referencing a destroyed object
                    }
                }
            }
            return Task.FromResult(_foundUpdates);
        }

        //private long _requestUpdateCount = 0;
        //private int requestUpdateCount
        //{
        //    get { return (int)Interlocked.Read(ref _requestUpdateCount); }
        //    set { Interlocked.Exchange(ref _requestUpdateCount, value); }
        //}
        //public int GetRequestUpdateCount() { return requestUpdateCount; }
        //public int DecreaseRequestUpdateCount() { return requestUpdateCount--; }
        //public void RequestUpdate() { requestUpdateCount = 2; }
        //public bool IsFrameTextureReady() { return textureFrameID_ready >= 0; }

        //public int MonitorOffsetX = 0;
        //public int MonitorOffsetY = 0;

        //public float Scaling = 1f;
        //public int FrameWidth = 1;
        //public int FrameHeight = 1;
        //public int FrameStride = 1;

        //public readonly object Lock_FrameData = new object();
        //public FMDesktopFrame FrameData = new FMDesktopFrame();

        //private int textureFrameID_ready = -1;
        //private int textureFrameID_current = 0;
        //private int textureFrameID_last = 0;
        //private void updateTextureFrameID() { textureFrameID_last = textureFrameID_current; textureFrameID_current++; if (textureFrameID_current >= textureFrameArray.Length) textureFrameID_current = 0; }
        //public Texture2D GetTextureFrame() { return textureFrameArray[textureFrameID_current]; }
        //public Texture2D GetTextureFrameReady() { return textureFrameArray[textureFrameID_ready]; }
        //public Texture2D GetTextureFrameBuffered() { return textureFrameArray[textureFrameID_last]; }
        ////private Texture2D[] textureFrameArray = new Texture2D[2];
        ///
        //private Texture2D[] textureFrameArray = new Texture2D[1];

        public void DestroyTextureFrames()
        {
            //if (FrameData != null) FrameData.Dispose();
            for (int i = 0; i < textureFrameArray.Length; i++)
            {
                if (textureFrameArray[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(textureFrameArray[i]);
                    textureFrameArray[i] = null; // Prevents referencing a destroyed texture
                }
            }
            GC.Collect();
        }

        //public Task<bool> UpdateFrameTask()
        //{
        //    bool _foundUpdates = false;
        //    if (FrameData.NeedUpdate)
        //    {
        //        try
        //        {
        //            updateTextureFrameID();
        //            FMDesktopCore.CheckTextureResolution(ref textureFrameArray[textureFrameID_current], FrameWidth, FrameHeight);
        //            FrameData.LoadRawTextureData(ref textureFrameArray[textureFrameID_current]);
        //            textureFrameID_ready = textureFrameID_current;
        //            _foundUpdates = true;
        //        }
        //        catch
        //        {
        //            if (textureFrameID_ready == textureFrameID_current) textureFrameID_ready = -1;
        //            if (textureFrameArray[textureFrameID_current] != null)
        //            {
        //                UnityEngine.Object.DestroyImmediate(textureFrameArray[textureFrameID_current]);
        //                textureFrameArray[textureFrameID_current] = null; // Prevents referencing a destroyed object
        //            }
        //        }
        //    }
        //    return Task.FromResult(_foundUpdates);
        //}
    }
    public static class FMDesktopCore
    {
        public static void CheckTextureResolution(ref Texture2D inputTexture, int inputWidth, int inputHeight)
        {
            if (inputTexture == null || inputTexture.width != inputWidth || inputTexture.height != inputHeight)
            {
                if (inputTexture != null)
                {
                    UnityEngine.Object.DestroyImmediate(inputTexture);
                    GC.Collect();
                }
                inputTexture = new Texture2D(inputWidth, inputHeight, TextureFormat.BGRA32, false, true)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                };
                inputTexture.Apply(false, false);
            }
        }
        public static int GetMonitorCount()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
#elif (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
#elif UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            return FMDesktopCorePlatformApple.GetMonitorCount();
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            return FMDesktopCorePlatformWindows.GetMonitorCount();
#elif UNITY_STANDALONE_LINUX || UNITY_EDITOR_LINUX
            return FMDesktopCorePlatformLinux.GetMonitorCount();
#elif UNITY_ANDROID
#else
#endif
            return 0;
        }
        public static FMDesktopReader CreateFMDesktopReader()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
#elif (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
#elif UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            return new FMDesktopCorePlatformApple.FMDesktopReader();
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                Debug.Log("Create??");
            return new FMDesktopCorePlatformWindows.FMDesktopReader();
#elif UNITY_STANDALONE_LINUX || UNITY_EDITOR_LINUX
            return new FMDesktopCorePlatformLinux.FMDesktopReader();
#elif UNITY_ANDROID
#else
#endif
            return new FMDesktopReader();
        }


        public class FMDesktopReader : IDisposable
        {
            internal long _disposed = 0;
            internal bool disposed
            {
                get { return Interlocked.Read(ref _disposed) == 1; }
                set { Interlocked.Exchange(ref _disposed, Convert.ToInt64(value)); }
            }
            ~FMDesktopReader() { Dispose(); }
            public virtual void Dispose() { }
            public virtual void Release() { }
            public virtual void Close() { Dispose(); }
            public virtual bool Open(int inputDisplayIndex, bool inputShowCursor, bool inputSupportHiDPI, bool inputSupportNativeTexture, Action<FMFrameData> inputCallback) { return false; }
            public virtual void Capture(bool asyncMode) { }
            public Action<FMFrameData> CallbackAction;
            public void Callback(FMFrameData frame)
            {
                if (disposed)
                {
                    frame = null;
                    CallbackAction.Invoke(null);
                }
                else
                {
                    CallbackAction.Invoke(frame);
                }
            }

            public bool Ready = false;
            public UInt16 Label = 1001;


            public int DisplayIndex = 0;
            public bool ShowCursor = true;
            public bool SupportHiDPI = false;
            public bool SupportNativeTexture = false;

            public int Width = 0;
            public int Height = 0;
            public int Stride = 4;
            public float FrameScaleFactor = 1f;
            public Vector2 Origin = Vector2.zero;
            public Vector2 DPI = Vector2.zero;
            public Vector2 CursorPosition = Vector2.zero;

            internal IntPtr logPtr = IntPtr.Zero;
            internal int logSize = 8192;
            internal string GetLogString()
            {
                if (logPtr == IntPtr.Zero) return null;
                byte[] _data = FMCoreTools.ConvertToByteArray(logPtr, logSize);
                string _string = System.Text.Encoding.UTF8.GetString(_data);

                Marshal.Copy(new byte[logSize], 0, logPtr, logSize);
                Marshal.WriteByte(logPtr, logSize, 0);

                return _string;
            }

            internal int global_frameSize = 0;
            internal IntPtr global_cursorPtr = IntPtr.Zero;
            internal IntPtr global_framePtr = IntPtr.Zero;
            internal void GlobalPointerDispose()
            {
                if (global_framePtr != IntPtr.Zero) FMCoreTools.FMMarshal.FreeHGlobal(global_framePtr);
                if (global_cursorPtr != IntPtr.Zero) FMCoreTools.FMMarshal.FreeHGlobal(global_cursorPtr);
                global_framePtr = IntPtr.Zero;
                global_cursorPtr = IntPtr.Zero;
                global_frameSize = 0;

                if (disposed)
                {
                    if (logPtr != IntPtr.Zero) FMCoreTools.FMMarshal.FreeHGlobal(logPtr);
                    logPtr = IntPtr.Zero;
                }
            }
            internal void GlobalPointerAllocation(int length)
            {
                if (global_frameSize < length)
                {
                    GlobalPointerDispose();
                    global_frameSize = length;
                }
                if (global_cursorPtr == IntPtr.Zero) global_cursorPtr = FMCoreTools.FMMarshal.AllocHGlobal(global_frameSize);
                if (global_framePtr == IntPtr.Zero) global_framePtr = FMCoreTools.FMMarshal.AllocHGlobal(global_frameSize);
            }


            internal long _Encoding = 0;
            internal bool Encoding
            {
                get { return Interlocked.Read(ref _Encoding) == 1; }
                set { Interlocked.Exchange(ref _Encoding, Convert.ToInt64(value)); }
            }
            internal ConcurrentQueue<byte[]> AppendQueueOutputFrame = new ConcurrentQueue<byte[]>();
        }

    }
}