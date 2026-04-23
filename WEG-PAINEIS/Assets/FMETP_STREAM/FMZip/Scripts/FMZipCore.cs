using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;


namespace FMSolution.FMZip
{
    [Serializable]
    public enum FMZipProcessMode
    {
        ///<summary>Disabled GZip</summary>
        None = 0,
        ///<summary>Apply GZip in current Thread(Sync)</summary>
        LowLatency = 1,
        ///<summary>Apply GZip in other Thread(Async)</summary>
        HighPerformance = 2
    }

    public enum FMZipCompressionLevel
    {
        Z_NO_COMPRESSION = 0,
        Z_BEST_SPEED = 1,
        Z_BEST_COMPRESSION = 9,
        Z_DEFAULT_COMPRESSION = -1
    }

    public enum FMZipCompressionResult
    {
        Z_OK = 0,
        Z_STREAM_END = 1,
        Z_NEED_DICT = 2,
        Z_ERRNO = -1,
        Z_STREAM_ERROR = -2,
        Z_DATA_ERROR = -3,
        Z_MEM_ERROR = -4,
        Z_BUF_ERROR = -5,
        Z_VERSION_ERROR = -6
    }

    public static class FMZipCore
    {
#if !UNITY_WEBGL || UNITY_EDITOR //FM Notes: stripped in build bug, with #if UNITY_WEBGL || !UNITY_EDITOR
#if (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
        private const string libName = "__Internal";
#elif UNITY_VISIONOS && !UNITY_EDITOR
        private const string libName = "__Internal";
#elif UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
        private const string libName = "libfmzip";
#elif UNITY_ANDROID
        private const string libName = "libfmzip";
#else
        private const string libName = "libfmzip";
#endif
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern UIntPtr fmzip_gzip_compressBound(int inputSize);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern UIntPtr fmzip_gzip_compress(IntPtr inputData, int inputSize, IntPtr compressedData, int compressionLevel);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern UIntPtr fmzip_gzip_decompress(IntPtr compressedData, int compressedSize, IntPtr outputData, int outputSize);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)]
        private static extern UInt32 fmzip_gzip_get_uncompressed_size(IntPtr compressedData, int compressedSize);


        private static int CompressBound(int inputSize)
        {
            UIntPtr _sizeTResult = fmzip_gzip_compressBound(inputSize);
            ulong _size = (ulong)_sizeTResult;
            return (int)_size;
        }
        public static byte[] Compress(byte[] input, FMZipCompressionLevel compressionLevel)
        {
            if (input == null || input.Length == 0) return null;

            byte[] compressedData = null;
            IntPtr inputPtr = IntPtr.Zero;
            IntPtr compressedPtr = IntPtr.Zero;

            try
            {
                inputPtr = FMCoreTools.ConvertToIntPtr(input);
                compressedPtr = Marshal.AllocHGlobal(CompressBound(input.Length));

                UIntPtr _sizeTResult = fmzip_gzip_compress(inputPtr, input.Length, compressedPtr, (int)compressionLevel);
                int _size = (int)((ulong)_sizeTResult);
                if (_size > 0)
                {
                    compressedData = FMCoreTools.ConvertToByteArray(compressedPtr, _size);
                }
                //else
                //{
                //    compressedData = input;
                //}
            }
            catch(Exception e)
            {
                Debug.Log("compressedSize: failed " + " | " + e.ToString());
            }
            finally
            {
                if (inputPtr != IntPtr.Zero) Marshal.FreeHGlobal(inputPtr);
                if (compressedPtr != IntPtr.Zero) Marshal.FreeHGlobal(compressedPtr);
            }

            return compressedData;
        }

        private static bool isValidGzipHeader(byte[] data)
        {
            if (data.Length < 10) return false;  // GZIP header must be at least 10 bytes
            return (data[0] == 0x1F && data[1] == 0x8B && data[2] == 0x08);
        }
        private static UInt32 GetUncompressedSize(byte[] compressedData)
        {
            return BitConverter.ToUInt32(compressedData, compressedData.Length - 4);
        }

        public static byte[] Decompress(byte[] compressedInput)
        {
            if (compressedInput == null || compressedInput.Length == 0) return null;
            //if (!isValidGzipHeader(compressedInput)) return null;

            byte[] outputData = null;
            IntPtr compressedPtr = IntPtr.Zero;
            IntPtr outputPtr = IntPtr.Zero;
            try
            {
                compressedPtr = FMCoreTools.ConvertToIntPtr(compressedInput);
                //UInt32 decompressedSize = fmzip_get_gzip_uncompressed_size(compressedPtr, compressedInput.Length);
                UInt32 decompressedSize = GetUncompressedSize(compressedInput);
                outputPtr = Marshal.AllocHGlobal((int)decompressedSize);

                UIntPtr _sizeTResult = fmzip_gzip_decompress(compressedPtr, compressedInput.Length, outputPtr, (int)decompressedSize);
                int _size = (int)((ulong)_sizeTResult);
                //ulong _size = fmzip_gzip_decompress(compressedPtr, compressedInput.Length, outputPtr, (int)decompressedSize);

                //Debug.Log(decompressedSize + " | | " + _size);
                if (_size > 0) outputData = FMCoreTools.ConvertToByteArray(outputPtr, _size);
            }
            catch (Exception e)
            {
                Debug.Log("uncompressedSize: failed " + e.ToString());
            }
            finally
            {
                if (compressedPtr != IntPtr.Zero) Marshal.FreeHGlobal(compressedPtr);
                if (outputPtr != IntPtr.Zero) Marshal.FreeHGlobal(outputPtr);
            }

            return outputData;
        }

