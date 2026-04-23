using System.Collections;
using UnityEngine;
using System;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using Unity.Collections;
using FMSolution.FMZip;
using FMSolution.FMMedia;
using System.Collections.Concurrent;
using UnityEngine.UI;

namespace FMSolution.FMETP
{
    [Serializable]
    public enum FMTextureType { Texture2D, RenderTexture, WebcamTexture }
    [AddComponentMenu("FMETP/Mapper/TextureEncoder")]
    public class TextureEncoder : MonoBehaviour
    {
        public bool ShowLog = true;
        private void DebugLog(string inputString)
        {
            if (ShowLog) Debug.Log(inputString);
        }

        #region EditorProps
        public bool EditorShowMode = true;
        public bool EditorShowSettings = true;
        public bool EditorShowNetworking = true;
        public bool EditorShowEncoded = true;
        public bool EditorShowPairing = true;
        public bool EditorShowPreview = false;
        #endregion

        public bool CropFlipX = false;
        public bool CropFlipY = false;
        [Range(0.001f, 1f)] public float CropRangeX = 1f;
        [Range(0.001f, 1f)] public float CropRangeY = 1f;
        [Range(-0.5f, 0.5f)] public float CropOffsetX = 0f;
        [Range(-0.5f, 0.5f)] public float CropOffsetY = 0f;

        public FMTextureType TextureType = FMTextureType.Texture2D;
        public Texture StreamTexture;
        //public RenderTexture StreamRenderTexture;

#if !FM_WEBCAM_DISABLED || POLYSPATIAL_ENABLE_WEBCAM
        public WebCamTexture StreamWebCamTexture;
        public RenderTexture StreamWebCamRenderTexture;
        public WebCamTexture SetStreamWebCamTexture { set { StreamWebCamTexture = value; } }
#endif

        //[Range(0.05f, 1f)]
        //public float ResolutionScaling = 0.5f;
        public FMMediaFramePreviewType PreviewType = FMMediaFramePreviewType.None;
        public RawImage PreviewRawImage;
        public MeshRenderer PreviewMeshRenderer;
        public Texture GetStreamTexture()
        {
            return StreamTexture;
//            if (TextureType == FMTextureType.Texture2D) return StreamTexture;
//#if !FM_WEBCAM_DISABLED || POLYSPATIAL_ENABLE_WEBCAM
//            if (TextureType == FMTextureType.WebcamTexture) return StreamWebCamTexture;
//#endif
//            return StreamRenderTexture;
        }
        public Texture GetPreviewTexture()
        {
            return StreamTexture;
//            if (TextureType == FMTextureType.Texture2D) return StreamTexture;
//#if !FM_WEBCAM_DISABLED || POLYSPATIAL_ENABLE_WEBCAM
//            if (TextureType == FMTextureType.WebcamTexture) return StreamWebCamRenderTexture;
//#endif
//            return StreamRenderTexture;
        }

        public FMMediaAsyncMode AsyncMode = FMMediaAsyncMode.Asynchronous;
        public bool TryHardwareAcceleration = false;
        public FMMediaCompressionMode CompressionMode = FMMediaCompressionMode.OptimizeForLatency;
        public FMMediaMotionEstimationLevel MotionEstimationLevel = FMMediaMotionEstimationLevel.Balanced;
        public FMMediaEncodingPassCount MediaEncodingPass = FMMediaEncodingPassCount.SinglePass;
        public FMMediaThreadCount MediaThreadCount = FMMediaThreadCount.Dual;
        [Range(1, 300)] public int MaxKeyframeInterval = 30;
        public FMZipProcessMode GZipMode = FMZipProcessMode.None;

        [Range(10, 100)]
        public int Quality = 40;
        public FMYUVCore.FMChromaSubsampling ChromaSubsampling = FMYUVCore.FMChromaSubsampling.Subsampling420;

        [Range(0f, 60f)]
        public float StreamFPS = 20f;
        private float interval = 0.05f;

        public bool ignoreSimilarTexture = true;
        private int lastRawDataByte = 0;
        [Tooltip("Compare previous image data size(byte)")]
        public int similarByteSizeThreshold = 8;

        private bool EncodingTexture = false;

        //experimental feature: check if your GPU supports AsyncReadback
        private bool supportsAsyncGPUReadback = false;
        public FMMediaAsyncGPUReadybackMode AsyncGPUReadbackMode = FMMediaAsyncGPUReadybackMode.Enabled;
        public bool SupportsAsyncGPUReadback { get { return supportsAsyncGPUReadback; } }

