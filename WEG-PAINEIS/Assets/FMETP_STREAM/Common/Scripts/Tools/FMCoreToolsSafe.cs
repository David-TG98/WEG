using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Collections;

namespace FMSolution
{
    public static class FMCoreToolsSafe
    {
        /// <summary>
        /// Converts a byte array containing PCM16 data to a float array normalized to [-1.0f, 1.0f].
        /// </summary>
        public static float[] Int16ToNormalizedFloatArray(byte[] byteArray)
        {
            int len = byteArray.Length / 2;
            float[] floatArray = new float[len];

            ReadOnlySpan<Int16> shortSpan = MemoryMarshal.Cast<byte, Int16>(byteArray);
            for (int i = 0; i < len; i++)
            {
                floatArray[i] = shortSpan[i] / 32767f;
            }

            return floatArray;
        }

        /// <summary>
        /// Converts a byte array of PCM16 data to a byte array of PCM float data.
        /// </summary>
        public static byte[] ConvertPCM16ToPCMFloat(byte[] pcm16Bytes)
        {
            if (pcm16Bytes == null)
                throw new ArgumentNullException(nameof(pcm16Bytes));
            if (pcm16Bytes.Length % 2 != 0)
                throw new ArgumentException("PCM16 byte array length must be even.");

            int sampleCount = pcm16Bytes.Length / 2;
            byte[] pcmFloatBytes = new byte[sampleCount * sizeof(float)];

            for (int i = 0; i < sampleCount; i++)
            {
                short pcm16 = BitConverter.ToInt16(pcm16Bytes, i * 2);
                float pcmFloat = pcm16 / 32768f;
                byte[] floatBytes = BitConverter.GetBytes(pcmFloat);
                Array.Copy(floatBytes, 0, pcmFloatBytes, i * sizeof(float), sizeof(float));
            }

            return pcmFloatBytes;
        }

        /// <summary>
        /// Converts a byte array directly to a float array.
        /// </summary>
        public static float[] ToFloatArray(byte[] byteArray)
        {
            if (byteArray.Length % 4 != 0) throw new ArgumentException("The length of the byte array must be a multiple of 4.");
            return MemoryMarshal.Cast<byte, float>(byteArray).ToArray();
        }

        /// <summary>
        /// Copies data from a NativeArray<byte> to a managed byte array.
        /// </summary>
        public static void NativeArrayCopyTo(NativeArray<byte> nativeArray, ref byte[] referenceByteArray)
        {
            if (referenceByteArray.Length != nativeArray.Length) referenceByteArray = new byte[nativeArray.Length];
            nativeArray.CopyTo(referenceByteArray);
        }

        public static NativeArray<byte> ConvertToNativeArray(IntPtr sourcePtr, int length, Allocator allocator)
        {
            // Create a byte array from the unmanaged memory pointed to by sourcePtr
            byte[] byteArray = new byte[length];

            // Copy data from unmanaged memory to managed byte array
            Marshal.Copy(sourcePtr, byteArray, 0, length);

            // Allocate a NativeArray to hold the data
            NativeArray<byte> nativeArray = new NativeArray<byte>(byteArray, allocator);

            return nativeArray;
        }

        public static IntPtr CopyToIntPtr(IntPtr sourcePtr, int length)
        {
            if (sourcePtr == IntPtr.Zero || length <= 0)
                throw new ArgumentException("Invalid source pointer or size.");

            // Allocate new unmanaged memory
            IntPtr destination = Marshal.AllocHGlobal(length);

            // Allocate a temporary managed buffer
            byte[] buffer = new byte[length];

            // Copy from unmanaged memory to managed buffer
            Marshal.Copy(sourcePtr, buffer, 0, length);

            // Copy from managed buffer to new unmanaged memory
            Marshal.Copy(buffer, 0, destination, length);

            return destination; // Return the new IntPtr (must be freed manually)
        }
        public static IntPtr CopyToIntPtr(IntPtr sourcePtr, int length, IntPtr destination)
        {
            if (sourcePtr == IntPtr.Zero || length <= 0)
                throw new ArgumentException("Invalid source pointer or size.");

            // Allocate new unmanaged memory
            if (destination != IntPtr.Zero) destination = Marshal.AllocHGlobal(length);

            // Allocate a temporary managed buffer
            byte[] buffer = new byte[length];

            // Copy from unmanaged memory to managed buffer
            Marshal.Copy(sourcePtr, buffer, 0, length);

            // Copy from managed buffer to new unmanaged memory
            Marshal.Copy(buffer, 0, destination, length);

            return destination; // Return the new IntPtr (must be freed manually)
        }

