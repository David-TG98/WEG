using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;
using AOT;
using System.Text;
using System.Threading.Tasks;

namespace FMSolution.FMMedia
{
    public enum FMMediaType : byte
    {
        Audio = 0,
        Video = 1,
        EndOfStream = 255
    }

    //public enum FMMediaAudioFormat
    //{
    //    FMPCM16 = (byte)0,
    //    PCM16 = (byte)1,
    //    FMOPUS16 = (byte)2,
    //    OPUS16 = (byte)3,
    //    //FMALAC = (byte)4
    //}
    public enum FMMediaAudioFormat
    {
        FMPCM16 = (byte)11,
        FMOPUS16 = (byte)21,
        FMALAC = (byte)31,
        FMAAC = (byte)41,


        PCM16 = (byte)10,
        OPUS16 = (byte)20,
        //ALAC = (byte)30,
        AAC = (byte)40,
    }

    public enum FMMediaAudioSampleRate
    {
        SampleRate8000Hz = 8000,
        SampleRate16000Hz = 16000,
        SampleRate24000Hz = 24000,
        SampleRate48000Hz = 48000,
    }
    public enum FMMediaAudioChannels
    {
        MonoChannel = 1,
        StereoChannel = 2,
    }
    public enum FMAudioReadMethod { OnAudioFilterRead, AudioListenerGetOutputData, DSPTimeGetOutputData }

    public enum FMMediaAudioFrameDuration
    {
        Frame2_5ms = 2,    // 2.5ms
        Frame5ms = 5,      // 5ms
        Frame10ms = 10,    // 10ms
        Frame20ms = 20,    // 20ms
        Frame40ms = 40,    // 40ms
        Frame60ms = 60     // 60ms
    }

    #region VideoFormat
    public enum FMMediaFramePreviewSource { RawFrame, Buffered }
    public enum FMMediaFramePreviewType { None, RawImage, MeshRenderer }
    //    public enum FMMediaFrameFormat
    //    {
    //        RGB24 = -1,
    //        YUV = 0,
    //        MJPEG = 1,
    //        FMMJPEG = 2,
    //        FMVPX = 3,
    //        VPX = 4,

    //        AV1 = 10,
    //        FMAV1 = 11,
    //#if FMMEDIA_ADDON
    //        AVC = 20, //Not for Asset Store version
    //        FMAVC = 21 //Not for Asset Store version
    //#endif
    //    }

    public enum FMMediaFrameFormat
    {
        FMMJPEG = 11,
        FMVPX = 21,
        FMAV1 = 31,


        MJPEG = 10,
        VPX = 20,
        AV1 = 30,

        RGBA = 0,
        YUV = 1,

#if FMMEDIA_ADDON
        AVC = 40, //Not for Asset Store version
        FMAVC = 41 //Not for Asset Store version
#endif
    }

    public enum FMMediaVPXVersion
    {
        VP8 = 8,
        VP9 = 9
    }

    public enum FMMediaCaptureMode
    {
        RenderCam = 0,
        MainCam = 1,
        FullScreen = 2,
        Desktop = 3
    }
    public enum FMMediaCubemapSampleRate
    {
        VeryHigh = 4096,
        High = 2048,
        Medium = 1024,
        Low = 512,
        Minimum = 256
    }
#endregion

    public enum FMMediaAsyncMode
    {
        Synchronous = 0,
        Asynchronous = 1
    }
    //Probably not needed for live stream purpose...
    public enum FMMediaEncodingPassCount
    {
        SinglePass = 1,
        DoublePass = 2,
        TriplePass = 3
    }
    public enum FMMediaThreadCount
    {
        Single = 1,       // 1 thread
        Dual = 2,         // 2 threads
        Quad = 4,         // 4 threads
        Octa = 8,         // 8 threads
        Max = 16          // 16 threads (maximum)
    }

    /**
     * Huffman table optimization [lossy compression, lossless transformation]
     *
     * **Value**
     * - `0` *[default]* The JPEG image will use the default Huffman tables.
     * - `1` Optimal Huffman tables will be computed for the JPEG image.  For
     * lossless transformation, this can also be specified using
     * #TJXOPT_OPTIMIZE.
     *
     * Huffman table optimization improves compression slightly (generally 5% or
     * less), but it reduces compression performance considerably.
     */
    public enum FMMediaCompressionMode
    {
        OptimizeForLatency = 0,       // Use the default Huffman tables
        OptimizeForSize = 1      // Compute optimal Huffman tables
    }

    public enum FMMediaMotionEstimationLevel
    {
        //UltimateQuality = -16,    // Absolute highest quality, very slow
        //ExtremeQuality = -12,     // Very high quality, slower speed
        //SuperiorQuality = -8,     // High quality, moderately slow
        //EnhancedQuality = -4,     // Good quality with slight prioritization of speed
        MaxQuality = 0,           // Focus on the highest quality
        HighQuality = 4,          // High quality with slightly better speed
        Balanced = 8,             // Equal balance between quality and speed
        HighSpeed = 12,           // Faster encoding, reduced quality
        MaxSpeed = 16             // Prioritizes speed over quality
    }