        public FMMediaFrameFormat OutputFormat = FMMediaFrameFormat.FMVPX;
        public FMMediaVPXVersion VPXVersion = FMMediaVPXVersion.VP8;
        public bool OutputAsChunks = true;
        public UnityEventByteArray OnDataByteReadyEvent = new UnityEventByteArray();
        public UnityEventByteArray OnRawMJPEGReadyEvent = new UnityEventByteArray();
        public UnityEventByteArray OnRawYUVReadyEvent = new UnityEventByteArray();
        public UnityEventByteArray OnRawRGB24ReadyEvent = new UnityEventByteArray();
        public UnityEventByteArray OnRawVPXReadyEvent = new UnityEventByteArray();
        public UnityEventByteArray OnRawAV1ReadyEvent = new UnityEventByteArray();
        public UnityEventByteArray OnRawAVCReadyEvent = new UnityEventByteArray();

        //[Header("Pair Encoder & Decoder")]
        [Range(1000, UInt16.MaxValue)] public UInt16 label = 1001;
        private UInt16 dataID = 0;
        private UInt16 maxID = 1024;
        private int maximumChunkSize = Int32.MaxValue - 1024;
        public int OutputChunkSize = 1436;//8096; //32768
        public int GetChunkSize() { return OutputAsChunks ? OutputChunkSize : maximumChunkSize; }
        private float next = 0f;
        private bool stop = false;
        private byte[] dataByte;
        private byte[] dataByteTemp;
        private ConcurrentQueue<byte[]> AppendQueueSendByteFMMJPEG = new ConcurrentQueue<byte[]>();
        private ConcurrentQueue<byte[]> AppendQueueSendByteFMVPX = new ConcurrentQueue<byte[]>();
        private ConcurrentQueue<byte[]> AppendQueueSendByteFMAV1 = new ConcurrentQueue<byte[]>();
        private ConcurrentQueue<byte[]> AppendQueueSendByteFMAVC = new ConcurrentQueue<byte[]>();

        private ConcurrentQueue<byte[]> AppendQueueSendByteMJPEG = new ConcurrentQueue<byte[]>();
        private ConcurrentQueue<byte[]> AppendQueueSendByteVPX = new ConcurrentQueue<byte[]>();
        private ConcurrentQueue<byte[]> AppendQueueSendByteAV1 = new ConcurrentQueue<byte[]>();
        private ConcurrentQueue<byte[]> AppendQueueSendByteAVC = new ConcurrentQueue<byte[]>();

        private void ClearAppendQueue()
        {
            AppendQueueSendByteFMMJPEG.Clear();
            AppendQueueSendByteFMVPX.Clear();
            AppendQueueSendByteFMAV1.Clear();
            AppendQueueSendByteFMAVC.Clear();

            AppendQueueSendByteMJPEG.Clear();
            AppendQueueSendByteVPX.Clear();
            AppendQueueSendByteAV1.Clear();
            AppendQueueSendByteAVC.Clear();
        }

        public int dataLength;

        //texture settings
        private byte[] RawTextureData = new byte[0];
        public Vector2 Resolution = new Vector2(1280, 720);
        private int streamWidth = 8;
        private int streamHeight = 8;
        public int GetStreamWidth() { return streamWidth; }
        public int GetStreamHeight() { return streamHeight; }
        private void CheckStreamResolution()
        {
            FMMediaCore.MatchPadSize(ref Resolution);
            streamWidth = Mathf.FloorToInt(Resolution.x);
            streamHeight = Mathf.FloorToInt(Resolution.y);
        }


        private void Start()
        {
            Application.runInBackground = true;

#if UNITY_2018_2_OR_NEWER
            supportsAsyncGPUReadback = SystemInfo.supportsAsyncGPUReadback;
#else
            supportsAsyncGPUReadback = false;
#endif

            StartAll();
        }


#if !FM_WEBCAM_DISABLED || POLYSPATIAL_ENABLE_WEBCAM
        public void Action_StreamWebcamTexture(WebCamTexture inputWebcamTexture)
        {
            if (inputWebcamTexture == null) return;
            TextureType = FMTextureType.WebcamTexture;
            Action_StreamTexture(inputWebcamTexture);
        }
#endif

