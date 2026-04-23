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
    public static class FMAOMCore
    {
        public enum FMAOM_OBU_TYPE
        {
            OBU_RESERVED_0 = 0,
            OBU_SEQUENCE_HEADER = 1,
            OBU_TEMPORAL_DELIMITER = 2,
            OBU_FRAME_HEADER = 3,
            OBU_TILE_GROUP = 4,
            OBU_METADATA = 5,
            OBU_FRAME = 6,
            OBU_REDUNDANT_FRAME_HEADER = 7,
            OBU_TILE_LIST = 8,
            OBU_RESERVED_9 = 9,
            OBU_RESERVED_10 = 10,
            OBU_RESERVED_11 = 11,
            OBU_RESERVED_12 = 12,
            OBU_RESERVED_13 = 13,
            OBU_RESERVED_14 = 14,
            OBU_PADDING = 15,
        };

        public static float timerStart = 0f;
        public static int encodedFrames = 0;
        public static int decodedFrames = 0;

        private static int GetLeb128Size(byte[] buffer, int offset, int maxSize, out ulong value)
        {
            value = 0;
            int size = 0;
            int shift = 0;

            // max 8 bytes per AV1 leb128 spec
            while (size < maxSize && size < 8)
            {
                byte b = buffer[offset + size];
                value |= (ulong)(b & 0x7F) << shift;
                size++;

                // if highest bit clear, this is final byte
                if ((b & 0x80) == 0)
                    return size;

                shift += 7;
            }

            // malformed if we exit without seeing MSB=0
            value = 0;
            return 0;
        }

        public static bool IsFirstOBUSequenceHeader(byte[] data)
        {
            if (data == null || data.Length < 3) return false;

            byte obuHeader = data[0];
            // Check for av1C header prefix
            if (data[0] == 0x12 && data[1] == 0x00)
            {
                // Byte 2 is the OBU header
                obuHeader = data[2];
            }
            // OBU type is bits 3..6
            int obuType = (obuHeader >> 3) & 0x0F;
            // Sequence Header OBU type = 1
            return obuType == 1;
        }

        public static bool ExtractAV1OBU(byte[] input, FMAOM_OBU_TYPE OBUType, out byte[] obuData)
        {
            obuData = null;

            bool hasStartCode = input.Length >= 2 && input[0] == 0x12 && input[1] == 0x00;
            int offset = hasStartCode ? 2 : 0;

            while (offset < input.Length)
            {
                if (offset + 1 > input.Length)
                    return false;

                byte obuHeader = input[offset++];
                int obuType = (obuHeader >> 3) & 0x0F;
                bool hasExtension = (obuHeader & 0x04) != 0;
                bool hasSizeField = (obuHeader & 0x02) != 0;

                if (hasExtension)
                {
                    if (offset + 1 > input.Length)
                        return false;
                    offset++; // skip extension
                }

                if (!hasSizeField) return false;

                // Decode leb128 size safely
                int lebSize = 0;
                int lebShift = 0;
                int lebStartPos = offset;
                while (offset < input.Length)
                {
                    byte leb = input[offset++];
                    lebSize |= (leb & 0x7F) << lebShift;
                    if ((leb & 0x80) == 0)
                        break;
                    lebShift += 7;
                    if (lebShift > 28) return false;
                }

                if (lebSize < 0 || offset + lebSize > input.Length)
                    return false;

                int payloadStart = offset;
                int payloadEnd = offset + lebSize;

                if (obuType == (int)OBUType)
                {
                    // Extract full OBU including header, extension, size field, payload
                    int obuStart = lebStartPos - 1; // OBU header is before lebStartPos
                    if (hasExtension) obuStart--;   // also extension byte before lebStartPos
                    int lebFieldSize = offset - lebStartPos;

                    obuStart -= lebFieldSize;

                    if (obuStart < 0) obuStart = 0;

                    int obuLength = payloadEnd - obuStart;
                    if (obuStart + obuLength > input.Length)
                        return false;

                    obuData = new byte[obuLength];
                    Array.Copy(input, obuStart, obuData, 0, obuLength);
                    return true;
                }

                offset += lebSize;
            }

            return false;
        }

        public static bool IsAV1Keyframe(byte[] av1Frame, out int width, out int height)
        {
            string debugOBU = "OBU Type: ";
            width = 0;
            height = 0;

            bool hasSequenceHeader = false;
            if (av1Frame.Length < 4) return false;

            bool hasStartCode = av1Frame.Length >= 2 && av1Frame[0] == 0x12 && av1Frame[1] == 0x00;
            int offset = hasStartCode ? 2 : 0;
            while (offset < av1Frame.Length)
            {
                if (offset + 1 > av1Frame.Length) break;

                byte obuHeader = av1Frame[offset++];
                FMAOM_OBU_TYPE obuType = (FMAOM_OBU_TYPE)((obuHeader >> 3) & 0x0F);
                bool hasExtension = (obuHeader & 0x04) != 0;
                bool hasSizeField = (obuHeader & 0x02) == 0;

                if (hasExtension)
                {
                    if (offset + 1 > av1Frame.Length) break;
                    offset++; // skip extension header
                }

                if (!hasSizeField) continue;

                // Safe LEB128 decode
                int lebSize = 0;
                int lebShift = 0;
                while (offset < av1Frame.Length)
                {
                    byte leb = av1Frame[offset++];
                    lebSize |= (leb & 0x7F) << lebShift;
                    if ((leb & 0x80) == 0)
                        break;
                    lebShift += 7;
                    if (lebShift > 28) return false; // overflow
                }

                Debug.Log(debugOBU + " | " + FMMediaCore.GetHex(av1Frame));
                if (lebSize < 0 || offset + lebSize > av1Frame.Length) return false;

                int payloadOffset = offset;
                int payloadEnd = offset + lebSize;
                debugOBU += obuType.ToString() + " | ";
                if (obuType == FMAOM_OBU_TYPE.OBU_SEQUENCE_HEADER) hasSequenceHeader = true;
                if (obuType == FMAOM_OBU_TYPE.OBU_FRAME_HEADER || obuType == FMAOM_OBU_TYPE.OBU_FRAME) // OBU_FRAME_HEADER or OBU_FRAME
                //if (obuType == FMAOM_OBU_TYPE.OBU_FRAME) // OBU_FRAME_HEADER or OBU_FRAME
                {
                    int pos = payloadOffset;
                    if (pos + 1 > av1Frame.Length) break;

                    byte frameHeader0 = av1Frame[pos++];
                    int frameType = (frameHeader0 >> 6) & 0b11;
                    bool showFrame = ((frameHeader0 >> 3) & 0b1) != 0;

                    if (frameType == 0 && showFrame) // keyframe
                    {
                        if (!hasSequenceHeader) return false; // Keyframe found, but no sequence header yet

                        // Try to parse width and height using basic pattern
                        for (int i = pos; i + 3 < payloadEnd; i++)
                        {
                            int w = ((av1Frame[i] << 8) | av1Frame[i + 1]) + 1;
                            int h = ((av1Frame[i + 2] << 8) | av1Frame[i + 3]) + 1;

                            if (w > 0 && w <= 8192 && h > 0 && h <= 4320)
                            {
                                width = w;
                                height = h;

                                Debug.Log(debugOBU + " | " + FMMediaCore.GetHex(av1Frame));
                                return true;
                            }
                        }

                        Debug.Log(debugOBU + " | " + FMMediaCore.GetHex(av1Frame));
                        return true;
                    }
                }

                offset += lebSize;
            }

            return false;
        }

        public static FMAOMEncoder CreateFMAOMEncoder(bool useHardwareAcceleration = false)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            //return new FMAOMCorePlatformWebGL.FMAOMEncoder();
            return new FMAOMEncoder();
#elif (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
            return new FMAOMCorePlatformCommon.FMAOMEncoder();
#elif UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            return new FMAOMCorePlatformCommon.FMAOMEncoder();
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (useHardwareAcceleration)
            {
                //Debug.Log("FMAOM Encoder(All)" + FMMediaCore.GetVideoEncoderCodecListMFT(false));
                //if (FMMediaCore.GetVideoEncoderCodecListMFT(true).ToLower().Contains("av1"))
                {
                    return new FMAOMCorePlatformWindows.FMAOMEncoder();
                }
            }
            return new FMAOMCorePlatformCommon.FMAOMEncoder();
#elif UNITY_STANDALONE_LINUX || UNITY_EDITOR_LINUX
            return new FMAOMCorePlatformCommon.FMAOMEncoder();
#elif UNITY_ANDROID
            if (useHardwareAcceleration) return new FMAOMCorePlatformAndroidMC.FMAOMEncoder();
            return new FMAOMCorePlatformCommon.FMAOMEncoder();
#else
            return new FMAOMCorePlatformCommon.FMAOMEncoder();
#endif
        }

        public static FMAOMDecoder CreateFMAOMDecoder(bool useHardwareAcceleration = false)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            //return new FMAOMCorePlatformWebGL.FMAOMDecoder();
            return new FMAOMDecoder();