    public enum FMMediaAsyncGPUReadybackMode
    {
        Disabled = 0,
        Enabled = 1
    }
    //public class FMFrameData
    //{
    //    public void Dispose()
    //    {
    //        if (YUVPtr != IntPtr.Zero)
    //        {
    //            Marshal.FreeHGlobal(YUVPtr);
    //            YUVPtr = IntPtr.Zero;
    //        }
    //    }
    //    public IntPtr YUVPtr { get; set; }
    //    public int YUVPtrLength { get; set; }
    //    public byte[] YUVData { get; set; }
    //    public byte[] YPlane { get; set; }
    //    public byte[] UPlane { get; set; }
    //    public byte[] VPlane { get; set; }

    //    public int Width { get; set; }
    //    public int Height { get; set; }
    //    public int Stride { get; set; }

    //    public int Subsample { get; set; }
    //    public int Colorspace { get; set; }

    //    public byte[] RGB24Data { get; set; }

    //    public int Quality { get; set; }
    //    public FMMediaCompressionMode CompressionMode { get; set; }
    //}

    public class FMFrameData : IDisposable
    {
        // for muxer only
        public FMMediaType MediaType { get; set; }
        public byte[] FrameData { get; set; }
        public float Timestamp { get; set; }

        // for cursor?
        public Vector2 Position { get; set; }
        //public Vector2 DPI { get; set; }

        // Unmanaged resource (YUVPtr)
        public IntPtr FramePtr { get; set; }
        public int FramePtrLength { get; set; }
        public bool ProtectFramePtr { get; set; }

        // Unmanaged resource (YUVPtr)
        public IntPtr YUVPtr { get; set; }
        public int YUVPtrLength { get; set; }
        public bool ProtectYUVPtr { get; set; }

        public NativeArray<byte> YUVNativeArray { get; set; }

        public FMYUVCore.FMYUVLayout YUVLayout { get; set; }
        public FMYUVCore.FMChromaSubsampling ChromaSubsampling { get; set; }
        // Managed resources (arrays)
        public byte[] YUVData { get; set; }
        public byte[] YPlane { get; set; }
        public byte[] UPlane { get; set; }
        public byte[] VPlane { get; set; }
        public byte[] RGB24Data { get; set; }

        // Other properties
        public bool VerticalFlip { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int Stride { get; set; }
        public int Subsample { get; set; }
        public int Colorspace { get; set; }
        public int Quality { get; set; }
        public FMMediaCompressionMode CompressionMode { get; set; }

        // Flag to track whether Dispose has been called
        private bool _disposed = false;
        // Lock object to synchronize access to Dispose
        private readonly object _disposeLock = new object();

        // Dispose method to clean up resources
        public void Dispose()
        {
            Dispose(true); // Dispose both managed and unmanaged resources
            GC.SuppressFinalize(this); // Prevent the finalizer from being called
        }

        // Dispose pattern implementation for releasing resources
        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;

            lock (_disposeLock) // Ensure only one thread accesses this code at a time
            {
                if (_disposed) return; // Check again after acquiring the lock

                if (disposing)
                {
                    // Dispose of managed resources (arrays)
                    YUVData = null;
                    YPlane = null;
                    UPlane = null;
                    VPlane = null;
                    RGB24Data = null;

                    YUVPtrLength = 0;
                    Width = 0;
                    Height = 0;
                }

                if (YUVNativeArray.IsCreated) YUVNativeArray.Dispose();

                // Dispose of unmanaged resources
                if (YUVPtr != IntPtr.Zero && !ProtectYUVPtr)
                {
                    Marshal.FreeHGlobal(YUVPtr); // Free unmanaged memory
                    YUVPtr = IntPtr.Zero; // Avoid accessing freed memory
                }

                // Dispose of unmanaged resources
                if (FramePtr != IntPtr.Zero && !ProtectFramePtr)
                {
                    Marshal.FreeHGlobal(FramePtr); // Free unmanaged memory
                    FramePtr = IntPtr.Zero; // Avoid accessing freed memory
                }

                _disposed = true;
            }
        }

        // Finalizer to ensure resources are cleaned up if Dispose was not called
        ~FMFrameData()
        {
            Dispose(false); // Only release unmanaged resources
        }
    }


    public static class FMMediaCore
    {
        //#region Test
        //[DllImport("libfmmedia", CallingConvention = CallingConvention.Cdecl)]
        //public static extern void fmcoretools_echo(FMMediaCore.OnFMCallbackBuffer callback);

        //[MonoPInvokeCallback(typeof(FMMediaCore.OnFMCallbackBuffer))]
        //public static void MyOnDecodedCallback(IntPtr data, UIntPtr sizeT)
        //{
        //    int size = (int)((ulong)sizeT);
        //    byte[] buffer = new byte[size];
        //    Marshal.Copy(data, buffer, 0, size);
        //    Debug.Log("buffer: " + buffer.Length + ", " + buffer[1]);
        //}

        //public static void CheckCallback()
        //{
        //    Debug.Log("Try call");
        //    FMMediaCore.OnFMCallbackBuffer callback = new FMMediaCore.OnFMCallbackBuffer(MyOnDecodedCallback);
        //    fmcoretools_echo(callback);
        //    //GC.KeepAlive(callback); // <- VERY IMPORTANT on mobile platforms!
        //}
        //#endregion

#region CPP_Callback
        // wrapper cpp: typedef void (*OnFMCallbackBuffer)(uint8_t* data, size_t size);
        //[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        //public delegate void OnFMCallbackBuffer(IntPtr data, UIntPtr _sizeT);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void OnFMCallbackBuffer(IntPtr callbackPtr, IntPtr data, UIntPtr _sizeT);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void OnFMCallback(IntPtr callbackPtr);

