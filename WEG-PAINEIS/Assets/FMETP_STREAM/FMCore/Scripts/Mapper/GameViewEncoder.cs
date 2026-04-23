using System.Collections;
using UnityEngine;
using System;

using UnityEngine.Rendering;
using System.Linq;
using System.Collections.Generic;

using UnityEngine.UI;
using System.Threading.Tasks;
using System.Threading;
using Unity.Collections;
using FMSolution.FMZip;
using FMSolution.FMMedia;
using FMSolution.FMDesktop;
using System.Collections.Concurrent;

#if FMETP_URP
using UnityEngine.Rendering.Universal;
#endif

namespace FMSolution.FMETP
{
    [AddComponentMenu("FMETP/Mapper/GameViewEncoder")]
    public class GameViewEncoder : MonoBehaviour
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

        public static GameViewEncoder InitAndCreateFMRecorder(GameObject go,
    FMMediaCaptureMode inputFMMediaCaptureMode,
    FMMediaFrameFormat inputFMMediaFrameFormat,

    Camera inputCamera,

    Vector2 inputResolution,
    float inputStreamFPS,

    bool inputAsyncMode,
    bool inputEnableAsyncGPUReadbacak,
    bool inputTryHardwareAcceleration

    )
        {
            GameViewEncoder _encoder = go.AddComponent<GameViewEncoder>();
            _encoder.RenderCam = inputCamera;
            _encoder.CaptureMode = inputFMMediaCaptureMode;
            _encoder.OutputFormat = inputFMMediaFrameFormat;
            _encoder.Resolution = inputResolution;
            _encoder.renderResolution = inputResolution;
            _encoder.StreamFPS = inputStreamFPS;

            //_encoder.FastMode = inputFastMode;
            _encoder.AsyncMode = inputAsyncMode ? FMMediaAsyncMode.Asynchronous : FMMediaAsyncMode.Synchronous;
            _encoder.AsyncGPUReadbackMode = inputEnableAsyncGPUReadbacak ? FMMediaAsyncGPUReadybackMode.Enabled : FMMediaAsyncGPUReadybackMode.Disabled;
            _encoder.TryHardwareAcceleration = inputTryHardwareAcceleration;
            _encoder.ResolutionScaling = 1f;

#if UNITY_ANDROID && !UNITY_EDITOR
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Vulkan) _encoder.ViewScaleY *= -1f;
#endif

            _encoder.MatchScreenAspect = false;
            _encoder.CaptureModeUpdate();