#else

        [DllImport("__Internal")] private static extern bool FMCoreTools_isModuleDefined(string moduleName);
        [DllImport("__Internal")] private static extern void FMCoreTools_WebGLRemoveScriptById(string _id);
        [DllImport("__Internal")] private static extern void FMCoreTools_WebGLAddScript_2021_2(string _innerHTML, string _src, string _id = "", string _onloadFunction = "");


        [DllImport("__Internal")] private static extern void fmzip_free(int ptr);
        [DllImport("__Internal")] private static extern IntPtr fmzip_gzip_compress(int inputPtr, int inputSize, int compressionLevel);
        [DllImport("__Internal")] private static extern IntPtr fmzip_gzip_decompress(int inputPtr, int inputSize);

        //[DllImport("__Internal")] private static extern IntPtr fmzip_gzip_compress(byte[] inputData, int inputSize, int compressionLevel);
        //[DllImport("__Internal")] private static extern IntPtr fmzip_gzip_decompress(byte[] inputData, int inputSize);

        public static byte[] Compress(byte[] input, FMZipCompressionLevel compressionLevel)
        {
            try { initialiseFMZipJavascript(); }
            catch { }
            if (!isModuleLibfmzipDefined) return null;

            if (input == null || input.Length == 0) return null;

            byte[] compressedData = null;
            IntPtr _inputPtr = IntPtr.Zero;

            try
            {
                //IntPtr _result = fmzip_gzip_compress(input, input.Length, (int)compressionLevel);
                _inputPtr = FMCoreTools.ConvertToIntPtr(input);
                IntPtr _result = fmzip_gzip_compress(_inputPtr.ToInt32(), input.Length, (int)compressionLevel);
                if (_result != IntPtr.Zero)
                {
                    byte[] _array = FMCoreTools.ConvertToByteArray(_result, 8);
                    int _ptr = BitConverter.ToInt32(_array, 0);
                    int _length = BitConverter.ToInt32(_array, 4);

                    if (_ptr != 0 && _length != 0) compressedData = FMCoreTools.ConvertToByteArray((IntPtr)_ptr, _length);
                    if (_ptr != 0) fmzip_free(_ptr);
                    fmzip_free(_result.ToInt32());
                }
            }
            catch
            {
                compressedData = null;
            }
            finally
            {
                if (_inputPtr != IntPtr.Zero) Marshal.FreeHGlobal(_inputPtr);
            }
            return compressedData;
        }

        public static byte[] Decompress(byte[] compressedInput)
        {
            try { initialiseFMZipJavascript(); }
            catch { }
            if (!isModuleLibfmzipDefined) return null;

            if (compressedInput == null || compressedInput.Length == 0) return null;

            byte[] decompressedData = null;
            IntPtr _compressedPtr = IntPtr.Zero;

            try
            {
                _compressedPtr = FMCoreTools.ConvertToIntPtr(compressedInput);
                IntPtr _result = fmzip_gzip_decompress(_compressedPtr.ToInt32(), compressedInput.Length);
                if (_result != IntPtr.Zero)
                {
                    byte[] _array = FMCoreTools.ConvertToByteArray(_result, 8);
                    int _ptr = BitConverter.ToInt32(_array, 0);
                    int _length = BitConverter.ToInt32(_array, 4);

                    if (_ptr != 0 && _length != 0) decompressedData = FMCoreTools.ConvertToByteArray((IntPtr)_ptr, _length);
                    if (_ptr != 0) fmzip_free(_ptr);
                    fmzip_free(_result.ToInt32());
                }
            }
            catch
            {
                decompressedData = null;
            }
            finally
            {
                if (_compressedPtr != IntPtr.Zero) Marshal.FreeHGlobal(_compressedPtr);
            }
            return decompressedData;
        }

        public static bool moduleLibfmzipLoaded = false;
        public static string fmzipLoadModuleJS = $@"
