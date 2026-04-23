using System.Collections;
using UnityEngine;
using System;

using UnityEngine.Rendering;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using Unity.Collections;
using FMSolution.FMZip;
using FMSolution.FMMedia;
using System.Collections.Concurrent;

namespace FMSolution.FMETP
{
    [RequireComponent(typeof(Camera)), AddComponentMenu("FMETP/Mapper/FMPCStreamEncoder")]
    public class FMPCStreamEncoder : MonoBehaviour
    {
        #region EditorProps
        public bool EditorShowSettings = true;
        public bool EditorShowNetworking = true;
        public bool EditorShowEncoded = true;
        public bool EditorShowPairing = true;
        #endregion

        public Camera TargetCamera;

        private RenderTextureDescriptor sourceDescriptor;
        //private RenderTexture rt;
        //private RenderTexture rt_fx;

        private int rt_index = 0;
        private long _EncodingCount = 0;
        private long EncodingCount
        {
            get { return Interlocked.Read(ref _EncodingCount); }
            set { Interlocked.Exchange(ref _EncodingCount, Convert.ToInt64(value)); }
        }
        private void EncodingCountIncrease() { EncodingCount++; }
        private void EncodingCountDecrease() { EncodingCount--; }
        private int getPreviewIndex()
        {
            int _index = rt_index - (int)EncodingCount;
            if (_index < 0) _index += rtArrayLength;
            return _index;
        }
        private void updateRenderTextureIndex() { rt_index++; if (rt_index >= rtArrayLength) rt_index = 0; }
        private static int rtArrayLength = 30;
        private RenderTexture[] rtArray = new RenderTexture[rtArrayLength];

        [Range(1, 8192)] public int TargetWidth = 256;
        [Range(1, 8192)] public int TargetHeight = 256;

        private int streamWidth = 256;
        private int streamHeight = 256;
        public int GetStreamWidth() { return streamWidth; }
        public int GetStreamHeight() { return streamHeight; }

        [Range(10, 100)]
        public int Quality = 80;
        public FMYUVCore.FMChromaSubsampling ChromaSubsampling = FMYUVCore.FMChromaSubsampling.Subsampling420;

        [Range(0f, 60f)]
        public float StreamFPS = 20f;
        private float interval = 0.05f;

        [HideInInspector] public Material MatFMPCStream;

        private void Reset()
        {
            MatFMPCStream = new Material(Shader.Find("Hidden/FMPCStreamEncoder"));
            TargetCamera = GetComponent<Camera>();
            TargetCamera.depthTextureMode = DepthTextureMode.DepthNormals;
        }

