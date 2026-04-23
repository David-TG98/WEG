using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Events;
using Unity.Collections.LowLevel.Unsafe;


namespace FMSolution
{
    public static class FMCoreTools
    {
        //public static int EnvironmentTickCountDelta(int currentMS, int lastMS)
        //{
        //    if (currentMS < 0 && lastMS > 0) return Mathf.Abs(currentMS - int.MinValue) + (int.MaxValue - lastMS);
        //    return currentMS - lastMS;
        //}
        public static int EnvironmentTickCountDelta(int current, int last)
        {
            return (int)((uint)current - (uint)last);
        }


        public static class FMMarshal
        {
#if !UNITY_WEBGL || UNITY_EDITOR //FM Notes: stripped in build bug, with #if UNITY_WEBGL || !UNITY_EDITOR
#else
            [DllImport("__Internal")] private static extern int FMCoreTools_malloc(int size);
            [DllImport("__Internal")] private static extern void FMCoreTools_free(int ptr);
#endif

            public static void FreeHGlobal(IntPtr ptr)
            {
#if !UNITY_WEBGL || UNITY_EDITOR
                Marshal.FreeHGlobal(ptr);
#else
                FMCoreTools_free(ptr.ToInt32());
#endif
            }

            public static IntPtr AllocHGlobal(int length)
            {
#if !UNITY_WEBGL || UNITY_EDITOR
                return Marshal.AllocHGlobal(length);
#else
                return (IntPtr)FMCoreTools_malloc(length);
#endif
            }
        }
        public static byte[] IntPtrToByteArray(IntPtr ptr, int length)
        {
            byte[] byteData = new byte[length];
            Marshal.Copy(ptr, byteData, 0, length);
            return byteData;
        }

        /// <summary>
        /// convert float to Int16 space
        /// </summary>
        public static Int16 FloatToInt16(float inputFloat)
        {
            return Convert.ToInt16(inputFloat * Int16.MaxValue);
            //inputFloat *= 32767;
            //if (inputFloat < -32768) inputFloat = -32768;
            //if (inputFloat > 32767) inputFloat = 32767;
            //return Convert.ToInt16(inputFloat);
        }

        public static float[] IntPtrToFloatArray(IntPtr ptr, int length)
        {
            if (length % sizeof(float) != 0) throw new ArgumentException("Length must be a multiple of the size of float.");
            int floatCount = length / sizeof(float);
            float[] floatArray = new float[floatCount];
            Marshal.Copy(ptr, floatArray, 0, floatCount);
            return floatArray;
        }
        public static byte[] FloatArrayToByteArray(float[] floatArray)
        {
            if (floatArray == null) throw new ArgumentNullException(nameof(floatArray));
            byte[] byteArray = new byte[floatArray.Length * sizeof(float)];
            Buffer.BlockCopy(floatArray, 0, byteArray, 0, byteArray.Length);
            return byteArray;
        }

        /// <summary>
        /// convert raw byte[] to Span<float>
        /// </summary>
        public static Span<float> ToSpanFloat(byte[] byteArray)
        {
            if (byteArray.Length % 4 != 0) throw new ArgumentException("The length of the byte array must be a multiple of 4.");
            return MemoryMarshal.Cast<byte, float>(byteArray);
        }

        /// <summary>
        /// convert float to Int16 space
        /// </summary>
        public static Int16 NormalizeFloatToInt16(float inputFloat)
        {
            if (inputFloat < -1f) inputFloat = -1f;
            else if (inputFloat > 1f) inputFloat = 1f;
            return (Int16)(inputFloat * 32767); // 32767 is Int16.MaxValue
        }

        /// <summary>
        /// convert normalised Float[] to PCM16 Int16[]
        /// </summary>
        public static Int16[] NormalizeFloatArrayToPCM16(float[] InputNormalizedSamples)
        {
            Int16[] pcm16Samples = new Int16[InputNormalizedSamples.Length];
            for (int i = 0; i < InputNormalizedSamples.Length; i++) pcm16Samples[i] = NormalizeFloatToInt16(InputNormalizedSamples[i]);
            return pcm16Samples;
        }