            return _encoder;
        }

        public static GameViewEncoder InitAndCreateFMLive(GameObject go,
            FMMediaCaptureMode inputFMMediaCaptureMode,
            FMMediaFrameFormat inputFMMediaFrameFormat,

            Vector2 inputResolution,
            float inputStreamFPS,

            bool inputFastMode,
            bool inputAsyncMode,
            bool inputEnableAsyncGPUReadbacak

            )
        {
            GameViewEncoder _encoder = go.AddComponent<GameViewEncoder>();
            _encoder.RenderCam = go.AddComponent<Camera>();

            _encoder.CaptureMode = inputFMMediaCaptureMode;
            _encoder.OutputFormat = inputFMMediaFrameFormat;
            _encoder.Resolution = inputResolution;
            _encoder.renderResolution = inputResolution;
            _encoder.StreamFPS = inputStreamFPS;

            //_encoder.FastMode = inputFastMode;
            _encoder.AsyncMode = inputAsyncMode ? FMMediaAsyncMode.Asynchronous : FMMediaAsyncMode.Synchronous;
            _encoder.AsyncGPUReadbackMode = inputEnableAsyncGPUReadbacak ? FMMediaAsyncGPUReadybackMode.Enabled : FMMediaAsyncGPUReadybackMode.Disabled;

            return _encoder;
        }

        public static GameViewEncoder InitAndCreateDesktopCapture(
            GameObject go,
            FMMediaCaptureMode inputCaptureMode,
            FMDesktopDisplayID inputFMDesktopTargetDisplay,
            bool inputFMDesktopShowCursor,
            bool inputFMDesktopFlipX,
            bool inputFMDesktopFlipY,
            float inputFMDesktopRangeX,
            float inputFMDesktopRangeY,
            float inputFMDesktopOffsetX,
            float inputFMDesktopOffsetY,
            FMDesktopRotationAngle inputFMDesktopRotationAngle,

            Vector2 inputResolution,
            bool inputMatchScreenAspect,
            float inputStreamFPS,
            int inputQuality,
            FMMediaAsyncMode inputAsyncMode,
            bool inputTryHardwareAcceleration,
            FMZipProcessMode inputGZipMode,
            FMYUVCore.FMChromaSubsampling inputChromaSubsampling,

            int inputMaxKeyframeInterval,
            FMMediaMotionEstimationLevel inputMotionEstimationLevel,
            FMMediaEncodingPassCount inputMediaEncodingPass,
            FMMediaThreadCount inputMediaThreadCount,

            bool inputIgnoreSimilarTexture,
            int inputSimilarByteSizeThreshold,
            FMMediaFramePreviewSource inputPreviewSource,
            FMMediaFramePreviewType inputPreviewType,
            RawImage inputPreviewRawImage,
            MeshRenderer inputPreviewMeshRenderer,
            FMMediaFrameFormat inputOutputFormat,
            FMMediaVPXVersion inputVPXVersion,
            bool inputOutputAsChunks,
            UInt16 inputLabel
            )
        {
            GameViewEncoder _encoder = go.AddComponent<GameViewEncoder>();

            _encoder.CaptureMode = inputCaptureMode;
            _encoder.FMDesktopTargetDisplay = inputFMDesktopTargetDisplay;
            _encoder.FMDesktopShowCursor = inputFMDesktopShowCursor;

            _encoder.FMDesktopFlipX = inputFMDesktopFlipX;
            _encoder.FMDesktopFlipY = inputFMDesktopFlipY;
            _encoder.FMDesktopRangeX = inputFMDesktopRangeX;
            _encoder.FMDesktopRangeY = inputFMDesktopRangeY;
            _encoder.FMDesktopOffsetX = inputFMDesktopOffsetX;
            _encoder.FMDesktopOffsetY = inputFMDesktopOffsetY;

            _encoder.FMDesktopRotationAngle = inputFMDesktopRotationAngle;

            _encoder.Resolution = inputResolution;
            _encoder.CheckTargetRenderResolution();
            _encoder.CheckResolution();

            _encoder.MatchScreenAspect = inputMatchScreenAspect;

            _encoder.StreamFPS = inputStreamFPS;
            _encoder.Quality = inputQuality;
            _encoder.AsyncMode = inputAsyncMode;
            _encoder.TryHardwareAcceleration = inputTryHardwareAcceleration;
            _encoder.GZipMode = inputGZipMode;
            _encoder.ChromaSubsampling = inputChromaSubsampling;

            _encoder.MaxKeyframeInterval = inputMaxKeyframeInterval;
            _encoder.MotionEstimationLevel = inputMotionEstimationLevel;
            _encoder.MediaEncodingPass = inputMediaEncodingPass;
            _encoder.MediaThreadCount = inputMediaThreadCount;

            _encoder.ignoreSimilarTexture = inputIgnoreSimilarTexture;
            _encoder.similarByteSizeThreshold = inputSimilarByteSizeThreshold;

            _encoder.PreviewSource = inputPreviewSource;
            _encoder.PreviewType = inputPreviewType;
            _encoder.PreviewRawImage = inputPreviewRawImage;
            _encoder.PreviewMeshRenderer = inputPreviewMeshRenderer;
            _encoder.OutputFormat = inputOutputFormat;
            _encoder.VPXVersion = inputVPXVersion;
            _encoder.OutputAsChunks = inputOutputAsChunks;

            _encoder.label = inputLabel;
            return _encoder;
        }


        public FMMediaCaptureMode CaptureMode = FMMediaCaptureMode.MainCam;
        private FMMediaCaptureMode _CaptureMode = FMMediaCaptureMode.MainCam;
        [Range(0.05f, 1f)] public float ResolutionScaling = 0.25f;

        public Camera MainCam;
        public Camera RenderCam;

        public Vector2 Resolution = new Vector2(1280, 720);
        public Vector2 fullScreenResolution = new Vector2(1280, 720);
        private Vector2 renderResolution = new Vector2(1280, 720);
        private void AutoResolutionScaling()
        {
            fullScreenResolution = new Vector2(Screen.width, Screen.height);
            float _downScaleRatio = 1f;
            if (fullScreenResolution.x > Resolution.x)
            {
                float _ratio = Resolution.x / fullScreenResolution.x;
                if (_ratio < _downScaleRatio) _downScaleRatio = _ratio;
            }
            if (fullScreenResolution.y > Resolution.y)
            {
                float _ratio = Resolution.y / fullScreenResolution.y;
                if (_ratio < _downScaleRatio) _downScaleRatio = _ratio;
            }
            fullScreenResolution *= _downScaleRatio;
            fullScreenResolution *= ResolutionScaling;
            renderResolution = fullScreenResolution;
            if (sourceDescriptor.vrUsage == VRTextureUsage.TwoEyes) renderResolution.x /= 2f;
        }

        private void CheckTargetRenderResolution()
        {
            if (_CaptureMode != FMMediaCaptureMode.MainCam)
            {
                FMMediaCore.MatchPadSize(ref Resolution);
                renderResolution = Resolution;
            }

            switch (_CaptureMode)
            {
                case FMMediaCaptureMode.MainCam:
                    if (!EncodingTexture()) AutoResolutionScaling();
                    break;
                case FMMediaCaptureMode.RenderCam:
                    if (MatchScreenAspect)
                    {
                        if (Screen.width > Screen.height) renderResolution.y = renderResolution.x / (float)(Screen.width) * (float)(Screen.height);
                        if (Screen.width < Screen.height) renderResolution.x = renderResolution.y / (float)(Screen.height) * (float)(Screen.width);
                        if (sourceDescriptor.vrUsage == VRTextureUsage.TwoEyes) renderResolution.x /= 2f;
                    }
                    break;
                case FMMediaCaptureMode.FullScreen:
                    AutoResolutionScaling();
                    break;
                case FMMediaCaptureMode.Desktop:
                    if (MatchScreenAspect)
                    {
                        if (fmDesktopMonitorAspectRatio > 1f) renderResolution.y = renderResolution.x / fmDesktopMonitorAspectRatio;
                        if (fmDesktopMonitorAspectRatio < 1f) renderResolution.x = renderResolution.y * fmDesktopMonitorAspectRatio;
                    }
                    break;
            }

            FMMediaCore.MatchPadSize(ref renderResolution);
            streamWidth = Mathf.FloorToInt(renderResolution.x);
            streamHeight = Mathf.FloorToInt(renderResolution.y);
        }

        public bool MatchScreenAspect = true;

        //public bool FastMode = true;
        public FMMediaAsyncMode AsyncMode = FMMediaAsyncMode.Asynchronous;
        public bool TryHardwareAcceleration = false;
        public FMMediaCompressionMode CompressionMode = FMMediaCompressionMode.OptimizeForLatency;
        public FMMediaMotionEstimationLevel MotionEstimationLevel = FMMediaMotionEstimationLevel.Balanced;
        public FMMediaEncodingPassCount MediaEncodingPass = FMMediaEncodingPassCount.SinglePass;
        public FMMediaThreadCount MediaThreadCount = FMMediaThreadCount.Dual;
        [Range(1, 300)] public int MaxKeyframeInterval = 30;

        ///<summary>
        /// None: Not Apply GZip
        /// LowLatency: Apply GZip in current Thread(Sync)
        /// Balance: Apply GZip in current Thread(Async)
        /// HighPerformance: Apply GZip in other Thread
        ///</summary>
        public FMZipProcessMode GZipMode = FMZipProcessMode.None;
        public bool PanoramaMode = false;

        [Range(10, 100)]
        public int Quality = 40;
        public FMYUVCore.FMChromaSubsampling ChromaSubsampling = FMYUVCore.FMChromaSubsampling.Subsampling420;

        [Range(1f, 60f)]
        public float StreamFPS = 20f;
        private float interval = 0.05f;

        [Tooltip("*only for these formats: FMJPEG, JPEG")]
        public bool ignoreSimilarTexture = true;
        private int lastRawDataByte = 0;
        [Tooltip("Compare previous image data size(byte)")]
        public int similarByteSizeThreshold = 8;

        private bool NeedUpdateTexture = false;
        private bool EncodingTexture() { return EncodingCount >= rtArrayLength; }

        //experimental feature: check if your GPU supports AsyncReadback
        private bool supportsAsyncGPUReadback = false;
        public FMMediaAsyncGPUReadybackMode AsyncGPUReadbackMode = FMMediaAsyncGPUReadybackMode.Enabled;
        public bool SupportsAsyncGPUReadback { get { return supportsAsyncGPUReadback; } }

        private int streamWidth;
        private int streamHeight;
        public int GetStreamWidth() { return streamWidth; }
        public int GetStreamHeight() { return streamHeight; }

        public FMMediaFramePreviewType PreviewType = FMMediaFramePreviewType.None;
        public RawImage PreviewRawImage;
        public MeshRenderer PreviewMeshRenderer;
        //public Texture2D CapturedTexture;
        public FMMediaFramePreviewSource PreviewSource = FMMediaFramePreviewSource.RawFrame;
        public Texture GetStreamTexture(bool displayRawFrame = true)
        {
            if (CaptureMode == FMMediaCaptureMode.Desktop)
            {
                if (desktopFrame != null)
                {
                    if (displayRawFrame) return desktopFrame;
                }
            }
            //if (CaptureMode == FMMediaCaptureMode.Desktop)
            //{
            //    if (fmDesktopManager != null)
            //    {
            //        if (fmDesktopManager.FMMonitors != null)
            //        {
            //            if (fmDesktopManager.FMMonitors[FMDesktopMonitorID] != null)
            //            {
            //                if (fmDesktopManager.FMMonitors[FMDesktopMonitorID].IsFrameTextureReady())
            //                {
            //                    if (displayRawFrame) return fmDesktopManager.FMMonitors[FMDesktopMonitorID].GetTextureFrameReady();
            //                    //Graphics.Blit(fmDesktopManager.FMMonitors[FMDesktopMonitorID].GetTextureFrameReady(), rtArray[rt_index], MatFMDesktop);
            //                    //return fmDesktopManager.FMMonitors[FMDesktopMonitorID].GetTextureFrameReady();
            //                    //return fmDesktopManager.FMMonitors[FMDesktopMonitorID].GetTextureFrameBuffered();
            //                }
            //            }
            //        }
            //    }
            //}
            //if (getPreviewIndex() > rtArrayLength )DebugLog("rtArray: " + rtArray.Length + " | " + getPreviewIndex() + " | " + rt_index + " | " + EncodingCount);
            return rtArray[getPreviewIndex()];
        }
        private RenderTextureDescriptor sourceDescriptor;
        public RenderTextureDescriptor OutputRenderTextureDescriptor { get { return sourceDescriptor; } }
        private RenderTexture rt_reserved;//try to reserved existing render texture in RenderCamera Mode
        private bool reservedExistingRenderTexture = false;

        private int rt_index = 0;
        private long _EncodingCount = 0;
        private long EncodingCount
        {
            get { return Interlocked.Read(ref _EncodingCount); }
            set { Interlocked.Exchange(ref _EncodingCount, Convert.ToInt64(value)); }
        }
        private void EncodingCountIncrease()
        {
            EncodingCount++;
            //Debug.LogWarning("Encoding++ | " + EncodingCount);
        }
        private void EncodingCountDecrease()
        {
            EncodingCount--;
            //if (EncodingCount < 0) EncodingCount = 0;
        }
        private long _LastUpdatedIndex = 0;
        private int LastUpdatedIndex
        {
            get { return (Int32)Interlocked.Read(ref _LastUpdatedIndex); }
            set { Interlocked.Exchange(ref _LastUpdatedIndex, Convert.ToInt64(value)); }
        }
        private int getPreviewIndex()
        {
            //DebugLog("getPreviewIndex: " + LastUpdatedIndex);
            return LastUpdatedIndex;
            //int _index = rt_index - (int)EncodingCount - 1;
            //if (_index < 0) _index += rtArrayLength;
            //return _index;
        }
        private void updateRenderTextureIndex() { rt_index++; if (rt_index >= rtArrayLength) rt_index = 0; }
        //public RenderTexture rtArray[rt_index]() { return rtArray[rt_index]; }
        private static int rtArrayLength = 8;
        private RenderTexture[] rtArray = new RenderTexture[rtArrayLength];
        private RenderTexture rtFullScreen;
        //private RenderTexture rt1, rt2, rtFullScreen;
        private RenderTexture rt_cube;
        private void DestroyAllRenderTexture()
        {
            for (int i = 0; i < rtArrayLength; i++)
            {
                if (rtArray[i] != null)
                {
                    rtArray[i].Release();
                    Destroy(rtArray[i]);
                    rtArray[i] = null;
                }
            }

            if (rtFullScreen != null)
            {
                rtFullScreen.Release();
                Destroy(rtFullScreen);
                rtFullScreen = null;
            }

            if (rt_cube != null)
            {
                rt_cube.Release();
                Destroy(rt_cube);
                rt_cube = null;
            }
        }

