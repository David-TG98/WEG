using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace FMSolution.FMMedia
{
    public class FMOPUSCorePlatformWebGL
    {
#if !UNITY_WEBGL || UNITY_EDITOR //FM Notes: stripped in build bug, with #if UNITY_WEBGL || !UNITY_EDITOR
#else
        #region Native Library
        [DllImport("__Internal")] private static extern void fmmedia_free(int ptr);
        [DllImport("__Internal")] private static extern void FMCoreTools_WebGLRemoveScriptById(string _id);
        [DllImport("__Internal")] private static extern void FMCoreTools_WebGLAddScript_2021_2(string _innerHTML, string _src, string _id = "", string _onloadFunction = "");
        [DllImport("__Internal")] private static extern void fmopus_encoder_close(int label);
        [DllImport("__Internal")] private static extern int fmopus_encoder_encode(int label, int pcmPtr, int pcmSize, int frameSize, int pcmBitDepth, int outputPtr);

        [DllImport("__Internal")] private static extern void fmopus_decoder_close(int label);
        //[DllImport("__Internal")] private static extern IntPtr fmopus_decoder_decode(int label, int opusPtr, int opusSize, int frameSize, int pcmLength, int pcmBitDepthDepth);
        [DllImport("__Internal")] private static extern int fmopus_decoder_decode(int label, int opusPtr, int opusSize, int frameSize, int pcmLength, int pcmBitDepthDepth, int outputPtr);

        private static string initialisedJavascript = null;
        private static void initialiseFMOPUSJavascript()
        {
            if (string.IsNullOrEmpty(initialisedJavascript))
            {
                string javascript = "";
                Debug.Log("FMFM: FMOPUSOpen");
                FMMediaCore.LoadModuleLibfmmedia();

                initialisedJavascript += FMMediaCoreJS.fmopusEncoderJS;
                FMCoreTools_WebGLAddScript_2021_2(FMMediaCoreJS.fmopusEncoderJS, "");
                Debug.Log("2: " + FMMediaCoreJS.fmopusEncoderJS);

                initialisedJavascript += FMMediaCoreJS.fmopusDecoderJS;
                FMCoreTools_WebGLAddScript_2021_2(FMMediaCoreJS.fmopusDecoderJS, "");
                Debug.Log("3: " + FMMediaCoreJS.fmopusDecoderJS);


                initialisedJavascript += FMMediaCoreJS.fmopus_core_InitJS;
                FMCoreTools_WebGLAddScript_2021_2(FMMediaCoreJS.fmopus_core_InitJS, "");
                Debug.Log("4: " + FMMediaCoreJS.fmopus_core_InitJS);

                Debug.Log(javascript);
            }
        }

        private static void fmopus_encoder_open(UInt16 inputLabel, int inputSamplerate, int inputChannels, int inputStreamMode, int inputMaxPacketSize, ref string webID)
        {
            if (!string.IsNullOrEmpty(initialisedJavascript))
            {
                string _js = FMMediaCoreJS.fmopusEncoderCreateJS(inputLabel, inputSamplerate, inputChannels, inputStreamMode, inputMaxPacketSize);
                FMCoreTools_WebGLAddScript_2021_2(_js, "", webID = "fmopus_encoder_" + FMMediaCore.GetWebID());
            }
        }
        private static void fmopus_decoder_open(UInt16 inputLabel, int inputSamplerate, int inputChannels, ref string webID)
        {
            if (!string.IsNullOrEmpty(initialisedJavascript))
            {
                string _js = FMMediaCoreJS.fmopusDecoderCreateJS(inputLabel, inputSamplerate, inputChannels);
                FMCoreTools_WebGLAddScript_2021_2(_js, "", webID = "fmopus_decoder_" + FMMediaCore.GetWebID());
            }
        }


        #endregion
        public class FMOPUSEncoder : FMOPUSCore.FMOPUSEncoder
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
                    fmopus_encoder_close(Label);
                    FMCoreTools_WebGLRemoveScriptById(webID);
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
                try
                {
                    //Init JS library
                    InitAsyncTokenSource();
                    OpenAsync();
                    _success = true;
                }
                catch { }
                return _success;
            }

            private string webID;
            private bool opened = false;
            private async void OpenAsync()
            {
                if (opened) return;
                opened = true;

                initialiseFMOPUSJavascript();

                while (!stoppedOrCancelled() && !FMMediaCore.IsModuleLibfmmediaDefined()) await FMCoreTools.AsyncTask.Delay(5);
                if (stoppedOrCancelled()) return;
                await FMCoreTools.AsyncTask.Yield();

                fmopus_encoder_open(Label, InputSamplingRate, InputChannels, (int)InputStreamMode, MaxPacketSize, ref webID);
                Ready = true;
            }


            //private ConcurrentQueue<byte[]> AppendQueueInputPCM = new ConcurrentQueue<byte[]>();
            //private ConcurrentQueue<byte[]> AppendQueueOutputOPUS = new ConcurrentQueue<byte[]>();
            public override void Encode(byte[] inputPcmSamples, int inputFrameCount, int pcmBitDepth, bool combineMultipleOpusFrames, bool asyncMode)
            {
                EncodePCMToOPUS(inputPcmSamples, inputFrameCount, pcmBitDepth, combineMultipleOpusFrames);
            }

            private void EncodePCMToOPUS(byte[] inputPcmSamples, int inputFrameCount, int pcmBitDepth, bool combineMultipleOpusFrames)
            {
                if (GetPCMCount() < 2) AppendQueueInputPCM.Enqueue(inputPcmSamples);
                if (!Encoding)
                {
                    Encoding = true;
                    EncodePCMToMultipleOPUSTask(inputPcmSamples, inputFrameCount, pcmBitDepth, combineMultipleOpusFrames);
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
                    Encoding = false;
                    Callback(FMOPUSCore.EncodeMultipleByteArrays(_opusFrames));
                }
                else
                {
                    for (int i = 0; i < inputFrameCount; i++)
                    {
                        Buffer.BlockCopy(inputPcmSamples, i * _pcmChunkSize, _pcm32Chunk, 0, _pcm32Chunk.Length);
                        Callback(EncodeFrame(_pcm32Chunk, pcmBitDepth));
                    }
                    Encoding = false;
                }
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
                    int _length = fmopus_encoder_encode(Label, global_pcmPtr.ToInt32(), inputPcmSamples.Length, _frameCount, pcmBitDepth, global_opusPtr.ToInt32());
                    if (_length > 0) _opusFrame = FMCoreTools.ConvertToByteArray(global_opusPtr, _length);
                }
                catch { }
                return _opusFrame;
            }
        }

        public class FMOPUSDecoder : FMOPUSCore.FMOPUSDecoder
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
                    fmopus_decoder_close(Label);
                    FMCoreTools_WebGLRemoveScriptById(webID);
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

                bool _success = false;
                try
                {
                    //Init JS library
                    InitAsyncTokenSource();
                    OpenAsync();
                    _success = true;
                }
                catch { }
                return _success;

            }

            private string webID;
            private bool opened = false;
            private async void OpenAsync()
            {
                if (opened) return;
                opened = true;

                initialiseFMOPUSJavascript();

                while (!stoppedOrCancelled() && !FMMediaCore.IsModuleLibfmmediaDefined()) await FMCoreTools.AsyncTask.Delay(5);
                if (stoppedOrCancelled()) return;
                await FMCoreTools.AsyncTask.Yield();

                fmopus_decoder_open(Label, InputSamplingRate, InputChannels, ref webID);
                Ready = true;
            }

            public override void Decode(byte[] inputOpusData, int inputFrameSize, int pcmBitDepth, bool inputMultipleFrames, bool asyncMode)
            {
                DecodeOPUSToPCM(inputOpusData, inputFrameSize, pcmBitDepth, inputMultipleFrames, asyncMode);
            }

            private void DecodeOPUSToPCM(byte[] inputOpusData, int inputFrameSize, int pcmBitDepth, bool inputMultipleFrames, bool asyncMode)
            {
                if (!Decoding)
                {
                    Decoding = true;
                    byte[] _result = DecodeMultipleFrames(inputOpusData, inputFrameSize, pcmBitDepth, inputMultipleFrames);

                    Callback(_result);
                    Decoding = false;
                }
            }

            private byte[] DecodeMultipleFrames(byte[] inputOpusData, int inputFrameSize, int pcmBitDepth, bool inputMultipleFrames)
            {
                if (inputMultipleFrames)
                {
                    List<byte[]> _opusFrames = FMOPUSCore.DecodeMultipleByteArrays(inputOpusData);
                    if (_opusFrames == null) return new byte[0];

                    List<byte> _pcmBytes = new List<byte>();
                    foreach (byte[] _opusframe in _opusFrames)
                    {
                        byte[] _pcmResult = DecodeFrameAsync(_opusframe, inputFrameSize, pcmBitDepth);
                        _pcmBytes.AddRange(_pcmResult);
                    }
                    return _pcmBytes.ToArray();
                }
                else
                {
                    return DecodeFrameAsync(inputOpusData, inputFrameSize, pcmBitDepth);
                }
            }

            private byte[] DecodeFrameAsync(byte[] inputOpusData, int inputFrameSize, int pcmBitDepth)
            {
                int _frameCount = inputFrameSize;
                int _pcmByteSize = pcmBitDepth / 8;
                int _pcmBufferLength = _frameCount * _pcmByteSize;
                GlobalPointerAllocation(_pcmBufferLength * InputChannels);
                byte[] _pcmFrame = null;
                try
                {
                    global_opusPtr = FMCoreTools.ConvertToIntPtr(inputOpusData, global_opusPtr);
                    int _length = fmopus_decoder_decode(Label, global_opusPtr.ToInt32(), inputOpusData.Length, _frameCount, _pcmBufferLength, pcmBitDepth, global_pcmPtr.ToInt32());
                    if (_length > 0) _pcmFrame = FMCoreTools.ConvertToByteArray(global_pcmPtr, _length);
                }
                catch { }
                return _pcmFrame;
            }
        }
#endif
    }
}