#elif (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
            return new FMAOMCorePlatformCommon.FMAOMDecoder();
#elif UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
//not fully supported...?
            //if (useHardwareAcceleration) return new FMAOMCorePlatformApple.FMAOMDecoder();
            return new FMAOMCorePlatformCommon.FMAOMDecoder();
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            //if (useHardwareAcceleration)
            //{
            //    Debug.Log("FMAOM Decoder(All)" + FMMediaCore.GetVideoDecoderCodecListMFT(false));
            //    //if (FMMediaCore.GetVideoDecoderCodecListMFT(true).ToLower().Contains("av1"))
            //    {
            //        return new FMAOMCorePlatformWindows.FMAOMDecoder();
            //    }
            //}
            //if (useHardwareAcceleration) return new FMAOMCorePlatformWindowsNV.FMAOMDecoder();
            return new FMAOMCorePlatformCommon.FMAOMDecoder();
#elif UNITY_STANDALONE_LINUX || UNITY_EDITOR_LINUX
            return new FMAOMCorePlatformCommon.FMAOMDecoder();
#elif UNITY_ANDROID
            if (useHardwareAcceleration) return new FMAOMCorePlatformAndroidMC.FMAOMDecoder();
            return new FMAOMCorePlatformCommon.FMAOMDecoder();
