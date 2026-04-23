using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using FMSolution.FMZip;
using System.Threading.Tasks;
using FMSolution.FMMedia;

namespace FMSolution.FMETP
{
    [Serializable]
    public enum MicDeviceMode { Default, TargetDevice }
    [AddComponentMenu("FMETP/Mapper/MicEncoder")]
    public class MicEncoder : MonoBehaviour
    {
        #region EditorProps
        public bool EditorShowCapture = true;
        public bool EditorShowAudioInfo = true;
        public bool EditorShowEncoded = true;
        public bool EditorShowPairing = true;
        #endregion

        #region FMOPUS
        //private const bool FMOPUSFixedConfiguration = true;
        private const bool FMOPUSFixedConfiguration = false;
        private const FMMediaAudioSampleRate FMOPUSFixedSampleRate = FMMediaAudioSampleRate.SampleRate16000Hz;
        private const FMMediaAudioChannels FMOPUSFixedChannels = FMMediaAudioChannels.MonoChannel;
        private int GetOPUSTargetSampleRate() { return FMOPUSFixedConfiguration ? (int)FMOPUSFixedSampleRate : (int)OutputSampleRate; }
        private int GetOPUSTargetChannelCount() { return FMOPUSFixedConfiguration ? (int)FMOPUSFixedChannels : (int)OutputChannels; }