        /// <summary>
        /// Downsample PCM32 float[]
        /// </summary>
        public static float[] PCM32Downsample(float[] inputBuffer, int inputSampleRate, int inputChannels, int outputSampleRate, int outputChannels, ref float?[] referenceLastSamples)
        {
            if (inputSampleRate == outputSampleRate && inputChannels == outputChannels) return inputBuffer;
            if (inputBuffer.Length == 0) return new float[0];
            if (referenceLastSamples == null) referenceLastSamples = new float?[inputChannels];

            float sampleRateRatio = (float)outputSampleRate / inputSampleRate;
            int outputLength = (int)(inputBuffer.Length / inputChannels * sampleRateRatio);
            float[] outputBuffer = new float[outputLength * outputChannels]; // Interleaved output buffer

            for (int i = 0; i < outputLength; i++)
            {
                float fractionalIndex = i / sampleRateRatio;
                int index = (int)fractionalIndex;
                float fraction = fractionalIndex - index;

                for (int c = 0; c < outputChannels; c++)
                {
                    // Map output channel to input channel, assuming simple downmixing (like averaging) if needed
                    int inputChannel = c % inputChannels;

                    // Calculate the current and next sample indices for the specific input channel
                    int currentSampleIndex = index * inputChannels + inputChannel;
                    int nextSampleIndex = currentSampleIndex + inputChannels;

                    if (currentSampleIndex < inputBuffer.Length)
                    {
                        float currentSample = inputBuffer[currentSampleIndex];
                        float nextSample = (nextSampleIndex < inputBuffer.Length) ? inputBuffer[nextSampleIndex] : currentSample;

                        if (index == 0 && referenceLastSamples[inputChannel].HasValue)
                        {
                            currentSample = referenceLastSamples[inputChannel].Value;
                        }

                        // Interleaved output
                        outputBuffer[i * outputChannels + c] = currentSample * (1 - fraction) + nextSample * fraction;
                    }
                    else
                    {
                        outputBuffer[i * outputChannels + c] = inputBuffer[currentSampleIndex]; // Fallback if current index is out of bounds
                    }
                }
            }

            // Store the last sample for each input channel
            for (int c = 0; c < inputChannels; c++)
            {
                referenceLastSamples[c] = inputBuffer[inputBuffer.Length - inputChannels + c];
            }

            return outputBuffer;
        }



        /// <summary>
        /// compare two int values, return true if they are similar referring to the sizeThreshold
        /// </summary>
        public static bool CheckSimilarSize(int inputByteLength1, int inputByteLength2, int sizeThreshold)
        {
            float diff = Mathf.Abs(inputByteLength1 - inputByteLength2);
            return diff < sizeThreshold;
        }

        public static class AsyncTask
        {
            /// <summary>
            /// Async Task delay
            /// </summary>
            public static async Task Yield()
            {
#if UNITY_WSA && !UNITY_EDITOR
                //found overhead issue on HoloLens 2, adding extra 1ms delay should help
                await Task.Delay(1);
#endif
                await Task.Yield();
            }

            private static TimeSpan timeSpanOneMS = TimeSpan.FromMilliseconds(1f);
            /// <summary>
            /// Async Task delay
            /// </summary>
            public static async Task Delay(TimeSpan inputTimeSpan)
            {
                try
                {
#if UNITY_WSA && !UNITY_EDITOR
                    //found overhead issue on HoloLens 2, force minimal 1ms delay
                    inputTimeSpan = inputTimeSpan < timeSpanOneMS ? timeSpanOneMS : inputTimeSpan;
#endif

#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY //FM Notes: stripped in build bug, with #if UNITY_WEBGL || !UNITY_EDITOR
                    // For NON-WebGL platform
                    await Task.Delay(inputTimeSpan);
#else
                    // Unity 2021 do NOT support Task.Delay() in WebGL
                    float startTime = Time.realtimeSinceStartup;
                    float delay = inputTimeSpan.Seconds;

                    while (Time.realtimeSinceStartup - startTime < delay)
                    {
                        // Wait for the delay time to pass
                        await Task.Yield();
                    }
#endif
                }
                catch { }
            }