        #endregion

        //public static int DefaultPadSize = 32;
        //public static void MatchPadSize(ref Vector2 ref_resolution, int padSize)
        //{
        //    ref_resolution.x = Mathf.FloorToInt(ref_resolution.x / padSize) * padSize;
        //    ref_resolution.y = Mathf.FloorToInt(ref_resolution.y / padSize) * padSize;
        //    if (ref_resolution.x < padSize) ref_resolution.x = padSize;
        //    if (ref_resolution.y < padSize) ref_resolution.y = padSize;
        //}
        public static int DefaultPadSize = 32;
        public static void MatchPadSize(ref Vector2 ref_resolution)
        {
            int padSize = 16;
            //int padSize = 16;
            if (ref_resolution.x == 1920 || ref_resolution.y == 1080) { padSize = 8; } // exception, only exception for 1080P
            else if (ref_resolution.x > 2048 || ref_resolution.y > 2048) { padSize = 64; } // For 4K, 8K — conservative safety
            else if (ref_resolution.x > 1920 || ref_resolution.y > 1080) { padSize = 32; } // For FHD+
            else if (ref_resolution.x > 1024 || ref_resolution.y > 720) { padSize = 16; } // For HD+

            ref_resolution.x = Mathf.FloorToInt(ref_resolution.x / padSize) * padSize;
            ref_resolution.y = Mathf.FloorToInt(ref_resolution.y / padSize) * padSize;
            if (ref_resolution.x < padSize) ref_resolution.x = padSize;
            if (ref_resolution.y < padSize) ref_resolution.y = padSize;
        }

        public static FMMediaAudioSampleRate GetClosestFMMediaAudioSampleRate(int systemSampleRate)
        {
            var sampleRates = Enum.GetValues(typeof(FMMediaAudioSampleRate)).Cast<FMMediaAudioSampleRate>();
            return sampleRates.OrderBy(rate => Math.Abs((int)rate - systemSampleRate)).First();
        }


        //private static readonly Dictionary<VideoQuality, float> BPPValues = new Dictionary<VideoQuality, float>
        //        {
        //            { VideoQuality.ExtremelyLow, 0.032768f },
        //            { VideoQuality.VeryLow, 0.04096f },
        //            { VideoQuality.Low, 0.0512f },
        //            { VideoQuality.Standard, 0.064f },
        //            { VideoQuality.High, 0.08f },
        //            { VideoQuality.VeryHigh, 0.1f }
        //        };

        public static int GetVPXBitrate(int inputWidth, int inputHeight, int inputFramerate, float inputQualityScale01, FMMediaVPXVersion vpxVersion)
        {
            if (vpxVersion == FMMediaVPXVersion.VP8) return FMMediaCore.GetVP8Bitrate(inputWidth, inputHeight, inputFramerate, inputQualityScale01);
            return FMMediaCore.GetVP9Bitrate(inputWidth, inputHeight, inputFramerate, inputQualityScale01);
        }

        public static int GetVP8Bitrate(int inputWidth, int inputHeight, int inputFramerate, float inputQualityScale01)
        {
            //float qualityScale = Mathf.Lerp(0.005f, 0.02f, inputQualityScale01); //offline
            //float qualityScale = Mathf.Lerp(0.015f, 0.025f, inputQualityScale01); //live
            float qualityScale = Mathf.Lerp(0.005f, 0.025f, inputQualityScale01);

            int targetBitrate = (int)(inputWidth * inputHeight * inputFramerate * qualityScale * 8f);
            if (targetBitrate < 100) targetBitrate = 100;
            return targetBitrate;
        }
        public static int GetVP9Bitrate(int inputWidth, int inputHeight, int inputFramerate, float inputQualityScale01)
        {
            //float qualityScale = Mathf.Lerp(0.0035f, 0.01f, inputQualityScale01); //offline
            //float qualityScale = Mathf.Lerp(0.01f, 0.013f, inputQualityScale01); //live
            float qualityScale = Mathf.Lerp(0035f, 0.013f, inputQualityScale01);

            int targetBitrate = (int)(inputWidth * inputHeight * inputFramerate * qualityScale * 8f);
            if (targetBitrate < 100) targetBitrate = 100;
            return targetBitrate;
        }
        public static int GetAV1Bitrate(int inputWidth, int inputHeight, int inputFramerate, float inputQualityScale01)
        {
            //float qualityScale = Mathf.Lerp(0.0025f, 0.007f, inputQualityScale01); //offline
            //float qualityScale = Mathf.Lerp(0.008f, 0.01f, inputQualityScale01); //live
            float qualityScale = Mathf.Lerp(0.0025f, 0.01f, inputQualityScale01);

            int targetBitrate = (int)(inputWidth * inputHeight * inputFramerate * qualityScale * 8f);
            if (targetBitrate < 100) targetBitrate = 100;
            return targetBitrate;
        }