#if !FM_WEBCAM_DISABLED || POLYSPATIAL_ENABLE_WEBCAM
        private Texture webcamTexture;
        public Texture WebcamTexture { get { return webcamTexture; } set { webcamTexture = value; } }
        public void Action_SetWebcamTexture(WebCamTexture inputWebcamTexture) { webcamTexture = inputWebcamTexture; }
        public void Action_SetWebcamTexture(Texture inputWebcamTexture) { webcamTexture = inputWebcamTexture; }
#endif

        [HideInInspector] public Material MatPano; //has to be public, otherwise the shader will be  missing
        [HideInInspector] public Material MatFMDesktop;

        public bool EnableMixedReality = false;
        public bool MixedRealityDefaultWebcam = true;
#if !FM_WEBCAM_DISABLED || POLYSPATIAL_ENABLE_WEBCAM
        private WebcamManager webcamManager;

        public int MixedRealityTargetCamID = 0;
        public bool MixedRealityUseFrontCam = false;
        public Vector2 MixedRealityRequestResolution = new Vector2(1280, 720);

        public bool MixedRealityFlipX = false;
        public bool MixedRealityFlipY = false;
        [Range(0.01f, 2f)] public float MixedRealityScaleX = 1f;
        [Range(0.01f, 2f)] public float MixedRealityScaleY = 1f;
        [Range(-0.5f, 0.5f)] public float MixedRealityOffsetX = 0f;
        [Range(-0.5f, 0.5f)] public float MixedRealityOffsetY = 0f;
