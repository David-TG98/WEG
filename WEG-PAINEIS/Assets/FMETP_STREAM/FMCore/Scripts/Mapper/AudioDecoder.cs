using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using System.Threading;
using FMSolution.FMZip;
using System.Runtime.InteropServices;
using FMSolution.FMMedia;

namespace FMSolution.FMETP
{
    public enum AudioDecoderSourceFormat { Auto, Manual }
    [RequireComponent(typeof(AudioSource)), AddComponentMenu("FMETP/Mapper/AudioDecoder")]
    public class AudioDecoder : MonoBehaviour
    {
        #region EditorProps
        public bool EditorShowSettings = true;
        public bool EditorShowPlayback = true;
        public bool EditorShowAudioInfo = true;
        public bool EditorShowDecoded = true;
        public bool EditorShowPairing = true;
        #endregion

        #region FMOPUS
        //private const bool FMOPUSFixedConfiguration = true;
        private const bool FMOPUSFixedConfiguration = false;
        private const int FMOPUSFixedSampleRate = 16000;
        private const int FMOPUSFixedChannels = 1;
        private int GetOPUSTargetSampleRate() { return FMOPUSFixedConfiguration ? FMOPUSFixedSampleRate : (int)SourceSampleRate; }
        private int GetOPUSTargetChannelCount() { return FMOPUSFixedConfiguration ? FMOPUSFixedChannels : (int)SourceChannels; }

        private FMOPUSCore.FMOPUSDecoder fmopusDecoder;
        // private FMALACCore.FMALACDecoder fmalacDecoder;
#if FMMEDIA_ADDON
        private FMAACCore.FMAACDecoder fmaacDecoder;
#endif
        private ConcurrentQueue<byte[]> AppendQueueAudioBuffer32Bit = new ConcurrentQueue<byte[]>();
        private ConcurrentQueue<byte[]> AppendQueueAudioBuffer16Bit = new ConcurrentQueue<byte[]>();

        internal long _RequestedBufferUpdate = 0;
        internal bool RequestedBufferUpdate
        {
            get { return Interlocked.Read(ref _RequestedBufferUpdate) == 1; }
            set { Interlocked.Exchange(ref _RequestedBufferUpdate, Convert.ToInt64(value)); }
        }
        private void callback_pcm16(byte[] decodedPCM)
        {
            if (decodedPCM != null) AppendQueueAudioBuffer16Bit.Enqueue(decodedPCM);
            RequestedBufferUpdate = true;
            ReadyToGetFrame = true;
        }
        private void callback_pcm32(byte[] decodedPCM)
        {
            if (decodedPCM != null) AppendQueueAudioBuffer32Bit.Enqueue(decodedPCM);
            RequestedBufferUpdate = true;
            ReadyToGetFrame = true;
        }