        public static int GetAVCBitrate(int inputWidth, int inputHeight, int inputFramerate, float inputQualityScale01)
        {
            // For H.264, a good starting qualityScale range is 0.004 to 0.02,
            // which is roughly 20% lower than VP8's range.
            float qualityScale = Mathf.Lerp(0.004f, 0.02f, inputQualityScale01);
            int targetBitrate = (int)(inputWidth * inputHeight * inputFramerate * qualityScale * 8f);
            if (targetBitrate < 100) targetBitrate = 100;
            return targetBitrate;
        }


#if !UNITY_WEBGL || UNITY_EDITOR //FM Notes: stripped in build bug, with #if UNITY_WEBGL || !UNITY_EDITOR
#else
        public static int fmwebID = 0;
        public static int GetWebID() { return fmwebID++; }

        [DllImport("__Internal")] private static extern void FMCoreTools_WebGLAddScript_2021_2(string _innerHTML, string _src, string _id = "", string _onloadFunction = "");
        [DllImport("__Internal")] private static extern bool FMCoreTools_isModuleDefined(string moduleName);

        public static bool moduleLibfmmediaLoaded = false;
        //public static string fmmediaLoadModuleJS = $@"
        //var ModuleLibfmmedia = null;
        //var ModuleReadyMap = {{}};
        //// Load the second module
        //    fetch('libfmmedia.js').then(function (response) {{
        //        return response.text();
        //    }}).then(function (script) {{
        //        eval(script); // Load the script
        //        createModule().then(function (instance) {{
        //            ModuleLibfmmedia = instance;

        //            if (!(""ModuleLibfmmedia"" in ModuleReadyMap)) ModuleReadyMap[""ModuleLibfmmedia""] = false;

        //            ModuleReadyMap[""ModuleLibfmmedia""] = true;
        //            console.log(""libfmmedia loaded"");
        //        }});
        //    }});
        //";

        public static string fmmediaLoadModuleJS = $@"
        var ModuleLibfmmediaEncoder = null;
        var ModuleLibfmmediaDecoder = null;
        var ModuleLibfmmedia = null;
        var ModuleReadyMap = {{}};
        // Load the second module
            fetch('libfmmedia.js').then(function (response) {{
                return response.text();
            }}).then(function (script) {{
                eval(script); // Load the script

                //encoder?
                createModule().then(function (instance) {{
                    ModuleLibfmmediaEncoder = instance;

                    if (!(""ModuleLibfmmediaEncoder"" in ModuleReadyMap)) ModuleReadyMap[""ModuleLibfmmediaEncoder""] = false;

                    ModuleReadyMap[""ModuleLibfmmediaEncoder""] = true;
                    console.log(""libfmmedia loaded"");
                }});

                //decoder?
                createModule().then(function (instance) {{
                    ModuleLibfmmediaDecoder = instance;

                    if (!(""ModuleLibfmmediaDecoder"" in ModuleReadyMap)) ModuleReadyMap[""ModuleLibfmmediaDecoder""] = false;

                    ModuleReadyMap[""ModuleLibfmmediaDecoder""] = true;
                    console.log(""libfmmedia loaded"");
                }});

                //general?
                createModule().then(function (instance) {{
                    ModuleLibfmmedia = instance;

                    if (!(""ModuleLibfmmedia"" in ModuleReadyMap)) ModuleReadyMap[""ModuleLibfmmedia""] = false;

                    ModuleReadyMap[""ModuleLibfmmedia""] = true;
                    console.log(""libfmmedia loaded"");
                }});
            }});
        ";

        public static void LoadModuleLibfmmedia()
        {
            if (moduleLibfmmediaLoaded) return;
            moduleLibfmmediaLoaded = true;

            //this single line script method not work, need to load the wasm dynamically via fetch()
            //FMCoreTools_WebGLAddScript_2021_2("", "libfmmedia.js", "script_libfmmedia", "ModuleLibfmmedia = createModule();");
            FMCoreTools_WebGLAddScript_2021_2(fmmediaLoadModuleJS, "");
        }
        public static bool IsModuleLibfmmediaDefined()
        {
            //Need to split instance for Encoder/Decoder, to prevent memory access issue in the same heap.
            //and reserve default ModuleLibfmmedia just in case...
            return FMCoreTools_isModuleDefined("ModuleLibfmmedia") && IsModuleLibfmmediaEncoderDefined() && IsModuleLibfmmediaDecoderDefined();
        }
        public static bool IsModuleLibfmmediaEncoderDefined()
        {
            return FMCoreTools_isModuleDefined("ModuleLibfmmediaEncoder");
        }
        public static bool IsModuleLibfmmediaDecoderDefined()
        {
            return FMCoreTools_isModuleDefined("ModuleLibfmmediaDecoder");
        }
#endif

        public static void PrintHex(byte[] data)
        {
            int length = Math.Min(data.Length, 100); // Ensure we don't exceed array size

            string _hexString = "";
            for (int i = 0; i < length; i++)
            {
                //_hexString += $"0x{data[i]:X2} ";
                _hexString += $"{data[i]:X2} ";
            }
            Debug.Log(_hexString); // Prints each byte in hex format
        }
        public static string GetHex(byte[] data, int maxLength = 100)
        {
            int length = Math.Min(data.Length, maxLength); // Ensure we don't exceed array size

            string _hexString = "";
            for (int i = 0; i < length; i++)
            {
                _hexString += $"{data[i]:X2} ";
            }
            return _hexString;
        }

        public static bool IsAnnexBFormat(byte[] data)
        {
            if (data == null || data.Length < 4) return false;
            // Check for 3-byte start code: 00 00 01
            if (data[0] == 0x00 && data[1] == 0x00 && data[2] == 0x01) return true;
            // Check for 4-byte start code: 00 00 00 01
            if (data[0] == 0x00 && data[1] == 0x00 && data[2] == 0x00 && data[3] == 0x01) return true;
            return false;
        }