        public void Action_StreamTexture2D(Texture2D inputTexture2D)
        {
            if (inputTexture2D == null) return;

            StreamTexture = inputTexture2D;
            TextureType = FMTextureType.Texture2D;
            Action_StreamTexture(inputTexture2D);
        }
        public void Action_StreamRenderTexture(RenderTexture inputRenderTexture)
        {
            if (inputRenderTexture == null) return;

            StreamTexture = inputRenderTexture;
            TextureType = FMTextureType.RenderTexture;
            Action_StreamTexture(inputRenderTexture);
        }
        public void Action_StreamTexture(Texture inputTexture)
        {
            StreamTexture = inputTexture;
            ProcessCapturedTexture(inputTexture);
        }

        private FMYUVCore.FMYUVEncoder fmyuvEncoder = new FMYUVCore.FMYUVEncoder();
        private void ProcessCapturedTexture(Texture inputTexture)
        {
            if (stoppedOrCancelled())
            {
                EncodingTexture = false;
                return;
            }

            FMYUVCore.FMYUVLayout _YUVLayout = FMYUVCore.FMYUVLayout.Planar;
//#if UNITY_ANDROID && !UNITY_EDITOR
//            if (OutputFormat == FMMediaFrameFormat.YUV) _YUVLayout = FMYUVCore.FMYUVLayout.SemiPlanar;
//#endif
            streamWidth = inputTexture.width;
            streamHeight = inputTexture.height;

            if (fmyuvEncoder == null) fmyuvEncoder = new FMYUVCore.FMYUVEncoder();
            CheckStreamResolution();
            fmyuvEncoder.CropSize(CropFlipX, CropFlipY, CropRangeX, CropRangeY, CropOffsetX, CropOffsetY);

            if (ChromaSubsampling != FMYUVCore.FMChromaSubsampling.Subsampling444) ChromaSubsampling = FMYUVCore.FMChromaSubsampling.Subsampling420;
            fmyuvEncoder.Encode(inputTexture, GetStreamWidth(), GetStreamHeight(), _YUVLayout, ChromaSubsampling,(supportsAsyncGPUReadback && AsyncGPUReadbackMode == FMMediaAsyncGPUReadybackMode.Enabled),
                0,
                (_data, _index) =>
                {
                    //if (_data == null) { EncodingTexture = false; }
                    //RawTextureData = _data; EncodeBytesAsync();

                    if (_data != null)
                    {
                        RawTextureData = _data;
                        EncodeBytesAsync();
                    }
                });
            //useFirstRenderTexture = !useFirstRenderTexture;
            //updateRenderTextureIndex();

            if (!fmyuvEncoder.EncodingTexture()) EncodingTexture = false;
        }

        private void RequestTextureUpdate()
        {
            if (!EncodingTexture)
            {
                //update it now
                EncodingTexture = true;

                switch (TextureType)
                {
                    case FMTextureType.Texture2D:
                        if (StreamTexture != null) Action_StreamTexture(StreamTexture);
                        break;
                    case FMTextureType.RenderTexture:
                        if (StreamTexture != null) Action_StreamTexture(StreamTexture);
                        break;
                    case FMTextureType.WebcamTexture:
#if !FM_WEBCAM_DISABLED || POLYSPATIAL_ENABLE_WEBCAM
                        if (StreamTexture != null) Action_StreamTexture(StreamTexture);
#endif
                        break;
                }
            }
        }


        private async void InvokeEventsCheckerAsync()
        {
            while (!stoppedOrCancelled())
            {
                bool _foundUpdates = false;
                while (AppendQueueSendByteFMMJPEG.TryDequeue(out byte[] _result))
                {
                    if (_result != null) OnDataByteReadyEvent.Invoke(_result);
                    _foundUpdates = true;
                }
                while (AppendQueueSendByteFMVPX.TryDequeue(out byte[] _result))
                {
                    if (_result != null) OnDataByteReadyEvent.Invoke(_result);
                    _foundUpdates = true;
                }
                while (AppendQueueSendByteFMAV1.TryDequeue(out byte[] _result))
                {
                    if (_result != null) OnDataByteReadyEvent.Invoke(_result);
                    _foundUpdates = true;
                }

                while (AppendQueueSendByteMJPEG.TryDequeue(out byte[] _result))
                {
                    if (_result != null) OnRawMJPEGReadyEvent.Invoke(_result);
                    _foundUpdates = true;
                }
                while (AppendQueueSendByteVPX.TryDequeue(out byte[] _result))
                {
                    if (_result != null) OnRawVPXReadyEvent.Invoke(_result);
                    _foundUpdates = true;
                }

                while (AppendQueueSendByteAV1.TryDequeue(out byte[] _result))
                {
                    if (_result != null) OnRawAV1ReadyEvent.Invoke(_result);
                    _foundUpdates = true;
                }

                while (AppendQueueSendByteFMAVC.TryDequeue(out byte[] _result))
                {
                    if (_result != null) OnDataByteReadyEvent.Invoke(_result);
                    _foundUpdates = true;
                }

                while (AppendQueueSendByteAVC.TryDequeue(out byte[] _result))
                {
                    if (_result != null) OnRawAVCReadyEvent.Invoke(_result);
                    _foundUpdates = true;
                }

                await FMCoreTools.AsyncTask.Delay(1);
                if (_foundUpdates) await FMCoreTools.AsyncTask.Yield();
            }
        }