        private void CheckResolution()
        {
            streamWidth = TargetWidth;
            streamHeight = TargetHeight;
            if (streamWidth < FMMediaCore.DefaultPadSize) streamWidth = FMMediaCore.DefaultPadSize;
            if (streamHeight < FMMediaCore.DefaultPadSize) streamHeight = FMMediaCore.DefaultPadSize;

            streamWidth = TargetWidth;
            streamHeight = TargetHeight;
            streamWidth = Mathf.Clamp(streamWidth, 1, 8192);
            streamHeight = Mathf.Clamp(streamHeight, 1, 8192);
            streamWidth = Mathf.FloorToInt((float)streamWidth / (float)FMMediaCore.DefaultPadSize) * FMMediaCore.DefaultPadSize;
            streamHeight = Mathf.FloorToInt((float)streamHeight / (float)FMMediaCore.DefaultPadSize) * FMMediaCore.DefaultPadSize;

            sourceDescriptor.width = streamWidth;
            sourceDescriptor.height = streamHeight;
            //rt = GetAndCheckRenderTexture(rt);
            for (int i = 0; i < rtArrayLength; i++)
            {
                GetAndCheckRenderTexture(ref rtArray[i]);
            }

            if (TargetCamera.depthTextureMode != DepthTextureMode.DepthNormals) TargetCamera.depthTextureMode = DepthTextureMode.DepthNormals;
        }
        private void GetAndCheckRenderTexture(ref RenderTexture inputRT)
        {
            //bool IsLinear = (ColorSpace == ColorSpace.Linear) && (CaptureMode == GameViewCaptureMode.FullScreen);
            if (inputRT == null)
            {
                // may have unsupport graphic format bug on Unity2019/2018, fallback to not using descriptor
                try
                {
                    sourceDescriptor.depthBufferBits = sourceDescriptor.depthBufferBits > 0 ? sourceDescriptor.depthBufferBits : 16;
                    inputRT = new RenderTexture(sourceDescriptor);
                }
                catch
                {
                    if (inputRT != null) DestroyImmediate(inputRT); // Free the previous resource if it exists.
                    inputRT = new RenderTexture(sourceDescriptor.width, sourceDescriptor.height, sourceDescriptor.depthBufferBits, RenderTextureFormat.ARGB32)
                    {
                        // enableRandomWrite = true,  // Allow GPU write access
                        useMipMap = false,          // Disable mipmaps
                        autoGenerateMips = false    // Avoid automatic mipmap generation
                    };
                }
                inputRT.Create();
            }
            else
            {
                // Check if the existing RenderTexture dimensions or sRGB mode don't match
                //if (inputRT.width != sourceDescriptor.width || inputRT.height != sourceDescriptor.height || inputRT.sRGB != IsLinear)
                if (inputRT.width != sourceDescriptor.width || inputRT.height != sourceDescriptor.height)
                {
                    //if (MainCam != null) { if (MainCam.targetTexture == inputRT) MainCam.targetTexture = null; }
                    //if (RenderCam != null) { if (RenderCam.targetTexture == inputRT) RenderCam.targetTexture = null; }
                    DestroyImmediate(inputRT);

                    // may have unsupport graphic format bug on Unity2019/2018, fallback to not using descriptor
                    try
                    {
                        inputRT = new RenderTexture(sourceDescriptor);
                    }
                    catch
                    {
                        if (inputRT != null) DestroyImmediate(inputRT);
                        inputRT = new RenderTexture(sourceDescriptor.width, sourceDescriptor.height, sourceDescriptor.depthBufferBits, RenderTextureFormat.ARGB32)
                        {
                            // enableRandomWrite = true,  // Allow GPU write access
                            useMipMap = false,          // Disable mipmaps
                            autoGenerateMips = false    // Avoid automatic mipmap generation
                        };
                    }
                    inputRT.Create();
                }
            }

            // Return the updated or newly created RenderTexture
            //return inputRT;
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            Graphics.Blit(source, destination);
            if (!initialised) return;
            if (NeedUpdateTexture && !EncodingTexture())
            {
                NeedUpdateTexture = false;
                EncodingCountIncrease();

                sourceDescriptor = source.descriptor;
                sourceDescriptor.sRGB = false;
                CheckResolution();

                Graphics.Blit(source, rtArray[rt_index], MatFMPCStream);

                //RenderTexture to Texture2D
                ProcessCapturedTexture(rtArray[rt_index]);
            }
        }

        private FMYUVCore.FMYUVEncoder fmyuvEncoder = new FMYUVCore.FMYUVEncoder();
        private void ProcessCapturedTexture(Texture inputTexture)
        {
            if (stoppedOrCancelled()) return;

            FMYUVCore.FMYUVLayout _YUVLayout = FMYUVCore.FMYUVLayout.Planar;
//#if UNITY_ANDROID && !UNITY_EDITOR
//            if (OutputFormat == FMMediaFrameFormat.YUV) _YUVLayout = FMYUVCore.FMYUVLayout.SemiPlanar;
//#endif
            streamWidth = inputTexture.width;
            streamHeight = inputTexture.height;

            if (fmyuvEncoder == null) fmyuvEncoder = new FMYUVCore.FMYUVEncoder();

            CameraInfoUpdate();
            if (ChromaSubsampling != FMYUVCore.FMChromaSubsampling.Subsampling444) ChromaSubsampling = FMYUVCore.FMChromaSubsampling.Subsampling420;
            fmyuvEncoder.Encode(inputTexture, inputTexture.width, inputTexture.height, _YUVLayout, ChromaSubsampling, (supportsAsyncGPUReadback && AsyncGPUReadbackMode == FMMediaAsyncGPUReadybackMode.Enabled),
                rt_index,
                (_data, _index) =>
                {
                    //if (x == null) { EncodingCountDecrease(); } RawTextureData = x; EncodeBytesAsync();
                    if (_data != null)
                    {
                        RawTextureData = _data;
                        EncodeBytesAsync();
                    }
                    EncodingCountDecrease();
                });
            //useFirstRenderTexture = !useFirstRenderTexture;
            updateRenderTextureIndex();
        }