        private FMOPUSCore.FMOPUSEncoder fmopusEncoder;
        // private FMALACCore.FMALACEncoder fmalacEncoder;
        private List<float> outputBufferPCM32Float = new List<float>();
        private async void EncodeOPUSAllAsync(float[] inputAudioPCM32Float, bool combineMultipleOpusFrames)
        {
            if (fmopusEncoder == null || fmopusEncoder.InputSamplingRate != GetOPUSTargetSampleRate() || fmopusEncoder.InputChannels != GetOPUSTargetChannelCount())
            {
                fmopusEncoder?.Close();
                fmopusEncoder = FMOPUSCore.CreateEncoder();
            }

            if (!fmopusEncoder.Ready)
            {
                bool _successed = fmopusEncoder.Open(GetOPUSTargetSampleRate(), GetOPUSTargetChannelCount(), FMOPUSCore.StreamMode.Voip, FMOPUSCore.GetMaxPacketSize(), callback_encoded, label);
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            while (!stoppedOrCancelled() && !fmopusEncoder.Ready)
            {
                await FMCoreTools.AsyncTask.Delay(5);
                await FMCoreTools.AsyncTask.Yield();
            }
#endif
            if (!fmopusEncoder.Ready) { fmopusEncoder.Close(); fmopusEncoder = null; return; }

            if (inputAudioPCM32Float.Length > 0)
            {
                outputBufferPCM32Float.AddRange(inputAudioPCM32Float);

                int _realPacketPCM32Count = FMOPUSCore.GetFrameSize((int)OutputSampleRate) * (int)OutputChannels;
                int _maxPacketPCM32Count = FMOPUSFixedConfiguration ? FMOPUSCore.GetFrameSize((int)FMOPUSFixedSampleRate) * (int)FMOPUSFixedChannels : _realPacketPCM32Count;
                int _thresholdPacketPCM32Count = _maxPacketPCM32Count * (Mathf.CeilToInt((float)_realPacketPCM32Count / (float)_maxPacketPCM32Count));

                int _frameCount = Mathf.FloorToInt(outputBufferPCM32Float.Count / _thresholdPacketPCM32Count);
                if (_frameCount > 0)
                {
                    byte[] _frameBytes = new byte[_maxPacketPCM32Count * sizeof(float) * _frameCount];
                    Buffer.BlockCopy(outputBufferPCM32Float.GetRange(0, _frameCount * _thresholdPacketPCM32Count).ToArray(), 0, _frameBytes, 0, _frameBytes.Length);
                    fmopusEncoder.Encode(_frameBytes, _frameCount, 32, combineMultipleOpusFrames, (AsyncMode == FMMediaAsyncMode.Asynchronous));
                    outputBufferPCM32Float.RemoveRange(0, _frameCount * _thresholdPacketPCM32Count);
                }
            }
            await FMCoreTools.AsyncTask.Yield();
        }
//        private async void EncodeALACAllAsync(float[] inputAudioPCM32Float, bool combineMultipleOpusFrames)
//        {
//            if (fmalacEncoder == null || fmalacEncoder.InputSamplingRate != GetOPUSTargetSampleRate() || fmalacEncoder.InputChannels != GetOPUSTargetChannelCount())
//            {
//                fmalacEncoder?.Close();
//                fmalacEncoder = FMALACCore.CreateEncoder();
//            }

//            if (!fmalacEncoder.Ready)
//            {
//                bool _successed = fmalacEncoder.Open(GetOPUSTargetSampleRate(), GetOPUSTargetChannelCount(), callback_encoded, label);
//            }

//#if UNITY_WEBGL && !UNITY_EDITOR
//                    while (!stoppedOrCancelled() && !fmalacEncoder.Ready)
//                    {
//                        await FMCoreTools.AsyncTask.Delay(5);
//                        await FMCoreTools.AsyncTask.Yield();
//                    }
//#endif
//            if (!fmalacEncoder.Ready) { fmalacEncoder.Close(); fmalacEncoder = null; return; }

//            if (inputAudioPCM32Float.Length > 0)
//            {
//                outputBufferPCM32Float.AddRange(inputAudioPCM32Float);

//                int _realPacketPCM32Count = FMALACCore.GetFrameSize((int)OutputSampleRate) * (int)OutputChannels;
//                //int _maxPacketPCM32Count = FMOPUSFixedConfiguration ? FMALACCore.GetFrameSize((int)FMOPUSFixedSampleRate) * (int)FMOPUSFixedChannels : _realPacketPCM32Count;
//                int _maxPacketPCM32Count = _realPacketPCM32Count;
//                int _thresholdPacketPCM32Count = _maxPacketPCM32Count * (Mathf.CeilToInt((float)_realPacketPCM32Count / (float)_maxPacketPCM32Count));

//                int _frameCount = Mathf.FloorToInt(outputBufferPCM32Float.Count / _thresholdPacketPCM32Count);
//                if (_frameCount > 0)
//                {
//                    byte[] _frameBytes = new byte[_maxPacketPCM32Count * sizeof(float) * _frameCount];
//                    Buffer.BlockCopy(outputBufferPCM32Float.GetRange(0, _frameCount * _thresholdPacketPCM32Count).ToArray(), 0, _frameBytes, 0, _frameBytes.Length);
//                    fmalacEncoder.Encode(_frameBytes, _frameCount, 32, combineMultipleOpusFrames, (AsyncMode == FMMediaAsyncMode.Asynchronous));
//                    outputBufferPCM32Float.RemoveRange(0, _frameCount * _thresholdPacketPCM32Count);
//                }
//            }
//            await FMCoreTools.AsyncTask.Yield();
//        }

#if FMMEDIA_ADDON
        private FMAACCore.FMAACEncoder fmaacEncoder;

        public byte[] GetMagicCookie()
        {
            if(OutputFormat == FMMediaAudioFormat.AAC || OutputFormat == FMMediaAudioFormat.FMAAC)
            {
                if(fmaacEncoder != null)
                {
                    return fmaacEncoder.GetMagicCookie();
                }
            }
            return null;
        }
        private async void EncodeAACAllAsync(float[] inputAudioPCM32Float, bool combineMultipleOpusFrames)
        {
            if (fmaacEncoder == null || fmaacEncoder.InputSamplingRate != (int)OutputSampleRate || fmaacEncoder.InputChannels != (int)OutputChannels)
            {
                fmaacEncoder?.Close();
                fmaacEncoder = FMAACCore.CreateEncoder();
            }

            if (!fmaacEncoder.Ready)
            {
                bool _successed = fmaacEncoder.Open(GetOPUSTargetSampleRate(), GetOPUSTargetChannelCount(), callback_encoded, label);
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            while (!stoppedOrCancelled() && !fmaacEncoder.Ready)
            {
                await FMCoreTools.AsyncTask.Delay(5);
                await FMCoreTools.AsyncTask.Yield();
            }
#endif
            if (!fmaacEncoder.Ready) { fmaacEncoder.Close(); fmaacEncoder = null; return; }

            if (inputAudioPCM32Float.Length > 0)
            {
                outputBufferPCM32Float.AddRange(inputAudioPCM32Float);

                int _realPacketPCM32Count = FMAACCore.GetFrameSize((int)OutputSampleRate) * (int)OutputChannels;
                int _maxPacketPCM32Count = _realPacketPCM32Count;
                int _thresholdPacketPCM32Count = _maxPacketPCM32Count * (Mathf.CeilToInt((float)_realPacketPCM32Count / (float)_maxPacketPCM32Count));

                int _frameCount = Mathf.FloorToInt(outputBufferPCM32Float.Count / _thresholdPacketPCM32Count);
                if (_frameCount > 0)
                {
                    byte[] _frameBytes = new byte[_maxPacketPCM32Count * sizeof(float) * _frameCount];
                    Buffer.BlockCopy(outputBufferPCM32Float.GetRange(0, _frameCount * _thresholdPacketPCM32Count).ToArray(), 0, _frameBytes, 0, _frameBytes.Length);
                    fmaacEncoder.Encode(_frameBytes, _frameCount, 32, combineMultipleOpusFrames, (AsyncMode == FMMediaAsyncMode.Asynchronous));
                    outputBufferPCM32Float.RemoveRange(0, _frameCount * _thresholdPacketPCM32Count);
                }
            }
            await FMCoreTools.AsyncTask.Yield();
        }
#endif
        private void callback_encoded(byte[] encodedData)
        {
            if (encodedData == null) return;
            if (OutputFormat.ToString().Contains("FM"))
            {
                byte[] _samplerateByte = BitConverter.GetBytes((int)OutputSampleRate);
                byte[] _channelsByte = BitConverter.GetBytes((int)OutputChannels);

                dataByte = new byte[encodedData.Length + _samplerateByte.Length + _channelsByte.Length];
                Buffer.BlockCopy(_samplerateByte, 0, dataByte, 0, _samplerateByte.Length);
                Buffer.BlockCopy(_channelsByte, 0, dataByte, 4, _channelsByte.Length);
                Buffer.BlockCopy(encodedData, 0, dataByte, 8, encodedData.Length);

                //Debug.Log("FMFM output working | " + encodedOpus.Length);
                CombinePacket(dataByte);
            }
            else
            {
                CombinePacket(encodedData);
            }
        }

        private void FMOPUSClose() { if (fmopusEncoder != null) { fmopusEncoder.Close(); fmopusEncoder = null; } }
        #endregion
        public FMMediaAsyncMode AsyncMode = FMMediaAsyncMode.Asynchronous;
        public FMMediaAudioFormat OutputFormat = FMMediaAudioFormat.FMPCM16;
        public bool OutputAsChunks = true;
        public UnityEventByteArray OnDataByteReadyEvent = new UnityEventByteArray();
        public UnityEventByteArray OnRawPCM16ReadyEvent = new UnityEventByteArray();
        public UnityEventByteArray OnRawOPUS16ReadyEvent = new UnityEventByteArray();
        public UnityEventByteArray OnRawAACReadyEvent = new UnityEventByteArray();


        private ConcurrentQueue<byte[]> AppendQueueSendByteFMData = new ConcurrentQueue<byte[]>();
        private ConcurrentQueue<byte[]> AppendQueueSendBytePCM16 = new ConcurrentQueue<byte[]>();
        private ConcurrentQueue<byte[]> AppendQueueSendByteOPUS16 = new ConcurrentQueue<byte[]>();
        private ConcurrentQueue<byte[]> AppendQueueSendByteAAC = new ConcurrentQueue<byte[]>();
        private void ClearAppendQueue()
        {
            AppendQueueSendByteFMData.Clear();
            AppendQueueSendBytePCM16.Clear();
            AppendQueueSendByteOPUS16.Clear();
            AppendQueueSendByteAAC.Clear();
        }


        //[Header("[Capture In-Game Sound]")]
        public bool StreamGameSound = true;
        public FMMediaAudioSampleRate OutputSampleRate = FMMediaAudioSampleRate.SampleRate16000Hz;
        public FMMediaAudioChannels OutputChannels = FMMediaAudioChannels.MonoChannel;


        //----------------------------------------------
        private ConcurrentQueue<float> AudioFloats = new ConcurrentQueue<float>();
        public MicDeviceMode DeviceMode = MicDeviceMode.Default;
        public string TargetDeviceName = "MacBook Pro FMMicrophone";

#if !UNITY_WEBGL || UNITY_EDITOR
        private FMMediaAudioSampleRate MicSampleRate = FMMediaAudioSampleRate.SampleRate16000Hz;
        private FMMediaAudioChannels MicChannels = FMMediaAudioChannels.MonoChannel;
        private AudioSource AudioMic;
        private float?[] referenceLastSamplePCM = null;  // Store the last sample from the previous chunk

        private string CurrentDeviceName = null;

        private int CurrentAudioTimeSample = 0;
        private int LastAudioTimeSample = 0;
#endif
        [TextArea]
        public string DetectedDevices;
        //----------------------------------------------

        [Range(1f, 60f)]
        public float StreamFPS = 20f;
        private float interval = 0.05f;
        public FMZipProcessMode GZipMode = FMZipProcessMode.None;

        //[Header("Pair Encoder & Decoder")]
        [Range(1000, UInt16.MaxValue)] public UInt16 label = 2001;
        private UInt16 dataID = 0;
        private UInt16 maxID = 1024;
        private int maximumChunkSize = Int32.MaxValue - 1024;
        public int OutputChunkSize = 1436;//8096; //32768
        public int GetChunkSize() { return OutputAsChunks ? OutputChunkSize : maximumChunkSize; }

        private float next = 0f;
        private bool stop = false;
        private byte[] dataByte;
        private byte[] dataByteTemp;

        public int dataLength;

#if !UNITY_WEBGL || UNITY_EDITOR

        // Use this for initialization
        private void Start() { StartAll(); }

        private int GetClosestSampleRate(int sourceSampleRate)
        {
            // Define the allowed sample rates
            int[] allowedRates = { 8000, 12000, 16000, 24000, 48000 };

            // Find the closest rate using LINQ
            int closestRate = allowedRates.OrderBy(rate => Math.Abs(rate - sourceSampleRate)).First();

            return closestRate;
        }

        private async void CaptureMicAsync()
        {
            if (AudioMic == null) AudioMic = GetComponent<AudioSource>();
            if (AudioMic == null) AudioMic = gameObject.AddComponent<AudioSource>();

            //Check Target Device
            DetectedDevices = "";
            string[] MicNames = FMMicrophone.devices;
            foreach (string _name in MicNames) DetectedDevices += _name + "\n";
            if (DeviceMode == MicDeviceMode.TargetDevice)
            {
                bool IsCorrectName = false;
                for (int i = 0; i < MicNames.Length; i++)
                {
                    if (MicNames[i] == TargetDeviceName)
                    {
                        IsCorrectName = true;
                        break;
                    }
                }
                if (!IsCorrectName) TargetDeviceName = null;
            }
            //Check Target Device

            CurrentDeviceName = DeviceMode == MicDeviceMode.Default ? MicNames[0] : TargetDeviceName;
            AudioMic.clip = FMMicrophone.Start(CurrentDeviceName, true, 1, (int)OutputSampleRate);
            AudioMic.loop = true;
            while (FMMicrophone.GetPosition(CurrentDeviceName) <= 0) await FMCoreTools.AsyncTask.Yield();
            Debug.Log(CurrentDeviceName + " Start Mic(pos): " + FMMicrophone.GetPosition(CurrentDeviceName));
            AudioMic.Play();

            AudioMic.volume = 0f;

            MicSampleRate = FMMediaCore.GetClosestFMMediaAudioSampleRate(AudioMic.clip.frequency);
            MicChannels = (FMMediaAudioChannels)AudioMic.clip.channels;
            if ((int)OutputSampleRate > (int)MicSampleRate) OutputSampleRate = MicSampleRate;
            if ((int)OutputChannels > (int)MicChannels) OutputChannels = MicChannels;

            while (!stoppedOrCancelled())
            {
                AddMicData();
                await FMCoreTools.AsyncTask.Delay(1);
                await FMCoreTools.AsyncTask.Yield();
            }
        }

        private void AddMicData()
        {
            LastAudioTimeSample = CurrentAudioTimeSample;
            CurrentAudioTimeSample = FMMicrophone.GetPosition(CurrentDeviceName);

            if (CurrentAudioTimeSample != LastAudioTimeSample)
            {
                float[] samples = new float[AudioMic.clip.samples];
                AudioMic.clip.GetData(samples, 0);

                if (CurrentAudioTimeSample > LastAudioTimeSample)
                {
                    for (int i = LastAudioTimeSample; i < CurrentAudioTimeSample; i++) AudioFloats.Enqueue(samples[i]);
                }
                else if (CurrentAudioTimeSample < LastAudioTimeSample)
                {
                    for (int i = LastAudioTimeSample; i < samples.Length; i++) AudioFloats.Enqueue(samples[i]);
                    for (int i = 0; i < CurrentAudioTimeSample; i++) AudioFloats.Enqueue(samples[i]);
                }
            }
        }

#else

#endif
        private void OnEnable() { StartAll(); }
        private void OnDisable() { StopAll(); }
        private void OnApplicationQuit() { StopAll(); }
        private void OnDestroy() { StopAll(); }

        private CancellationTokenSource cancellationTokenSource_global;
        private bool stoppedOrCancelled() { return stop || cancellationTokenSource_global.IsCancellationRequested; }
        private void InitAsyncTokenSource() { cancellationTokenSource_global = new CancellationTokenSource(); }
        private void StopAllAsync()
        {
            if (cancellationTokenSource_global != null)
            {
                if (!cancellationTokenSource_global.IsCancellationRequested) cancellationTokenSource_global.Cancel();
            }
        }

        public void OnReceivedRawPCMData(float[] floatArray)
        {
            foreach (float _float in floatArray) AudioFloats.Enqueue(_float);
        }
#if !UNITY_WEBGL || UNITY_EDITOR
#else
        private int webMicID = -1;
#endif
        private bool initialised = false;
        private void StartAll()
        {
            if (initialised) return;
            initialised = true;

            stop = false;
            InitAsyncTokenSource();

#if !UNITY_WEBGL || UNITY_EDITOR
            CaptureMicAsync();
#else
            webMicID = FMMicrophone.StartFMMicrophoneWebGL(OutputFormat, (int)OutputSampleRate, (int)OutputChannels, OnReceivedRawPCMData);
#endif

            SenderAsync();
        }

        private void StopAll()
        {
            initialised = false;
            stop = true;
            StopAllAsync();

            FMOPUSClose();

#if !UNITY_WEBGL || UNITY_EDITOR
            if (AudioMic != null)
            {
                AudioMic.Stop();
                FMMicrophone.End(CurrentDeviceName);
            }
#else
            FMMicrophone.StopWebGL(webMicID);
#endif
            ClearAppendQueue();
        }

        private async void InvokeEventsCheckerAsync()
        {
            while (!stoppedOrCancelled())
            {
                //await FMCoreTools.AsyncTask.Delay(1);
                //await FMCoreTools.AsyncTask.Yield();
                //while (AppendQueueSendByteFMPCM16.Count > 0) OnDataByteReadyEvent.Invoke(AppendQueueSendByteFMPCM16.Dequeue());
                //while (AppendQueueSendBytePCM16.Count > 0) OnRawPCM16ReadyEvent.Invoke(AppendQueueSendBytePCM16.Dequeue());
                //while (AppendQueueSendByteFMOPUS16.Count > 0) OnDataByteReadyEvent.Invoke(AppendQueueSendByteFMOPUS16.Dequeue());
                //while (AppendQueueSendByteOPUS16.Count > 0) OnRawOPUS16ReadyEvent.Invoke(AppendQueueSendByteOPUS16.Dequeue());

                bool _foundUpdates = false;
                while (AppendQueueSendByteFMData.TryDequeue(out byte[] _result))
                {
                    if (_result != null) OnDataByteReadyEvent.Invoke(_result);
                    _foundUpdates = true;
                }
                while (AppendQueueSendBytePCM16.TryDequeue(out byte[] _result))
                {
                    if (_result != null) OnRawPCM16ReadyEvent.Invoke(_result);
                    _foundUpdates = true;
                }
                while (AppendQueueSendByteOPUS16.TryDequeue(out byte[] _result))
                {
                    if (_result != null) OnRawOPUS16ReadyEvent.Invoke(_result);
                    _foundUpdates = true;
                }
                while (AppendQueueSendByteAAC.TryDequeue(out byte[] _result))
                {
                    if (_result != null) OnRawAACReadyEvent.Invoke(_result);
                    _foundUpdates = true;
                }

                await FMCoreTools.AsyncTask.Delay(1);
                if (_foundUpdates) await FMCoreTools.AsyncTask.Yield();
            }
        }

        private async void CombinePacket(byte[] inputData)
        {
            if (OutputFormat == FMMediaAudioFormat.OPUS16)
            {
                AppendQueueSendByteOPUS16.Enqueue(inputData);
                dataLength = inputData.Length;
                return;
            }
#if FMMEDIA_ADDON
            else if (OutputFormat == FMMediaAudioFormat.AAC)
            {
                AppendQueueSendByteAAC.Enqueue(inputData);
                dataLength = inputData.Length;
                return;
            }
#endif

            bool _autoSkipGZip = inputData.Length < 1024 || GZipMode == FMZipProcessMode.None || OutputFormat == FMMediaAudioFormat.PCM16 || OutputFormat == FMMediaAudioFormat.OPUS16;
            dataByteTemp = _autoSkipGZip ? inputData.ToArray() : await FMZipHelper.FMZippedByteAsync(inputData, FMZipCompressionLevel.Z_BEST_COMPRESSION, GZipMode, cancellationTokenSource_global.Token);
            //==================getting byte data==================
            int _length = dataByteTemp.Length;
            dataLength = _length;

            int _offset = 0;
            byte[] _meta_label = BitConverter.GetBytes(label);
            byte[] _meta_id = BitConverter.GetBytes(dataID);
            byte[] _meta_length = BitConverter.GetBytes(_length);

            int _metaByteLength = 14;
            int _chunkSize = GetChunkSize();
            if (OutputFormat.ToString().Contains("FM")) _chunkSize -= _metaByteLength;
            int _chunkCount = Mathf.CeilToInt((float)_length / (float)_chunkSize);
            for (int i = 1; i <= _chunkCount; i++)
            {
                int dataByteLength = (i == _chunkCount) ? (_length % _chunkSize) : (_chunkSize);
                if (OutputFormat.ToString().Contains("FM"))
                {
                    byte[] _meta_offset = BitConverter.GetBytes(_offset);
                    byte[] SendByte = new byte[dataByteLength + _metaByteLength];

                    Buffer.BlockCopy(_meta_label, 0, SendByte, 0, 2);
                    Buffer.BlockCopy(_meta_id, 0, SendByte, 2, 2);
                    Buffer.BlockCopy(_meta_length, 0, SendByte, 4, 4);
                    Buffer.BlockCopy(_meta_offset, 0, SendByte, 8, 4);
                    SendByte[12] = (byte)(_autoSkipGZip ? 0 : 1);
                    SendByte[13] = (byte)OutputFormat;

                    Buffer.BlockCopy(dataByteTemp, _offset, SendByte, 14, dataByteLength);
                    AppendQueueSendByteFMData.Enqueue(SendByte);
                }
                else
                {
                    if (OutputFormat == FMMediaAudioFormat.PCM16)
                    {
                        byte[] SendByte = new byte[dataByteLength];
                        Buffer.BlockCopy(dataByteTemp, _offset, SendByte, 0, dataByteLength);
                        if (!BitConverter.IsLittleEndian) Array.Reverse(SendByte);

                        if (OutputFormat == FMMediaAudioFormat.PCM16) { AppendQueueSendBytePCM16.Enqueue(SendByte); }
                    }
                }

                _offset += _chunkSize;
            }

            dataID++;
            if (dataID > maxID) dataID = 0;
        }
        private async void SenderAsync()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            GZipMode = FMZipProcessMode.None;//WebGL doesn't support GZip
#endif
            InvokeEventsCheckerAsync();
            await FMCoreTools.AsyncTask.Delay(1);
            await FMCoreTools.AsyncTask.Yield(); //just skip one frame, in case that you want to change audio read mode

            while (!stoppedOrCancelled())
            {
                if (Time.realtimeSinceStartup > next)
                {
                    interval = 1f / StreamFPS;
                    next = Time.realtimeSinceStartup + interval;

                    while (!stoppedOrCancelled() && AudioFloats.IsEmpty)
                    {
                        await FMCoreTools.AsyncTask.Delay(1);
                        await FMCoreTools.AsyncTask.Yield();
                    }

                    //==================getting byte data==================
                    byte[] _samplerateByte = BitConverter.GetBytes((int)OutputSampleRate);
                    byte[] _channelsByte = BitConverter.GetBytes((int)OutputChannels);

                    float[] _tempAudioFloats = AudioFloats.ToArray();
#if UNITY_WEBGL && !UNITY_EDITOR
#else
                    _tempAudioFloats = FMCoreTools.PCM32Downsample(_tempAudioFloats, (int)MicSampleRate, (int)MicChannels, (int)OutputSampleRate, (int)OutputChannels, ref referenceLastSamplePCM);
#endif
                    AudioFloats = new ConcurrentQueue<float>();

                    int _pcm16ByteCount = _tempAudioFloats.Length * sizeof(Int16);//16bit -> 2 bytes
                    switch (OutputFormat)
                    {
                        case FMMediaAudioFormat.FMPCM16:
                            dataByte = new byte[_pcm16ByteCount + _samplerateByte.Length + _channelsByte.Length];
                            Buffer.BlockCopy(_samplerateByte, 0, dataByte, 0, _samplerateByte.Length);
                            Buffer.BlockCopy(_channelsByte, 0, dataByte, 4, _channelsByte.Length);
                            Buffer.BlockCopy(FMCoreTools.NormalizeFloatArrayToPCM16(_tempAudioFloats), 0, dataByte, 8, _pcm16ByteCount);

                            CombinePacket(dataByte);
                            break;
                        case FMMediaAudioFormat.PCM16:
                            dataByte = new byte[_pcm16ByteCount];
                            Buffer.BlockCopy(FMCoreTools.NormalizeFloatArrayToPCM16(_tempAudioFloats), 0, dataByte, 0, _pcm16ByteCount);

                            CombinePacket(dataByte);
                            break;
                        case FMMediaAudioFormat.FMOPUS16:
                            EncodeOPUSAllAsync(_tempAudioFloats, true);
                            break;
                        case FMMediaAudioFormat.OPUS16:
                            EncodeOPUSAllAsync(_tempAudioFloats, false);
                            break;
#if FMMEDIA_ADDON
                        case FMMediaAudioFormat.FMAAC:
                            EncodeAACAllAsync(_tempAudioFloats, true);
                            break;
                        case FMMediaAudioFormat.AAC:
                            EncodeAACAllAsync(_tempAudioFloats, false);
                            break;
#endif
                        //case FMMediaAudioFormat.FMALAC:
                        //    EncodeALACAllAsync(_tempAudioFloats, true);
                        //    break;
                    }
                }
                await FMCoreTools.AsyncTask.Delay(1);
                await FMCoreTools.AsyncTask.Yield();
            }
        }
    }
}