        public enum NALUFormat { AVCC = 1, AnnexB = 2 }
        public enum FMMediaNalUnitType : byte
        {
            Unspecified = 0,
            NonIDRSlice = 1,
            DpaSlice = 2,
            DpbSlice = 3,
            DpcSlice = 4,
            IDRSlice = 5, // Keyframe
            SEI = 6,
            SPS = 7,      // Sequence Parameter Set
            PPS = 8,      // Picture Parameter Set
            AUD = 9,      // Access Unit Delimiter
            EndOfSequence = 10,
            EndOfStream = 11,
            FillerData = 12,
            SPS_Extension = 13,
            PrefixNALUnit = 14,
            SubsetSPS = 15,
            // 16-18 reserved
            // 19-23 for "unspecified" slices
            Reserved = 24
        }

        public static FMMediaNalUnitType GetFMMediaNalUnitType(byte[] data, int inOffset = 0)
        {
            FMMediaNalUnitType nalUnitType = FMMediaNalUnitType.Unspecified;
            int offset = 0;
            int length = 0;
            nalUnitType = IsAnnexBFormat(data) ? GetNalUnitTypesFromAnnexB(data, inOffset, out offset, out length) : GetNalUnitTypesFromAVCC(data, inOffset, out offset, out length);
            return nalUnitType;
        }
        public static FMMediaNalUnitType GetFMMediaNalUnitType(byte[] data)
        {
            FMMediaNalUnitType nalUnitType = FMMediaNalUnitType.Unspecified;
            int offset = 0;
            int length = 0;
            nalUnitType = IsAnnexBFormat(data) ? GetNalUnitTypesFromAnnexB(data, 0, out offset, out length) : GetNalUnitTypesFromAVCC(data, 0, out offset, out length);
            return nalUnitType;
        }

        public static FMMediaNalUnitType GetFMMediaNalUnitTypeSPS(byte[] data, int inOffset, out byte[] sps)
        {
            FMMediaNalUnitType nalUnitType = FMMediaNalUnitType.Unspecified;
            int offset = 0;
            int length = 0;
            sps = null;
            nalUnitType = IsAnnexBFormat(data) ? GetNalUnitTypesFromAnnexB(data, inOffset, out offset, out length) : GetNalUnitTypesFromAVCC(data, inOffset, out offset, out length);

            if (nalUnitType == FMMediaNalUnitType.SPS && length > 0)
            {
                sps = new byte[length];
                Buffer.BlockCopy(data, inOffset + 4, sps, 0, length);
            }
            return nalUnitType;
        }
        public static FMMediaNalUnitType GetFMMediaNalUnitTypePPS(byte[] data, int inOffset, out byte[] pps)
        {
            FMMediaNalUnitType nalUnitType = FMMediaNalUnitType.Unspecified;
            int offset = 0;
            int length = 0;
            pps = null;
            nalUnitType = IsAnnexBFormat(data) ? GetNalUnitTypesFromAnnexB(data, inOffset, out offset, out length) : GetNalUnitTypesFromAVCC(data, inOffset, out offset, out length);

            if (nalUnitType == FMMediaNalUnitType.PPS && length > 0)
            {
                pps = new byte[length];
                Buffer.BlockCopy(data, inOffset + 4, pps, 0, length);
            }
            return nalUnitType;
        }