            /// <summary>
            /// Async Task delay
            /// </summary>
            public static async Task Delay(TimeSpan inputTimeSpan, CancellationToken ct)
            {
                try
                {
#if UNITY_WSA && !UNITY_EDITOR
                    //found overhead issue on HoloLens 2, force minimal 1ms delay
                    inputTimeSpan = inputTimeSpan < timeSpanOneMS ? timeSpanOneMS : inputTimeSpan;
#endif

#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY //FM Notes: stripped in build bug, with #if UNITY_WEBGL || !UNITY_EDITOR
                    // For NON-WebGL platform
                    await Task.Delay(inputTimeSpan, ct);
#else
                    // Unity 2021 do NOT support Task.Delay() in WebGL
                    float startTime = Time.realtimeSinceStartup;
                    float delay = inputTimeSpan.Seconds;

                    while (Time.realtimeSinceStartup - startTime < delay && !ct.IsCancellationRequested)
                    {
                        // Wait for the delay time to pass
                        await Task.Yield();
                    }
#endif
                }
                catch { }
            }

            /// <summary>
            /// Async Task delay
            /// </summary>
            public static async Task Delay(int inputMS)
            {
                try
                {
#if UNITY_WSA && !UNITY_EDITOR
                    //found overhead issue on HoloLens 2, force minimal 1ms delay
                    inputMS = Mathf.Clamp(inputMS, 1, int.MaxValue);
#endif

#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY //FM Notes: stripped in build bug, with #if UNITY_WEBGL || !UNITY_EDITOR
                    // For NON-WebGL platform
                    await Task.Delay(inputMS);
#else
                    // Unity 2021 do NOT support Task.Delay() in WebGL
                    float startTime = Time.realtimeSinceStartup;
                    float delay = (float)inputMS / 1000f;

                    while (Time.realtimeSinceStartup - startTime < delay)
                    {
                        // Wait for the delay time to pass
                        await Task.Yield();
                    }
#endif
                }
                catch { }
            }
            /// <summary>
            /// Async Task delay
            /// </summary>
            public static async Task Delay(int inputMS, CancellationToken ct)
            {
                try
                {
#if UNITY_WSA && !UNITY_EDITOR
                    //found overhead issue on HoloLens 2, force minimal 1ms delay
                    inputMS = Mathf.Clamp(inputMS, 1, int.MaxValue);
#endif

#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY //FM Notes: stripped in build bug, with #if UNITY_WEBGL || !UNITY_EDITOR
                    // For NON-WebGL platform
                    await Task.Delay(inputMS, ct);
#else
                    // Unity 2021 do NOT support Task.Delay() in WebGL
                    float startTime = Time.realtimeSinceStartup;
                    float delay = (float)inputMS / 1000f;

                    while (Time.realtimeSinceStartup - startTime < delay && !ct.IsCancellationRequested)
                    {
                        // Wait for the delay time to pass
                        await Task.Yield();
                    }
#endif
                }
                catch { }
            }

            public static IEnumerator WaitForEndOfFrameCOR(TaskCompletionSource<bool> tcs)
            {
                yield return new WaitForEndOfFrame();
                tcs.TrySetResult(true);
            }
        }


        //WebGL Specific
#if UNITY_WEBGL || !UNITY_EDITOR
        private static int dictionaryID = 0;
        private static int getDictionaryID { get { dictionaryID++; dictionaryID %= UInt16.MaxValue - 1; return dictionaryID; } }
        private static Dictionary<int, TaskCompletionSource<byte[]>> dictionary_callbackTaskCompletionSource = new Dictionary<int, TaskCompletionSource<byte[]>>();

        public static async Task<byte[]> GetBufferWebGL(Action<int, Action<int, int, IntPtr>> action, CancellationToken ct)
        {
            try
            {
                int _callbackID = getDictionaryID;
                TaskCompletionSource<byte[]> _taskCompletionSource = new TaskCompletionSource<byte[]>();
                dictionary_callbackTaskCompletionSource.Add(_callbackID, _taskCompletionSource);

                action.Invoke(_callbackID, callback_buffer);

                byte[] byteData = await _taskCompletionSource.Task;
                dictionary_callbackTaskCompletionSource.Remove(_callbackID);
                return byteData;
            }
            catch (OperationCanceledException) { }
            return null;
        }

        public static async Task<byte[]> GetBufferWebGL(int label, byte[] inputByteArray, int inputByteArraySize, Action<int, int, int, int, Action<int, int, IntPtr>> action, CancellationToken ct)
        {
            try
            {
                int _callbackID = getDictionaryID;
                TaskCompletionSource<byte[]> _taskCompletionSource = new TaskCompletionSource<byte[]>();
                dictionary_callbackTaskCompletionSource.Add(_callbackID, _taskCompletionSource);

                action.Invoke(label, FMCoreTools.ConvertToIntPtr(inputByteArray).ToInt32(), inputByteArraySize, _callbackID, callback_buffer);

                byte[] byteData = await _taskCompletionSource.Task;
                dictionary_callbackTaskCompletionSource.Remove(_callbackID);
                return byteData;
            }
            catch (OperationCanceledException) { }
            return null;
        }