        private void FMOPUSClose() { if (fmopusDecoder != null) { fmopusDecoder.Close(); fmopusDecoder = null; } }
        private async void ProcessAudioDataOPUSAsync(byte[] inputOPUSByte, int inputSampleRate, int pcmBitDepth, bool inputMultipleFrames)
        {
            //Debug.Log("OPUS: " + inputOPUSByte.Length + " | " + inputSampleRate + " | " + pcmBitDepth + " | " + inputMultipleFrames);
            if (fmopusDecoder == null || fmopusDecoder.InputSamplingRate != GetOPUSTargetSampleRate() || fmopusDecoder.InputChannels != GetOPUSTargetChannelCount())
            {
                fmopusDecoder?.Close();
                fmopusDecoder = FMOPUSCore.CreateDecoder();
            }

            if (!fmopusDecoder.Ready)
            {
                bool _successed = fmopusDecoder.Open(GetOPUSTargetSampleRate(), GetOPUSTargetChannelCount(), pcmBitDepth > 16 ? callback_pcm32 : callback_pcm16, label);
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            while (!stoppedOrCancelled() && !fmopusDecoder.Ready)
            {
                await FMCoreTools.AsyncTask.Delay(5);
                await FMCoreTools.AsyncTask.Yield();
            }
#endif

            if (fmopusDecoder.Ready)
            {
                try
                {
                    int _frameSize = FMOPUSCore.GetFrameSize(FMOPUSFixedConfiguration ? FMOPUSFixedSampleRate : inputSampleRate);
                    fmopusDecoder.Decode(inputOPUSByte, _frameSize, pcmBitDepth, inputMultipleFrames, (AsyncMode == FMMediaAsyncMode.Asynchronous));
                }
                catch { ReadyToGetFrame = true; }
            }
            else
            {
                fmopusDecoder.Close();
                fmopusDecoder = null;
                ReadyToGetFrame = true;
            }

            await FMCoreTools.AsyncTask.Yield();
        }

#if FMMEDIA_ADDON
        private async void ProcessAudioDataAACAsync(byte[] inputOPUSByte, int inputSampleRate, int pcmBitDepth, bool inputMultipleFrames)
        {
            //Debug.Log("input ALAC: " + inputOPUSByte.Length + " | " + inputSampleRate + " | " + pcmBitDepth + " | " + inputMultipleFrames);
            if (fmaacDecoder == null || fmaacDecoder.InputSamplingRate != (int)SourceSampleRate || fmaacDecoder.InputChannels != (int)SourceChannels)
            {
                fmaacDecoder?.Close();
                fmaacDecoder = FMAACCore.CreateDecoder();
            }

            if (!fmaacDecoder.Ready)
            {
                bool _successed = fmaacDecoder.Open((int)SourceSampleRate, (int)SourceChannels, pcmBitDepth > 16 ? callback_pcm32 : callback_pcm16, label);
            }

#if UNITY_WEBGL && !UNITY_EDITOR
    while (!stoppedOrCancelled() && !fmaacDecoder.Ready)
    {
        await FMCoreTools.AsyncTask.Delay(5);
        await FMCoreTools.AsyncTask.Yield();
    }
#endif

            if (fmaacDecoder.Ready)
            {
                try
                {
                    int _frameSize = FMAACCore.GetFrameSize(inputSampleRate);
                    fmaacDecoder.Decode(inputOPUSByte, _frameSize, pcmBitDepth, inputMultipleFrames, (AsyncMode == FMMediaAsyncMode.Asynchronous));
                }
                catch { ReadyToGetFrame = true; }
            }
            else
            {
                fmaacDecoder.Close();
                fmaacDecoder = null;
                ReadyToGetFrame = true;
            }

            await FMCoreTools.AsyncTask.Yield();
        }
#endif

//        private async void ProcessAudioDataALACAsync(byte[] inputOPUSByte, int inputSampleRate, int pcmBitDepth, bool inputMultipleFrames)
//        {
//            //Debug.Log("input ALAC: " + inputOPUSByte.Length + " | " + inputSampleRate + " | " + pcmBitDepth + " | " + inputMultipleFrames);
//            if (fmalacDecoder == null || fmalacDecoder.InputSamplingRate != (int)SourceSampleRate || fmalacDecoder.InputChannels != (int)SourceChannels)
//            {
//                fmalacDecoder?.Close();
//                fmalacDecoder = FMALACCore.CreateDecoder();
//            }

//            if (!fmalacDecoder.Ready)
//            {
//                bool _successed = fmalacDecoder.Open((int)SourceSampleRate, (int)SourceChannels, pcmBitDepth > 16 ? callback_pcm32 : callback_pcm16, label);
//            }

//#if UNITY_WEBGL && !UNITY_EDITOR
//            while (!stoppedOrCancelled() && !fmalacDecoder.Ready)
//            {
//                await FMCoreTools.AsyncTask.Delay(5);
//                await FMCoreTools.AsyncTask.Yield();
//            }
//#endif

//            if (fmalacDecoder.Ready)
//            {
//                try
//                {
//                    int _frameSize = FMALACCore.GetFrameSize(inputSampleRate);
//                    fmalacDecoder.Decode(inputOPUSByte, _frameSize, pcmBitDepth, inputMultipleFrames, (AsyncMode == FMMediaAsyncMode.Asynchronous));
//                }
//                catch { ReadyToGetFrame = true; }
//            }
//            else
//            {
//                fmalacDecoder.Close();
//                fmalacDecoder = null;
//                ReadyToGetFrame = true;
//            }

//            await FMCoreTools.AsyncTask.Yield();
//        }
        #endregion

        // Use this for initialization
        private void Start()
        {
            Application.runInBackground = true;
            DeviceSampleRate = FMMediaCore.GetClosestFMMediaAudioSampleRate(AudioSettings.GetConfiguration().sampleRate);

            if (Audio == null) Audio = GetComponent<AudioSource>();
            Audio.volume = volume;

            LoopAudioUpdateRequestAsync();
        }

        private async void LoopAudioUpdateRequestAsync()
        {
            while(!stoppedOrCancelled())
            {
                await FMCoreTools.AsyncTask.Delay(1);
                await FMCoreTools.AsyncTask.Yield();

                if (RequestedBufferUpdate)
                {
                    RequestedBufferUpdate = false;
                    while(AppendQueueAudioBuffer32Bit.Count > 0)
                    {
                        if (AppendQueueAudioBuffer32Bit.TryDequeue(out byte[] _pcmBuffer)) ProcessAudioData(_pcmBuffer, 32);
                    }

                    while (AppendQueueAudioBuffer16Bit.Count > 0)
                    {
                        if(AppendQueueAudioBuffer16Bit.TryDequeue(out byte[] _pcmBuffer)) ProcessAudioData(_pcmBuffer, 16);
                    }
                }
            }
        }

        internal long _ReadyToGetFrame = 1; //true by default
        internal bool ReadyToGetFrame
        {
            get { return Interlocked.Read(ref _ReadyToGetFrame) == 1; }
            set { Interlocked.Exchange(ref _ReadyToGetFrame, Convert.ToInt64(value)); }
        }

        [Range(1000, UInt16.MaxValue)] public UInt16 label = 2001;
        private UInt16 dataID = 0;
        private int dataLength = 0;
        private int receivedLength = 0;

        private byte[] dataByte;
        private bool isGZipped = false;
        public FMMediaAsyncMode AsyncMode = FMMediaAsyncMode.Asynchronous;
        public FMZipProcessMode GZipMode = FMZipProcessMode.HighPerformance;
        private FMMediaAudioFormat audioFormat = FMMediaAudioFormat.FMPCM16;

        [Range(0f, 1f)]
        [SerializeField] private float volume = 1f;
        public float Volume
        {
            get { return volume; }
            set
            {
                volume = Mathf.Clamp(value, 0f, 1f);
                if (Audio == null) Audio = GetComponent<AudioSource>();
                Audio.volume = volume;
            }
        }

        public AudioDecoderSourceFormat SourceFormatDection = AudioDecoderSourceFormat.Auto;

        public FMMediaAudioChannels SourceChannels = FMMediaAudioChannels.MonoChannel;
        public FMMediaAudioSampleRate SourceSampleRate = FMMediaAudioSampleRate.SampleRate24000Hz;
        public FMMediaAudioSampleRate DeviceSampleRate = FMMediaAudioSampleRate.SampleRate24000Hz;

        private ConcurrentQueue<float> AppendQueueAudioFloat = new ConcurrentQueue<float>();
        //public UnityEventFloatArray OnPCMFloatReadyEvent = new UnityEventFloatArray();
        //public UnityEventByteArray OnPCM16ReadyEvent = new UnityEventByteArray();
        public UnityEventByteArray OnPCMFloatReadyEvent = new UnityEventByteArray();

        //debug
        public UnityEventByteArray OnPCMBytesReadyEvent = new UnityEventByteArray();

        /// <summary>
        /// By default, this function equals to Action_ProcessFMPCM16Data(byte[]);
        /// </summary>
        public void Action_ProcessData(byte[] _byteData)
        {
            if (!enabled) return;
            if (_byteData == null) return;
            if (_byteData.Length <= 14) return;

            UInt16 _label = BitConverter.ToUInt16(_byteData, 0);
            if (_label != label) return;
            Action_ProcessFMAudioData(_byteData);
        }

        /// <summary>
        /// Require input byte[] of FMPCM16 streams, which includes all meta data of sample rate, channels
        /// </summary>
        public void Action_ProcessFMAudioData(byte[] _byteData)
        {
            if (!enabled) return;
            if (_byteData.Length <= 14) return;

            UInt16 _label = BitConverter.ToUInt16(_byteData, 0);
            if (_label != label) return;
            UInt16 _dataID = BitConverter.ToUInt16(_byteData, 2);

            if (_dataID != dataID) receivedLength = 0;
            dataID = _dataID;
            dataLength = BitConverter.ToInt32(_byteData, 4);
            int _offset = BitConverter.ToInt32(_byteData, 8);

            isGZipped = _byteData[12] == 1;
            audioFormat = (FMMediaAudioFormat)_byteData[13];

            if (receivedLength == 0) dataByte = new byte[dataLength];
            int chunkLength = _byteData.Length - 14;
            if (_offset + chunkLength <= dataByte.Length)
            {
                receivedLength += chunkLength;
                Buffer.BlockCopy(_byteData, 14, dataByte, _offset, chunkLength);
            }

            if (ReadyToGetFrame)
            {
                if (receivedLength == dataLength)
                {
                    if (this.isActiveAndEnabled) ProcessAudioDataFMAudioAsync(dataByte);
                }
            }
        }

        private void EnqueueAudioBufferToQueue(Span<float> buffer) { foreach (float sample in buffer) AppendQueueAudioFloat.Enqueue(sample); }
        private void ProcessAudioData(byte[] inputByteData, int pcmBitDepth)
        {
            OnPCMBytesReadyEvent.Invoke(inputByteData);
            try
            {
                if (pcmBitDepth <= 16) inputByteData = FMCoreTools.ConvertPCM16ToPCMFloat(inputByteData);

#if !UNITY_WEBGL || UNITY_EDITOR
                // Efficiently enqueue the entire buffer
                EnqueueAudioBufferToQueue(FMCoreTools.ToSpanFloat(inputByteData));
                CreateClip(); // Create clip for non-WebGL platforms
#else
                CreateClipWeb(inputByteData); // WebGL specific handling
#endif
                //await FMCoreTools.AsyncTask.Yield(); // Ensuring non-blocking operation
                OnPCMFloatReadyEvent.Invoke(inputByteData); // Invoke event once the buffer is ready

                //Debug.Log($@"FMFM pcmBitDepth{pcmBitDepth}: {BitConverter.ToSingle(inputByteData, 0)} size: {inputByteData.Length}");
            }
            catch { }
            //ReadyToGetFrame = true;
        }

        /// <summary>
        /// Require input byte[] of Raw PCM16 streams, but you have to set the Playback Samplate Rate, Channels manually
        /// </summary>
        public void Action_ProcessPCM16Data(byte[] _byteData)
        {
            if (!enabled) return;
            if (_byteData.Length <= 18) return;

            if (!ReadyToGetFrame) return;
            if (this.isActiveAndEnabled) ProcessAudioDataFormat(_byteData, FMMediaAudioFormat.PCM16);
        }

        private void ProcessAudioDataPCM16(byte[] inputByteData)
        {
            AppendQueueAudioBuffer16Bit.Enqueue(inputByteData);
            RequestedBufferUpdate = true;
            ReadyToGetFrame = true;
        }
        public void Action_ProcessOPUS16(byte[] _byteData)
        {
            if (!enabled) return;
            if (_byteData.Length <= 18) return;

            if (!ReadyToGetFrame) return;
            if (this.isActiveAndEnabled) ProcessAudioDataFormat(_byteData, FMMediaAudioFormat.OPUS16);
        }
        private void ProcessAudioDataFormat(byte[] inputAudioByte, FMMediaAudioFormat inputFormat)
        {
            ReadyToGetFrame = false;
            switch (inputFormat)
            {
                case FMMediaAudioFormat.FMPCM16: ProcessAudioDataPCM16(inputAudioByte); break;
                case FMMediaAudioFormat.FMOPUS16: ProcessAudioDataOPUSAsync(inputAudioByte, (int)SourceSampleRate, 32, true); break;
                case FMMediaAudioFormat.PCM16: ProcessAudioDataPCM16(inputAudioByte); break;
                case FMMediaAudioFormat.OPUS16: ProcessAudioDataOPUSAsync(inputAudioByte, (int)SourceSampleRate, 32, false); break;
#if FMMEDIA_ADDON
                case FMMediaAudioFormat.FMAAC: ProcessAudioDataAACAsync(inputAudioByte, (int)SourceSampleRate, 32, true); break;
#endif
                //case FMMediaAudioFormat.FMALAC: ProcessAudioDataALACAsync(inputAudioByte, (int)SourceSampleRate, 32, true); break;
            }
        }

        private async void ProcessAudioDataFMAudioAsync(byte[] inputByteData)
        {
            ReadyToGetFrame = false;
            if (isGZipped)
            {
#if !UNITY_WEBGL || UNITY_EDITOR //FM Notes: stripped in build bug, with #if UNITY_WEBGL || !UNITY_EDITOR
#else
                if (GZipMode == FMZipProcessMode.HighPerformance) GZipMode = FMZipProcessMode.LowLatency;
#endif
                inputByteData = await FMZipHelper.FMUnzippedByteAsync(inputByteData, cancellationTokenSource_global.Token, GZipMode);
                if (inputByteData == null) { return; }
            }

            //assuming there should be 8byte metadata plus at least 32byte audio data(either pcm or opus chunk)
            if (inputByteData.Length < 8 + 32) { ReadyToGetFrame = true; return; }

            SourceSampleRate = (FMMediaAudioSampleRate)BitConverter.ToInt32(inputByteData, 0);
            SourceChannels = (FMMediaAudioChannels)BitConverter.ToInt32(inputByteData, 4);
            byte[] _audioByte = new byte[inputByteData.Length - 8];
            Buffer.BlockCopy(inputByteData, 8, _audioByte, 0, _audioByte.Length);

            ProcessAudioDataFormat(_audioByte, audioFormat);
        }

        private int position = 0;
        private int samplerate = 44100;
        private int channel = 2;

        private AudioClip audioClip;
        private AudioSource Audio;
        private void CreateClip()
        {
            if (samplerate != (int)SourceSampleRate || channel != (int)SourceChannels)
            {
                samplerate = (int)SourceSampleRate;
                channel = (int)SourceChannels;

                if (Audio != null) Audio.Stop();
                if (audioClip != null) DestroyImmediate(audioClip);

                audioClip = AudioClip.Create("StreamingAudio", samplerate * (int)SourceChannels, (int)SourceChannels, samplerate, true, OnAudioRead, OnAudioSetPosition);
                Audio = GetComponent<AudioSource>();
                Audio.clip = audioClip;
                Audio.loop = true;
                Audio.Play();
            }
        }

        private int global_pcmBufferSize = 0;
        private IntPtr global_pcmPtr = IntPtr.Zero;
        private void GlobalPointerDispose()
        {
            if (global_pcmPtr != IntPtr.Zero) FMCoreTools.FMMarshal.FreeHGlobal(global_pcmPtr);
            global_pcmPtr = IntPtr.Zero;
            global_pcmBufferSize = 0;
        }
        private void GlobalPointerAllocation(int length)
        {
            if (global_pcmBufferSize < length)
            {
                GlobalPointerDispose();
                global_pcmBufferSize = length;
            }
            if (global_pcmPtr == IntPtr.Zero) global_pcmPtr = FMCoreTools.FMMarshal.AllocHGlobal(global_pcmBufferSize);
        }
#if !UNITY_WEBGL || UNITY_EDITOR //FM Notes: stripped in build bug, with #if UNITY_WEBGL || !UNITY_EDITOR
#else
        private void CreateClipWeb(byte[] inputByteData)
        {
            if (samplerate != (int)SourceSampleRate || channel != (int)SourceChannels)
            {
                samplerate = (int)SourceSampleRate;
                channel = (int)SourceChannels;
            }

            initialiseAudioContextJavascript(label);
            if (SourceSampleRate != 0 && SourceSampleRate != 0)
            {
                GlobalPointerAllocation(inputByteData.Length);
                global_pcmPtr = FMCoreTools.ConvertToIntPtr(inputByteData, global_pcmPtr);

                int _numSample = (inputByteData.Length / sizeof(float)) / channel; //this is per channel sample, not the total pcm length
                FMAudioDecoderStreamWeb((int)label, (int)SourceChannels, _numSample, (int)SourceSampleRate, global_pcmPtr.ToInt32(), inputByteData.Length);
            }
        }

        [DllImport("__Internal")] private static extern void FMCoreTools_WebGLAddScript_2021_2(string _innerHTML, string _src, string _id = "", string _onloadFunction = "");
        [DllImport("__Internal")] private static extern void FMAudioDecoderStreamWeb(int NUM_LABEL, int NUM_CHANNELS, int NUM_SAMPLES, int SAMPLE_RATE, int PCM_Ptr, int PCM_BYTES_SIZE);

        private static string initialisedJavascript = null;
        private static void initialiseAudioContextJavascript(UInt16 inputLabel)
        {
            if (string.IsNullOrEmpty(initialisedJavascript))
            {
                {
                    string _js = FMAudioDecoder_ClassJS;

                    initialisedJavascript = _js;
                    FMCoreTools_WebGLAddScript_2021_2(_js, "");
                    Debug.Log(_js);
                }
                {
                    string _js = FMAudioDecoder_InitJS;

                    initialisedJavascript = _js;
                    FMCoreTools_WebGLAddScript_2021_2(_js, "");
                    Debug.Log(_js);
                }
            }

            if (!string.IsNullOrEmpty(initialisedJavascript))
            {
                string _js = FMAudioDecoderCreateJS(inputLabel);
                if (!initialisedJavascript.Contains(_js))
                {
                    initialisedJavascript += _js;
                    FMCoreTools_WebGLAddScript_2021_2(_js, "");
                }
            }
        }

        private static string FMAudioDecoder_ClassJS = $@"
class FMAudioDecoder
{{
    constructor()
    {{
        this.audioCtx = new (window.AudioContext || window.webkitAudioContext)();
        this.startTime = this.audioCtx.currentTime; // Initialize start time

        this.numChannels = 0;
        this.sampleRate = 0;
    }}

    Stream(numChannels, numSamples, sampleRate, pcmArray)
    {{
        if (this.numChannels != numChannels || this.sampleRate != sampleRate)
        {{
            if (this.audioCtx)
            {{
                this.audioCtx.close();
                this.audioCtx = null;
            }}
            this.numChannels = numChannels;
            this.sampleRate = sampleRate;
            this.audioCtx = new (window.AudioContext || window.webkitAudioContext)();
            this.startTime = this.audioCtx.currentTime; // Initialize start time
        }}

        // Create an audio buffer
        const audioBuffer = this.audioCtx.createBuffer(numChannels, numSamples, sampleRate);

        // Populate the audio buffer with data
        for (let channel = 0; channel < numChannels; channel++)
        {{
            const channelSamples = new Float32Array(numSamples);
            for (let i = 0; i < numSamples; i++)
            {{
                channelSamples[i] = pcmArray[i * numChannels + channel];
            }}
            audioBuffer.getChannelData(channel).set(channelSamples);
        }}

        // Create a buffer source
        const source = this.audioCtx.createBufferSource();
        source.channelCount = numChannels;
        source.channelCountMode = ""explicit"";
        source.buffer = audioBuffer;
        source.connect(this.audioCtx.destination);
        source.onended = () => {{
            source.disconnect();
        }};


        // Synchronize playback using the current time of the AudioContext
        const currentTime = this.audioCtx.currentTime;
        const startTime = Math.max(currentTime, this.startTime);
        source.start(startTime);

        // Update the start time for the next stream
        this.startTime = startTime + audioBuffer.duration;

        //console.log(""audioBuffer.duration: "" + audioBuffer.duration);
    }}

    Close()
    {{
        if (this.audioCtx)
        {{
            this.audioCtx.close();
            this.audioCtx = null;
        }}
    }}
}}
";
        public static string FMAudioDecoder_InitJS = $@"
let fmAudioDecoderArray = [];
";
        private static string FMAudioDecoderCreateJS(UInt16 inputLabel)
        {
            return $@"fmAudioDecoderArray[{inputLabel}] = new FMAudioDecoder();";
        }

#endif

        private void OnAudioRead(float[] data)
        {
            int count = 0;
            while (count < data.Length)
            {
                if (AppendQueueAudioFloat.Count > 0) { AppendQueueAudioFloat.TryDequeue(out data[count]); }
                else { data[count] = 0f; }

                position++;
                count++;
            }
        }

        private void OnAudioSetPosition(int newPosition) { position = newPosition; }

        private CancellationTokenSource cancellationTokenSource_global;
        private void OnEnable() { InitAsyncTokenSource(); }
        private void OnDisable() { StopAllAsync(); }
        private bool stoppedOrCancelled() { return cancellationTokenSource_global.IsCancellationRequested; }
        private void InitAsyncTokenSource() { cancellationTokenSource_global = new CancellationTokenSource(); }
        private void StopAllAsync()
        {
            if (cancellationTokenSource_global != null)
            {
                if (!cancellationTokenSource_global.IsCancellationRequested) cancellationTokenSource_global.Cancel();
            }
            FMCoreTools.FMMarshal.FreeHGlobal(global_pcmPtr);
            global_pcmPtr = IntPtr.Zero;
            global_pcmBufferSize = 0;
            FMOPUSClose();
        }
    }
}