        private async void SenderAsync()
        {
            InvokeEventsCheckerAsync();

            await FMCoreTools.AsyncTask.Delay(10);
            await FMCoreTools.AsyncTask.Yield();

            float _currentMS = Time.realtimeSinceStartup;
            while (!stoppedOrCancelled())
            {
                if (StreamFPS > 0)
                {
                    _currentMS = Time.realtimeSinceStartup;
                    if (_currentMS > next)
                    {
                        interval = 1f / StreamFPS;
                        next = _currentMS + interval;
                        RequestTextureUpdate();

                        int _minDelayMS = Mathf.FloorToInt(interval * 1000f);
                        if (_minDelayMS > 5) _minDelayMS -= 2;
                        if (_minDelayMS <= 0) _minDelayMS = 1;
                        await FMCoreTools.AsyncTask.Delay(_minDelayMS);
                    }
                    await FMCoreTools.AsyncTask.Delay(1);
                }
                else
                {
                    await FMCoreTools.AsyncTask.Delay(1);
                    await FMCoreTools.AsyncTask.Yield();
                }
            }
        }

        private FMJPEGCore.FMJPEGEncoder fmjpegEncoder;
        private FMVPXCore.FMVPXEncoder fmvpxEncoder;
        private void callback_completed(byte[] inputData)
        {
            if (inputData != null)
            {
                ProcessDataPacket(inputData);
            }

            /////////
            ///
            EncodingTexture = false;
        }

