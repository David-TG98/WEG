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

namespace FMSolution.FMMedia
{
    public static class FMVPXCore
    {
        public static float timerStart = 0f;
        public static int encodedFrames = 0;
        public static int decodedFrames = 0;

        public static bool IsVP8Keyframe(byte[] frame, out int width, out int height)
        {

            width = height = 0;  // Initialize width, height
            if (frame == null || frame.Length < 10) return false;
            bool isKeyframe = (frame[0] & 0x01) == 0;
            if (!isKeyframe) return false;

            // Verify the start code (0x9D 0x01 0x2A) at bytes 3, 4, and 5
            if (frame[3] != 0x9D || frame[4] != 0x01 || frame[5] != 0x2A) return false;
            width = (frame[6] | ((frame[7] & 0x3F) << 8)); // Parse width (bytes 6-7)
            height = (frame[8] | ((frame[9] & 0x3F) << 8));// Parse height (bytes 8-9)

            return true;
        }

        public static bool IsVP9Keyframe(byte[] data, out int width, out int height)
        {
            width = 0;
            height = 0;

            if (data == null || data.Length < 10) return false;

            // Check if the keyframe flag is set (0x02 indicates VP9 keyframe)
            if ((data[0] & 0x02) == 0)
            {
                // Not a VP9 keyframe
                return false;
            }

            byte frameMarker = (byte)(data[0] >> 6); // should be 0b10 (2)
            if (frameMarker != 0b10) return false; // invalid VP9 frame marker

            byte profile = (byte)(((data[0] >> 4) & 0x3));
            byte profileLowBit = (byte)((data[0] >> 4) & 0x1);
            byte profileHighBit = (byte)((data[0] >> 5) & 0x1);
            int actualProfile = profileLowBit | (profileHighBit << 1);

            byte showExistingFrame = (byte)((data[0] >> 3) & 0x1);
            if (showExistingFrame != 0) return false;

            bool isKeyframe = (data[0] & 0x01) == 0;
            if (!isKeyframe) return false;

            // Skip over uncompressed header
            int offset = 1;
            if (actualProfile >= 2) offset += 1; // additional byte for profile >= 2 (16-bit sync code)

            // Check sync code: 0x49, 0x83, 0x42 for Profile 0, 1 (YUV420)
            if (actualProfile < 2)
            {
                if (data.Length < offset + 3) return false;
                if (data[offset] != 0x49 || data[offset + 1] != 0x83 || data[offset + 2] != 0x42) return false;
            }
            // For Profile 2, 3 (YUV444), check for a different sync code (assuming it's different)
            else
            {
                // Example: Adjust this for actual sync code used by YUV444 frames
                //if (data.Length < offset + 3) return false;
                //if (data[offset] != 0x50 || data[offset + 1] != 0x81 || data[offset + 2] != 0x43) return false;
            }

            offset += 3;

            // Now parse 14-bit width and height from 2 bytes each (little-endian)
            if (data.Length < offset + 4) return false;

            int w = data[offset] | ((data[offset + 1] & 0x3F) << 8);
            int h = data[offset + 2] | ((data[offset + 3] & 0x3F) << 8);

            width = w;
            height = h;

            return true;
        }




        public static FMVPXEncoder CreateFMVPXEncoder(FMMediaVPXVersion vpxVersion, bool useHardwareAcceleration = false)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new FMVPXCorePlatformWebGL.FMVPXEncoder();
#elif (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
            return new FMVPXCorePlatformCommon.FMVPXEncoder();
#elif UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            return new FMVPXCorePlatformCommon.FMVPXEncoder();
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            //buggy not work...?
            if (useHardwareAcceleration && vpxVersion == FMMediaVPXVersion.VP9) return new FMVPXCorePlatformWindows.FMVPXEncoder();
            return new FMVPXCorePlatformCommon.FMVPXEncoder();
#elif UNITY_STANDALONE_LINUX || UNITY_EDITOR_LINUX
            return new FMVPXCorePlatformCommon.FMVPXEncoder();
#elif UNITY_ANDROID
            if (useHardwareAcceleration) return new FMVPXCorePlatformAndroidMC.FMVPXEncoder();
            return new FMVPXCorePlatformCommon.FMVPXEncoder();
#else
            return new FMVPXCorePlatformCommon.FMVPXEncoder();
#endif
        }

