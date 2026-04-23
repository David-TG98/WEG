using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using System.Linq;

using System;
using System.Threading.Tasks;
using System.Threading;
using FMSolution.FMZip;
using Unity.Collections;
using FMSolution.FMMedia;

namespace FMSolution.FMETP
{
    [AddComponentMenu("FMETP/Mapper/FMPCStreamDecoder")]
    public class FMPCStreamDecoder : MonoBehaviour
    {
        #region EditorProps
        public bool EditorShowSettings = true;
        public bool EditorShowDecoded = true;
        public bool EditorShowPairing = true;
        #endregion

        public int PCWidth = 0;
        public int PCHeight = 0;
        public int PCCount = 0;

        public Color MainColor = Color.white;
        [Range(0.000001f, 100f)]
        public float PointSize = 0.04f;
        public bool ApplyDistance = true;

        public Mesh PMesh;
        public Material MatFMPCStreamDecoder;

        //init when added component, or reset component
        private void Reset() { MatFMPCStreamDecoder = new Material(Shader.Find("Hidden/FMPCStreamDecoder")); }

        //public bool FastMode = true;
        public FMMediaAsyncMode AsyncMode = FMMediaAsyncMode.Asynchronous;
        public bool TryHardwareAcceleration = false;

        private bool requestedUpdate = false;

        private void Start()
        {
            Application.runInBackground = true;
            this.gameObject.AddComponent<MeshRenderer>().hideFlags = HideFlags.HideInInspector;
            this.gameObject.AddComponent<MeshFilter>().hideFlags = HideFlags.HideInInspector;
        }

        private void Update()
        {
            if (PCCount > 0)
            {
                MatFMPCStreamDecoder.color = MainColor;
                MatFMPCStreamDecoder.SetFloat("_PointSize", PointSize);
                MatFMPCStreamDecoder.SetFloat("_ApplyDistance", ApplyDistance ? 1f : 0f);
            }

            if (requestedUpdate)
            {
                requestedUpdate = false;
                MeshUpdate();
            }
        }

        private bool ReadyToGetFrame = true;

        //[Header("Pair Encoder & Decoder")]
        [Range(1000, UInt16.MaxValue)] public UInt16 label = 4001;
        private UInt16 dataID = 0;
        //UInt16 maxID = 1024;
        private int dataLength = 0;
        private int receivedLength = 0;

        private byte[] dataByte;
        //private bool isGZipped = false;
        public FMZipProcessMode GZipMode = FMZipProcessMode.HighPerformance;
        public FMMediaFrameFormat frameFormat = FMMediaFrameFormat.FMVPX;
        public FMMediaVPXVersion VPXVersion = FMMediaVPXVersion.VP8;

        public void Action_ProcessPointCloudData(byte[] _byteData)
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

            if (receivedLength == 0) dataByte = new byte[dataLength];
            int chunkLength = _byteData.Length - 14;
            if (_offset + chunkLength <= dataByte.Length)
            {
                receivedLength += chunkLength;
                Buffer.BlockCopy(_byteData, 14, dataByte, _offset, chunkLength);
            }

            //if (ReadyToGetFrame)
            //{
            //    if (receivedLength == dataLength)
            //    {
            //        if (this.isActiveAndEnabled) DecodePacket(dataByte);
            //    }
            //}

            if (receivedLength == dataLength)
            {
                //if (DecoderDelay_old != DecoderDelay) StopAll();
                if (this.isActiveAndEnabled)
                {
                    //if (isDesktopFrame)
                    //{
                    //    fmDesktopMonitorScaling = (float)_byteData[14];
                    //    fmDesktopSystemOS = (FMDesktopSystemOS)((int)_byteData[15]);
                    //    fmDesktopFrameRect.x = (float)BitConverter.ToInt16(_byteData, 16);
                    //    fmDesktopFrameRect.y = (float)BitConverter.ToInt16(_byteData, 18);
                    //    fmDesktopFrameRect.width = (float)BitConverter.ToInt16(_byteData, 20);
                    //    fmDesktopFrameRect.height = (float)BitConverter.ToInt16(_byteData, 22);
                    //}
                    //ProcessImageDataAsync(dataByte, _isGZipped, frameFormat);

                    //
                    //read camera meta data
                    camNearClipPlane = BitConverter.ToSingle(dataByte, 0);
                    camFarClipPlane = BitConverter.ToSingle(dataByte, 4);
                    camFOV = BitConverter.ToSingle(dataByte, 8);
                    camAspect = BitConverter.ToSingle(dataByte, 12);
                    camOrthographicProjection = BitConverter.ToSingle(dataByte, 16);
                    camOrthographicSize = BitConverter.ToSingle(dataByte, 20);

                    byte[] _imageData = new byte[dataByte.Length - 24];
                    Buffer.BlockCopy(dataByte, 24, _imageData, 0, _imageData.Length);
                    ProcessImageDataAsync(_imageData, _isGZipped, frameFormat);
                }
            }
        }

        private FMYUVCore.FMYUVDecoder fmyuvDecoder = new FMYUVCore.FMYUVDecoder();
        private FMJPEGCore.FMJPEGDecoder fmjpegDecoder;