#endif
        public bool ShowAdvancedViewSettings = false;
        public bool ViewFlipX = false;
        public bool ViewFlipY = false;
        [Range(0.01f, 2f)] public float ViewScaleX = 1f;
        [Range(0.01f, 2f)] public float ViewScaleY = 1f;
        [Range(-0.5f, 0.5f)] public float ViewOffsetX = 0f;
        [Range(-0.5f, 0.5f)] public float ViewOffsetY = 0f;

        public FMMediaCubemapSampleRate CubemapResolution = FMMediaCubemapSampleRate.Medium;

        private Texture2D Screenshot;
        private ColorSpace ColorSpace;

        public bool FMDesktopShowAdvancedOptions = false;
        //private FMDesktopManager fmDesktopManager;
        private float fmDesktopMonitorAspectRatio = 1f;

        private FMDesktopSystemOS fmDesktopSystemOS = FMDesktopSystemOS.NULL;
        private Int16 fmDesktopMonitorOffsetX = 0;
        private Int16 fmDesktopMonitorOffsetY = 0;
        private Int16 fmDesktopMonitorScaling = 1;
        private Int16 fmDesktopFrameWidth = 0;
        private Int16 fmDesktopFrameHeight = 0;
        private Int16 fmDesktopFrameStride = 0;
        public Int16 FMDesktopMonitorOffsetX { get { return fmDesktopMonitorOffsetX; } }
        public Int16 FMDesktopMonitorOffsetY { get { return fmDesktopMonitorOffsetY; } }
        public Int16 FMDesktopMonitorScaling { get { return fmDesktopMonitorScaling; } }
        public Int16 FMDesktopFrameWidth { get { return fmDesktopFrameWidth; } }
        public Int16 FMDesktopFrameHeight { get { return fmDesktopFrameHeight; } }
        public Int16 FMDesktopFrameStride { get { return fmDesktopFrameStride; } }

        //public Int16 FMDesktopStreamMonitorOffsetX { get { return (Int16)((float)fmDesktopMonitorOffsetX + (((float)fmDesktopFrameWidth - ((float)fmDesktopFrameWidth * FMDesktopRangeX)) * 0.5f) + ((float)fmDesktopFrameWidth * FMDesktopOffsetX)); } }
        //public Int16 FMDesktopStreamMonitorOffsetY { get { return (Int16)((float)fmDesktopMonitorOffsetY + (((float)fmDesktopFrameHeight - ((float)fmDesktopFrameHeight * FMDesktopRangeY)) * 0.5f) + ((float)fmDesktopFrameHeight * FMDesktopOffsetY)); } }
        //simplified result..
        //Calculation for cropped streaming result
        public Int16 FMDesktopStreamMonitorOffsetX { get { return (Int16)((float)fmDesktopMonitorOffsetX + ((float)fmDesktopFrameWidth * (((1f - FMDesktopRangeX) * 0.5f) + FMDesktopOffsetX))); } }
        public Int16 FMDesktopStreamMonitorOffsetY { get { return (Int16)((float)fmDesktopMonitorOffsetY + ((float)fmDesktopFrameHeight * (((1f - FMDesktopRangeY) * 0.5f) + FMDesktopOffsetY))); } }

        public Int16 FMDesktopStreamMonitorScaling { get { return fmDesktopMonitorScaling; } }
        public Int16 FMDesktopStreamFrameWidth { get { return (Int16)((float)fmDesktopFrameWidth * FMDesktopRangeX); } }
        public Int16 FMDesktopStreamFrameHeight { get { return (Int16)((float)fmDesktopFrameHeight * FMDesktopRangeY); } }

        public float FMDesktopRotation = 0f;

        public Vector2 FMDesktopResolution = Vector2.zero;
        public bool FMDesktopFlipX = false;
        public bool FMDesktopFlipY = false;
        public bool FMDesktopShowCursor = true;
        public bool FMDesktopSupportHiDPI = true;
        public bool SupportNativeTexture = true;
        public bool FMDesktopAsyncCapture = true;

        [Range(0.001f, 1f)] public float FMDesktopRangeX = 1f;
        [Range(0.001f, 1f)] public float FMDesktopRangeY = 1f;
        [Range(-0.5f, 0.5f)] public float FMDesktopOffsetX = 0f;
        [Range(-0.5f, 0.5f)] public float FMDesktopOffsetY = 0f;
        public FMDesktopRotationAngle FMDesktopRotationAngle = FMDesktopRotationAngle.Degree0;
        public TextureFormat FMDesktopTextureFormat = TextureFormat.RGBA32;

        public FMDesktopDisplayID FMDesktopTargetDisplay = FMDesktopDisplayID.Display1;
        public int FMDesktopMonitorID { get { return (int)FMDesktopTargetDisplay; } }
        [Range(0, 8)] public int FMDesktopMonitorCount = 0;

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

        private void CaptureModeUpdate()
        {
#if !UNITY_EDITOR && !UNITY_STANDALONE
            if (CaptureMode == FMMediaCaptureMode.Desktop) CaptureMode = FMMediaCaptureMode.FullScreen;
#endif
            if (_CaptureMode != CaptureMode)
            {
                _CaptureMode = CaptureMode;
                if (rtArray[rt_index] != null)
                {
                    rtArray[rt_index].Release();
                    Destroy(rtArray[rt_index]);
                    rtArray[rt_index] = null;
                }
                //if (CapturedTexture != null) Destroy(CapturedTexture);
                if (fmDesktopManager != null) Destroy(fmDesktopManager);

                AssignMaterials();
            }

            switch (_CaptureMode)
            {
                case FMMediaCaptureMode.MainCam:
                    if (MainCam == null) MainCam = this.GetComponent<Camera>();
#if !FM_WEBCAM_DISABLED || POLYSPATIAL_ENABLE_WEBCAM
                    if (EnableMixedReality && MixedRealityDefaultWebcam)
                    {
                        if (webcamManager == null)
                        {
                            webcamManager = this.gameObject.AddComponent<WebcamManager>();
                            webcamManager.hideFlags = HideFlags.HideInInspector;

                            webcamManager.TargetCamID = MixedRealityTargetCamID;
                            webcamManager.useFrontCam = MixedRealityUseFrontCam;
                            webcamManager.requestResolution = MixedRealityRequestResolution;

                            webcamManager.useFrontCam = false;
                            webcamManager.OnWebcamTextureReady.AddListener(Action_SetWebcamTexture);

                            MainCam.clearFlags = CameraClearFlags.SolidColor;
                            MainCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                        }
                    }
                    else
                    {
                        if (webcamManager != null)
                        {
                            Destroy(webcamManager);
                            webcamManager = null;
                        }
                    }
#else
                    EnableMixedReality = false;
#endif
                    break;
                case FMMediaCaptureMode.RenderCam:
                    break;
                case FMMediaCaptureMode.FullScreen:
                    break;
                case FMMediaCaptureMode.Desktop:
                    break;
            }

            if (_CaptureMode != FMMediaCaptureMode.RenderCam)
            {
                if (RenderCam != null)
                {
                    if (RenderCam.targetTexture != null) RenderCam.targetTexture = null;
                }
            }
        }

        private const string shader_Texture2DArray = "Hidden/FMConvertFromTexture2DArray";
        public Material MatTexture2DArray = null;
        private const string shader_Pano = "Hidden/FMCubemapToEquirect";
        private const string shader_FMDesktop = "Hidden/FMDesktopMask";
        private void AssignMaterials()
        {
            if (MatPano == null || MatPano.shader.name != shader_Pano) try { MatPano = new Material(Shader.Find(shader_Pano)); } catch (Exception e) { Debug.LogWarning(e); }
            if (MatFMDesktop == null || MatFMDesktop.shader.name != shader_FMDesktop) try { MatFMDesktop = new Material(Shader.Find(shader_FMDesktop)); } catch (Exception e) { Debug.LogWarning(e); }

            if (MatTexture2DArray == null || MatTexture2DArray.shader.name != shader_Texture2DArray) try { MatTexture2DArray = new Material(Shader.Find(shader_Texture2DArray)); } catch (Exception e) { Debug.LogWarning(e); }
        }
        private void Reset() { AssignMaterials(); }
        private void Start()
        {
            Application.runInBackground = true;
            ColorSpace = QualitySettings.activeColorSpace;

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            fmDesktopSystemOS = FMDesktopSystemOS.WIN;
#elif UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
            fmDesktopSystemOS = FMDesktopSystemOS.OSX;
#elif UNITY_EDITOR_LINUX || UNITY_STANDALONE_LINUX
            fmDesktopSystemOS = FMDesktopSystemOS.LINUX;
#endif

#if UNITY_2018_2_OR_NEWER
            try { supportsAsyncGPUReadback = SystemInfo.supportsAsyncGPUReadback; }
            catch { supportsAsyncGPUReadback = false; }
#else
            supportsAsyncGPUReadback = false;
#endif

            sourceDescriptor = (UnityEngine.XR.XRSettings.enabled) ? UnityEngine.XR.XRSettings.eyeTextureDesc : new RenderTextureDescriptor(Screen.width, Screen.height, RenderTextureFormat.ARGB32);
            sourceDescriptor.depthBufferBits = 24;

            if (RenderCam != null)
            {
                if (RenderCam.targetTexture != null)
                {
                    rt_reserved = RenderCam.targetTexture;
                    reservedExistingRenderTexture = true;
                }
                else
                {
                    reservedExistingRenderTexture = false;
                }
            }

            CaptureModeUpdate();
            StartAll();
        }

        private void Update()
        {
            CaptureModeUpdate();
        }

        private void CheckResolution()
        {
            CheckTargetRenderResolution();

            bool IsLinear = (ColorSpace == ColorSpace.Linear) && (CaptureMode == FMMediaCaptureMode.FullScreen);
            sourceDescriptor.width = Mathf.FloorToInt(renderResolution.x);
            sourceDescriptor.height = Mathf.FloorToInt(renderResolution.y);
            sourceDescriptor.sRGB = !IsLinear;

            if (PanoramaMode && CaptureMode == FMMediaCaptureMode.RenderCam)
            {
                if (rt_cube == null)
                {
                    rt_cube = new RenderTexture((int)CubemapResolution, (int)CubemapResolution, 0, RenderTextureFormat.ARGB32, IsLinear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
                    //rt_cube.Create();
                }
                else
                {
                    if (rt_cube.width != (int)CubemapResolution || rt_cube.height != (int)CubemapResolution || rt_cube.sRGB != !IsLinear)
                    {
                        if (MainCam != null) { if (MainCam.targetTexture == rt_cube) MainCam.targetTexture = null; }
                        if (RenderCam != null) { if (RenderCam.targetTexture == rt_cube) RenderCam.targetTexture = null; }
                        Destroy(rt_cube);
                        rt_cube = new RenderTexture((int)CubemapResolution, (int)CubemapResolution, 0, RenderTextureFormat.ARGB32, IsLinear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
                        //rt_cube.Create();
                    }
                }

                rt_cube.antiAliasing = 1;
                rt_cube.filterMode = FilterMode.Bilinear;
                rt_cube.anisoLevel = 0;
                rt_cube.dimension = TextureDimension.Cube;
                rt_cube.autoGenerateMips = false;
            }

            //rt1 = GetAndCheckRenderTexture(rt1);
            //rt2 = GetAndCheckRenderTexture(rt2);

            for (int i = 0; i < rtArrayLength; i++)
            {
                GetAndCheckRenderTexture(ref rtArray[i]);
            }

            //if (CapturedTexture == null) { CapturedTexture = new Texture2D(sourceDescriptor.width, sourceDescriptor.height, TextureFormat.RGB24, false, IsLinear); }
            //else
            //{
            //    if (CapturedTexture.width != sourceDescriptor.width || CapturedTexture.height != sourceDescriptor.height)
            //    {
            //        DestroyImmediate(CapturedTexture);
            //        CapturedTexture = new Texture2D(sourceDescriptor.width, sourceDescriptor.height, TextureFormat.RGB24, false, IsLinear);
            //    }
            //}
            AssignMaterials();
        }

        private void GetAndCheckRenderTexture(ref RenderTexture inputRT)
        {
            bool IsLinear = (ColorSpace == ColorSpace.Linear) && (CaptureMode == FMMediaCaptureMode.FullScreen);
            RenderTextureReadWrite readWriteFormat = IsLinear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB;
            //readWriteFormat = RenderTextureReadWrite.Linear;
            if (inputRT == null || inputRT.width != sourceDescriptor.width || inputRT.height != sourceDescriptor.height || inputRT.sRGB != !IsLinear)
            {
                // may have unsupport graphic format bug on Unity2019/2018, fallback to not using descriptor
                if (MainCam != null) { if (MainCam.targetTexture == inputRT) MainCam.targetTexture = null; }
                if (RenderCam != null) { if (RenderCam.targetTexture == inputRT) RenderCam.targetTexture = null; }
                if (inputRT != null) DestroyImmediate(inputRT);

                // may have unsupport graphic format bug on Unity2019/2018, fallback to not using descriptor
                try
                {
                    sourceDescriptor.sRGB = !IsLinear;
                    sourceDescriptor.depthBufferBits = sourceDescriptor.depthBufferBits > 0 ? sourceDescriptor.depthBufferBits : 16;
                    sourceDescriptor.useMipMap = false;
                    sourceDescriptor.autoGenerateMips = false;
                    sourceDescriptor.mipCount = 0;
                    inputRT = new RenderTexture(sourceDescriptor);
                }
                catch
                {
                    if (inputRT != null) DestroyImmediate(inputRT);
                    inputRT = new RenderTexture(sourceDescriptor.width, sourceDescriptor.height, sourceDescriptor.depthBufferBits, RenderTextureFormat.ARGB32, readWriteFormat)
                    {
                        // enableRandomWrite = true,  // Allow GPU write access
                        useMipMap = false,          // Disable mipmaps
                        autoGenerateMips = false    // Avoid automatic mipmap generation
                    };
                }

                inputRT.Create();
            }

            // Return the updated or newly created RenderTexture
            //return inputRT;
        }


        private FMYUVCore.FMYUVEncoder fmyuvEncoder;
        private FMYUVCore.FMYUVLayout YUVLayout = FMYUVCore.FMYUVLayout.None;
        public FMYUVCore.FMYUVLayout GetYUVLayout() { return YUVLayout; }
        private void ProcessCapturedTexture(Texture inputTexture)
        {
            if (stoppedOrCancelled()) return;

            YUVLayout = OutputFormat == FMMediaFrameFormat.RGBA ? FMYUVCore.FMYUVLayout.None : FMYUVCore.FMYUVLayout.Planar;
            if (OutputFormat == FMMediaFrameFormat.FMVPX || OutputFormat == FMMediaFrameFormat.VPX)
            {
                if (TryHardwareAcceleration)
                {
#if UNITY_ANDROID && !UNITY_EDITOR
                    YUVLayout = FMYUVCore.FMYUVLayout.SemiPlanar;
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                    //try using MFVideoFormat_VP90, but not work...
                    if (VPXVersion == FMMediaVPXVersion.VP9) YUVLayout = FMYUVCore.FMYUVLayout.SemiPlanar;
#endif
                }
            }
            if (OutputFormat == FMMediaFrameFormat.FMAV1 || OutputFormat == FMMediaFrameFormat.AV1)
            {
                if (TryHardwareAcceleration)
                {
#if UNITY_ANDROID && !UNITY_EDITOR
                    YUVLayout = FMYUVCore.FMYUVLayout.SemiPlanar;
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                    YUVLayout = FMYUVCore.FMYUVLayout.SemiPlanar;
#endif
                }
            }
            if (OutputFormat == FMMediaFrameFormat.FMMJPEG || OutputFormat == FMMediaFrameFormat.MJPEG)
            {

#if (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
                TryHardwareAcceleration = true;
#endif
                if (TryHardwareAcceleration)
                {
#if (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
                    YUVLayout = FMYUVCore.FMYUVLayout.None;
#elif UNITY_VISIONOS && !UNITY_EDITOR
                    YUVLayout = FMYUVCore.FMYUVLayout.None;
#elif UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
                    YUVLayout = FMYUVCore.FMYUVLayout.None;
#elif UNITY_ANDROID
#else
#endif
                }
            }
#if FMMEDIA_ADDON
            if (OutputFormat == FMMediaFrameFormat.FMAVC || OutputFormat == FMMediaFrameFormat.AVC)
            {
                //if (TryHardwareAcceleration)
                {
#if (UNITY_IOS || UNITY_VISIONOS) && !UNITY_EDITOR
                    YUVLayout = FMYUVCore.FMYUVLayout.SemiPlanar;
#elif UNITY_VISIONOS && !UNITY_EDITOR
                    YUVLayout = FMYUVCore.FMYUVLayout.SemiPlanar;
#elif UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
                    YUVLayout = FMYUVCore.FMYUVLayout.SemiPlanar;
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                    YUVLayout = FMYUVCore.FMYUVLayout.SemiPlanar;
#elif UNITY_ANDROID
                    YUVLayout = FMYUVCore.FMYUVLayout.SemiPlanar;
#else
#endif
                }
            }
            #endif
            //streamWidth = inputTexture.width;
            //streamHeight = inputTexture.height;

            if (fmyuvEncoder == null) fmyuvEncoder = new FMYUVCore.FMYUVEncoder();
#if !FM_WEBCAM_DISABLED || POLYSPATIAL_ENABLE_WEBCAM
            if (EnableMixedReality) fmyuvEncoder.AddMixedRealityBackground(webcamTexture, MixedRealityFlipX, MixedRealityFlipY, MixedRealityScaleX, MixedRealityScaleY, MixedRealityOffsetX, MixedRealityOffsetY);
#endif
            if (!EnableMixedReality) fmyuvEncoder.DisableWebcam();

            fmyuvEncoder.SetFMMediaCaptureMode(CaptureMode);
            //fmyuvEncoder.CropSize(false, false, 1f, 1f, 0f, 0f);
            fmyuvEncoder.CropSize(ViewFlipX, ViewFlipY, ViewScaleX, ViewScaleY, ViewOffsetX, ViewOffsetY);
            //updateRenderTextureIndex();
            //if (ChromaSubsampling == FMYUVCore.FMChromaSubsampling.Subsampling444)
            //{
            //    if(OutputFormat != FMMediaFrameFormat.FMMJPEG && OutputFormat != FMMediaFrameFormat.YUV)
            //    ChromaSubsampling = FMYUVCore.FMChromaSubsampling.Subsampling420;
            //}

            fmyuvEncoder.Encode(inputTexture, GetStreamWidth(), GetStreamHeight(), YUVLayout, ChromaSubsampling, (supportsAsyncGPUReadback && AsyncGPUReadbackMode == FMMediaAsyncGPUReadybackMode.Enabled),
                rt_index,
                (_data, _index) =>
                {
                    if (_data != null)
                    {
                        RawTextureData = _data;
                        EncodeBytesAsync();
                    }
                    EncodingCountDecrease();

                    if (_index >= 0)
                    {
                        LastUpdatedIndex = _index;
                        //DebugLog("LastUpdatedIndex: " + LastUpdatedIndex);
                    }
                });
            //useFirstRenderTexture = !useFirstRenderTexture;

            updateRenderTextureIndex();
        }

        public byte[] RawTextureData = new byte[0];

#if FMETP_URP
        //private RenderTexture rt_source;
        //private RenderTexture currentRenderTexture; // In URP Editor Camera, we have to backup its current render texture, otherwise it will be black screen in scene's view(runtime)
        private async void DelayAddRenderPipelineListenersAsync(int inputDelayMS)
        {
            await FMCoreTools.AsyncTask.Delay(inputDelayMS);
#if UNITY_VISIONOS
            while (!stoppedOrCancelled())
            {
                await FMCoreTools.AsyncTask.Delay(1);
                await FMCoreTools.AsyncTask.Yield();
                if (urpRenderRequested) OnRenderImageURP(rtArray[rt_index]);
            }
#else
            AddRenderPipelineListeners();
#endif
        }

        private void AddRenderPipelineListeners()
        {
            RenderPipelineManager.endCameraRendering += RenderPipelineManager_endCameraRendering;
            RenderPipelineManager.beginCameraRendering += RenderPipelineManager_beginCameraRendering;
            
            //probably need this, to fix the bug on older Unity version, which seems likely overriding the render texture buffer
            DestroyAllRenderTexture();
        }

        private void RemoveRenderPipelineListeners()
        {
            RenderPipelineManager.endCameraRendering -= RenderPipelineManager_endCameraRendering;
            RenderPipelineManager.beginCameraRendering -= RenderPipelineManager_beginCameraRendering;
        }

        private void RenderPipelineManager_beginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (EnableMixedReality)
            {
                MainCam.allowHDR = false;
                UniversalAdditionalCameraData cameraData = MainCam.GetComponent<UniversalAdditionalCameraData>();
                if (cameraData != null)
                {
                    cameraData.renderPostProcessing = false;
                }
            }
        }

        private void RenderPipelineManager_endCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            //OnPostRender();
            OnRenderImageURP(rtArray[rt_index]);
        }
        //private RenderPipeline.StandardRequest urpRenderRequest = null;
        private bool urpRenderRequested = false;
        private async void URPMainCameraRenderTextureRefreshAsync()
        {
            if (CaptureMode != FMMediaCaptureMode.MainCam) return;
            if (NeedUpdateTexture && !EncodingTexture())
            {
                NeedUpdateTexture = false;
                EncodingCountIncrease();

                //#if UNITY_2023_1_OR_NEWER
                //                await Awaitable.NextFrameAsync();
                //#else
                //                await WaitForEndOfFrameAsync();
                //#endif

                //await FMCoreTools.AsyncTask.Yield();
                CheckResolution();

                //if (urpRenderRequest == null) urpRenderRequest = new RenderPipeline.StandardRequest();
                RenderPipeline.StandardRequest urpRenderRequest = new RenderPipeline.StandardRequest();
                if (RenderPipeline.SupportsRenderRequest(MainCam, urpRenderRequest))
                {
                    urpRenderRequest.destination = rtArray[rt_index];
                    RenderPipeline.SubmitRenderRequest(MainCam, urpRenderRequest);
                    urpRenderRequested = true;
                }
                else { EncodingCountDecrease(); }
            }
        }
        private void OnRenderImageURP(RenderTexture source)
        {
            //DebugLog("urpRenderRequested: " + urpRenderRequested + " | " + EncodingTexture());
            if (_CaptureMode == FMMediaCaptureMode.MainCam)
            {
                if (urpRenderRequested)
                {
                    //NeedUpdateTexture = false;
                    //CheckResolution();

                    urpRenderRequested = false;

                    //RenderTexture to Texture2D
                    ProcessCapturedTexture(rtArray[rt_index]);
                }
            }
        }