        public static FMMediaNalUnitType GetNalUnitTypesFromAVCC(byte[] data, int inOffset, out int offset, out int length)
        {
            offset = inOffset;
            length = 0;
            FMMediaNalUnitType nalUnitType = FMMediaNalUnitType.Unspecified;
            if (data == null || data.Length - offset < 5) return nalUnitType;
            // Read the 4-byte NAL unit length (big endian)
            int nalLength = (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
            if (nalLength <= 0 || nalLength + 4 > data.Length) return nalUnitType;

            byte nalHeader = data[offset + 4]; // First byte of the NAL unit
            nalUnitType = (FMMediaNalUnitType)((byte)(nalHeader & 0x1F));

            offset += 4;
            length = nalLength;
            return nalUnitType;
        }
        public static FMMediaNalUnitType GetNalUnitTypesFromAnnexB(byte[] data, int inOffset, out int offset, out int length, int startCodeLength = 4)
        {
            offset = inOffset;
            length = 0;
            FMMediaNalUnitType nalUnitType = FMMediaNalUnitType.Unspecified;
            if (data == null || data.Length - offset < 5) return nalUnitType;
            // Look for 4-byte Annex B start code: 00 00 00 01
            while (offset <= data.Length - startCodeLength - 1)
            {
                if (data[offset] == 0x00 && data[offset + 1] == 0x00 && data[offset + 2] == 0x00 && data[offset + 3] == 0x01)
                {
                    offset += startCodeLength; break;
                }
                offset++;
            }

            if (offset >= data.Length) return nalUnitType;

            byte nalHeader = data[offset];
            nalUnitType = (FMMediaNalUnitType)((byte)(nalHeader & 0x1F));

            // Find the next start code to determine the end of the current NAL unit
            int end = offset + 1;
            while (end <= data.Length - 4)
            {
                if (data[end] == 0x00 && data[end + 1] == 0x00 && ((data[end + 2] == 0x00 && data[end + 3] == 0x01) || (data[end + 2] == 0x01)))
                {
                    break;
                }
                end++;
            }
            length = end - offset;

            return nalUnitType;
        }


        public static int CountSliceNALUs(byte[] h264Data)
        {
            int sliceCount = 0;
            int i = 0;

            while (i < h264Data.Length - 4)
            {
                // Look for start code: 0x000001 or 0x00000001
                int startCodeLength = 0;
                if (h264Data[i] == 0x00 && h264Data[i + 1] == 0x00)
                {
                    if (h264Data[i + 2] == 0x01)
                    {
                        startCodeLength = 3;
                    }
                    else if (h264Data[i + 2] == 0x00 && h264Data[i + 3] == 0x01)
                    {
                        startCodeLength = 4;
                    }
                }

                if (startCodeLength > 0)
                {
                    int nalStart = i + startCodeLength;
                    if (nalStart >= h264Data.Length)
                        break;

                    byte nalHeader = h264Data[nalStart];
                    int nalType = nalHeader & 0x1F;

                    // Check for slice NAL types
                    if (nalType == 1 || nalType == 5)
                    {
                        sliceCount++;
                    }

                    // Move to the next start code
                    i = nalStart;
                }
                else
                {
                    i++;
                }
            }

            return sliceCount;
        }


        private static bool FMNMedia_NativeEncoder_VP8 = false;
        private static bool FMNMedia_NativeEncoder_VP9 = false;
        private static bool FMNMedia_NativeEncoder_AV1 = false;
        private static bool FMNMedia_NativeEncoder_AVC = false;
        private static bool FMNMedia_NativeDecoder_VP8 = false;
        private static bool FMNMedia_NativeDecoder_VP9 = false;
        private static bool FMNMedia_NativeDecoder_AV1 = false;
        private static bool FMNMedia_NativeDecoder_AVC = false;

        public static bool GetNativeEncoder_VP8() { return FMNMedia_NativeEncoder_VP8; }
        public static bool GetNativeEncoder_VP9() { return FMNMedia_NativeEncoder_VP9; }
        public static bool GetNativeEncoder_AV1() { return FMNMedia_NativeEncoder_AV1; }
        public static bool GetNativeEncoder_AVC() { return FMNMedia_NativeEncoder_AVC; }

        public static bool GetNativeDecoder_VP8() { return FMNMedia_NativeDecoder_VP8; }
        public static bool GetNativeDecoder_VP9() { return FMNMedia_NativeDecoder_VP9; }
        public static bool GetNativeDecoder_AV1() { return FMNMedia_NativeDecoder_AV1; }
        public static bool GetNativeDecoder_AVC() { return FMNMedia_NativeDecoder_AVC; }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN || true
        public enum FMMFT_ENUM_Category
        {
            MFT_CATEGORY_AUDIO_DECODER = 1,
            MFT_CATEGORY_AUDIO_EFFECT = 2,
            MFT_CATEGORY_AUDIO_ENCODER = 3,
            MFT_CATEGORY_DEMULTIPLEXER = 4,
            MFT_CATEGORY_MULTIPLEXER = 5,
            MFT_CATEGORY_OTHER = 6,
            MFT_CATEGORY_VIDEO_DECODER = 7,
            MFT_CATEGORY_VIDEO_EFFECT = 8,
            MFT_CATEGORY_VIDEO_RENDERER_EFFECT = 9,
            MFT_CATEGORY_VIDEO_ENCODER = 10,
            MFT_CATEGORY_VIDEO_PROCESSOR = 11
        };
        public enum FMMFT_ENUM_FLAG
        {
            MFT_ENUM_FLAG_SYNCMFT = 0x00000001,
            MFT_ENUM_FLAG_ASYNCMFT = 0x00000002,
            MFT_ENUM_FLAG_HARDWARE = 0x00000004,
            MFT_ENUM_FLAG_FIELDOFUSE = 0x00000008,
            MFT_ENUM_FLAG_LOCALMFT = 0x00000010,
            MFT_ENUM_FLAG_TRANSCODE_ONLY = 0x00000020,
            MFT_ENUM_FLAG_SORTANDFILTER = 0x00000040,
            MFT_ENUM_FLAG_SORTANDFILTER_APPROVED_ONLY = 0x000000C0,
            MFT_ENUM_FLAG_SORTANDFILTER_WEB_ONLY = 0x00000140,
            MFT_ENUM_FLAG_SORTANDFILTER_WEB_ONLY_EDGEMODE = 0x00000240,
            MFT_ENUM_FLAG_UNTRUSTED_STOREMFT = 0x00000400,
            MFT_ENUM_FLAG_ALL = 0x0000003F
        };

        private const string libName = "libfmmedia";

        //[DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        //public static extern int fmcoretoolsmf_getAllCodecs(IntPtr outputPtr);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmcoretoolsmf_getCodecs(int mftCategory, int mftFlag, IntPtr outputPtr);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        public static extern int fmcoretoolsmf_getAllCodecs(IntPtr outputPtr, UIntPtr maxOutputSize);

        public static string MF_Codecs = "";
        private static bool MF_RequestingCodecs = false;

        public static string GetAllMFCodecs()
        {
            if (string.IsNullOrEmpty(MF_Codecs))
            {
                if (!MF_RequestingCodecs)
                {
                    MF_RequestingCodecs = true;
                    _ = Task.Run(() =>
                    {
                        int _stringSize = 8192;
                        IntPtr _stringPtr = FMCoreTools.FMMarshal.AllocHGlobal(_stringSize);
                        int _result = fmcoretoolsmf_getAllCodecs(_stringPtr, (UIntPtr)_stringSize);
                        byte[] _data = FMCoreTools.ConvertToByteArray(_stringPtr, _stringSize);
                        string _string = System.Text.Encoding.UTF8.GetString(_data);
                        FMCoreTools.FMMarshal.FreeHGlobal(_stringPtr);
                        MF_Codecs = _string;
                        MF_RequestingCodecs = false;
                    });
                }
            }
            return MF_Codecs;
        }

        public static async Task<string> GetAllMFCodecsAsync()
        {
            if (string.IsNullOrEmpty(MF_Codecs))
            {
                if (!MF_RequestingCodecs)
                {
                    MF_RequestingCodecs = true;
                    _ = Task.Run(() =>
                    {
                        int _stringSize = 8192;
                        IntPtr _stringPtr = FMCoreTools.FMMarshal.AllocHGlobal(_stringSize);
                        int _result = fmcoretoolsmf_getAllCodecs(_stringPtr, (UIntPtr)_stringSize);
                        byte[] _data = FMCoreTools.ConvertToByteArray(_stringPtr, _stringSize);
                        string _string = System.Text.Encoding.UTF8.GetString(_data);
                        FMCoreTools.FMMarshal.FreeHGlobal(_stringPtr);
                        MF_Codecs = _string;
                        MF_RequestingCodecs = false;
                    });

                    while (MF_RequestingCodecs) await FMCoreTools.AsyncTask.Delay(1);


                    {
                        //Debug.Log(MF_Codecs);
                        string[] _lines = MF_Codecs.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                        foreach (string _line in _lines)
                        {
                            string _lowerCase = _line.ToLowerInvariant();
                            if (_lowerCase.Contains("video encoder"))
                            {
                                if (_lowerCase.Contains("vp8") || _lowerCase.Contains("vp80"))
                                {
                                    FMNMedia_NativeEncoder_VP8 = true;
                                }
                                if (_lowerCase.Contains("vp9") || _lowerCase.Contains("vp90"))
                                {
                                    FMNMedia_NativeEncoder_VP9 = true;
                                }
                                if (_lowerCase.Contains("av1") || _lowerCase.Contains("aom"))
                                {
                                    FMNMedia_NativeEncoder_AV1 = true;
                                }
                                if (_lowerCase.Contains("avc") || _lowerCase.Contains("H264"))
                                {
                                    FMNMedia_NativeEncoder_AVC = true;
                                }
                            }
                            if (_lowerCase.Contains("video decoder"))
                            {
                                if (_lowerCase.Contains("vp8") || _lowerCase.Contains("vp80"))
                                {
                                    FMNMedia_NativeDecoder_VP8 = true;
                                }
                                if (_lowerCase.Contains("vp9") || _lowerCase.Contains("vp90"))
                                {
                                    FMNMedia_NativeDecoder_VP9 = true;
                                }
                                if (_lowerCase.Contains("av1") || _lowerCase.Contains("aom"))
                                {
                                    FMNMedia_NativeDecoder_AV1 = true;
                                }
                                if (_lowerCase.Contains("avc") || _lowerCase.Contains("H264"))
                                {
                                    FMNMedia_NativeDecoder_AVC = true;
                                }
                            }
                        }
                    }

                }
            }
            return MF_Codecs;
        }


        public static string GetMediaCodecListMFT(FMMFT_ENUM_Category mftCategory, int mftFlag)
        {
            int _stringSize = 8192;
            IntPtr _stringPtr = FMCoreTools.FMMarshal.AllocHGlobal(_stringSize);
            int _result = fmcoretoolsmf_getCodecs((int)mftCategory, (int)mftFlag, _stringPtr);
            byte[] _data = FMCoreTools.ConvertToByteArray(_stringPtr, _stringSize);
            string _string = System.Text.Encoding.UTF8.GetString(_data);

            Marshal.Copy(new byte[_stringSize], 0, _stringPtr, _stringSize);
            Marshal.WriteByte(_stringPtr, _stringSize, 0);
            FMCoreTools.FMMarshal.FreeHGlobal(_stringPtr);
            _stringPtr = IntPtr.Zero;
            return _string;
        }

        public static string GetVideoEncoderCodecListMFT(bool requireHardware)
        {
            if (requireHardware) return GetMediaCodecListMFT(FMMFT_ENUM_Category.MFT_CATEGORY_VIDEO_ENCODER, (int)(FMMFT_ENUM_FLAG.MFT_ENUM_FLAG_HARDWARE));
            return GetMediaCodecListMFT(FMMFT_ENUM_Category.MFT_CATEGORY_VIDEO_ENCODER, (int)(FMMFT_ENUM_FLAG.MFT_ENUM_FLAG_SYNCMFT | FMMFT_ENUM_FLAG.MFT_ENUM_FLAG_ASYNCMFT | FMMFT_ENUM_FLAG.MFT_ENUM_FLAG_HARDWARE));
        }

        public static string GetVideoDecoderCodecListMFT(bool requireHardware)
        {
            if (requireHardware) return GetMediaCodecListMFT(FMMFT_ENUM_Category.MFT_CATEGORY_VIDEO_DECODER, (int)(FMMFT_ENUM_FLAG.MFT_ENUM_FLAG_HARDWARE));
            return GetMediaCodecListMFT(FMMFT_ENUM_Category.MFT_CATEGORY_VIDEO_DECODER, (int)(FMMFT_ENUM_FLAG.MFT_ENUM_FLAG_SYNCMFT | FMMFT_ENUM_FLAG.MFT_ENUM_FLAG_ASYNCMFT | FMMFT_ENUM_FLAG.MFT_ENUM_FLAG_HARDWARE));
        }

        public static string GetAudioEncoderCodecListMFT(bool requireHardware)
        {
            if (requireHardware) return GetMediaCodecListMFT(FMMFT_ENUM_Category.MFT_CATEGORY_AUDIO_ENCODER, (int)(FMMFT_ENUM_FLAG.MFT_ENUM_FLAG_HARDWARE));
            return GetMediaCodecListMFT(FMMFT_ENUM_Category.MFT_CATEGORY_AUDIO_ENCODER, (int)(FMMFT_ENUM_FLAG.MFT_ENUM_FLAG_SYNCMFT | FMMFT_ENUM_FLAG.MFT_ENUM_FLAG_ASYNCMFT | FMMFT_ENUM_FLAG.MFT_ENUM_FLAG_HARDWARE));
        }

        public static string GetAudioDecoderCodecListMFT(bool requireHardware)
        {
            if (requireHardware) return GetMediaCodecListMFT(FMMFT_ENUM_Category.MFT_CATEGORY_AUDIO_DECODER, (int)(FMMFT_ENUM_FLAG.MFT_ENUM_FLAG_HARDWARE));
            return GetMediaCodecListMFT(FMMFT_ENUM_Category.MFT_CATEGORY_AUDIO_DECODER, (int)(FMMFT_ENUM_FLAG.MFT_ENUM_FLAG_SYNCMFT | FMMFT_ENUM_FLAG.MFT_ENUM_FLAG_ASYNCMFT | FMMFT_ENUM_FLAG.MFT_ENUM_FLAG_HARDWARE));
        }

        //public static string GetMediaCodecListViaMediaFoundation()
        //{
        //    int _stringSize = 8192;
        //    IntPtr _stringPtr = FMCoreTools.FMMarshal.AllocHGlobal(_stringSize);
        //    int _result = fmcoretoolsmf_getAllCodecs(_stringPtr);
        //    byte[] _data = FMCoreTools.ConvertToByteArray(_stringPtr, _stringSize);
        //    string _string = System.Text.Encoding.UTF8.GetString(_data);

        //    Marshal.Copy(new byte[_stringSize], 0, _stringPtr, _stringSize);
        //    Marshal.WriteByte(_stringPtr, _stringSize, 0);
        //    FMCoreTools.FMMarshal.FreeHGlobal(_stringPtr);
        //    return _string;
        //}
#endif

        #region AndroidJNI
        public static string GetMediaCodecList()
        {
            return GetMediaCodecListViaJNI();
        }
        public static string GetMediaCodecListViaJNI()
        {
            StringBuilder codecList = new StringBuilder();

            try
            {
                using (AndroidJavaObject mediaCodecList = new AndroidJavaObject("android.media.MediaCodecList", 1)) // ALL_CODECS = 1
                {
                    AndroidJavaObject[] codecInfos = mediaCodecList.Call<AndroidJavaObject[]>("getCodecInfos");

                    foreach (AndroidJavaObject codecInfo in codecInfos)
                    {
                        string name = codecInfo.Call<string>("getName");
                        bool isEncoder = codecInfo.Call<bool>("isEncoder");
                        bool isSoftwareOnly = codecInfo.Call<bool>("isSoftwareOnly");
                        bool isHardwareAccelerated = codecInfo.Call<bool>("isHardwareAccelerated");

                        // Simple filter to focus on relevant codecs
                        if (name.Contains("avc") || name.Contains("264") || name.Contains("vp") || name.Contains("av")
                            || name.Contains("audio") || name.Contains("aac") || name.Contains("mp4") || name.Contains("latm"))
                        {
                            codecList.Append(name);
                            //codecList.Append(isEncoder ? " [Encoder]" : " [Decoder]");
                            //codecList.Append(" | " + (isSoftware ? "SW" : "HW"));

                            if (isSoftwareOnly)
                            {
                                codecList.Append(" | Software");
                            }
                            else if (isHardwareAccelerated)
                            {
                                codecList.Append(" | Hardware");
                            }
                            else
                            {
                                // Simple heuristic: names with "google" are software codecs
                                bool isSoftware = name.ToLower().Contains("google") || name.ToLower().Contains("sw");
                                if (isSoftware)
                                {
                                    codecList.Append(" | Software(?)");
                                }
                                else
                                {
                                    codecList.Append(" | Unknown");
                                }
                            }

                            codecList.Append("\n");

                            //string[] types = codecInfo.Call<string[]>("getSupportedTypes");
                            //foreach (string type in types)
                            //{
                            //    codecList.Append("   - ").Append(type).Append("\n");
                            //}

                            //codecList.Append("\n");
                        }
                    }
                }
            }
            catch (Exception e)
            {
                codecList.Append("Error: ").Append(e.Message);
            }

            return codecList.ToString();
        }
        #endregion
    }
}