        public RenderTexture ReceivedRenderTexture;
        private void callback_completed(FMFrameData decodedResult)
        {
            if (fmyuvDecoder == null) fmyuvDecoder = new FMYUVCore.FMYUVDecoder();
            if (decodedResult.Width <= 0 || decodedResult.Height <= 0) return;
            if (!decodedResult.YUVNativeArray.IsCreated && decodedResult.YUVPtr == IntPtr.Zero && decodedResult.YUVData == null) return;

            //fmyuvDecoder.SetMono(Mono);
            //fmyuvDecoder.SetSharpen(Sharpen);
            //fmyuvDecoder.SetDeNoise(DeNoise);
            //fmyuvDecoder.SetDither(Dither);
            //fmyuvDecoder.SetFilterMode(DecodedFilterMode);
            //fmyuvDecoder.SetWrapMode(DecodedWrapMode);

            //fmyuvDecoder.Decode(decodedResult, decodedResult.YUVLayout, (rt) =>
            //{
            //    onDecodedRenderTexture(rt);
            //}, true);

            fmyuvDecoder.Decode(decodedResult, decodedResult.YUVLayout, (rt) =>
            {
                Action_ProcessImage(rt);
                ReadyToGetFrame = true;
            }, true);

        }

        private async void ProcessImageDataAsync(byte[] inputByteData, bool _isGZipped, FMMediaFrameFormat _frameFormat)
        {
            //if (DecoderDelay > 0) await FMCoreTools.AsyncTask.Delay((int)(DecoderDelay * 1000), cancellationTokenSource_global.Token);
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
                    //Debug.Log("isKeyVP8: " + streamWidth + " x " + streamHeight);
                    VPXVersion = FMMediaVPXVersion.VP8;
                }
                else if (FMVPXCore.IsVP9Keyframe(inputByteData, out int _vp9keyWidth, out int _vp9keyHeight))
                {
                    //streamWidth = _vp9keyWidth;
                    //streamHeight = _vp9keyHeight;
                    streamWidth = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 4);
                    streamHeight = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 2);
                    //Debug.Log("isKeyVP9: " + streamWidth + " x " + streamHeight);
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
                if (FMAOMCore.IsAV1Keyframe(inputByteData, out int _width, out int _height))
                {
                    //streamWidth = _width;
                    //streamHeight = _height;
                    streamWidth = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 4);
                    streamHeight = BitConverter.ToUInt16(inputByteData, inputByteData.Length - 2);
                    //Debug.Log("is AV1: " + streamWidth + " x " + streamHeight);
                }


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
                    Debug.Log("isKeyH264 " + _keyWidth + " x " + _keyHeight);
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
            if (fileBytes == null || fileBytes.Length < 2) return false;
            return fileBytes[0] == 0xFF && fileBytes[1] == 0xD8 && fileBytes[fileBytes.Length - 2] == 0xFF && fileBytes[fileBytes.Length - 1] == 0xD9;
        }

        private float camNearClipPlane = 0f;
        private float camFarClipPlane = 0f;
        private float camFOV = 60f;
        private float camAspect = 1f;
        private float camOrthographicProjection = 0f;
        private float camOrthographicSize = 1f;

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

        private Vector3[] pcVertices = new Vector3[0];
        private int[] pcIndices = new int[0];
        public void Action_ProcessImage(RenderTexture inputTexture)
        {
            requestedUpdate = true;
            ReceivedRenderTexture = inputTexture;
        }

        public void MeshUpdate()
        {
            if (ReceivedRenderTexture == null) return;
            if (ReceivedRenderTexture.width != PCWidth || ReceivedRenderTexture.height != PCHeight)
            {
                PCWidth = ReceivedRenderTexture.width / 2;
                PCHeight = ReceivedRenderTexture.height;
                PCCount = PCWidth * PCHeight;

                //if (PMesh != null) DestroyImmediate(PMesh);
                if (PMesh == null) PMesh = new Mesh();
                PMesh.name = "PMesh_" + PCWidth + "x" + PCHeight;

                PMesh.indexFormat = PCCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;

                if (pcVertices.Length != PCCount)
                {
                    pcVertices = new Vector3[PCCount];
                    for (int j = 0; j < PCHeight; j++)
                    {
                        for (int i = 0; i < PCWidth; i++)
                        {
                            int index = (j * PCWidth) + i;
                            pcVertices[index].x = ((float)i / (float)PCWidth);
                            pcVertices[index].y = ((float)j / (float)PCHeight);
                            pcVertices[index].z = 0f;
                        }
                    }

                    PMesh.vertices = pcVertices;

                    if (pcIndices.Length != pcVertices.Length) pcIndices = Enumerable.Range(0, PMesh.vertices.Length).ToArray();
                    PMesh.SetIndices(pcIndices, MeshTopology.Points, 0);
                    PMesh.UploadMeshData(false);

                    PMesh.bounds = new Bounds(Vector3.zero, new Vector3(2, 2, 2) * camFarClipPlane);
                    GetComponent<MeshFilter>().sharedMesh = PMesh;
                    GetComponent<MeshRenderer>().sharedMaterial = MatFMPCStreamDecoder;
                }
            }

            //Debug.Log("nullllll   " + PCWidth + " x " + PCHeight);

            if (MatFMPCStreamDecoder != null) MatFMPCStreamDecoder.mainTexture = ReceivedRenderTexture;

            MatFMPCStreamDecoder.SetFloat("_NearClipPlane", camNearClipPlane);
            MatFMPCStreamDecoder.SetFloat("_FarClipPlane", camFarClipPlane);

            MatFMPCStreamDecoder.SetFloat("_VerticalFOV", camFOV);
            MatFMPCStreamDecoder.SetFloat("_Aspect", camAspect);

            MatFMPCStreamDecoder.SetFloat("_OrthographicProjection", camOrthographicProjection);
            MatFMPCStreamDecoder.SetFloat("_OrthographicSize", camOrthographicSize);
        }
    }
}