#else
        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            Graphics.Blit(source, destination);
            if (!initialised) return;
            if (_CaptureMode == FMMediaCaptureMode.MainCam)
            {
                if (NeedUpdateTexture && !EncodingTexture())
                {
                    NeedUpdateTexture = false;
                    EncodingCountIncrease();

                    CheckResolution();
                    if (source.dimension == TextureDimension.Tex2DArray)
                    {
                        MatTexture2DArray.SetTexture("_MainTexArray", source);
                        MatTexture2DArray.SetFloat("_LayerIndex", 0);
                        Graphics.Blit(null, rtArray[rt_index], MatTexture2DArray);
                    }
                    else
                    {
                        Graphics.Blit(source, rtArray[rt_index]);
                    }

                    ProcessCapturedTexture(rtArray[rt_index]);

                    //// Create or reuse the RenderTexture from rtArray[rt_index]
                    //RenderTexture captureTexture = rtArray[rt_index];

                    //// Blit source to the capture texture
                    //Graphics.Blit(source, captureTexture);

                    //// Process the texture
                    //ProcessCapturedTexture(captureTexture);

                    //// Release the texture after use to prevent memory growth
                    //captureTexture.Release();
                }
            }
        }
#endif

        #region FMDesktopCore New

        private FMDesktopManager fmDesktopManager;
        private Texture2D desktopFrame;

        #endregion
        private async void RenderTextureRefreshAsync()
        {
            if (NeedUpdateTexture && !EncodingTexture())
            {
                NeedUpdateTexture = false;
                EncodingCountIncrease();

#if UNITY_2023_1_OR_NEWER
                await Awaitable.EndOfFrameAsync();
#else
                await WaitForEndOfFrameAsync();
#endif
                CheckResolution();

                if (_CaptureMode == FMMediaCaptureMode.RenderCam)
                {
                    if (RenderCam != null)
                    {
                        if (RenderCam.enabled == false) RenderCam.enabled = true;
                        if (PanoramaMode)
                        {
                            RenderCam.targetTexture = rt_cube;
                            RenderCam.RenderToCubemap(rt_cube);

                            Shader.SetGlobalFloat("FORWARD", RenderCam.transform.eulerAngles.y * 0.01745f);
                            //MatPano.SetFloat("_Brightness", brightness);
                            Graphics.Blit(rt_cube, rtArray[rt_index], MatPano);
                        }
                        else
                        {
                            if (reservedExistingRenderTexture)
                            {
                                RenderCam.targetTexture = rt_reserved;
                                Graphics.Blit(rt_reserved, rtArray[rt_index]);
                            }
                            else
                            {
                                RenderCam.targetTexture = rtArray[rt_index];
                                RenderCam.Render();
                                RenderCam.targetTexture = null;
                            }

                        }

                        ProcessCapturedTexture(rtArray[rt_index]);
                    }
                    else { EncodingCountDecrease(); }
                }

                if (_CaptureMode == FMMediaCaptureMode.FullScreen)
                {
                    if (rtFullScreen == null || rtFullScreen.width != Screen.width || rtFullScreen.height != Screen.height)
                    {
                        if (rtFullScreen != null) Destroy(rtFullScreen);
                        rtFullScreen = new RenderTexture(Screen.width, Screen.height, 0);
                    }
                    ScreenCapture.CaptureScreenshotIntoRenderTexture(rtFullScreen);

                    if (ResolutionScaling == 1f)
                    {
                        ProcessCapturedTexture(rtFullScreen);
                    }
                    else
                    {
                        Graphics.Blit(rtFullScreen, rtArray[rt_index]);
                        ProcessCapturedTexture(rtArray[rt_index]);
                    }
                }

                if (_CaptureMode == FMMediaCaptureMode.Desktop)
                {
                    #if UNITY_EDITOR || UNITY_STANDALONE
                    if (fmDesktopManager == null)
                    {
                        if (FMDesktopManager.instance == null)
                        {
                            fmDesktopManager = this.gameObject.AddComponent<FMDesktopManager>();
                            fmDesktopManager.hideFlags = HideFlags.HideInInspector;
                        }
                        else
                        {
                            fmDesktopManager = FMDesktopManager.instance;
                        }
                    }

                    FMDesktopMonitorCount = fmDesktopManager.GetMonitorCount();
                    if ((int)FMDesktopTargetDisplay >= FMDesktopMonitorCount)
                    {
                        FMDesktopTargetDisplay = (FMDesktopDisplayID)(FMDesktopMonitorCount - 1);
                    }

                    while (!stoppedOrCancelled() && !fmDesktopManager.IsReady()) await FMCoreTools.AsyncTask.Delay(1);

                    int _displayIndex = (int)FMDesktopTargetDisplay;
                    FMDesktop.FMDesktop _desktop = fmDesktopManager.GetDesktop(_displayIndex);
                    _desktop.ShowCursor(FMDesktopShowCursor);
                    _desktop.SupportHiDPI(FMDesktopSupportHiDPI);
                    _desktop.SupportNativeTexture(SupportNativeTexture);
                    _desktop.RequestUpdate(FMDesktopAsyncCapture);

                    while (!stoppedOrCancelled() && _desktop.GetTextureFrame() == null) await FMCoreTools.AsyncTask.Delay(1);

                    desktopFrame = _desktop.GetTextureFrame();
                    if (desktopFrame != null)
                    {
                        fmDesktopFrameWidth = (Int16)_desktop.GetFrameWidth();
                        fmDesktopFrameHeight = (Int16)_desktop.GetFrameHeight();
                        fmDesktopFrameStride = (Int16)4;
                        fmDesktopMonitorOffsetX = (Int16)_desktop.GetFrameOrigin().x;
                        fmDesktopMonitorOffsetY = (Int16)_desktop.GetFrameOrigin().y;
                        fmDesktopMonitorScaling = (Int16)_desktop.GetFrameScaleFactor();

                        CheckResolution();

                        if (fmyuvEncoder == null) fmyuvEncoder = new FMYUVCore.FMYUVEncoder();
                        fmyuvEncoder.AddFMDesktopFrame(desktopFrame, FMDesktopRangeX, FMDesktopRangeY, (float)FMDesktopRotationAngle,
                            2.2f, //assuming the default gamma of your monitor is 2.2
                            FMDesktopFlipX, FMDesktopFlipY, 1f, 1f, FMDesktopOffsetX, FMDesktopOffsetY
                            );

                        if (PreviewSource == FMMediaFramePreviewSource.Buffered)
                        {
                            MatFMDesktop.SetFloat("_ShowCursor", 0f);
                            MatFMDesktop.SetFloat("_FlipX", FMDesktopFlipX ? 1f : 0f);
                            MatFMDesktop.SetFloat("_FlipY", FMDesktopFlipY ? 1f : 0f);
                            MatFMDesktop.SetFloat("_RangeX", FMDesktopRangeX);
                            MatFMDesktop.SetFloat("_RangeY", FMDesktopRangeY);
                            MatFMDesktop.SetFloat("_OffsetX", FMDesktopOffsetX);
                            MatFMDesktop.SetFloat("_OffsetY", FMDesktopOffsetY);
                            MatFMDesktop.SetFloat("_RotationAngle", (float)FMDesktopRotationAngle);
                            MatFMDesktop.SetTexture("_MainTex", desktopFrame);
                            Graphics.Blit(desktopFrame, rtArray[rt_index], MatFMDesktop);
                        }
                        ProcessCapturedTexture(desktopFrame);

                        _desktop.RequestUpdate(FMDesktopAsyncCapture);
                    }
                    else
                    {
                        EncodingCountDecrease();
                    }

                    #endif
                }
            }
        }

        public void Action_UpdateTexture() { RequestTextureUpdate(); }

        private void RequestTextureUpdate()
        {
            if (EncodingTexture()) return;
            NeedUpdateTexture = true;
            if (_CaptureMode != FMMediaCaptureMode.MainCam) RenderTextureRefreshAsync();

#if FMETP_URP
            URPMainCameraRenderTextureRefreshAsync();
#endif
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

            if (OutputFormat != FMMediaFrameFormat.MJPEG && !OutputFormat.ToString().Contains("FM"))
            {
                switch(OutputFormat)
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
            if (OutputFormat != FMMediaFrameFormat.FMMJPEG && OutputFormat != FMMediaFrameFormat.FMVPX) GZipMode = FMZipProcessMode.None;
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
                dataByteTemp = _autoSkipGZip ? inputData : await FMZipHelper.FMZippedByteAsync(inputData, FMZipCompressionLevel.Z_BEST_COMPRESSION, GZipMode, cancellationTokenSource_global.Token);

                if (dataByteTemp == null)
                {
                    _autoSkipGZip = true; //when error occurs, use the original data instead...
                    dataByteTemp = inputData;
                }

                //==================getting byte data==================
                int _length = dataByteTemp.Length;
                dataLength = _length;

                int _offset = 0;
                byte[] _meta_label = BitConverter.GetBytes(label);
                byte[] _meta_id = BitConverter.GetBytes(dataID);
                byte[] _meta_length = BitConverter.GetBytes(_length);

                byte[] _meta_monitorOffsetX = BitConverter.GetBytes(FMDesktopStreamMonitorOffsetX);
                byte[] _meta_monitorOffsetY = BitConverter.GetBytes(FMDesktopStreamMonitorOffsetY);
                byte[] _meta_frameWidth = BitConverter.GetBytes(FMDesktopStreamFrameWidth);
                byte[] _meta_frameHeight = BitConverter.GetBytes(FMDesktopStreamFrameHeight);

                //for mac retina x2, otherwise the default value should be 1 on other platforms
                byte _meta_monitorScaling = (byte)FMDesktopStreamMonitorScaling;
                byte _meta_OS = (byte)fmDesktopSystemOS;

                int _metaByteLength = 15;
                if (CaptureMode == FMMediaCaptureMode.Desktop) _metaByteLength += 9;

                int _chunkSize = GetChunkSize();
                if (OutputFormat == FMMediaFrameFormat.FMMJPEG) _chunkSize -= _metaByteLength;
                int _chunkCount = Mathf.CeilToInt((float)_length / (float)_chunkSize);

                for (int i = 1; i <= _chunkCount; i++)
                {
                    //int _dataByteLength = (i == _chunkCount) ? (_length % _chunkSize) : (_chunkSize);
                    int _dataByteLength = Mathf.Min(_length - _offset, _chunkSize);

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
                        SendByte[14] = (byte)(CaptureMode == FMMediaCaptureMode.Desktop ? _meta_monitorScaling : 0);
                        if (CaptureMode == FMMediaCaptureMode.Desktop)
                        {
                            SendByte[15] = _meta_OS;
                            Buffer.BlockCopy(_meta_monitorOffsetX, 0, SendByte, 16, 2);
                            Buffer.BlockCopy(_meta_monitorOffsetY, 0, SendByte, 18, 2);
                            Buffer.BlockCopy(_meta_frameWidth, 0, SendByte, 20, 2);
                            Buffer.BlockCopy(_meta_frameHeight, 0, SendByte, 22, 2);
                        }

                        Buffer.BlockCopy(dataByteTemp, _offset, SendByte, _metaByteLength, _dataByteLength);
                        switch(OutputFormat)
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
                //_canRefreshPreviewImage = true;
            }
        }

        private void LateUpdate()
        {
            if (!EncodingTexture()) CleanupAndUpdatePreview();
        }

        private void CleanupAndUpdatePreview()
        {
            //if (_canRefreshPreviewImage)
            {
                switch (PreviewType)
                {
                    case FMMediaFramePreviewType.None: break;
                    case FMMediaFramePreviewType.RawImage: PreviewRawImage.texture = GetStreamTexture(PreviewSource == FMMediaFramePreviewSource.RawFrame); break;
                    case FMMediaFramePreviewType.MeshRenderer: PreviewMeshRenderer.material.mainTexture = GetStreamTexture(PreviewSource == FMMediaFramePreviewSource.RawFrame); break;
                }
            }
        }
        //private bool _canRefreshPreviewImage = false;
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
                if(OutputFormat == FMMediaFrameFormat.FMVPX || OutputFormat == FMMediaFrameFormat.VPX)
                {
                    if (VPXVersion == FMMediaVPXVersion.VP8) ChromaSubsampling = FMYUVCore.FMChromaSubsampling.Subsampling420;
                }
            }

            //_canRefreshPreviewImage = false;
            if (OutputFormat == FMMediaFrameFormat.RGBA)
            {
                OnRawRGB24ReadyEvent.Invoke(RawTextureData);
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
                if (VPXVersion == FMMediaVPXVersion.VP9)
                {
//#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
//                await FMMediaCore.GetAllMFCodecsAsync();
//                if (!FMMediaCore.GetNativeEncoder_VP9()) TryHardwareAcceleration = false;
//#endif
                }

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
//#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
//                await FMMediaCore.GetAllMFCodecsAsync();
//                if (!FMMediaCore.GetNativeEncoder_AV1()) TryHardwareAcceleration = false;
//#endif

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
            else if(OutputFormat == FMMediaFrameFormat.FMAVC || OutputFormat == FMMediaFrameFormat.AVC)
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

#if FMETP_URP
            RemoveRenderPipelineListeners();
#endif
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

            //Cleanup old render textures
            DestroyAllRenderTexture();
            //CheckTargetRenderResolution();
            CheckResolution();
#if FMETP_URP
            DelayAddRenderPipelineListenersAsync(2000);
#endif
            stop = false;
            SenderAsync();

            NeedUpdateTexture = false;
            EncodingCount = 0;
        }
    }
}