        public static FMVPXDecoder CreateFMVPXDecoder(bool useHardwareAcceleration = false)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new FMVPXCorePlatformWebGL.FMVPXDecoder();
#elif (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
            return new FMVPXCorePlatformCommon.FMVPXDecoder();
#elif UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            return new FMVPXCorePlatformCommon.FMVPXDecoder();
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            //if (useHardwareAcceleration) return new FMVPXCorePlatformWindows.FMVPXDecoder();
            //if (useHardwareAcceleration) return new FMVPXCorePlatformWindowsNV.FMVPXDecoder();
            return new FMVPXCorePlatformCommon.FMVPXDecoder();
#elif UNITY_STANDALONE_LINUX || UNITY_EDITOR_LINUX
            return new FMVPXCorePlatformCommon.FMVPXDecoder();
#elif UNITY_ANDROID
            if (useHardwareAcceleration) return new FMVPXCorePlatformAndroidMC.FMVPXDecoder();
            return new FMVPXCorePlatformCommon.FMVPXDecoder();
#else
            return new FMVPXCorePlatformCommon.FMVPXDecoder();
#endif
        }

        public class FMVPXEncoder : IDisposable
        {
            public bool IncludeFMSuffix = true;
            internal long _disposed = 0;
            internal bool disposed
            {
                get { return Interlocked.Read(ref _disposed) == 1; }
                set { Interlocked.Exchange(ref _disposed, Convert.ToInt64(value)); }
            }
            ~FMVPXEncoder() { Dispose(); }
            public virtual void Dispose() { }
            public virtual void Release() { }
            public virtual void Close() { Dispose(); }
            public virtual bool Open(int inputWidth, int inputHeight, int inputFramerate, int inputBitrate, FMYUVCore.FMChromaSubsampling inputChromaSubsampling, int maxKeyframeInterval, int motionEstimationLevel, int encodingPassCount, int threadCount, FMMediaVPXVersion vpxVersion, Action<byte[]> inputCallback, UInt16 inputLabel) { return false; }
            public virtual void Encode(byte[] inputRawData, bool asyncMode) { }
            public Action<byte[]> CallbackAction;
            public void Callback(byte[] frame)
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

            public FMMediaVPXVersion VPXVersion = FMMediaVPXVersion.VP8;
            public FMYUVCore.FMChromaSubsampling ChromaSubsampling = FMYUVCore.FMChromaSubsampling.Subsampling420;
            public int Width = 0;
            public int Height = 0;
            public int Framerate = 0;
            public int Bitrate = 0;

            private bool firstTimestamp = true;
            internal int firstFrameTimestampTickCount = 0;
            internal float _lastTimestamp = 0f;
            internal float getTimestamp()
            {
                if (firstTimestamp)
                {
                    firstTimestamp = false;
                    firstFrameTimestampTickCount = Environment.TickCount;
                    return 0f;
                }
                return (float)((float)FMCoreTools.EnvironmentTickCountDelta(Environment.TickCount, firstFrameTimestampTickCount) / 1000f);
            }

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

            internal int global_yuvSize = 0;
            internal IntPtr global_yuvPtr = IntPtr.Zero;
            internal IntPtr global_framePtr = IntPtr.Zero;
            internal void GlobalPointerDispose()
            {
                if (global_framePtr != IntPtr.Zero) FMCoreTools.FMMarshal.FreeHGlobal(global_framePtr);
                if (global_yuvPtr != IntPtr.Zero) FMCoreTools.FMMarshal.FreeHGlobal(global_yuvPtr);
                global_framePtr = IntPtr.Zero;
                global_yuvPtr = IntPtr.Zero;
                global_yuvSize = 0;

                if (disposed)
                {
                    if (logPtr != IntPtr.Zero) FMCoreTools.FMMarshal.FreeHGlobal(logPtr);
                    logPtr = IntPtr.Zero;
                }
            }
            internal void GlobalPointerAllocation(int length)
            {
                if (global_yuvSize < length)
                {
                    GlobalPointerDispose();
                    global_yuvSize = length;
                }
                if (global_yuvPtr == IntPtr.Zero) global_yuvPtr = FMCoreTools.FMMarshal.AllocHGlobal(global_yuvSize);
                if (global_framePtr == IntPtr.Zero) global_framePtr = FMCoreTools.FMMarshal.AllocHGlobal(global_yuvSize);
            }


            internal long _Encoding = 0;
            internal bool Encoding
            {
                get { return Interlocked.Read(ref _Encoding) == 1; }
                set { Interlocked.Exchange(ref _Encoding, Convert.ToInt64(value)); }
            }

            internal ConcurrentQueue<FMFrameData> AppendQueueInputYUV = new ConcurrentQueue<FMFrameData>();
            internal void EnqueueYUV(byte[] inputYUV)
            {
                FMFrameData _yuv = new FMFrameData();
                _yuv.YUVData = inputYUV;
                _yuv.Timestamp = getTimestamp();
                AppendQueueInputYUV.Enqueue(_yuv);
            }
            internal ConcurrentQueue<byte[]> AppendQueueOutputFrame = new ConcurrentQueue<byte[]>();
            //internal bool Encoding = false;
            internal int GetYUVCount() { return AppendQueueInputYUV.Count; }
            internal FMFrameData GetTheLatestYUV()
            {
                int _count = AppendQueueInputYUV.Count;
                while (_count > 0)
                {
                    _count--;
                    if (AppendQueueInputYUV.TryDequeue(out FMFrameData _result))
                    {
                        if (_count > 0) { _result = null; }
                        else { return _result; }
                    }
                }
                return null;
            }
        }
        public class FMVPXDecoder : IDisposable
        {
            public bool IncludeFMSuffix = true;
            internal long _disposed = 0;
            internal bool disposed
            {
                get { return Interlocked.Read(ref _disposed) == 1; }
                set { Interlocked.Exchange(ref _disposed, Convert.ToInt64(value)); }
            }
            ~FMVPXDecoder() { Dispose(); }
            public virtual void Dispose() { }
            public virtual void Release() { }
            public virtual void Close() { Dispose(); }
            public virtual bool Open(int inputWidth, int inputHeight, int threadCount, FMMediaVPXVersion vpxVersion, Action<FMFrameData> inputCallback, UInt16 inputLabel) { return false; }
            public virtual void Decode(byte[] inputFrameData, bool asyncMode) { }

            public Action<FMFrameData> CallbackAction;
            public void Callback(FMFrameData frameData)
            {
                if (disposed)
                {
                    frameData.Dispose();
                    CallbackAction.Invoke(new FMFrameData());
                }
                else
                {
                    CallbackAction.Invoke(frameData);
                }
            }

            public bool Ready = false;
            public UInt16 Label = 1001;

            public FMMediaVPXVersion VPXVersion = FMMediaVPXVersion.VP8;
            public int Width = 0;
            public int Height = 0;
            public int OutputWidth = 0;
            public int OutputHeight = 0;
            public int OutputStride = 0;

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

            internal int global_yuvSize = 0;
            internal IntPtr global_yuvPtr = IntPtr.Zero;
            internal IntPtr global_framePtr = IntPtr.Zero;
            internal void GlobalPointerDispose()
            {
                if (global_framePtr != IntPtr.Zero) FMCoreTools.FMMarshal.FreeHGlobal(global_framePtr);
                if (global_yuvPtr != IntPtr.Zero) FMCoreTools.FMMarshal.FreeHGlobal(global_yuvPtr);
                global_framePtr = IntPtr.Zero;
                global_yuvPtr = IntPtr.Zero;
                global_yuvSize = 0;

                if (disposed)
                {
                    if (logPtr != IntPtr.Zero) FMCoreTools.FMMarshal.FreeHGlobal(logPtr);
                    logPtr = IntPtr.Zero;
                }
            }
            internal void GlobalPointerAllocation(int length)
            {
                if (global_yuvSize < length)
                {
                    GlobalPointerDispose();
                    global_yuvSize = length;
                }
                if (global_yuvPtr == IntPtr.Zero) global_yuvPtr = FMCoreTools.FMMarshal.AllocHGlobal(global_yuvSize);
                if (global_framePtr == IntPtr.Zero) global_framePtr = FMCoreTools.FMMarshal.AllocHGlobal(global_yuvSize);
            }

            internal long _Decoding = 0;
            internal bool Decoding
            {
                get { return Interlocked.Read(ref _Decoding) == 1; }
                set { Interlocked.Exchange(ref _Decoding, Convert.ToInt64(value)); }
            }

            internal ConcurrentQueue<byte[]> AppendQueueInputFrameBuffer = new ConcurrentQueue<byte[]>();
            //internal bool Decoding = false;
            internal int GetFrameCount() { return AppendQueueInputFrameBuffer.Count; }

            internal ConcurrentQueue<FMFrameData> AppendQueueOutputFrame = new ConcurrentQueue<FMFrameData>();
        }

    }
}