        private async void ProcessDataPacket(byte[] inputData)
        {
            if (inputData == null) return;

            if (OutputFormat != FMMediaFrameFormat.MJPEG && !OutputFormat.ToString().Contains("FM"))
            {
                switch (OutputFormat)
                {
                    case FMMediaFrameFormat.VPX: AppendQueueSendByteVPX.Enqueue(inputData); break;
                    case FMMediaFrameFormat.AV1: AppendQueueSendByteAV1.Enqueue(inputData); break;
#if FMMEDIA_ADDON
                    case FMMediaFrameFormat.AVC: AppendQueueSendByteAVC.Enqueue(inputData); break;
#endif
                }
                dataLength = inputData.Length;
                return;
            }

            //==================getting byte data==================
            if (OutputFormat != FMMediaFrameFormat.FMMJPEG) GZipMode = FMZipProcessMode.None;
#if !UNITY_WEBGL || UNITY_EDITOR
#else
                GZipMode = FMZipProcessMode.None; //ignore GZipMode on WebGL for now...
#endif
            bool detectedSimilarTexture = false;
            if (ignoreSimilarTexture && OutputFormat != FMMediaFrameFormat.FMVPX && OutputFormat != FMMediaFrameFormat.YUV) detectedSimilarTexture = FMCoreTools.CheckSimilarSize(inputData.Length, lastRawDataByte, similarByteSizeThreshold);
            lastRawDataByte = inputData.Length;


            if (!detectedSimilarTexture)
            {
                //dataByteTemp = dataByte.ToArray();
                bool _autoSkipGZip = inputData.Length < 1024 || GZipMode == FMZipProcessMode.None || OutputFormat == FMMediaFrameFormat.MJPEG || OutputFormat == FMMediaFrameFormat.YUV;
                dataByteTemp = _autoSkipGZip ? inputData.ToArray() : await FMZipHelper.FMZippedByteAsync(inputData, FMZipCompressionLevel.Z_BEST_COMPRESSION, GZipMode, cancellationTokenSource_global.Token);

                EncodingTexture = false;
                //==================getting byte data==================
                int _length = dataByteTemp.Length;
                dataLength = _length;

                int _offset = 0;
                byte[] _meta_label = BitConverter.GetBytes(label);
                byte[] _meta_id = BitConverter.GetBytes(dataID);
                byte[] _meta_length = BitConverter.GetBytes(_length);

                //byte[] _meta_monitorOffsetX = BitConverter.GetBytes(FMDesktopStreamMonitorOffsetX);
                //byte[] _meta_monitorOffsetY = BitConverter.GetBytes(FMDesktopStreamMonitorOffsetY);
                //byte[] _meta_frameWidth = BitConverter.GetBytes(FMDesktopStreamFrameWidth);
                //byte[] _meta_frameHeight = BitConverter.GetBytes(FMDesktopStreamFrameHeight);

                //for mac retina x2, otherwise the default value should be 1 on other platforms
                //byte _meta_monitorScaling = (byte)FMDesktopStreamMonitorScaling;
                //byte _meta_OS = (byte)fmDesktopSystemOS;

                int _metaByteLength = 15;
                int _chunkSize = GetChunkSize();
                if (OutputFormat == FMMediaFrameFormat.FMMJPEG) _chunkSize -= _metaByteLength;
                int _chunkCount = Mathf.CeilToInt((float)_length / (float)_chunkSize);
                for (int i = 1; i <= _chunkCount; i++)
                {
                    int _dataByteLength = (i == _chunkCount) ? (_length % _chunkSize) : (_chunkSize);

                    if (OutputFormat.ToString().Contains("FM"))
                    {
                        byte[] _meta_offset = BitConverter.GetBytes(_offset);
                        byte[] SendByte = new byte[_dataByteLength + _metaByteLength];

                        Buffer.BlockCopy(_meta_label, 0, SendByte, 0, 2);
                        Buffer.BlockCopy(_meta_id, 0, SendByte, 2, 2);
                        Buffer.BlockCopy(_meta_length, 0, SendByte, 4, 4);

                        Buffer.BlockCopy(_meta_offset, 0, SendByte, 8, 4);
                        SendByte[12] = (byte)(_autoSkipGZip ? 0 : 1);
                        SendByte[13] = (byte)OutputFormat;

                        //for desktop, if it's desktop capture mode, use monitor scaling byte(usually 1, or 2 for retina display)
                        SendByte[14] = (byte)0;

                        Buffer.BlockCopy(dataByteTemp, _offset, SendByte, _metaByteLength, _dataByteLength);
                        switch (OutputFormat)
                        {
                            case FMMediaFrameFormat.FMMJPEG: AppendQueueSendByteFMMJPEG.Enqueue(SendByte); break;
                            case FMMediaFrameFormat.FMVPX: AppendQueueSendByteFMVPX.Enqueue(SendByte); break;
                            case FMMediaFrameFormat.FMAV1: AppendQueueSendByteFMAV1.Enqueue(SendByte); break;
#if FMMEDIA_ADDON
                            case FMMediaFrameFormat.FMAVC: AppendQueueSendByteFMAVC.Enqueue(SendByte); break;
#endif
                        }
                    }
                    else
                    {
                        if (OutputFormat == FMMediaFrameFormat.MJPEG)
                        {
                            //==================output raw mjpeg data==================
                            byte[] SendByte = new byte[_dataByteLength];
                            Buffer.BlockCopy(dataByteTemp, _offset, SendByte, 0, _dataByteLength);
                            AppendQueueSendByteMJPEG.Enqueue(SendByte);
                        }
                    }

                    _offset += _chunkSize;
                }

                dataID++;
                if (dataID > maxID) dataID = 0;
                _canRefreshPreviewImage = true;
            }
        }