var ModuleLibfmzip = null;
// Load the second module
    fetch('libfmzip.js').then(function (response) {{
        return response.text();
    }}).then(function (script) {{
        eval(script); // Load the script
        createModule().then(function (instance) {{
            ModuleLibfmzip = instance;
            console.log(""libfmzip loaded"");
        }});
    }});
";
        public static void LoadModuleLibfmzip()
        {
            if (moduleLibfmzipLoaded) return;
            moduleLibfmzipLoaded = true;
            FMCoreTools_WebGLAddScript_2021_2(fmzipLoadModuleJS, "");
        }
        public static bool IsModuleLibfmzipDefined()
        {
            return FMCoreTools_isModuleDefined("ModuleLibfmzip");
        }

        private static bool isModuleLibfmzipDefined = false;
        private static string initialisedJavascript = null;
        private static void initialiseFMZipJavascript()
        {
            if (string.IsNullOrEmpty(initialisedJavascript))
            {
                LoadModuleLibfmzip();

                initialisedJavascript += fmzipJS;
                FMCoreTools_WebGLAddScript_2021_2(FMZipCore.fmzipJS, "");
                Debug.Log("FMFMZIP: " + FMZipCore.fmzipJS);

                CheckIsModuleLibfmzipDefined();
            }
        }

        private static async void CheckIsModuleLibfmzipDefined()
        {
            while (!FMZipCore.IsModuleLibfmzipDefined()) await FMCoreTools.AsyncTask.Delay(5);
            isModuleLibfmzipDefined = true;
        }

        public static string fmzipJS = $@"

var FMZip = {{
    compressBound: function (inputSize)
    {{
        return ModuleLibfmzip._fmzip_gzip_compressBound(inputSize);
    }},

    getUncompressedSize: function (compressedData)
    {{
        const compressedPtr = ModuleLibfmzip._malloc(compressedData.length);
        ModuleLibfmzip.HEAPU8.set(compressedData, compressedPtr);
        const uncompressedSize = ModuleLibfmzip._fmzip_gzip_get_uncompressed_size(compressedPtr, compressedData.length);
        if (compressedPtr) {{ ModuleLibfmzip._free(compressedPtr); }}
        return uncompressedSize;
    }},

    compress: function (inputData, compressionLevel)
    {{
        const inputPtr = ModuleLibfmzip._malloc(inputData.length);
        const compressedSize = FMZip.compressBound(inputData.length);
        const compressedPtr = ModuleLibfmzip._malloc(compressedSize);

        ModuleLibfmzip.HEAPU8.set(inputData, inputPtr);
        const _size = ModuleLibfmzip._fmzip_gzip_compress(inputPtr, inputData.length, compressedPtr, compressionLevel);

        let compressedData = null;
        if (_size > 0)
        {{
            compressedData = new Uint8Array(ModuleLibfmzip.HEAPU8.buffer, compressedPtr, _size);
        }}

        if (inputPtr) {{ ModuleLibfmzip._free(inputPtr); }}
        if (compressedPtr) {{ ModuleLibfmzip._free(compressedPtr); }}
        return compressedData;
    }},

    decompress: function (compressedData)
    {{
        const compressedPtr = ModuleLibfmzip._malloc(compressedData.length);
        ModuleLibfmzip.HEAPU8.set(compressedData, compressedPtr);

        const uncompressedSize = FMZip.getUncompressedSize(compressedData);
        const outputPtr = ModuleLibfmzip._malloc(uncompressedSize);

        const _size = ModuleLibfmzip._fmzip_gzip_decompress(compressedPtr, compressedData.length, outputPtr, uncompressedSize);
        let outputData = null;

        if (_size > 0)
        {{
            outputData = new Uint8Array(ModuleLibfmzip.HEAPU8.buffer, outputPtr, _size);
        }}

        if (compressedPtr) {{ ModuleLibfmzip._free(compressedPtr); }}
        if (outputPtr) {{ ModuleLibfmzip._free(outputPtr); }}
        return outputData;
    }}
}};
";

#endif
    }
}