        //public static async Task<byte[]> GetBufferWebGL(int label, byte[] inputByteArray, int inputByteArraySize, Action<int, byte[], int, int, Action<int, int, IntPtr>> action, CancellationToken ct)
        //{
        //    try
        //    {
        //        int _callbackID = getDictionaryID;
        //        TaskCompletionSource<byte[]> _taskCompletionSource = new TaskCompletionSource<byte[]>();
        //        dictionary_callbackTaskCompletionSource.Add(_callbackID, _taskCompletionSource);

        //        action.Invoke(label, inputByteArray, inputByteArraySize, _callbackID, callback_buffer);

        //        byte[] byteData = await _taskCompletionSource.Task;
        //        dictionary_callbackTaskCompletionSource.Remove(_callbackID);
        //        return byteData;
        //    }
        //    catch (OperationCanceledException) { }
        //    return null;
        //}

        [AOT.MonoPInvokeCallback(typeof(Action<int, int, IntPtr>))]
        private static void callback_buffer(int dictionaryID, int length, IntPtr ptr)
        {
            if (dictionary_callbackTaskCompletionSource.TryGetValue(dictionaryID, out TaskCompletionSource<byte[]> _taskCompletionSource))
            {
                if (length == 0 || ptr == IntPtr.Zero) { _taskCompletionSource.SetResult(null); }
                else { _taskCompletionSource.SetResult(FMCoreTools.ConvertToByteArray(ptr, length)); }
            }
            else
            {
                _taskCompletionSource.SetResult(null);
            }
        }


        //public class FMWebGLIntPtr
        //{
        //    public IntPtr DataPtr;
        //    public int DataLength;
        //    public FMWebGLIntPtr(IntPtr inputPtr, int inputLength)
        //    {
        //        DataPtr = inputPtr;
        //        DataLength = inputLength;
        //    }
        //}

        //private static int dictionaryID = 0;
        //private static int getDictionaryID { get { dictionaryID++; dictionaryID %= UInt16.MaxValue - 1; return dictionaryID; } }
        //private static Dictionary<int, TaskCompletionSource<FMWebGLIntPtr>> dictionary_callbackTaskCompletionSource = new Dictionary<int, TaskCompletionSource<FMWebGLIntPtr>>();

        //public static async Task<FMWebGLIntPtr> GetBufferWebGL(Action<int, Action<int, int, IntPtr>> action, CancellationToken ct)
        //{
        //    try
        //    {
        //        int _callbackID = getDictionaryID;
        //        TaskCompletionSource<FMWebGLIntPtr> _taskCompletionSource = new TaskCompletionSource<FMWebGLIntPtr>();
        //        dictionary_callbackTaskCompletionSource.Add(_callbackID, _taskCompletionSource);

        //        action.Invoke(_callbackID, callback_buffer);

        //        FMWebGLIntPtr _data = await _taskCompletionSource.Task;
        //        dictionary_callbackTaskCompletionSource.Remove(_callbackID);
        //        return _data;
        //    }
        //    catch (OperationCanceledException) { }
        //    return null;
        //}

        //public static async Task<FMWebGLIntPtr> GetBufferWebGL(int label, byte[] inputByteArray, int inputByteArraySize, Action<int, int, int, int, Action<int, int, IntPtr>> action, CancellationToken ct)
        //{
        //    try
        //    {
        //        int _callbackID = getDictionaryID;
        //        TaskCompletionSource<FMWebGLIntPtr> _taskCompletionSource = new TaskCompletionSource<FMWebGLIntPtr>();
        //        dictionary_callbackTaskCompletionSource.Add(_callbackID, _taskCompletionSource);

        //        action.Invoke(label, (int)FMCoreToolsUnsafe.ConvertToIntPtr(inputByteArray).ToInt64(), inputByteArraySize, _callbackID, callback_buffer);