        private void RequestTextureUpdate()
        {
            if (EncodingTexture()) return;
            NeedUpdateTexture = true;

            CheckResolution();
            TargetCamera.Render();
        }

        public FMMediaAsyncMode AsyncMode = FMMediaAsyncMode.Asynchronous;
        public bool TryHardwareAcceleration = false;
        public FMMediaCompressionMode CompressionMode = FMMediaCompressionMode.OptimizeForLatency;
        public FMMediaMotionEstimationLevel MotionEstimationLevel = FMMediaMotionEstimationLevel.Balanced;
        public FMMediaEncodingPassCount MediaEncodingPass = FMMediaEncodingPassCount.SinglePass;
        public FMMediaThreadCount MediaThreadCount = FMMediaThreadCount.Dual;
        [Range(1, 300)] public int MaxKeyframeInterval = 30;

        public FMZipProcessMode GZipMode = FMZipProcessMode.None;
        private bool NeedUpdateTexture = false;
        private bool EncodingTexture() { return EncodingCount >= rtArrayLength; }

        public bool ignoreSimilarTexture = true;
        private int lastRawDataByte = 0;
        [Tooltip("Compare previous image data size(byte)")]
        public int similarByteSizeThreshold = 8;

        //experimental feature: check if your GPU supports AsyncReadback
        private bool supportsAsyncGPUReadback = false;
        public FMMediaAsyncGPUReadybackMode AsyncGPUReadbackMode = FMMediaAsyncGPUReadybackMode.Enabled;
        public bool SupportsAsyncGPUReadback { get { return supportsAsyncGPUReadback; } }

        //public Texture2D CapturedTexture;
        public Texture GetStreamTexture
        {
            get
            {
                //if (supportsAsyncGPUReadback && AsyncGPUReadbackMode == FMMediaAsyncGPUReadybackMode.Enabled) return rt;
                //return CapturedTexture;
                return rtArray[getPreviewIndex()];
            }
        }

        public FMMediaFrameFormat OutputFormat = FMMediaFrameFormat.FMVPX;
        public FMMediaVPXVersion VPXVersion = FMMediaVPXVersion.VP8;

        public bool OutputAsChunks = true;
        public UnityEventByteArray OnDataByteReadyEvent = new UnityEventByteArray();
        public UnityEventByteArray OnRawMJPEGReadyEvent = new UnityEventByteArray();
        public UnityEventByteArray OnRawYUVReadyEvent = new UnityEventByteArray();

        //[Header("Pair Encoder & Decoder")]
        [Range(1000, UInt16.MaxValue)] public UInt16 label = 4001;
        private UInt16 dataID = 0;
        private UInt16 maxID = 1024;
        private int maximumChunkSize = Int32.MaxValue - 1024;
        public int OutputChunkSize = 1436;//8096; //32768
        public int GetChunkSize() { return OutputAsChunks ? OutputChunkSize : maximumChunkSize; }

        private float next = 0f;
        private bool stop = false;
        private byte[] dataByte;
        private byte[] dataByteTemp;
        private ConcurrentQueue<byte[]> AppendQueueSendByte = new ConcurrentQueue<byte[]>();

        public int dataLength;


