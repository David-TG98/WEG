using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace FMSolution.FMMedia
{
    public class FMOPUSCorePlatformCommon
    {
#if ((UNITY_IOS || UNITY_VISIONOS) || UNITY_VISIONOS) && !UNITY_EDITOR
        private const string libName = "__Internal";
#elif UNITY_STANDALONE || UNITY_EDITOR
        private const string libName = "libfmmedia";
#else
        private const string libName = "libfmmedia";
#endif

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)] internal static extern IntPtr fmopus_encoder_create();
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)] internal static extern int fmopus_encoder_open(IntPtr encoder, int Fs, int channels, int inputMode, int maxPacketSize);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)] internal static extern void fmopus_encoder_close(IntPtr encoder);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)] internal static extern int fmopus_encoder_encode(IntPtr encoder, IntPtr pcmPtr, int pcmSize, IntPtr data, int frameSize, int pcmBitDepthDepth);

        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)] internal static extern IntPtr fmopus_decoder_create();
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)] internal static extern int fmopus_decoder_open(IntPtr decoder, int Fs, int channels);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)] internal static extern void fmopus_decoder_close(IntPtr decoder);
        [DllImport(libName, CallingConvention = CallingConvention.Cdecl)] internal static extern int fmopus_decoder_decode(IntPtr decoder, IntPtr opusPtr, int opusSize, IntPtr pcmData, int frameSize, int pcmBitDepthDepth);


        public class FMOPUSEncoder : FMOPUSCore.FMOPUSEncoder
        {
            public override void Dispose()
            {
                if (disposed) return;
                disposed = true;
                try
                {
                    if (encoder != IntPtr.Zero)
                    {
                        fmopus_encoder_close(encoder);
                        encoder = IntPtr.Zero;
                    }
                    GlobalPointerDispose();
                }
                finally
                {
                    GC.SuppressFinalize(this);
                }
            }

            private IntPtr encoder = IntPtr.Zero;
            public override bool Open(int inputSamplingRate, int inputChannels, FMOPUSCore.StreamMode inputStreamMode, int inputMaxPacketSize, Action<byte[]> inputCallback, UInt16 inputLabel)
            {
                Label = inputLabel;
                CallbackAction = inputCallback;

                InputSamplingRate = inputSamplingRate;
                InputChannels = inputChannels;
                InputStreamMode = inputStreamMode;
                MaxPacketSize = inputMaxPacketSize;

                bool _success = false;
                if (InputSamplingRate != 8000 && InputSamplingRate != 12000 && InputSamplingRate != 16000 && InputSamplingRate != 24000 && InputSamplingRate != 48000) throw new ArgumentOutOfRangeException("inputSamplingRate");
                if (InputChannels != 1 && InputChannels != 2) throw new ArgumentOutOfRangeException("inputChannels");

                encoder = fmopus_encoder_create();
                if (fmopus_encoder_open(encoder, InputSamplingRate, InputChannels, (int)InputStreamMode, MaxPacketSize) == 0) _success = true;
                Debug.Log("FMOPUS_COMMON(encoder): " + _success + " | " + InputSamplingRate + " | " + InputChannels);
                Ready = _success;
                return _success;
            }

            public override void Encode(byte[] inputPcmSamples, int inputFrameCount, int pcmBitDepth, bool combineMultipleOpusFrames, bool asyncMode)
            {
                EncodePCMToOPUS(inputPcmSamples, inputFrameCount, pcmBitDepth, combineMultipleOpusFrames, asyncMode);
            }

            public void EncodePCMToOPUS(byte[] inputPcmSamples, int inputFrameCount, int pcmBitDepth, bool combineMultipleOpusFrames, bool asyncMode)
            {
                if (encoder == IntPtr.Zero) return;
                if (GetPCMCount() < 2) AppendQueueInputPCM.Enqueue(inputPcmSamples);
                if (!Encoding)
                {
                    Encoding = true;
                    if (asyncMode) { _ = Task.Run(() => { EncodePCMToMultipleOPUSTask(GetTheLatestPCM(), inputFrameCount, pcmBitDepth, combineMultipleOpusFrames); }); }
                    else { EncodePCMToMultipleOPUSTask(GetTheLatestPCM(), inputFrameCount, pcmBitDepth, combineMultipleOpusFrames); }
                    //Encoding = false;
                }
            }
            private void EncodePCMToMultipleOPUSTask(byte[] inputPcmSamples, int inputFrameCount, int pcmBitDepth, bool combineMultipleOpusFrames)
            {
                int _pcmChunkSize = inputPcmSamples.Length / inputFrameCount;
                byte[] _pcm32Chunk = new byte[_pcmChunkSize];

                if (combineMultipleOpusFrames)
                {
                    List<byte[]> _opusFrames = new List<byte[]>();
                    for (int i = 0; i < inputFrameCount; i++)
                    {
                        Buffer.BlockCopy(inputPcmSamples, i * _pcmChunkSize, _pcm32Chunk, 0, _pcm32Chunk.Length);
                        byte[] _opusFrame = EncodeFrame(_pcm32Chunk, pcmBitDepth);
                        _opusFrames.Add(_opusFrame);
                    }
                    Callback(FMOPUSCore.EncodeMultipleByteArrays(_opusFrames));
                }
                else
                {
                    for (int i = 0; i < inputFrameCount; i++)
                    {
                        Buffer.BlockCopy(inputPcmSamples, i * _pcmChunkSize, _pcm32Chunk, 0, _pcm32Chunk.Length);
                        Callback(EncodeFrame(_pcm32Chunk, pcmBitDepth));
                    }
                }
                Encoding = false;
            }

            private byte[] EncodeFrame(byte[] inputPcmSamples, int pcmBitDepth)
            {
                int _pcmByteSize = pcmBitDepth / 8;
                int _frameCount = (inputPcmSamples.Length / InputChannels) / _pcmByteSize;
                GlobalPointerAllocation(inputPcmSamples.Length);

                byte[] _opusFrame = null;
                try
                {
                    global_pcmPtr = FMCoreTools.ConvertToIntPtr(inputPcmSamples, global_pcmPtr);
                    int _length = fmopus_encoder_encode(encoder, global_pcmPtr, inputPcmSamples.Length, global_opusPtr, _frameCount, pcmBitDepth);
                    if (_length > 0) _opusFrame = FMCoreTools.ConvertToByteArray(global_opusPtr, _length);
                }
                catch (Exception e) { Debug.LogError(e.ToString()); }
                return _opusFrame;
            }
        }

        public class FMOPUSDecoder : FMOPUSCore.FMOPUSDecoder
        {
            public override void Dispose()
            {
                if (disposed) return;
                disposed = true;
                try
                {
                    if (decoder != IntPtr.Zero)
                    {
                        fmopus_decoder_close(decoder);
                        decoder = IntPtr.Zero;
                    }
                    GlobalPointerDispose();
                }
                finally
                {
                    GC.SuppressFinalize(this);
                }
            }

            private IntPtr decoder = IntPtr.Zero;
            public override bool Open(int inputSamplingRate, int inputChannels, Action<byte[]> inputCallback, UInt16 inputLabel)
            {
                Label = inputLabel;
                CallbackAction = inputCallback;

                InputSamplingRate = inputSamplingRate;
                InputChannels = inputChannels;

                if (!disposed) Close();
                disposed = false;

                bool _success = false;
                if (InputSamplingRate != 8000 && InputSamplingRate != 12000 && InputSamplingRate != 16000 && InputSamplingRate != 24000 && InputSamplingRate != 48000) return _success;
                if (InputChannels != 1 && InputChannels != 2) return _success;

                decoder = fmopus_decoder_create();

                if (fmopus_decoder_open(decoder, InputSamplingRate, InputChannels) == 0) _success = true;
                Debug.Log("FMOPUS_COMMON(decoder): " + _success + " | " + InputSamplingRate + " | " + InputChannels);

                Ready = _success;
                return _success;
            }

            public override void Decode(byte[] inputOpusData, int inputFrameSize, int pcmBitDepth, bool inputMultipleFrames, bool asyncMode)
            {
                DecodeOPUSToPCMAsync(inputOpusData, inputFrameSize, pcmBitDepth, inputMultipleFrames, asyncMode);
            }

            private async void DecodeOPUSToPCMAsync(byte[] inputOpusData, int inputFrameSize, int pcmBitDepth, bool inputMultipleFrames, bool asyncMode)
            {
                if (decoder == IntPtr.Zero) return;
                AppendQueueInputOPUSBuffer.Enqueue(inputOpusData);
                if (!Decoding)
                {
                    Decoding = true;
                    if (asyncMode)
                    {
                        _ = Task.Run(() => { DecodeMultipleFramesTask(GetTheLatestOPUS(), inputFrameSize, pcmBitDepth, inputMultipleFrames); });
                    }
                    else
                    {
                        DecodeMultipleFramesTask(GetTheLatestOPUS(), inputFrameSize, pcmBitDepth, inputMultipleFrames);
                    }
                    //Decoding = false;
                }
                await FMCoreTools.AsyncTask.Yield();
            }

            private void DecodeMultipleFramesTask(byte[] inputOpusData, int inputFrameSize, int pcmBitDepth, bool inputMultipleFrames)
            {
                byte[] _pcmData = null;
                if (inputMultipleFrames)
                {
                    List<byte[]> _opusFrames = FMOPUSCore.DecodeMultipleByteArrays(inputOpusData);
                    if (_opusFrames != null)
                    {
                        List<byte> _pcmBytes = new List<byte>();
                        foreach (byte[] _opusframe in _opusFrames)
                        {
                            byte[] _pcm = DecodeFrame(_opusframe, inputFrameSize, pcmBitDepth);
                            if (_pcm != null) _pcmBytes.AddRange(_pcm);
                        }
                        _pcmData = _pcmBytes.ToArray();
                    }
                }
                else
                {
                    _pcmData = DecodeFrame(inputOpusData, inputFrameSize, pcmBitDepth);
                }
                Decoding = false;

                Callback(_pcmData);
            }

            private byte[] DecodeFrame(byte[] inputOpusData, int inputFrameSize, int pcmBitDepth)
            {
                if (disposed) throw new ObjectDisposedException("OpusDecoder");

                int _pcmByteSize = pcmBitDepth / 8;
                int _frameCount = inputFrameSize;

                int _pcmBufferSize = _frameCount * InputChannels * _pcmByteSize;
                GlobalPointerAllocation(_pcmBufferSize);
                byte[] _pcmFrame = null;
                try
                {
                    global_opusPtr = FMCoreTools.ConvertToIntPtr(inputOpusData, global_opusPtr);
                    int _length = fmopus_decoder_decode(decoder, global_opusPtr, inputOpusData.Length, global_pcmPtr, _frameCount, pcmBitDepth);
                    if (_length > 0) _pcmFrame = FMCoreTools.ConvertToByteArray(global_pcmPtr, _length * InputChannels * _pcmByteSize);
                }
                catch (Exception ex) { Debug.Log("EX: " + ex); }
                return _pcmFrame;
            }

        }
    }
}