        //        FMWebGLIntPtr _data = await _taskCompletionSource.Task;
        //        dictionary_callbackTaskCompletionSource.Remove(_callbackID);
        //        return _data;
        //    }
        //    catch (OperationCanceledException) { }
        //    return null;
        //}

        //[AOT.MonoPInvokeCallback(typeof(Action<int, int, IntPtr>))]
        //private static void callback_buffer(int dictionaryID, int length, IntPtr ptr)
        //{
        //    if (dictionary_callbackTaskCompletionSource.TryGetValue(dictionaryID, out TaskCompletionSource<FMWebGLIntPtr> _taskCompletionSource))
        //    {
        //        _taskCompletionSource.SetResult(new FMWebGLIntPtr(ptr, length));
        //    }
        //    else
        //    {
        //        _taskCompletionSource.SetResult(new FMWebGLIntPtr(IntPtr.Zero, 0));
        //    }
        //}
#endif

#region New Methods

        public static int ConvertToInt(IntPtr ptr)
        {
            // If running on a 64-bit platform, ensure the pointer fits into an int
            if (IntPtr.Size == 8) // 8 bytes for 64-bit pointers
            {
                long value = ptr.ToInt64();
                if (value > int.MaxValue || value < int.MinValue)
                {
                    throw new OverflowException($"Pointer value {value} exceeds 32-bit integer range.");
                }
                return (int)value;
            }

            // On 32-bit platforms, just convert directly
            return ptr.ToInt32();
        }
        public static ulong ConvertToULong(IntPtr ptr)
        {
            if (IntPtr.Size == 8) // 8 bytes for 64-bit pointers
            {
                long value = ptr.ToInt64();
                if (value < 0)
                {
                    throw new OverflowException($"Pointer value {value} is negative and cannot be converted to ulong.");
                }
                return (ulong)value;
            }

            // On 32-bit platforms, just convert directly
            int value32 = ptr.ToInt32();
            if (value32 < 0)
            {
                throw new OverflowException($"Pointer value {value32} is negative and cannot be converted to ulong.");
            }
            return (ulong)value32;
        }

        public static int ConvertIntPtrToInt32(IntPtr ptr)
        {
            return unchecked(ptr.ToInt32());
        }
        public static ulong ConvertIntPtrToULong(IntPtr ptr)
        {
            return unchecked((ulong)ptr.ToInt64());
        }


        //#if ((!UNITY_WEBGL && !UNITY_IOS) || UNITY_EDITOR) && !FM_SAFE_ONLY
        //#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
        //(!UNITY_WEBGL || UNITY_EDITOR) && !FM_SAFE_ONLY

        /// <summary>
        /// Converts a byte array containing PCM16 data to a float array normalized to [-1.0f, 1.0f].
        /// </summary>
        public static float[] Int16ToNormalizedFloatArray(byte[] byteArray)
        {
#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
            return FMCoreToolsUnsafe.Int16ToNormalizedFloatArray(byteArray);
#else
            return FMCoreToolsSafe.Int16ToNormalizedFloatArray(byteArray);
#endif
        }

        /// <summary>
        /// Converts a byte array of PCM16 data to a byte array of PCM float data.
        /// </summary>
        public static byte[] ConvertPCM16ToPCMFloat(byte[] pcm16Bytes)
        {
#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
            return FMCoreToolsUnsafe.ConvertPCM16ToPCMFloat(pcm16Bytes);
#else
            return FMCoreToolsSafe.ConvertPCM16ToPCMFloat(pcm16Bytes);
#endif
        }

        /// <summary>
        /// Converts a byte array directly to a float array.
        /// </summary>
        public static float[] ToFloatArray(byte[] byteArray)
        {
#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
            return FMCoreToolsUnsafe.ToFloatArray(byteArray);
#else
            return FMCoreToolsSafe.ToFloatArray(byteArray);
#endif
        }

        /// <summary>
        /// Copies data from a NativeArray<byte> to a managed byte array.
        /// </summary>
        public static void NativeArrayCopyTo(NativeArray<byte> nativeArray, ref byte[] referenceByteArray)
        {
#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
            FMCoreToolsUnsafe.NativeArrayCopyToUnsafeUtility(nativeArray, ref referenceByteArray);
#else
            FMCoreToolsSafe.NativeArrayCopyTo(nativeArray, ref referenceByteArray);
#endif
        }