        private void CleanupAndUpdatePreview()
        {
            if (_canRefreshPreviewImage)
            {
                switch (PreviewType)
                {
                    case FMMediaFramePreviewType.None: break;
                    case FMMediaFramePreviewType.RawImage: PreviewRawImage.texture = GetStreamTexture(); break;
                    case FMMediaFramePreviewType.MeshRenderer: PreviewMeshRenderer.material.mainTexture = GetStreamTexture(); break;
                }
            }
        }
        private bool _canRefreshPreviewImage = false;
        private async void EncodeBytesAsync()
        {
            _canRefreshPreviewImage = false;

            if (ChromaSubsampling == FMYUVCore.FMChromaSubsampling.Subsampling444)
            {
                if (TryHardwareAcceleration)
                {
#if UNITY_ANDROID && !UNITY_EDITOR
                ChromaSubsampling = FMYUVCore.FMChromaSubsampling.Subsampling420;
#endif
                }
                if (OutputFormat == FMMediaFrameFormat.FMVPX || OutputFormat == FMMediaFrameFormat.VPX)
                {
                    if (VPXVersion == FMMediaVPXVersion.VP8) ChromaSubsampling = FMYUVCore.FMChromaSubsampling.Subsampling420;
                }
            }

            if (OutputFormat == FMMediaFrameFormat.YUV)
            {
                OnRawYUVReadyEvent.Invoke(RawTextureData);

                EncodingTexture = false;
                CleanupAndUpdatePreview();
            }
            else if (OutputFormat == FMMediaFrameFormat.FMMJPEG)
            {
                if (fmjpegEncoder == null) fmjpegEncoder = FMJPEGCore.CreateEncoder(TryHardwareAcceleration);
                if (!fmjpegEncoder.Ready)
                {
                    bool _ready = fmjpegEncoder.Open(callback_completed, label);
                }

#if UNITY_WEBGL && !UNITY_EDITOR
                while (!stoppedOrCancelled() && !fmjpegEncoder.Ready)
                {
                    await FMCoreTools.AsyncTask.Delay(1);
                    await FMCoreTools.AsyncTask.Yield();
                }
#endif
                if (fmjpegEncoder.Ready) fmjpegEncoder.Encode(RawTextureData, GetStreamWidth(), GetStreamHeight(), Quality, ChromaSubsampling, CompressionMode, (AsyncMode == FMMediaAsyncMode.Asynchronous));
            }
            else if (OutputFormat == FMMediaFrameFormat.FMVPX)
            {
                if (fmvpxEncoder == null || fmvpxEncoder.Width != GetStreamWidth() || fmvpxEncoder.Height != GetStreamHeight() || fmvpxEncoder.VPXVersion != VPXVersion || fmvpxEncoder.ChromaSubsampling != ChromaSubsampling)
                {
                    fmvpxEncoder?.Close();
                    fmvpxEncoder = FMVPXCore.CreateFMVPXEncoder(VPXVersion, TryHardwareAcceleration);
                    fmvpxEncoder.IncludeFMSuffix = OutputFormat == FMMediaFrameFormat.FMVPX;
                }

                if (!fmvpxEncoder.Ready)
                {
                    bool _successed = fmvpxEncoder.Open(GetStreamWidth(), GetStreamHeight(), (int)StreamFPS, FMMediaCore.GetVPXBitrate(GetStreamWidth(), GetStreamHeight(), (int)StreamFPS, ((float)Quality / 100f), VPXVersion), ChromaSubsampling, MaxKeyframeInterval, (int)MotionEstimationLevel, (int)MediaEncodingPass, (int)MediaThreadCount, VPXVersion, callback_completed, label);
#if UNITY_WEBGL && !UNITY_EDITOR
#else
                    if (!_successed) { fmvpxEncoder.Close(); fmvpxEncoder = null; EncodingTexture = false; return; }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
                    while (!stoppedOrCancelled() && !fmvpxEncoder.Ready)
                    {
                        await FMCoreTools.AsyncTask.Delay(1);
                        await FMCoreTools.AsyncTask.Yield();
                    }
#endif
                }

                if (fmvpxEncoder.Ready) fmvpxEncoder.Encode(RawTextureData, (AsyncMode == FMMediaAsyncMode.Asynchronous));
            }
            await FMCoreTools.AsyncTask.Yield();
        }

        private void OnEnable() { StartAll(); }
        private void OnDisable() { StopAll(); }
        private void OnApplicationQuit() { StopAll(); }
        private void OnDestroy() { StopAll(); }

        private CancellationTokenSource cancellationTokenSource_global;
        private bool stoppedOrCancelled() { return stop || cancellationTokenSource_global.IsCancellationRequested; }
        private void StopAllAsync()
        {
            if (cancellationTokenSource_global != null)
            {
                if (!cancellationTokenSource_global.IsCancellationRequested) cancellationTokenSource_global.Cancel();
            }
        }
        public Task<bool> WaitForEndOfFrameAsync()
        {
            var tcs = new TaskCompletionSource<bool>();
            StartCoroutine(FMCoreTools.AsyncTask.WaitForEndOfFrameCOR(tcs));
            return tcs.Task;
        }

        private void StopAll()
        {
            initialised = false;
            stop = true;
            StopAllAsync();

            lastRawDataByte = 0;
            ClearAppendQueue();
        }

        private bool initialised = false;
        private void StartAll()
        {
            cancellationTokenSource_global = new CancellationTokenSource();

            if (initialised) return;
            initialised = true;

            stop = false;
            SenderAsync();

            EncodingTexture = false;
        }
    }
}