#else
            return new FMAOMCorePlatformCommon.FMAOMDecoder();
#endif
        }

        public class FMAOMEncoder : IDisposable
        {
            public bool IncludeFMSuffix = true;
            internal long _disposed = 0;
            internal bool disposed
            {
                get { return Interlocked.Read(ref _disposed) == 1; }
                set { Interlocked.Exchange(ref _disposed, Convert.ToInt64(value)); }
            }
            ~FMAOMEncoder() { Dispose(); }
            public virtual void Dispose() { }
            public virtual void Release() { }
            public virtual void Close() { Dispose(); }
            public virtual bool Open(int inputWidth, int inputHeight, int inputFramerate, int inputBitrate, FMYUVCore.FMChromaSubsampling inputChromaSubsampling, int maxKeyframeInterval, int motionEstimationLevel, int encodingPassCount, int threadCount, Action<byte[]> inputCallback, UInt16 inputLabel) { return false; }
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
        public class FMAOMDecoder : IDisposable
        {
            public bool IncludeFMSuffix = true;
            internal long _disposed = 0;
            internal bool disposed
            {
                get { return Interlocked.Read(ref _disposed) == 1; }
                set { Interlocked.Exchange(ref _disposed, Convert.ToInt64(value)); }
            }
            ~FMAOMDecoder() { Dispose(); }
            public virtual void Dispose() { }
            public virtual void Release() { }
            public virtual void Close() { Dispose(); }
            public virtual bool Open(int inputWidth, int inputHeight, int threadCount, Action<FMFrameData> inputCallback, UInt16 inputLabel) { return false; }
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