        //        //this method won't create a copy
        //        public static NativeArray<byte> ConvertToNativeArray(IntPtr sourcePtr, int length, Allocator allocator)
        //        {
        //#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
        //            NativeArray<byte> _nativeArray = FMCoreToolsUnsafe.ConvertToNativeArray(sourcePtr, length, allocator);
        //#if ENABLE_UNITY_COLLECTIONS_CHECKS
        //            //AtomicSafetyHandle safetyHandle;
        //            //if (allocator == Allocator.Temp || allocator == Allocator.TempJob)
        //            //{
        //            //    safetyHandle = AtomicSafetyHandle.GetTempMemoryHandle();
        //            //}
        //            //else if (allocator == Allocator.None)
        //            //{
        //            //    safetyHandle = AtomicSafetyHandle.Create();
        //            //    AtomicSafetyHandle.SetAllowSecondaryVersionWriting(safetyHandle, true);
        //            //}
        //            //else // Persistent or other allocators
        //            //{
        //            //    safetyHandle = AtomicSafetyHandle.Create();
        //            //    // Store handle to release later if using Allocator.Persistent
        //            //}
        //            //NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref _nativeArray, safetyHandle);

        //            if (allocator == Allocator.None)
        //            {
        //                AtomicSafetyHandle safetyHandle = AtomicSafetyHandle.Create();
        //                AtomicSafetyHandle.SetAllowSecondaryVersionWriting(safetyHandle, true);
        //                NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref _nativeArray, safetyHandle);
        //            }
        //#endif
        //#else
        //            if (allocator == Allocator.None) allocator = Allocator.Persistent;
        //            NativeArray<byte> _nativeArray = FMCoreToolsSafe.ConvertToNativeArray(sourcePtr, length, allocator);
        //#endif
        //            return _nativeArray;
        //        }

        //        public static void LoadRawTextureData(IntPtr sourcePtr, int length, ref Texture2D referenceTexture)
        //        {
        //            Allocator allocator = Allocator.Temp;
        //#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
        //            NativeArray<byte> _nativeArray = FMCoreToolsUnsafe.ConvertToNativeArray(sourcePtr, length, allocator);
        //#if ENABLE_UNITY_COLLECTIONS_CHECKS
        //            AtomicSafetyHandle safetyHandle = AtomicSafetyHandle.Create();
        //            if (allocator == Allocator.None)
        //            {
        //                AtomicSafetyHandle.SetAllowSecondaryVersionWriting(safetyHandle, true);
        //                NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref _nativeArray, safetyHandle);
        //            }
        //#endif
        //#else
        //            if (allocator == Allocator.None) allocator = Allocator.Persistent;
        //            NativeArray<byte> _nativeArray = FMCoreToolsSafe.ConvertToNativeArray(sourcePtr, length, allocator);
        //#endif

        //            referenceTexture.LoadRawTextureData(_nativeArray);
        //            referenceTexture.Apply();

        //#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
        //#if ENABLE_UNITY_COLLECTIONS_CHECKS
        //            AtomicSafetyHandle.Release(safetyHandle);
        //#endif
        //#else
        //#endif
        //            _nativeArray.Dispose();
        //        }

        public static void LoadRawTextureData(IntPtr sourcePtr, int length, ref Texture2D referenceTexture, bool makeNoLongerReadable)
        {
            Allocator allocator = Allocator.None;
#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
            NativeArray<byte> _nativeArray = FMCoreToolsUnsafe.ConvertToNativeArray(sourcePtr, length, allocator);
            try
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if (allocator == Allocator.None)
                {
                    AtomicSafetyHandle safetyHandle = AtomicSafetyHandle.Create();
                    AtomicSafetyHandle.SetAllowSecondaryVersionWriting(safetyHandle, true);
                    NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref _nativeArray, safetyHandle);

                    referenceTexture.LoadRawTextureData(_nativeArray);
                    referenceTexture.Apply(false, makeNoLongerReadable);

                    AtomicSafetyHandle.Release(safetyHandle);
                }
                else
                {
                    referenceTexture.LoadRawTextureData(_nativeArray);
                    referenceTexture.Apply(false, makeNoLongerReadable);
                }
#else
                referenceTexture.LoadRawTextureData(_nativeArray);
                referenceTexture.Apply(false, makeNoLongerReadable);
#endif
            }
            catch { }
            finally
            {
                _nativeArray.Dispose(); // Ensure disposal even if there's an exception
            }
#else
            //if (allocator == Allocator.None) allocator = Allocator.Temp;
            //NativeArray<byte> _nativeArray = FMCoreToolsSafe.ConvertToNativeArray(sourcePtr, length, allocator);
            //try
            //{
            //    referenceTexture.LoadRawTextureData(_nativeArray);
            //    referenceTexture.Apply();
            //}
            //catch { }
            //finally
            //{
            //    _nativeArray.Dispose(); // Ensure disposal
            //}

