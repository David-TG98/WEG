using System.Collections;
using UnityEngine;
using System;
using UnityEngine.UI;
using System.IO;
using System.Threading;
using FMSolution.FMZip;
using FMSolution.FMMedia;
using FMSolution.FMDesktop;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace FMSolution.FMETP
{
    [AddComponentMenu("FMETP/Mapper/GameViewDecoder")]
    public class GameViewDecoder : MonoBehaviour
    {
        public bool ShowLog = true;
        private void DebugLog(string inputString)
        {
            if (ShowLog) Debug.Log(inputString);
        }

        #region EditorProps
        public bool EditorShowSettings = true;
        public bool EditorShowDecoded = true;
        public bool EditorShowDesktopFrameInfo = false;
        public bool EditorShowPairing = true;


        public bool EditorShowPreview = false;
        #endregion

        public static GameViewDecoder InitAndCreate(
            GameObject go,

            FMMediaAsyncMode inputAsyncMode,
            float inputDecoderDelay,
            bool inputMono,
            FilterMode inputDecodedFilterMode,
            TextureWrapMode inputDecodedWrapMode,
            float inputSharpen,
            float inputDeNoise,
            FMMediaFramePreviewType inputPreviewType,
            RawImage inputPreviewRawImage,
            MeshRenderer inputPreviewMeshRenderer,
            UInt16 inputlabel
            )
        {
            GameViewDecoder _decoder = go.AddComponent<GameViewDecoder>();

            _decoder.AsyncMode = inputAsyncMode;

            _decoder.DecoderDelay = inputDecoderDelay;
            _decoder.Mono = inputMono;

            _decoder.DecodedFilterMode = inputDecodedFilterMode;
            _decoder.DecodedWrapMode = inputDecodedWrapMode;

            _decoder.Sharpen = inputSharpen;
            _decoder.DeNoise = inputDeNoise;

            _decoder.PreviewType = inputPreviewType;
            _decoder.PreviewRawImage = inputPreviewRawImage;
            _decoder.PreviewMeshRenderer = inputPreviewMeshRenderer;

            _decoder.label = inputlabel;
            return _decoder;
        }

        //public bool FastMode = true;
        public FMMediaAsyncMode AsyncMode = FMMediaAsyncMode.Asynchronous;
        public bool TryHardwareAcceleration = false;

        [Range(0f, 10f)]
        public float DecoderDelay = 0f;
        private float DecoderDelay_old = 0f;

        //public Texture ReceivedTexture { get { return (ColorReductionLevel > 0 || DeNoise > 0 || Sharpen > 0 ? (Texture)receivedRenderTexture : (Texture)ReceivedTexture2D); } }
        public Texture GetReceivedTexture() { return receivedRenderTexture; }
        //public Texture2D ReceivedTexture2D;
        private RenderTexture receivedRenderTexture;
        public int ColorReductionLevel = 0;

        private bool isDesktopFrame = false;
        private Rect fmDesktopFrameRect = new Rect(0, 0, 0, 0);
        private float fmDesktopMonitorScaling = 1f;

        public bool IsDesktopFrame { get { return isDesktopFrame; } }
        private FMDesktopSystemOS fmDesktopSystemOS = FMDesktopSystemOS.NULL;
        /// <summary>
        /// Return original Desktop Monitor Frame OffsetX, OffsetY, Width, Height when detected, otherwise return zero value;
        /// </summary>
        public Rect GetFMDesktopFrameRect { get { return isDesktopFrame ? fmDesktopFrameRect : new Rect(0, 0, 0, 0); } }
        public float GetFMDesktopMonitorScaling { get { return isDesktopFrame ? fmDesktopMonitorScaling : 1f; } }
        public FMDesktopSystemOS GetFMDesktopSystemOS { get { return fmDesktopSystemOS; } }

        public FMMediaFramePreviewType PreviewType = FMMediaFramePreviewType.None;
        public RawImage PreviewRawImage;
        public MeshRenderer PreviewMeshRenderer;

        /// <summary>
        /// OnReceivedTextureEvent() will be invoked when the received new texture is ready
        /// </summary>
        public UnityEventTexture OnReceivedTextureEvent = new UnityEventTexture();
        /// <summary>
        /// OnReceivedDesktopFrameRectEvent will be invoked when the received frame is detected as Desktop Monitor frame, and it will be invoke once after OnReceivedTextureEvent().
        /// </summary>
        public UnityEventRect OnReceivedDesktopFrameRectEvent = new UnityEventRect();

        public FilterMode DecodedFilterMode = FilterMode.Bilinear;
        public TextureWrapMode DecodedWrapMode = TextureWrapMode.Clamp;
        public bool Mono = false;
        [Range(0f, 1f)] public float Sharpen = 0f;
        [Range(0f, 1f)] public float DeNoise = 0f;
        [Range(0f, 1f)] public float Dither = 2f / 255f;
        [Range(0f, 1f)] public float DitherTimeScale = 1f;

        //private void Reset() { AssignMaterials(true); }

        // Use this for initialization
        private void Start()
        {
            Application.runInBackground = true;
            //AssignMaterials();
        }

        private bool ReadyToGetFrame = true;

        //[Header("Pair Encoder & Decoder")]
        [Range(1000, UInt16.MaxValue)] public UInt16 label = 1001;
        private UInt16 dataID = 0;
        private int dataLength = 0;
        private int receivedLength = 0;

        private byte[] dataByte;
        //private bool isGZipped = false;
        public FMZipProcessMode GZipMode = FMZipProcessMode.HighPerformance;
        private FMMediaFrameFormat frameFormat;
        public FMMediaVPXVersion VPXVersion = FMMediaVPXVersion.VP8;

        public void Action_ProcessImageData(byte[] _byteData)
        {
            if (!enabled) return;
            if (_byteData == null) return;
            if (_byteData.Length <= 14) return;

            UInt16 _label = BitConverter.ToUInt16(_byteData, 0);
            if (_label != label) return;
            UInt16 _dataID = BitConverter.ToUInt16(_byteData, 2);

            if (_dataID != dataID) receivedLength = 0;
            dataID = _dataID;
            dataLength = BitConverter.ToInt32(_byteData, 4);
            int _offset = BitConverter.ToInt32(_byteData, 8);

            bool _isGZipped = _byteData[12] == 1;
            if (_byteData[13] != (byte)frameFormat)
            {
                frameFormat = (FMMediaFrameFormat)_byteData[13];
                ReadyToGetFrame = true;
            }

            //check if the texture is Desktop frame?
            isDesktopFrame = _byteData[14] != 0 ? true : false;
            int _metaByteLength = isDesktopFrame ? 24 : 15;

            if (receivedLength == 0) dataByte = new byte[dataLength];
            int _chunkLength = _byteData.Length - _metaByteLength;
            if (_offset + _chunkLength <= dataByte.Length)
            {
                receivedLength += _chunkLength;
                Buffer.BlockCopy(_byteData, _metaByteLength, dataByte, _offset, _chunkLength);
            }

            if (receivedLength == dataLength)
            {
                //if (DecoderDelay_old != DecoderDelay) StopAll();
                if (this.isActiveAndEnabled)
                {
                    if (isDesktopFrame)
                    {
                        fmDesktopMonitorScaling = (float)_byteData[14];
                        fmDesktopSystemOS = (FMDesktopSystemOS)((int)_byteData[15]);
                        fmDesktopFrameRect.x = (float)BitConverter.ToInt16(_byteData, 16);
                        fmDesktopFrameRect.y = (float)BitConverter.ToInt16(_byteData, 18);
                        fmDesktopFrameRect.width = (float)BitConverter.ToInt16(_byteData, 20);
                        fmDesktopFrameRect.height = (float)BitConverter.ToInt16(_byteData, 22);
                    }
                    ProcessImageDataAsync(dataByte, _isGZipped, frameFormat);
                }
            }
        }

        /*
        //try syncing the packet order? (probably not need, the previous packet order bug is due to the async callback_completion time...
        private int maxBufferSize = 5;
        private Dictionary<UInt16, (byte[] data, int receivedLength, int dataLength, byte[] metadata)> dataBuffer = new();
        private UInt16? GetOldestKey(Dictionary<UInt16, (byte[] data, int receivedLength, int dataLength, byte[] metadata)> buffer)
        {
            if (buffer.Count == 0) return null;
            return buffer.Keys.First(); // Keys are returned in insertion order (C# 7.3+)
        }
        private int lastID = 0;
        private UInt16 maxID = 1024;
        private UInt16 bufferedIDThreshold = 5;
        private UInt16 GetRemovableID(UInt16 inputID)
        {
            if(inputID > bufferedIDThreshold)
            {
                return (UInt16)(inputID - bufferedIDThreshold);
            }
            else
            {
                return (UInt16)(maxID - inputID);
            }
        }
        public void Action_ProcessImageData(byte[] _byteData)
        {
            if (!enabled || _byteData == null || _byteData.Length <= 14) return;

            UInt16 _label = BitConverter.ToUInt16(_byteData, 0);
            if (_label != label) return;

            UInt16 _dataID = BitConverter.ToUInt16(_byteData, 2);
            int _dataLength = BitConverter.ToInt32(_byteData, 4);
            int _offset = BitConverter.ToInt32(_byteData, 8);
            bool _isGZipped = _byteData[12] == 1;
            FMMediaFrameFormat _frameFormat = (FMMediaFrameFormat)_byteData[13];
            bool _isDesktopFrame = _byteData[14] != 0;

            int _metaByteLength = _isDesktopFrame ? 24 : 15;
            int _chunkLength = _byteData.Length - _metaByteLength;
            if (_chunkLength <= 0 || _offset + _chunkLength > _dataLength) return;

            lock (dataBuffer) // Ensure thread safety
            {

                // Remove the oldest entry if the buffer size exceeds the limit
                //if (!dataBuffer.ContainsKey(_dataID) && dataBuffer.Count >= maxBufferSize)
                //{
                //    var oldestKey = GetOldestKey(dataBuffer);
                //    if (oldestKey != null)
                //    {
                //        dataBuffer.Remove(oldestKey.Value);
                //    }

                //    DebugLog("dataBuffer: " + dataBuffer.Count);
                //}

                DebugLog("lastID: " + lastID + " | " + _dataID);
                if (!dataBuffer.TryGetValue(_dataID, out var buffer))
                {
                    buffer = (new byte[_dataLength], 0, _dataLength, new byte[_metaByteLength]);
                    Buffer.BlockCopy(_byteData, 0, buffer.metadata, 0, _metaByteLength);
                    dataBuffer[_dataID] = buffer;

                    lastID = _dataID;

                    UInt16 _removableID = GetRemovableID(_dataID);
                    if (dataBuffer.ContainsKey(_removableID))
                    {
                        dataBuffer.Remove(_removableID);
                        DebugLog("Remove!: " + _removableID + " | " + _dataID);
                    }
                }

                var (data, receivedLength, dataLength, metadata) = buffer;

                try
                {
                    // Copy the chunk into the buffer
                    Buffer.BlockCopy(_byteData, _metaByteLength, data, _offset, _chunkLength);
                }
                catch(Exception e)
                {
                    DebugLog("decode bug: "+_byteData.Length + " | " + _metaByteLength + " | " + data.Length + " | " + _offset + " | " + _chunkLength);
                    DebugLogError(e);
                }
                receivedLength += _chunkLength;

                // Update buffer state
                dataBuffer[_dataID] = (data, receivedLength, dataLength, metadata);

                // Check if all chunks are received
                if (receivedLength == dataLength)
                {
                    DebugLog("okok: "+_dataID + " | " + receivedLength + " / " + dataLength);
                    // Remove from buffer
                    dataBuffer.Remove(_dataID);

                    // Process complete image data
                    if (_byteData[14] != 0)
                    {
                        ProcessDesktopMetadata(metadata);
                    }

                    ProcessImageDataAsync(data, metadata[12] == 1, (FMMediaFrameFormat)metadata[13]);
                }
            }
        }
        */

        private void ProcessDesktopMetadata(byte[] data)
        {
            fmDesktopMonitorScaling = (float)data[14];
            fmDesktopSystemOS = (FMDesktopSystemOS)((int)data[15]);
            fmDesktopFrameRect.x = (float)BitConverter.ToInt16(data, 16);
            fmDesktopFrameRect.y = (float)BitConverter.ToInt16(data, 18);
            fmDesktopFrameRect.width = (float)BitConverter.ToInt16(data, 20);
            fmDesktopFrameRect.height = (float)BitConverter.ToInt16(data, 22);
        }

        private FMYUVCore.FMYUVDecoder fmyuvDecoder = new FMYUVCore.FMYUVDecoder();
        private FMJPEGCore.FMJPEGDecoder fmjpegDecoder;
        private void onDecodedRenderTexture(RenderTexture inputRT)
        {
            if (!stoppedOrCancelled())
            {
                receivedRenderTexture = inputRT;
#if UNITY_VISIONOS
                    Unity.PolySpatial.PolySpatialObjectUtils.MarkDirty(receivedRenderTexture);
#endif
                switch (PreviewType)
                {
                    case FMMediaFramePreviewType.None: break;
                    case FMMediaFramePreviewType.RawImage: PreviewRawImage.texture = GetReceivedTexture(); break;
                    case FMMediaFramePreviewType.MeshRenderer: PreviewMeshRenderer.material.mainTexture = GetReceivedTexture(); break;
                }
                OnReceivedTextureEvent.Invoke(GetReceivedTexture());
                if (isDesktopFrame) OnReceivedDesktopFrameRectEvent.Invoke(fmDesktopFrameRect);
            }
        }
        
        private void callback_completed(FMFrameData decodedResult)
        {
            if (fmyuvDecoder == null) fmyuvDecoder = new FMYUVCore.FMYUVDecoder();
            if (decodedResult.Width <= 0 || decodedResult.Height <= 0) return;
            if (!decodedResult.YUVNativeArray.IsCreated && decodedResult.YUVPtr == IntPtr.Zero && decodedResult.YUVData == null) return;

            fmyuvDecoder.SetMono(Mono);
            fmyuvDecoder.SetSharpen(Sharpen);
            fmyuvDecoder.SetDeNoise(DeNoise);
            fmyuvDecoder.SetDither(Dither);
            fmyuvDecoder.SetDitherTimeScale(DitherTimeScale);
            fmyuvDecoder.SetFilterMode(DecodedFilterMode);
            fmyuvDecoder.SetWrapMode(DecodedWrapMode);

            fmyuvDecoder.Decode(decodedResult, decodedResult.YUVLayout, (rt) =>
            {
                onDecodedRenderTexture(rt);
            }, true);
        }

        private async void ProcessImageDataAsync(byte[] inputByteData, bool _isGZipped, FMMediaFrameFormat _frameFormat)
        {
            if (DecoderDelay > 0) await FMCoreTools.AsyncTask.Delay((int)(DecoderDelay * 1000), cancellationTokenSource_global.Token);
            if (_isGZipped)
            {
#if !UNITY_WEBGL || UNITY_EDITOR //FM Notes: stripped in build bug, with #if UNITY_WEBGL || !UNITY_EDITOR
#else
                if (GZipMode == FMZipProcessMode.HighPerformance) GZipMode = FMZipProcessMode.LowLatency;
#endif
                inputByteData = await FMZipHelper.FMUnzippedByteAsync(inputByteData, cancellationTokenSource_global.Token, GZipMode);
                if (inputByteData == null) { return; }
            }

            if (_frameFormat == FMMediaFrameFormat.FMMJPEG || _frameFormat == FMMediaFrameFormat.MJPEG)
            {
                if (!IsValidJPEG(inputByteData)) { return; }
                if (fmjpegDecoder == null) fmjpegDecoder = FMJPEGCore.CreateDecoder(TryHardwareAcceleration);
                if (!fmjpegDecoder.Ready)
                {
                    bool _opened = fmjpegDecoder.Open(callback_completed, label);
                }
#if UNITY_WEBGL && !UNITY_EDITOR
                    while (!stoppedOrCancelled() && !fmjpegDecoder.Ready)
                    {
                        await FMCoreTools.AsyncTask.Delay(1);
                        await FMCoreTools.AsyncTask.Yield();
                    }
#endif

                if (fmjpegDecoder.Ready) fmjpegDecoder.Decode(inputByteData, AsyncMode == FMMediaAsyncMode.Asynchronous);
            }
            else if (_frameFormat == FMMediaFrameFormat.FMVPX)
            {

                if (FMVPXCore.IsVP8Keyframe(inputByteData, out int _vp8keyWidth, out int _vp8keyHeight))
                {
                    //streamWidth = _vp8keyWidth;
                    //streamHeight = _vp8keyHeight;
                    streamWidth = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 4);
                    streamHeight = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 2);
                    //DebugLog("isKeyVP8: " + streamWidth + " x " + streamHeight);
                    VPXVersion = FMMediaVPXVersion.VP8;
                }
                else if (FMVPXCore.IsVP9Keyframe(inputByteData, out int _vp9keyWidth, out int _vp9keyHeight))
                {
                    //streamWidth = _vp9keyWidth;
                    //streamHeight = _vp9keyHeight;
                    streamWidth = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 4);
                    streamHeight = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 2);
                    //DebugLog("isKeyVP9: " + streamWidth + " x " + streamHeight);
                    VPXVersion = FMMediaVPXVersion.VP9;
                }

                if (streamWidth > 0 && streamHeight > 0)
                {
                    if (fmvpxDecoder == null || fmvpxDecoder.Width != streamWidth || fmvpxDecoder.Height != streamHeight || fmvpxDecoder.VPXVersion != VPXVersion)
                    {
                        fmvpxDecoder?.Close(); // Close if not null
                        fmvpxDecoder = FMVPXCore.CreateFMVPXDecoder(TryHardwareAcceleration);
                        fmvpxDecoder.IncludeFMSuffix = frameFormat == FMMediaFrameFormat.FMVPX;
                    }

                    if (!fmvpxDecoder.Ready)
                    {
                        bool _successed = fmvpxDecoder.Open(streamWidth, streamHeight, (int)MediaThreadCount, VPXVersion, callback_completed, label);
#if UNITY_WEBGL && !UNITY_EDITOR
                        while (!stoppedOrCancelled() && !fmvpxDecoder.Ready)
                        {
                            await FMCoreTools.AsyncTask.Delay(1);
                            await FMCoreTools.AsyncTask.Yield();
                        }
#endif
                    }
                    if (!fmvpxDecoder.Ready)
                    {
                        fmvpxDecoder?.Close();
                        fmvpxDecoder = null;
                        ReadyToGetFrame = true;
                        streamWidth = streamHeight = 0;
                        return;
                    }
                    fmvpxDecoder.Decode(inputByteData, AsyncMode == FMMediaAsyncMode.Asynchronous);
                }
            }
            else if (_frameFormat == FMMediaFrameFormat.FMAV1)
            {
                ////if (FMAOMCore.ExtractAV1SequenceHeaderOBU(inputByteData, out byte[] sequenceHeaderOBU))
                //{
                //    //DebugLog("AV1 Sequence Header: " + FMMediaCore.GetHex(sequenceHeaderOBU));

                //    //if (sequenceHeaderOBU != null)
                //    {
                //        //FMAOMCore.FMAOM_OBU_TYPE OBUType = FMAOMCore.FMAOM_OBU_TYPE.OBU_FRAME;
                //        FMAOMCore.FMAOM_OBU_TYPE OBUType = FMAOMCore.FMAOM_OBU_TYPE.OBU_SEQUENCE_HEADER;
                //        if (FMAOMCore.ExtractAV1OBU(inputByteData, OBUType, out byte[] frameHeaderOBU))
                //        {
                //            DebugLog($@"AV1 {OBUType}: " + FMMediaCore.GetHex(frameHeaderOBU));
                //        }
                //    }
                //    //if (FMAOMCore.IsAV1Keyframe(inputByteData, out int _width, out int _height))
                //    //{
                //    //    //streamWidth = _width;
                //    //    //streamHeight = _height;
                //    //    streamWidth = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 4);
                //    //    streamHeight = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 2);
                //    //    DebugLog("is AV1: " + streamWidth + " x " + streamHeight);
                //    //}
                //}
                //FMAOMCore.FMAOM_OBU_TYPE OBUType = FMAOMCore.FMAOM_OBU_TYPE.OBU_SEQUENCE_HEADER;
                //if (FMAOMCore.ExtractAV1OBU(inputByteData, OBUType, out byte[] frameHeaderOBU))
                //{

                //    DebugLog($@"AV1 {OBUType}: " + FMMediaCore.GetHex(frameHeaderOBU));
                //    if (FMAOMCore.IsAV1Keyframe(inputByteData, out int _width, out int _height))
                //    {
                //        streamWidth = _width;
                //        streamHeight = _height;
                //        //streamWidth = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 4);
                //        //streamHeight = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 2);
                //        DebugLog("is AV1: " + streamWidth + " x " + streamHeight);
                //    }
                //}
                //FMAOMCore.FMAOM_OBU_TYPE OBUType = FMAOMCore.FMAOM_OBU_TYPE.OBU_SEQUENCE_HEADER;
                //if (FMAOMCore.ExtractAV1OBU(inputByteData, OBUType, out byte[] frameHeaderOBU))
                //{
                //    //DebugLog($@"AV1 {OBUType}: " + FMMediaCore.GetHex(frameHeaderOBU) + " | " + FMMediaCore.GetHex(inputByteData));
                //    if (FMAOMCore.IsAV1Keyframe(inputByteData, out int _width, out int _height))
                //    {
                //        //streamWidth = _width;
                //        //streamHeight = _height;
                //        streamWidth = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 4);
                //        streamHeight = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 2);
                //        DebugLog("is AV1: " + streamWidth + " x " + streamHeight);
                //    }
                //}

                bool isSequenceHeader = FMAOMCore.IsFirstOBUSequenceHeader(inputByteData);
                //DebugLog("isSequenceHeader: " + isSequenceHeader);
                if (isSequenceHeader)
                {
                    streamWidth = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 4);
                    streamHeight = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 2);
                    DebugLog("is AV1: " + streamWidth + " x " + streamHeight);

                    //if (FMAOMCore.IsAV1Keyframe(inputByteData, out int _width, out int _height))
                    //{
                    //    //streamWidth = _width;
                    //    //streamHeight = _height;
                    //    streamWidth = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 4);
                    //    streamHeight = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 2);
                    //    DebugLog("is AV1: " + streamWidth + " x " + streamHeight);
                    //}
                }

                //if (FMAOMCore.IsFirstOBUSequenceHeader(inputByteData)
                //    || FMAOMCore.IsAV1Keyframe(inputByteData, out int _width, out int _height))
                //{
                //    streamWidth = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 4);
                //    streamHeight = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 2);
                //    DebugLog("is AV1: " + streamWidth + " x " + streamHeight);
                //}

                if (streamWidth > 0 && streamHeight > 0)
                {
                    if (fmaomDecoder == null || fmaomDecoder.Width != streamWidth || fmaomDecoder.Height != streamHeight)
                    {
                        fmaomDecoder?.Close(); // Close if not null
                        fmaomDecoder = FMAOMCore.CreateFMAOMDecoder(TryHardwareAcceleration);
                        fmaomDecoder.IncludeFMSuffix = frameFormat == FMMediaFrameFormat.FMAV1;
                    }

                    if (!fmaomDecoder.Ready)
                    {
                        bool _successed = fmaomDecoder.Open(streamWidth, streamHeight, (int)MediaThreadCount, callback_completed, label);
#if UNITY_WEBGL && !UNITY_EDITOR
                        while (!stoppedOrCancelled() && !fmaomDecoder.Ready)
                        {
                            await FMCoreTools.AsyncTask.Delay(1);
                            await FMCoreTools.AsyncTask.Yield();
                        }
#endif
                    }
                    if (!fmaomDecoder.Ready)
                    {
                        fmaomDecoder?.Close();
                        fmaomDecoder = null;
                        ReadyToGetFrame = true;
                        streamWidth = streamHeight = 0;
                        return;
                    }
                    fmaomDecoder.Decode(inputByteData, AsyncMode == FMMediaAsyncMode.Asynchronous);
                }
            }
            #if FMMEDIA_ADDON
            else if (_frameFormat == FMMediaFrameFormat.FMAVC)
            {
                if (FMAVCCore.IsAVCSPSKeyframe(inputByteData, out int _keyWidth, out int _keyHeight))
                {
                    //streamWidth = _keyWidth;
                    //streamHeight = _keyHeight;
                    streamWidth = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 4);
                    streamHeight = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 2);
                    //DebugLog("isKeyH264 " + _keyWidth + " x " + _keyHeight);
                }

                if (streamWidth > 0 && streamHeight > 0)
                {
                    if (fmavcDecoder == null || fmavcDecoder.Width != streamWidth || fmavcDecoder.Height != streamHeight)
                    {
                        fmavcDecoder?.Close(); // Close if not null
                        fmavcDecoder = FMAVCCore.CreateFMAVCDecoder(TryHardwareAcceleration);
                        fmavcDecoder.IncludeFMSuffix = frameFormat == FMMediaFrameFormat.FMAVC;
                    }

                    if (!fmavcDecoder.Ready)
                    {
                        bool _successed = fmavcDecoder.Open(streamWidth, streamHeight, (int)MediaThreadCount, TryHardwareAcceleration, callback_completed, label);
#if UNITY_WEBGL && !UNITY_EDITOR
                        while (!stoppedOrCancelled() && !fmavcDecoder.Ready)
                        {
                            await FMCoreTools.AsyncTask.Delay(1);
                            await FMCoreTools.AsyncTask.Yield();
                        }
#endif
                    }
                    if (!fmavcDecoder.Ready)
                    {
                        fmavcDecoder?.Close();
                        fmavcDecoder = null;
                        ReadyToGetFrame = true;
                        streamWidth = streamHeight = 0;
                        return;
                    }
                    fmavcDecoder.Decode(inputByteData, AsyncMode == FMMediaAsyncMode.Asynchronous);
                }
            }
            #endif
        }

        private FMVPXCore.FMVPXDecoder fmvpxDecoder;
        private FMAOMCore.FMAOMDecoder fmaomDecoder;
