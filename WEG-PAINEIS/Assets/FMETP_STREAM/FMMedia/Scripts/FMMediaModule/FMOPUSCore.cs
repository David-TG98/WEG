using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace FMSolution.FMMedia
{
    public class FMOPUSCore
    {

        /// <summary> Supported coding modes. </summary>
        public enum StreamMode
        {
            /// <summary> Best for most VoIP/videoconference applications where listening quality and intelligibility matter most. </summary>
            Voip = 2048,
            /// <summary> Best for broadcast/high-fidelity inputMode where the decoded audio should be as close as possible to input. </summary>
            Audio = 2049,
            /// <summary> Only use when lowest-achievable latency is what matters most. Voice-optimized modes cannot be used. </summary>
            Restricted_LowLatency = 2051
        }

        public enum Errors
        {
            /// <summary> No error. </summary>
            OK = 0,
            /// <summary> One or more invalid/out of range arguments. </summary>
            BadArg = -1,
            /// <summary> The mode struct passed is invalid. </summary>
            BufferToSmall = -2,
            /// <summary> An internal error was detected. </summary>
            InternalError = -3,
            /// <summary> The compressed data passed is corrupted. </summary>
            InvalidPacket = -4,
            /// <summary> Invalid/unsupported request number. </summary>
            Unimplemented = -5,
            /// <summary> An encoder or decoder structure is invalid or already freed. </summary>
            InvalidState = -6,
            /// <summary> Memory allocation has failed. </summary>
            AllocFail = -7
        }

        public static int GetMaxPacketSize() { return 1436; }
        //public static int GetMaxPacketSize() { return int.MaxValue; }
        //public static int GetFrameSize(int inputSampleRate) { return inputSampleRate / 50; } //960?
        //public static int GetFrameSize(int inputSampleRate) { return 640; } //frame960 + samplerate 16000 works on iOS 
        //public static int GetFrameSize(int inputSampleRate) { return (inputSampleRate / 100) * 6; } //frame960 + samplerate 16000 works on iOS 
        //public static int GetFrameSize(int inputSampleRate) { return (inputSampleRate / 100) * 6; }
        //public static int GetFrameSize(int inputSampleRate) { return 960; }
        public static int GetFrameSize(int inputSampleRate) { return GetFrameSize(inputSampleRate, FMMediaAudioFrameDuration.Frame20ms); }
        public static int GetFrameSize(int inputSampleRate, FMMediaAudioFrameDuration frameDuration)
        {
            // Validate supported sample rates
            if (inputSampleRate != 8000 && inputSampleRate != 16000 &&
                inputSampleRate != 24000 && inputSampleRate != 48000)
            {
                throw new ArgumentException($"Unsupported sample rate: {inputSampleRate}");
            }

            // Calculate frame size using the selected frame duration (in milliseconds)
            return (int)((inputSampleRate / 1000.0) * (int)frameDuration);
        }

        public static int GetFrameByteCount(int inputFrameCount, int inputChannels, int pcmBitDepth) { return inputFrameCount * inputChannels * (pcmBitDepth / 8); }

        public static int GetTargetChunks(int inputSampleRate, int inputFrameSize) { return Mathf.FloorToInt(inputSampleRate / inputFrameSize); }


        public static byte[] EncodeMultipleByteArrays(List<byte[]> byteArrays)
        {
            using (MemoryStream memoryStream = new MemoryStream())
            {
                foreach (var byteArray in byteArrays)
                {
                    if (byteArray.Length > ushort.MaxValue)
                        throw new InvalidOperationException("Chunk size exceeds 65535 bytes.");

                    // Write 4-byte length
                    memoryStream.Write(BitConverter.GetBytes(byteArray.Length), 0, 4);

                    // Write data
                    memoryStream.Write(byteArray, 0, byteArray.Length);
                }

                return memoryStream.ToArray();
            }
        }

        public static List<byte[]> DecodeMultipleByteArrays(byte[] encodedData)
        {
            List<byte[]> byteArrays = new List<byte[]>();

            try
            {
                using (MemoryStream memoryStream = new MemoryStream(encodedData))
                {
                    BinaryReader reader = new BinaryReader(memoryStream);

                    while (memoryStream.Position < memoryStream.Length)
                    {
                        // Read 4-byte length
                        int length = reader.ReadInt32();

                        // Read the chunk
                        byte[] chunk = reader.ReadBytes(length);
                        byteArrays.Add(chunk);
                    }
                }
            }
            catch
            {
                byteArrays = null;
            }

            return byteArrays;
        }


        public static FMOPUSEncoder CreateEncoder()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new FMOPUSCorePlatformWebGL.FMOPUSEncoder();
#elif (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
            return new FMOPUSCorePlatformCommon.FMOPUSEncoder();
#elif UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            return new FMOPUSCorePlatformCommon.FMOPUSEncoder();
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            return new FMOPUSCorePlatformCommon.FMOPUSEncoder();
#elif UNITY_ANDROID
            return new FMOPUSCorePlatformCommon.FMOPUSEncoder();
#else
            return new FMOPUSCorePlatformCommon.FMOPUSEncoder();
#endif
        }
        public static FMOPUSDecoder CreateDecoder()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new FMOPUSCorePlatformWebGL.FMOPUSDecoder();
#elif (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
            return new FMOPUSCorePlatformCommon.FMOPUSDecoder();
#elif UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            return new FMOPUSCorePlatformCommon.FMOPUSDecoder();
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            return new FMOPUSCorePlatformCommon.FMOPUSDecoder();
#elif UNITY_ANDROID
            return new FMOPUSCorePlatformCommon.FMOPUSDecoder();
#else
            return new FMOPUSCorePlatformCommon.FMOPUSDecoder();
#endif
        }


        public class FMOPUSEncoder : IDisposable
        {
            internal long _disposed = 0;
            internal bool disposed
            {
                get { return Interlocked.Read(ref _disposed) == 1; }
                set { Interlocked.Exchange(ref _disposed, Convert.ToInt64(value)); }
            }
            public int InputSamplingRate = 0;
            public int InputChannels = 0;
            public StreamMode InputStreamMode = 0;
            public int MaxPacketSize = 0;

            ~FMOPUSEncoder() { Dispose(); }
            public virtual void Dispose() { }
            public virtual void Release() { }
            public virtual void Close() { Dispose(); }
            public virtual bool Open(int inputSamplingRate, int inputChannels, StreamMode inputStreamMode, int inputMaxPacketSize, Action<byte[]> inputCallback, UInt16 inputLabel) { return false; }
            public virtual void Encode(byte[] inputPcmSamples, int inputFrameCount, int pcmBitDepth, bool combineMultipleOpusFrames, bool asyncMode) { }

            public Action<byte[]> CallbackAction;
            public void Callback(byte[] opusFrame)
            {
                if (disposed)
                {
                    opusFrame = null;
                    CallbackAction.Invoke(null);
                }
                else
                {
                    CallbackAction.Invoke(opusFrame);
                }
            }

            public bool Ready = false;
            public UInt16 Label = 2001;

            public const bool FMOPUSFixedConfiguration = true;
            public const int FMOPUSFixedSampleRate = 16000;
            public const int FMOPUSFixedChannels = 1;

            ///// <summary> Determines the number of frames in the PCM samples. </summary>
            ///// <param name="pcmSamples"></param>
            ///// <returns></returns>
            public int FrameCount(byte[] pcmSamples, int pcmBitDepth)
            {
                int bitrate = pcmBitDepth; //pcm16 -> 2bytes -> 16bits
                int bytesPerSample = (bitrate / 8) * InputChannels;
                return pcmSamples.Length / bytesPerSample;
            }

            internal int global_pcmSize = 0;
            internal IntPtr global_pcmPtr = IntPtr.Zero;
            internal IntPtr global_opusPtr = IntPtr.Zero;
            internal void GlobalPointerDispose()
            {
                if (global_opusPtr != IntPtr.Zero) FMCoreTools.FMMarshal.FreeHGlobal(global_opusPtr);
                if (global_pcmPtr != IntPtr.Zero) FMCoreTools.FMMarshal.FreeHGlobal(global_pcmPtr);
                global_opusPtr = IntPtr.Zero;
                global_pcmPtr = IntPtr.Zero;
                global_pcmSize = 0;
            }
            internal void GlobalPointerAllocation(int length)
            {
                if (global_pcmSize < length)
                {
                    GlobalPointerDispose();
                    global_pcmSize = length;
                }
                if (global_pcmPtr == IntPtr.Zero) global_pcmPtr = FMCoreTools.FMMarshal.AllocHGlobal(global_pcmSize);
                if (global_opusPtr == IntPtr.Zero) global_opusPtr = FMCoreTools.FMMarshal.AllocHGlobal(global_pcmSize);
            }

            internal long _Encoding = 0;
            internal bool Encoding
            {
                get { return Interlocked.Read(ref _Encoding) == 1; }
                set { Interlocked.Exchange(ref _Encoding, Convert.ToInt64(value)); }
            }

            internal ConcurrentQueue<byte[]> AppendQueueInputPCM= new ConcurrentQueue<byte[]>();
            //internal ConcurrentQueue<byte[]> AppendQueueOutputOPUS = new ConcurrentQueue<byte[]>();
            //internal bool Encoding = false;
            internal int GetPCMCount() { return AppendQueueInputPCM.Count; }
            internal byte[] GetTheLatestPCM()
            {
                byte[] _result = null;
                while (AppendQueueInputPCM.TryDequeue(out byte[] _buffer)) _result = _buffer;
                return _result;
            }
        }



        public class FMOPUSDecoder : IDisposable
        {
            internal long _disposed = 0;
            internal bool disposed
            {
                get { return Interlocked.Read(ref _disposed) == 1; }
                set { Interlocked.Exchange(ref _disposed, Convert.ToInt64(value)); }
            }
            ~FMOPUSDecoder() { Dispose(); }
            public virtual void Dispose() { }
            public virtual void Release() { }
            public virtual void Close() { Dispose(); }
            public virtual bool Open(int inputSamplingRate, int inputChannels, Action<byte[]> inputCallback, UInt16 inputLabel) { return false; }
            public virtual void Decode(byte[] inputOpusData, int inputFrameSize, int pcmBitDepth, bool inputMultipleFrames, bool asyncMode) { }
            public Action<byte[]> CallbackAction;
            public void Callback(byte[] pcmData)
            {
                if (disposed)
                {
                    pcmData = null;
                    CallbackAction.Invoke(null);
                }
                else
                {
                    CallbackAction.Invoke(pcmData);
                }
            }

            public bool Ready = false;
            public UInt16 Label = 2001;

            //private IntPtr decoder = IntPtr.Zero;
            public int InputSamplingRate = 0;
            public int InputChannels = 0;

            internal int global_pcmSize = 0;
            internal IntPtr global_pcmPtr = IntPtr.Zero;
            internal IntPtr global_opusPtr = IntPtr.Zero;
            internal void GlobalPointerDispose()
            {
                if (global_opusPtr != IntPtr.Zero) FMCoreTools.FMMarshal.FreeHGlobal(global_opusPtr);
                if (global_pcmPtr != IntPtr.Zero) FMCoreTools.FMMarshal.FreeHGlobal(global_pcmPtr);
                global_opusPtr = IntPtr.Zero;
                global_pcmPtr = IntPtr.Zero;
                global_pcmSize = 0;
            }
            internal void GlobalPointerAllocation(int length)
            {
                if (global_pcmSize < length)
                {
                    GlobalPointerDispose();
                    global_pcmSize = length;
                }
                if (global_pcmPtr == IntPtr.Zero) global_pcmPtr = FMCoreTools.FMMarshal.AllocHGlobal(global_pcmSize);
                if (global_opusPtr == IntPtr.Zero) global_opusPtr = FMCoreTools.FMMarshal.AllocHGlobal(global_pcmSize);
            }

            internal long _Decoding = 0;
            internal bool Decoding
            {
                get { return Interlocked.Read(ref _Decoding) == 1; }
                set { Interlocked.Exchange(ref _Decoding, Convert.ToInt64(value)); }
            }

            internal ConcurrentQueue<byte[]> AppendQueueInputOPUSBuffer = new ConcurrentQueue<byte[]>();
            //internal bool Decoding = false;
            internal int GetOPUSCount() { return AppendQueueInputOPUSBuffer.Count; }
            internal byte[] GetTheLatestOPUS()
            {
                byte[] _result = null;
                while (AppendQueueInputOPUSBuffer.TryDequeue(out byte[] _buffer)) _result = _buffer;
                return _result;
            }
        }
    }

}