        private byte[] RawTextureData = new byte[0];
        private async void InvokeEventsCheckerAsync()
        {
            while (!stoppedOrCancelled())
            {
                bool _foundUpdates = false;
                while (AppendQueueSendByte.TryDequeue(out byte[] _result))
                {
                    if (_result != null) OnDataByteReadyEvent.Invoke(_result);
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

        private async void EncodeBytesAsync()
        {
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

            //_canRefreshPreviewImage = false;
            if (OutputFormat == FMMediaFrameFormat.RGBA)
            {
                //OnRawRGB24ReadyEvent.Invoke(RawTextureData);
                dataLength = RawTextureData.Length;
            }
            else if (OutputFormat == FMMediaFrameFormat.YUV)
            {
                byte[] _yuvBuffer = null;
                if (RawTextureData != null)
                {
                    switch (ChromaSubsampling)
                    {
                        case FMYUVCore.FMChromaSubsampling.Subsampling444: _yuvBuffer = new byte[RawTextureData.Length]; break;
                        case FMYUVCore.FMChromaSubsampling.Subsampling420: _yuvBuffer = new byte[RawTextureData.Length / 2]; break;
                        case FMYUVCore.FMChromaSubsampling.Gray: _yuvBuffer = new byte[RawTextureData.Length / 3]; break;
                    }

                    Buffer.BlockCopy(RawTextureData, 0, _yuvBuffer, 0, _yuvBuffer.Length);
                }
                OnRawYUVReadyEvent.Invoke(_yuvBuffer);
                dataLength = RawTextureData.Length;
            }
            else if (OutputFormat == FMMediaFrameFormat.FMMJPEG || OutputFormat == FMMediaFrameFormat.MJPEG)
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
                if (!fmjpegEncoder.Ready) { fmjpegEncoder.Close(); fmjpegEncoder = null; return; }
                fmjpegEncoder.Encode(RawTextureData, GetStreamWidth(), GetStreamHeight(), Quality, ChromaSubsampling, CompressionMode, AsyncMode == FMMediaAsyncMode.Asynchronous);
            }
            else if (OutputFormat == FMMediaFrameFormat.FMVPX || OutputFormat == FMMediaFrameFormat.VPX)
            {
                if (fmvpxEncoder == null || fmvpxEncoder.Width != GetStreamWidth() || fmvpxEncoder.Height != GetStreamHeight() || fmvpxEncoder.VPXVersion != VPXVersion || fmvpxEncoder.ChromaSubsampling != ChromaSubsampling)
                {
                    fmvpxEncoder?.Close(); // Close if not null
                    fmvpxEncoder = FMVPXCore.CreateFMVPXEncoder(VPXVersion, TryHardwareAcceleration);
                    fmvpxEncoder.IncludeFMSuffix = OutputFormat == FMMediaFrameFormat.FMVPX;
                }

                if (!fmvpxEncoder.Ready)
                {
                    bool _successed = fmvpxEncoder.Open(GetStreamWidth(), GetStreamHeight(), (int)StreamFPS, FMMediaCore.GetVPXBitrate(GetStreamWidth(), GetStreamHeight(), (int)StreamFPS, ((float)Quality / 100f), VPXVersion), ChromaSubsampling, MaxKeyframeInterval, (int)MotionEstimationLevel, (int)MediaEncodingPass, (int)MediaThreadCount, VPXVersion, callback_completed, label);
                }

#if UNITY_WEBGL && !UNITY_EDITOR
                while (!stoppedOrCancelled() && !fmvpxEncoder.Ready)
                {
                    await FMCoreTools.AsyncTask.Delay(5);
                    await FMCoreTools.AsyncTask.Yield();
                }
#endif
                if (!fmvpxEncoder.Ready)
                {
                    fmvpxEncoder.Close();
                    fmvpxEncoder = null;
                    return;
                }
                fmvpxEncoder.Encode(RawTextureData, AsyncMode == FMMediaAsyncMode.Asynchronous);
            }
            else if (OutputFormat == FMMediaFrameFormat.FMAV1 || OutputFormat == FMMediaFrameFormat.AV1)
            {
                if (fmaomEncoder == null || fmaomEncoder.Width != GetStreamWidth() || fmaomEncoder.Height != GetStreamHeight() || fmaomEncoder.ChromaSubsampling != ChromaSubsampling)
                {
                    fmaomEncoder?.Close(); // Close if not null
                    fmaomEncoder = FMAOMCore.CreateFMAOMEncoder(TryHardwareAcceleration);
                    fmaomEncoder.IncludeFMSuffix = OutputFormat == FMMediaFrameFormat.FMAV1;
                }

                if (!fmaomEncoder.Ready)
                {
                    bool _successed = fmaomEncoder.Open(GetStreamWidth(), GetStreamHeight(), (int)StreamFPS, FMMediaCore.GetAV1Bitrate(GetStreamWidth(), GetStreamHeight(), (int)StreamFPS, ((float)Quality / 100f)), ChromaSubsampling, MaxKeyframeInterval, (int)MotionEstimationLevel, (int)MediaEncodingPass, (int)MediaThreadCount, callback_completed, label);
                }

#if UNITY_WEBGL && !UNITY_EDITOR
                while (!stoppedOrCancelled() && !fmaomEncoder.Ready)
                {
                    await FMCoreTools.AsyncTask.Delay(5);
                    await FMCoreTools.AsyncTask.Yield();
                }
#endif
                if (!fmaomEncoder.Ready) { fmaomEncoder.Close(); fmaomEncoder = null; return; }
                fmaomEncoder.Encode(RawTextureData, AsyncMode == FMMediaAsyncMode.Asynchronous);
            }
#if FMMEDIA_ADDON
            else if (OutputFormat == FMMediaFrameFormat.FMAVC || OutputFormat == FMMediaFrameFormat.AVC)
            {
                if (fmavcEncoder == null || fmavcEncoder.Width != GetStreamWidth() || fmavcEncoder.Height != GetStreamHeight())
                {
                    fmavcEncoder?.Close();
                    fmavcEncoder = FMAVCCore.CreateFMAVCEncoder(TryHardwareAcceleration);
                    fmavcEncoder.IncludeFMSuffix = OutputFormat == FMMediaFrameFormat.FMAVC;
                }
                if (!fmavcEncoder.Ready)
                {
                    bool _successed = fmavcEncoder.Open(GetStreamWidth(), GetStreamHeight(), (int)StreamFPS, FMMediaCore.GetAVCBitrate(GetStreamWidth(), GetStreamHeight(), (int)StreamFPS, ((float)Quality / 100f)), MaxKeyframeInterval, (int)MotionEstimationLevel, (int)MediaEncodingPass, (int)MediaThreadCount, TryHardwareAcceleration, callback_completed, label);
                }

#if UNITY_WEBGL && !UNITY_EDITOR
                while (!stoppedOrCancelled() && !fmavcEncoder.Ready)
                {
                    await FMCoreTools.AsyncTask.Delay(5);
                    await FMCoreTools.AsyncTask.Yield();
                }
#endif
                if (!fmavcEncoder.Ready) { fmavcEncoder.Close(); fmavcEncoder = null; return; }
                fmavcEncoder.Encode(RawTextureData, AsyncMode == FMMediaAsyncMode.Asynchronous);
            }
#endif
            await FMCoreTools.AsyncTask.Yield();
        }

        //private float nearClipPlane = 0;
        //private float farClipPlane = 0;
        //private float fieldOfView = 0;
        //private float aspect = 0;
        //private float orthographic = 0;
        //private float orthographicSize = 0;

        private byte[] cameraInfoBytes = null;
        private void CameraInfoUpdate()
        {
            cameraInfoBytes = new byte[24];
            byte[] _camNearClipPlane = BitConverter.GetBytes(TargetCamera.nearClipPlane);
            byte[] _camFarClipPlane = BitConverter.GetBytes(TargetCamera.farClipPlane);
            byte[] _camFOV = BitConverter.GetBytes(TargetCamera.fieldOfView);
            byte[] _camAspect = BitConverter.GetBytes(TargetCamera.aspect);
            byte[] _camOrthographicProjection = BitConverter.GetBytes((TargetCamera.orthographic ? 1f : 0f));
            byte[] _camOrthographicSize = BitConverter.GetBytes(TargetCamera.orthographicSize);

            Buffer.BlockCopy(_camNearClipPlane, 0, cameraInfoBytes, 0, 4);
            Buffer.BlockCopy(_camFarClipPlane, 0, cameraInfoBytes, 4, 4);
            Buffer.BlockCopy(_camFOV, 0, cameraInfoBytes, 8, 4);
            Buffer.BlockCopy(_camAspect, 0, cameraInfoBytes, 12, 4);
            Buffer.BlockCopy(_camOrthographicProjection, 0, cameraInfoBytes, 16, 4);
            Buffer.BlockCopy(_camOrthographicSize, 0, cameraInfoBytes, 20, 4);
        }

        private FMJPEGCore.FMJPEGEncoder fmjpegEncoder;
        private FMVPXCore.FMVPXEncoder fmvpxEncoder;
        private FMAOMCore.FMAOMEncoder fmaomEncoder;
#if FMMEDIA_ADDON
        private FMAVCCore.FMAVCEncoder fmavcEncoder;
#endif
        private void callback_completed(byte[] inputData)
        {
            if (inputData != null) ProcessDataPacket(inputData);
        }

        private async void ProcessDataPacket(byte[] inputData)
        {
            if (inputData == null) return;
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

                //add camera meta data
                byte[] _dataWithMetadata = new byte[dataByteTemp.Length + 24];
                Buffer.BlockCopy(cameraInfoBytes, 0, _dataWithMetadata, 0, cameraInfoBytes.Length);
                Buffer.BlockCopy(dataByteTemp, 0, _dataWithMetadata, 24, dataByteTemp.Length);
                //dataByte = _dataByteTmp;

                dataByteTemp = _dataWithMetadata.ToArray();
                //==================getting byte data==================
                int _length = dataByteTemp.Length;
                dataLength = _length;

                int _offset = 0;
                byte[] _meta_label = BitConverter.GetBytes(label);
                byte[] _meta_id = BitConverter.GetBytes(dataID);
                byte[] _meta_length = BitConverter.GetBytes(_length);

                int _metaByteLength = 14;
                int _chunkSize = GetChunkSize();
                _chunkSize -= _metaByteLength;
                int _chunkCount = Mathf.CeilToInt((float)_length / (float)_chunkSize);
                for (int i = 1; i <= _chunkCount; i++)
                {
                    int _dataByteLength = (i == _chunkCount) ? (_length % _chunkSize) : (_chunkSize);
                    byte[] _meta_offset = BitConverter.GetBytes(_offset);
                    byte[] SendByte = new byte[_dataByteLength + _metaByteLength];

                    Buffer.BlockCopy(_meta_label, 0, SendByte, 0, 2);
                    Buffer.BlockCopy(_meta_id, 0, SendByte, 2, 2);
                    Buffer.BlockCopy(_meta_length, 0, SendByte, 4, 4);

                    Buffer.BlockCopy(_meta_offset, 0, SendByte, 8, 4);
                    SendByte[12] = (byte)(GZipMode != FMZipProcessMode.None ? 1 : 0);
                    SendByte[13] = (byte)OutputFormat;

                    Buffer.BlockCopy(dataByteTemp, _offset, SendByte, 14, _dataByteLength);
                    AppendQueueSendByte.Enqueue(SendByte);

                    _offset += _chunkSize;
                }

                dataID++;
                if (dataID > maxID) dataID = 0;
                //_canRefreshPreviewImage = true;
            }
        }

        private void Start()
        {
#if UNITY_2018_2_OR_NEWER
            try { supportsAsyncGPUReadback = SystemInfo.supportsAsyncGPUReadback; }
            catch { supportsAsyncGPUReadback = false; }
#else
            supportsAsyncGPUReadback = false;
#endif

            StartAll();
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
            AppendQueueSendByte.Clear();

            if (fmyuvEncoder != null) { fmyuvEncoder.Close(); fmyuvEncoder = null; }
            if (fmjpegEncoder != null) { fmjpegEncoder.Close(); fmjpegEncoder = null; }
            if (fmvpxEncoder != null) { fmvpxEncoder.Close(); fmvpxEncoder = null; }
#if FMMEDIA_ADDON
            if (fmavcEncoder != null) { fmavcEncoder.Close(); fmavcEncoder = null; }
#endif
        }

        private bool initialised = false;
        private void StartAll()
        {
            cancellationTokenSource_global = new CancellationTokenSource();

            if (initialised) return;
            initialised = true;

            stop = false;
            SenderAsync();

            NeedUpdateTexture = false;
            EncodingCount = 0;
        }
    }
}