#if FMMEDIA_ADDON
        private FMAVCCore.FMAVCDecoder fmavcDecoder;
#endif
        private int streamWidth, streamHeight;
        public FMMediaThreadCount MediaThreadCount = FMMediaThreadCount.Single;
        public bool IsValidJPEG(byte[] fileBytes)
        {
            if (fileBytes == null || fileBytes.Length < 32) return false;
            return fileBytes[0] == 0xFF && fileBytes[1] == 0xD8 && fileBytes[fileBytes.Length - 2] == 0xFF && fileBytes[fileBytes.Length - 1] == 0xD9;
        }

        private void StartAll()
        {
            InitAsyncTokenSource();
        }
        private void StopAll()
        {
            StopAllAsync();
            ReadyToGetFrame = true;
            DecoderDelay_old = DecoderDelay;
            if (fmyuvDecoder != null) { fmyuvDecoder.Close(); fmyuvDecoder = null; }
            if (fmjpegDecoder != null) { fmjpegDecoder.Close(); fmjpegDecoder = null; }
            if (fmvpxDecoder != null) { fmvpxDecoder.Close(); fmvpxDecoder = null; }
        }
        private void OnDisable() { StopAll(); }

        private CancellationTokenSource cancellationTokenSource_global;
        private void OnEnable() { StartAll(); }
        private bool stoppedOrCancelled() { return cancellationTokenSource_global.IsCancellationRequested; }
        private void InitAsyncTokenSource() { cancellationTokenSource_global = new CancellationTokenSource(); }
        private void StopAllAsync()
        {
            if (cancellationTokenSource_global != null)
            {
                if (!cancellationTokenSource_global.IsCancellationRequested) cancellationTokenSource_global.Cancel();
            }
        }
        private void DestroyAsyncObject(UnityEngine.Object inputObject)
        {
            if (cancellationTokenSource_global != null)
            {
                if (cancellationTokenSource_global.IsCancellationRequested)
                {
                    DestroyImmediate(inputObject);
                    GC.Collect();
                    return;
                }
            }

            Destroy(inputObject);
            GC.Collect();
        }

        //Motion JPEG: frame buffer
        private static int frameBufferSize = 650000;//300000
        private byte[] frameBuffer = new byte[frameBufferSize];
        private const byte picMarker = 0xFF;
        private const byte picStart = 0xD8;
        private const byte picEnd = 0xD9;

        private int frameIdx = 0;
        private bool inPicture = false;
        private byte previous = (byte)0;
        private byte current = (byte)0;

        private int idx = 0;
        private int streamLength = 0;