            try
            {
                referenceTexture.LoadRawTextureData(FMCoreToolsSafe.ConvertToByteArray(sourcePtr, length));
                referenceTexture.Apply(false, makeNoLongerReadable);
            }
            catch { }
            finally { }
#endif
        }
        public static void LoadRawTextureData(NativeArray<byte> inputNativeArray, ref Texture2D referenceTexture, bool makeNoLongerReadable)
        {
            referenceTexture.LoadRawTextureData(inputNativeArray);
            referenceTexture.Apply(false, makeNoLongerReadable);
        }

        public static IntPtr CopyToIntPtr(IntPtr sourcePtr, int length)
        {
#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
            return FMCoreToolsUnsafe.CopyToIntPtr(sourcePtr, length);
#else
            return FMCoreToolsSafe.CopyToIntPtr(sourcePtr, length);
#endif
        }
        public static IntPtr CopyToIntPtr(IntPtr sourcePtr, int length, IntPtr destination)
        {
#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
            return FMCoreToolsUnsafe.CopyToIntPtr(sourcePtr, length, destination);
#else
            return FMCoreToolsSafe.CopyToIntPtr(sourcePtr, length, destination);
#endif
        }


        /// <summary>
        /// Copies data from an unmanaged pointer to a managed byte array.
        /// </summary>
        public static byte[] ConvertToByteArray(IntPtr source, int size)
        {
#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
            return FMCoreToolsUnsafe.ConvertToByteArrayUnsafeUtility(source, size);
#else
            return FMCoreToolsSafe.ConvertToByteArray(source, size);
#endif
        }

        /// <summary>
        /// Copies data from a byte array to an unmanaged memory pointer.
        /// </summary>
        public static IntPtr ConvertToIntPtr(byte[] source)
        {
#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
            return FMCoreToolsUnsafe.ConvertToIntPtr(source);
#else
            return FMCoreToolsSafe.ConvertToIntPtr(source);
#endif
        }
        /// <summary>
        /// Copies data from a byte array to an unmanaged memory pointer.
        /// </summary>
        public static IntPtr ConvertToIntPtr(byte[] source, IntPtr destination)
        {
#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
            return FMCoreToolsUnsafe.ConvertToIntPtr(source, destination);
#else
            return FMCoreToolsSafe.ConvertToIntPtr(source, destination);
#endif
        }

        public static IntPtr ConvertToIntPtr(sbyte[] source)
        {
#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
            return FMCoreToolsUnsafe.ConvertToIntPtr(source);
#else
            return FMCoreToolsSafe.ConvertToIntPtr(source);
#endif
        }
        public static IntPtr ConvertToIntPtr(sbyte[] source, IntPtr destination)
        {
#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
            return FMCoreToolsUnsafe.ConvertToIntPtr(source, destination);
#else
            return FMCoreToolsSafe.ConvertToIntPtr(source, destination);
#endif
        }

        /// <summary>
        /// Converts a signed byte array (sbyte[]) to a byte array.
        /// </summary>
        public static byte[] ConvertToByteArray(sbyte[] sbyteArray)
        {
#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
            return FMCoreToolsUnsafe.ConvertToByteArray(sbyteArray);
#else
            return FMCoreToolsSafe.ConvertToByteArray(sbyteArray);
#endif
        }

        /// <summary>
        /// Converts a byte array to a signed byte array (sbyte[]).
        /// </summary>
        public static sbyte[] ConvertToSByteArray(byte[] byteArray)
        {
#if ((!UNITY_WEBGL) || UNITY_EDITOR) && !FM_SAFE_ONLY
            return FMCoreToolsUnsafe.ConvertToSByteArray(byteArray);
#else
            return FMCoreToolsSafe.ConvertToSByteArray(byteArray);
#endif
        }
#endregion
    }
}