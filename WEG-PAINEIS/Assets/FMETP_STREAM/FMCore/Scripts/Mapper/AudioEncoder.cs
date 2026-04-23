using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FMSolution.FMZip;
using FMSolution.FMMedia;

namespace FMSolution.FMETP
{
    [AddComponentMenu("FMETP/Mapper/AudioEncoder")]
    public class AudioEncoder : MonoBehaviour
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
#if FMMEDIA_ADDON
        private FMAACCore.FMAACEncoder fmaacEncoder;
        public byte[] GetMagicCookie()
        {
            if (OutputFormat == FMMediaAudioFormat.AAC || OutputFormat == FMMediaAudioFormat.FMAAC)
            {
                if (fmaacEncoder != null)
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

                    AppendQueueSendBytePCM.Enqueue(_frameBytes);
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

        //----------------------------------------------
        private AudioListener[] AudioListenerObject;
        private bool isReadingOrEncodingAudioBuffer = false;
        private ConcurrentQueue<float> AudioFloats = new ConcurrentQueue<float>();
        private float?[] referenceLastSamplePCM = null;  // Store the last sample from the previous chunk

        //[Header("[Capture In-Game Sound]")]
        public bool StreamGameSound = true;
        public int SystemSampleRate = 48000;
        [Range(1, 8)]
        public int SystemChannels = 2;

        [Tooltip("Mute the local audio playback when the In-Game audio is streaming")]
        public bool MuteLocalAudioPlayback = false;
        public FMAudioReadMethod AudioReadMode = FMAudioReadMethod.OnAudioFilterRead;
        //----------------------------------------------

        [Range(1f, 60f)]
        public float StreamFPS = 20f;
        private float interval = 0.05f;

        public FMMediaAsyncMode AsyncMode = FMMediaAsyncMode.Asynchronous;
        public FMZipProcessMode GZipMode = FMZipProcessMode.HighPerformance;

        public FMMediaAudioFormat OutputFormat = FMMediaAudioFormat.FMOPUS16;
        public bool OutputAsChunks = true;
        public UnityEventByteArray OnDataByteReadyEvent = new UnityEventByteArray();
        public UnityEventByteArray OnRawPCM16ReadyEvent = new UnityEventByteArray();
        public UnityEventByteArray OnRawOPUS16ReadyEvent = new UnityEventByteArray();
        public UnityEventByteArray OnRawAACReadyEvent = new UnityEventByteArray();


        public UnityEventByteArray OnRawPCMReadyEvent = new UnityEventByteArray();
        private ConcurrentQueue<byte[]> AppendQueueSendBytePCM = new ConcurrentQueue<byte[]>();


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

        //[Header("Pair Encoder & Decoder")]
        [Range(1000, UInt16.MaxValue)] public UInt16 label = 2001;
        private UInt16 dataID = 0;
        private UInt16 maxID = 1024;
        private int maximumChunkSize = Int32.MaxValue - 1024;
        public int OutputChunkSize = 1436; //32768;
        public int GetChunkSize() { return OutputAsChunks ? OutputChunkSize : maximumChunkSize; }
        private float next = 0f;
        private bool stop = false;
        private byte[] dataByte;
        private byte[] dataByteTemp;

        public int dataLength;

        // Use this for initialization
        private void Start()
        {
            Application.runInBackground = true;

            SystemSampleRate = AudioSettings.GetConfiguration().sampleRate;

            if (GetComponent<AudioListener>() == null) this.gameObject.AddComponent<AudioListener>();
            AudioListenerObject = FindObjectsOfType<AudioListener>();
            for (int i = 0; i < AudioListenerObject.Length; i++)
            {
                if (AudioListenerObject[i] != null) AudioListenerObject[i].enabled = (AudioListenerObject[i].gameObject == this.gameObject);
            }

            StartAll();
        }

        public FMMediaAudioSampleRate OutputSampleRate = FMMediaAudioSampleRate.SampleRate24000Hz;
        public FMMediaAudioChannels OutputChannels = FMMediaAudioChannels.MonoChannel;
        public bool MatchSystemSampleRate = true;
        public FMMediaAudioSampleRate TargetSampleRate = FMMediaAudioSampleRate.SampleRate24000Hz;

        private long _readCount = 0;
        public int ReadCount
        {
            get { return Convert.ToInt32(Interlocked.Read(ref _readCount)); }
            set { Interlocked.Exchange(ref _readCount, (long)value); }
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

                //debug
                while (AppendQueueSendBytePCM.TryDequeue(out byte[] _result))
                {
                    if (_result != null) OnRawPCMReadyEvent.Invoke(_result);
                    _foundUpdates = true;
                }

                await FMCoreTools.AsyncTask.Delay(1);
                if (_foundUpdates) await FMCoreTools.AsyncTask.Yield();
            }
        }

        private bool isPlaying = false;
        private void Awake()
        {
            isPlaying = true;
        }
        private void OnAudioFilterRead(float[] data, int channels)
        {
            if (!isPlaying) return; //fixed the bug for Unity Editor linux... which trigger this function when not playing..

            OutputSampleRate = MatchSystemSampleRate ? FMMediaCore.GetClosestFMMediaAudioSampleRate(SystemSampleRate) : TargetSampleRate;
            SystemChannels = channels;
            if ((int)OutputChannels > SystemChannels) OutputChannels = (FMMediaAudioChannels)SystemChannels;

            if (StreamGameSound && !stoppedOrCancelled())
            {
                if (AudioReadMode == FMAudioReadMethod.OnAudioFilterRead)
                {
                    ReadCount = 0;
                    int _targetChannels = (int)OutputChannels;
                    int _audioDataLength = data.Length;
                    for (int i = 0; i < _audioDataLength; i += channels)
                    {
                        for (int j = 0; j < _targetChannels; j++)
                        {
                            AudioFloats.Enqueue(data[i+j]);
                        }
                    }
                    if (MuteLocalAudioPlayback) Array.Copy(new float[_audioDataLength], data, _audioDataLength);
                }
                else if (AudioReadMode == FMAudioReadMethod.AudioListenerGetOutputData)
                {
                    ReadCount += data.Length / channels;
                }
            }
        }

        private async void EncodeAudioBufferAsync()
        {
            while (!stoppedOrCancelled())
            {
                if (AudioReadMode == FMAudioReadMethod.OnAudioFilterRead) { }
                else if (AudioReadMode == FMAudioReadMethod.AudioListenerGetOutputData)
                {
                    //Read audio buffer from AudioListener.GetOutputData() directly and Encode Bytes in the main thread
                    if (ReadCount > 0)
                    {
                        int _readCount = ReadCount;
                        ReadCount = 0;

                        if (!StreamGameSound) _readCount = 0; //skip data if not streaming
                        if (_readCount > SystemSampleRate) _readCount = SystemSampleRate; //skip overloaded buffer...
                        if (_readCount > 0)
                        {
                            isReadingOrEncodingAudioBuffer = true;
                            List<float[]> data = new List<float[]>();
                            for (int i = 0; i < (int)OutputChannels; i++)
                            {
                                data.Add(new float[_readCount]);
                                AudioListener.GetOutputData(data[i], i);
                            }

                            for (int i = 0; i < _readCount; i++)
                            {
                                for (int targetChannel = 0; targetChannel < (int)OutputChannels; targetChannel++)
                                {
                                    AudioFloats.Enqueue(data[targetChannel][i]);
                                }
                            }
                            isReadingOrEncodingAudioBuffer = false;
                        }
                    }
                }

                await FMCoreTools.AsyncTask.Yield();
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

            EncodeAudioBufferAsync();
            while (!stoppedOrCancelled())
            {
                if (Time.realtimeSinceStartup > next)
                {
                    interval = 1f / StreamFPS;
                    next = Time.realtimeSinceStartup + interval;

                    while (!stoppedOrCancelled() && (isReadingOrEncodingAudioBuffer || AudioFloats.IsEmpty))
                    {
                        await FMCoreTools.AsyncTask.Delay(1);
                        await FMCoreTools.AsyncTask.Yield();
                    }

                    //==================getting byte data==================
                    byte[] _samplerateByte = BitConverter.GetBytes((int)OutputSampleRate);
                    byte[] _channelsByte = BitConverter.GetBytes((int)OutputChannels);

                    float[] _tempAudioFloats = FMCoreTools.PCM32Downsample(AudioFloats.ToArray(), SystemSampleRate, (int)OutputChannels, (int)OutputSampleRate, (int)OutputChannels, ref referenceLastSamplePCM);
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
                    }

                }
                await FMCoreTools.AsyncTask.Delay(1);
                await FMCoreTools.AsyncTask.Yield();
            }
        }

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

        private bool initialised = false;
        private void StartAll()
        {
            if (initialised) return;
            initialised = true;

            stop = false;
            InitAsyncTokenSource();

            //if (OutputFormat == FMMediaAudioFormat.FMOPUS16 || OutputFormat == FMMediaAudioFormat.OPUS16) FMOPUSOpen(OutputSampleRate, OutputChannels);
            SenderAsync();

            if (AudioListenerObject != null)
            {
                for (int i = 0; i < AudioListenerObject.Length; i++)
                {
                    if (AudioListenerObject[i] != null) AudioListenerObject[i].enabled = (AudioListenerObject[i].gameObject == this.gameObject);
                }
            }
        }
        private void StopAll()
        {
            initialised = false;
            stop = true;
            StopAllAsync();

            FMOPUSClose();

            ClearAppendQueue();

            //reset listener
            if (AudioListenerObject != null)
            {
                for (int i = 0; i < AudioListenerObject.Length; i++)
                {
                    if (AudioListenerObject[i] != null) AudioListenerObject[i].enabled = (AudioListenerObject[i].gameObject != this.gameObject);
                }
            }
        }
    }
}