#region MJPEG stream
        public void Action_ProcessMJPEGData(byte[] _byteData) { parseStreamBuffer(_byteData); }
        private void parseStreamBuffer(byte[] streamBuffer)
        {
            idx = 0;
            streamLength = streamBuffer.Length;

            while (idx < streamLength)
            {
                if (inPicture) { parsePicture(streamBuffer); }
                else { searchPicture(streamBuffer); }
            }
        }

        //look for a jpeg frame(begin with FF D8)
        private void searchPicture(byte[] streamBuffer)
        {
            do
            {
                previous = current;
                current = streamBuffer[idx++];

                // JPEG picture start ?
                if (previous == picMarker && current == picStart)
                {
                    frameIdx = 2;
                    frameBuffer[0] = picMarker;
                    frameBuffer[1] = picStart;
                    inPicture = true;
                    return;
                }
            } while (idx < streamLength);
        }

        //fill the frame buffer, until FFD9 is reach.
        private void parsePicture(byte[] streamBuffer)
        {
            do
            {
                previous = current;
                current = streamBuffer[idx++];

                if (frameIdx >= frameBufferSize)
                {
                    byte[] _frameBuffer = new byte[frameBufferSize];
                    Buffer.BlockCopy(frameBuffer, 0, _frameBuffer, 0, frameBuffer.Length);

                    //increase buffer, try double it
                    frameBufferSize = frameBufferSize <= (int.MaxValue / 2) ? frameBufferSize * 2 : int.MaxValue;
                    frameBuffer = new byte[frameBufferSize];
                    Buffer.BlockCopy(_frameBuffer, 0, frameBuffer, 0, _frameBuffer.Length);
                }

                frameBuffer[frameIdx++] = current;

                // JPEG picture end ?
                if (previous == picMarker && current == picEnd)
                {
                    // Using a memorystream this way prevent arrays copy and allocations
                    using (MemoryStream s = new MemoryStream(frameBuffer, 0, frameIdx))
                    {
                        if (ReadyToGetFrame)
                        {
                            if (DecoderDelay_old != DecoderDelay) StopAll();
                            ProcessImageDataAsync(s.ToArray(), false, FMMediaFrameFormat.MJPEG);
                        }
                    }

                    inPicture = false;
                    return;
                }
            } while (idx < streamLength);
        }
#endregion
    }
}