        /// <summary>
        /// Copies data from an unmanaged pointer to a managed byte array.
        /// </summary>
        public static byte[] ConvertToByteArray(IntPtr sourcePtr, int length)
        {
            if (sourcePtr == IntPtr.Zero) throw new ArgumentNullException(nameof(sourcePtr));
            if (length <= 0) throw new ArgumentOutOfRangeException(nameof(length));

            byte[] destination = new byte[length];
            Marshal.Copy(sourcePtr, destination, 0, length);
            return destination;
        }

        /// <summary>
        /// Copies data from a byte array to an unmanaged memory pointer.
        /// </summary>
        public static IntPtr ConvertToIntPtr(byte[] source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));

            IntPtr destination = Marshal.AllocHGlobal(source.Length);
            Marshal.Copy(source, 0, destination, source.Length);
            return destination;
        }
        /// <summary>
        /// Copies data from a byte array to an unmanaged memory pointer.
        /// </summary>
        public static IntPtr ConvertToIntPtr(byte[] source, IntPtr destination)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));

            if (destination == IntPtr.Zero) destination = Marshal.AllocHGlobal(source.Length);
            Marshal.Copy(source, 0, destination, source.Length);
            return destination;
        }

        /// <summary>
        /// Copies data from a byte array to an unmanaged memory pointer.
        /// </summary>
        public static IntPtr ConvertToIntPtr(sbyte[] source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            // Allocate unmanaged memory for the array
            IntPtr destination = Marshal.AllocHGlobal(source.Length);

            // Convert sbyte[] to byte[] using LINQ and copy it to unmanaged memory
            byte[] byteArray = Array.ConvertAll(source, b => (byte)b);
            Marshal.Copy(byteArray, 0, destination, source.Length);

            return destination;
        }
        /// <summary>
        /// Copies data from a byte array to an unmanaged memory pointer.
        /// </summary>
        public static IntPtr ConvertToIntPtr(sbyte[] source, IntPtr destination)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            // Allocate unmanaged memory for the array
            if (destination == IntPtr.Zero) destination = Marshal.AllocHGlobal(source.Length);

            // Convert sbyte[] to byte[] using LINQ and copy it to unmanaged memory
            byte[] byteArray = Array.ConvertAll(source, b => (byte)b);
            Marshal.Copy(byteArray, 0, destination, source.Length);

            return destination;
        }

        /// <summary>
        /// Converts a signed byte array (sbyte[]) to a byte array.
        /// </summary>
        public static byte[] ConvertToByteArray(sbyte[] sbyteArray)
        {
            if (sbyteArray == null) throw new ArgumentNullException(nameof(sbyteArray));

            byte[] byteArray = new byte[sbyteArray.Length];
            Buffer.BlockCopy(sbyteArray, 0, byteArray, 0, sbyteArray.Length);
            return byteArray;
        }

        /// <summary>
        /// Converts a byte array to a signed byte array (sbyte[]).
        /// </summary>
        public static sbyte[] ConvertToSByteArray(byte[] byteArray)
        {
            if (byteArray == null) throw new ArgumentNullException(nameof(byteArray));

            sbyte[] sbyteArray = new sbyte[byteArray.Length];
            Buffer.BlockCopy(byteArray, 0, sbyteArray, 0, byteArray.Length);
            return sbyteArray;
        }

        public static T PtrToStructure<T>(IntPtr ptr)
        {
            return Marshal.PtrToStructure<T>(ptr);
        }
    }
}
