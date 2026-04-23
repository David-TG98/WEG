using System;
using UnityEngine;
using Unity.Collections;
using UnityEngine.Rendering;
using FMSolution;
using System.Runtime.InteropServices;
using Unity.Collections.LowLevel.Unsafe;
using FMSolution.FMMedia;
using System.Threading;

namespace FMSolution
{
    public static class FMYUVCore
    {

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void FMBlockOpenGLPipeline();
        [DllImport("__Internal")] private static extern int FMReadRenderTexturePixels(int textureId, int width, int height, int channelCount);
        private static byte[] GetRenderTexturePixelData(RenderTexture rt, int channelCount)
        {
            FMBlockOpenGLPipeline();
            RenderBuffer cb = rt.colorBuffer;
            int pixelDataPtr = FMReadRenderTexturePixels((int)rt.GetNativeTexturePtr().ToInt64(), rt.width, rt.height, channelCount);

            if (pixelDataPtr == 0)
            {
                Debug.LogError("Failed to read RenderTexture pixels.");
                return null;
            }

            // Copy data from the pointer into a byte array
            int byteLength = rt.width * rt.height * channelCount; // Assuming R8 format
            return FMCoreTools.ConvertToByteArray((IntPtr)pixelDataPtr, byteLength);
        }
#endif

        //public enum FMYUVLayout
        //{
        //    None = 0,
        //    I420 = 1,
        //    NV12 = 2
        //}
        public enum FMYUVLayout
        {
            None = 0, //RGB24..etc
            Planar = 1, //[Y plane],[U plane],[V plane]
            SemiPlanar = 2, //[Y plane],[UV plane interleaved]
            Packed = 3 //[Y,U,Y,V],[Y,U,Y,V]...
        }
        public enum FMChromaSubsampling
        {
            Subsampling444 = 0,
            //Subsampling422 = 1,
            Subsampling420 = 2,
            Gray = 3,

            Subsampling44416 = 10,
            //Subsampling42216 = 11,
            Subsampling42016 = 12,
            Gray16 = 13
        }

        public class FMYUVEncoder : IDisposable
        {
            //RGB2YUV
            ~FMYUVEncoder() { Dispose(); }
            public void Dispose()
            {
                //UnityEngine.Object.Destroy(rt_yuv);
                if (nativeArrayYUV.IsCreated) nativeArrayYUV.Dispose();

                for (int i = 0; i < rtArrayLength; i++)
                {
                    if (rtArray[i] != null)
                    {
                        rtArray[i].Release();
                        UnityEngine.Object.Destroy(rtArray[i]);
                        rtArray[i] = null;
                    }
                }
            }
            public void Close() { Dispose(); }
            public FMYUVEncoder() { }

            private Material MatRGBComposition;
            private Material MatRGB2YUV;
            private void CheckAndCreateMaterial()
            {
                if (MatRGBComposition == null) MatRGBComposition = new Material(Shader.Find("Hidden/FMConvertRGBComposition"));
                if (MatRGB2YUV == null) MatRGB2YUV = new Material(Shader.Find("Hidden/FMConvertRGB2YUV"));
            }
            private RenderTexture rt_rgb;

            //private RenderTexture rt_yuv;
            public bool EncodingTexture() { return EncodingCount >= rtArrayLength; }
            private int rt_index = 0;
            private long _EncodingCount = 0;
            private long EncodingCount
            {
                get { return (Int32)Interlocked.Read(ref _EncodingCount); }
                set { Interlocked.Exchange(ref _EncodingCount, Convert.ToInt64(value)); }
            }
            private void EncodingCountIncrease() { EncodingCount++; }
            private void EncodingCountDecrease() { EncodingCount--; }
            //private int getPreviewIndex()
            //{
            //    int _index = rt_index - (int)EncodingCount;
            //    if (_index < 0) _index += rtArrayLength;
            //    return _index;
            //}
            private void updateRenderTextureIndex() { rt_index++; if (rt_index >= rtArrayLength) rt_index = 0; }
            private static int rtArrayLength = 8;
            private RenderTexture[] rtArray = new RenderTexture[rtArrayLength];

            private Texture2D texture2D_yuv;
            private byte[] rawTextureData = new byte[0];

            public void SetFMMediaCaptureMode(FMMediaCaptureMode mode)
            {
                CheckAndCreateMaterial();
                MatRGBComposition.SetFloat("_FMMediaCaptureMode", (int)mode);

                MatRGBComposition.SetFloat("_UseLimitedRangeYUV", mode == FMMediaCaptureMode.Desktop ? 1f : 0f);
            }

            public void CropSize(bool flipX, bool flipY, float rangeX, float rangeY, float offsetX, float offsetY)
            {
                CheckAndCreateMaterial();
                MatRGBComposition.SetFloat("_CropFlipX", flipX ? 1f : 0f);
                MatRGBComposition.SetFloat("_CropFlipY", flipY ? 1f : 0f);
                MatRGBComposition.SetFloat("_CropRangeX", rangeX);
                MatRGBComposition.SetFloat("_CropRangeY", rangeY);
                MatRGBComposition.SetFloat("_CropOffsetX", offsetX);
                MatRGBComposition.SetFloat("_CropOffsetY", offsetY);
            }

            public void DisableWebcam()
            {
                CheckAndCreateMaterial();
                MatRGBComposition.SetFloat("_EnabledWebcam", 0);
            }

            private Texture textureWebcam = null;
            public void AddMixedRealityBackground(Texture inputTexture, bool flipX, bool flipY, float scaleX, float scaleY, float offsetX, float offsetY)
            {
                CheckAndCreateMaterial();
#if !FM_WEBCAM_DISABLED || POLYSPATIAL_ENABLE_WEBCAM
                MatRGBComposition.SetFloat("_EnabledWebcam", 1);
                MatRGBComposition.SetFloat("_WebFlipX", flipX ? 1f : 0f);
                MatRGBComposition.SetFloat("_WebFlipY", flipY ? 1f : 0f);
                MatRGBComposition.SetFloat("_WebScaleX", scaleX);
                MatRGBComposition.SetFloat("_WebScaleY", scaleY);
                MatRGBComposition.SetFloat("_WebOffsetX", offsetX);
                MatRGBComposition.SetFloat("_WebOffsetY", offsetY);

                if (textureWebcam != inputTexture)
                {
                    textureWebcam = inputTexture;
                    if (inputTexture != null) MatRGBComposition.SetTexture("_WebcamTex", textureWebcam);
                }
#endif
            }

            private Texture textureDesktopFrame = null;
            private Texture textureDesktopCursor = null;
            public void AddFMDesktopFrame(Texture inputFrame, Texture inputCursor,
                bool showCursor, int frameWidth, int frameHeight, float fmmonitorScaling,
                float cursorWidth, float cursorHeight,
                float cursorPointX, float cursorPointY,
                float rangeX, float rangeY, float rotationAngle, float desktopGamma,
                bool flipX, bool flipY, float scaleX, float scaleY, float offsetX, float offsetY)
            {

                CheckAndCreateMaterial();
                MatRGBComposition.SetFloat("_ShowCursor", showCursor ? 1f : 0f);
                if (showCursor)
                {
                    MatRGBComposition.SetFloat("_FrameWidth", frameWidth);
                    MatRGBComposition.SetFloat("_FrameHeight", frameHeight);
                    MatRGBComposition.SetFloat("_CursorWidth", cursorWidth);
                    MatRGBComposition.SetFloat("_CursorHeight", cursorHeight);

                    MatRGBComposition.SetFloat("_MonitorScaling", fmmonitorScaling);
                    MatRGBComposition.SetFloat("_CursorPointX", cursorPointX);
                    MatRGBComposition.SetFloat("_CursorPointY", cursorPointY);

                    if (textureDesktopCursor != inputCursor)
                    {
                        textureDesktopCursor = inputCursor;
                        MatRGBComposition.SetTexture("_CursorTex", inputCursor);
                    }
                }

                MatRGBComposition.SetFloat("_FMDesktopFlipX", flipX ? 1f : 0f);
                MatRGBComposition.SetFloat("_FMDesktopFlipY", flipY ? 1f : 0f);
                MatRGBComposition.SetFloat("_FMDesktopScaleX", scaleX);
                MatRGBComposition.SetFloat("_FMDesktopScaleY", scaleY);
                MatRGBComposition.SetFloat("_FMDesktopOffsetX", offsetX);
                MatRGBComposition.SetFloat("_FMDesktopOffsetY", offsetY);

                MatRGBComposition.SetFloat("_FMDesktopRangeX", rangeX);
                MatRGBComposition.SetFloat("_FMDesktopRangeY", rangeY);
                MatRGBComposition.SetFloat("_RotationAngle", rotationAngle);
                MatRGBComposition.SetFloat("_FMDesktopGamma", desktopGamma);

                if (textureDesktopFrame != inputFrame)
                {
                    textureDesktopFrame = inputFrame;
                    MatRGBComposition.SetTexture("_MainTex", inputFrame);
                }
            }

            public void AddFMDesktopFrame(Texture inputFrame, float rangeX, float rangeY, float rotationAngle, float desktopGamma,
                bool flipX, bool flipY, float scaleX, float scaleY, float offsetX, float offsetY)
            {

                CheckAndCreateMaterial();
                MatRGBComposition.SetFloat("_ShowCursor", 0f); //cursor included already..

                MatRGBComposition.SetFloat("_FMDesktopFlipX", flipX ? 1f : 0f);
                MatRGBComposition.SetFloat("_FMDesktopFlipY", flipY ? 1f : 0f);
                MatRGBComposition.SetFloat("_FMDesktopScaleX", scaleX);
                MatRGBComposition.SetFloat("_FMDesktopScaleY", scaleY);
                MatRGBComposition.SetFloat("_FMDesktopOffsetX", offsetX);
                MatRGBComposition.SetFloat("_FMDesktopOffsetY", offsetY);

                MatRGBComposition.SetFloat("_FMDesktopRangeX", rangeX);
                MatRGBComposition.SetFloat("_FMDesktopRangeY", rangeY);
                MatRGBComposition.SetFloat("_RotationAngle", rotationAngle);
                MatRGBComposition.SetFloat("_FMDesktopGamma", desktopGamma);

                if (textureDesktopFrame != inputFrame)
                {
                    textureDesktopFrame = inputFrame;
                    MatRGBComposition.SetTexture("_MainTex", inputFrame);
                }
            }

            private void UpdateRTYUV(int inputWidth, int inputHeight, FMYUVLayout inputYUVLayout, FMChromaSubsampling inputChromaSubsampling)
            {
                if (rt_rgb == null || rt_rgb.width != inputWidth || rt_rgb.height != inputHeight)
                {
                    if (rt_rgb != null)
                    {
                        rt_rgb.Release();
                        //UnityEngine.Object.Destroy(rt_yuv);
                        rt_rgb = null;
                    }
                    rt_rgb = new RenderTexture(inputWidth, inputHeight, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                    {
                        useMipMap = false,         // Disable mipmaps
                        autoGenerateMips = false,   // Avoid automatic mipmap generation
                        filterMode = FilterMode.Point
                    };
                    rt_rgb.Create();
                }

                RenderTextureFormat _yuvRenderTextureFormat = RenderTextureFormat.ARGB32;
                if (inputChromaSubsampling.ToString().Contains("16")) _yuvRenderTextureFormat = RenderTextureFormat.ARGB64;

                RenderTextureReadWrite renderTextureReadWrite = RenderTextureReadWrite.Linear; //linear for YUV output
                if (inputYUVLayout == FMYUVLayout.None)
                {
                    renderTextureReadWrite = RenderTextureReadWrite.sRGB; //sRGB for pixel RGB output
                }
                for (int i = 0; i < rtArrayLength; i++)
                {
                    GetAndCheckRenderTexture(ref rtArray[i], inputWidth, inputHeight, _yuvRenderTextureFormat, renderTextureReadWrite);
                }

                //if (inputYUVLayout != FMYUVLayout.None)
                //{
                //    //if (rt_yuv == null || rt_yuv.width != inputWidth || rt_yuv.height != inputHeight)
                //    //{
                //    //    if (rt_yuv != null)
                //    //    {
                //    //        rt_yuv.Release();
                //    //        UnityEngine.Object.Destroy(rt_yuv);
                //    //        rt_yuv = null;
                //    //    }
                //    //    rt_yuv = new RenderTexture(inputWidth, inputHeight, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                //    //    {
                //    //        useMipMap = false,         // Disable mipmaps
                //    //        autoGenerateMips = false,   // Avoid automatic mipmap generation
                //    //        filterMode = FilterMode.Point
                //    //    };
                //    //    rt_yuv.Create();
                //    //}
                //}

                TextureFormat _yuvTextureFormat = TextureFormat.RGBA32;
                if (inputChromaSubsampling.ToString().Contains("16")) _yuvTextureFormat = TextureFormat.RGBA64;
                if (texture2D_yuv == null || texture2D_yuv.width != inputWidth || texture2D_yuv.height != inputHeight || texture2D_yuv.format != _yuvTextureFormat)
                {
                    if (texture2D_yuv != null) UnityEngine.Object.Destroy(texture2D_yuv);

                    texture2D_yuv = new Texture2D(inputWidth, inputHeight, _yuvTextureFormat, false);
                    texture2D_yuv.filterMode = FilterMode.Point;
                    texture2D_yuv.Apply();
                }

                CheckAndCreateMaterial();

                MatRGB2YUV.SetFloat("_TextureWidth", inputWidth);
                MatRGB2YUV.SetFloat("_TextureHeight", inputHeight);
                MatRGB2YUV.SetFloat("_YUVLayout", (float)inputYUVLayout);
                MatRGB2YUV.SetFloat("_ChromaSubsampling", (float)inputChromaSubsampling);
            }

            private void GetAndCheckRenderTexture(ref RenderTexture inputRT, int inputWidth, int inputHeight, RenderTextureFormat inputFormat, RenderTextureReadWrite renderTextureReadWrite = RenderTextureReadWrite.Linear)
            {
                if (inputRT == null || inputRT.width != inputWidth || inputRT.height != inputHeight || inputRT.format != inputFormat)
                {
                    if (inputRT != null)
                    {
                        inputRT.Release();
                        UnityEngine.Object.Destroy(inputRT);
                        inputRT = null;
                    }

                    inputRT = new RenderTexture(inputWidth, inputHeight, 0, inputFormat, renderTextureReadWrite)
                    {
                        useMipMap = false,         // Disable mipmaps
                        autoGenerateMips = false,   // Avoid automatic mipmap generation
                        filterMode = FilterMode.Point
                    };
                    inputRT.Create();
                }
            }

            //private bool isReadingGPU = false;
            private NativeArray<byte> nativeArrayYUV = new NativeArray<byte>();
            private void RenderTextureToRawTextureData(RenderTexture inputRT, Action<byte[], int> callback, bool asyncGPUReadback)
            {
                //int _tickStart = Environment.TickCount;
                //if (!isReadingGPU)
                //if (!EncodingTexture())
                {
                    try
                    {
                        if (asyncGPUReadback)
                        {
#if UNITY_2018_2_OR_NEWER
                            //if (inputRT != null && !EncodingTexture())
                            if (inputRT != null)
                            {
                                //isReadingGPU = true;
#if UNITY_WEBGL && !UNITY_EDITOR && false
                                callback.Invoke(GetRenderTexturePixelData(inputRT, 1));
                                //isReadingGPU = false;
                                EncodingCountDecrease();
#else
                                //AsyncGPUReadback.Request(inputRT, 0, TextureFormat.RGB24, (request) =>
                                //AsyncGPUReadback.Request(inputRT, 0, TextureFormat.RGBA32, (request) =>
                                AsyncGPUReadback.Request(inputRT, 0, (request) =>
                                {
                                    //isReadingGPU = false;
                                    EncodingCountDecrease();
                                    if (!request.hasError)
                                    {
                                        nativeArrayYUV = request.GetData<byte>();
                                        FMCoreTools.NativeArrayCopyTo(nativeArrayYUV, ref rawTextureData);
                                        if (nativeArrayYUV.IsCreated) nativeArrayYUV.Dispose();//probably no need, as it's owned by Unity?
                                        //inputRT.Release();
                                        callback.Invoke(rawTextureData, renderTextureIndex);
                                    }
                                    else { callback.Invoke(null, -1); }

                                    //int _tickDelta = FMCoreTools.EnvironmentTickCountDelta(Environment.TickCount, _tickStart);
                                    //Debug.Log("_tickDelta: " + _tickDelta);
                                });
#endif
                            }
                            else
                            {
                                //isReadingGPU = false;
                                EncodingCountDecrease();
                                callback.Invoke(null, -1);
                            }
#endif
                        }
                        else
                        {
                            RenderTexture.active = inputRT;
                            texture2D_yuv.ReadPixels(new Rect(0, 0, inputRT.width, inputRT.height), 0, 0);
                            texture2D_yuv.Apply();
                            RenderTexture.active = null;
                            //inputRT.Release();
                            nativeArrayYUV = texture2D_yuv.GetRawTextureData<byte>();
                            FMCoreTools.NativeArrayCopyTo(nativeArrayYUV, ref rawTextureData);
                            if (nativeArrayYUV.IsCreated) nativeArrayYUV.Dispose();
                            callback.Invoke(rawTextureData, renderTextureIndex);

                            //int _tickDelta = FMCoreTools.EnvironmentTickCountDelta(Environment.TickCount, _tickStart);
                            //Debug.Log("_tickDelta: " + _tickDelta);
                        }
                    }
                    catch(Exception e)
                    {
                        Debug.Log("Failed Encoding YUV..." + " | " + e.ToString());
                        callback.Invoke(null, -1);
                        //inputRT.Release();

                        System.GC.Collect();
                        Resources.UnloadUnusedAssets();
                    }
                }
                //else
                //{
                //    callback.Invoke(null);
                //    //inputRT.Release();
                //}
            }

            private int renderTextureIndex = -1;
            public void Encode(Texture inputTexture, int inputWidth, int inputHeight, FMYUVLayout inputYUVLayout, FMChromaSubsampling inputChromaSubsampling, bool asyncGPUReadback, int inputIndex, Action<byte[], int> callback)
            {
                renderTextureIndex = inputIndex;
                if (EncodingTexture())
                {
                    callback.Invoke(null, -1);
                    return;
                }

                UpdateRTYUV(inputWidth, inputHeight, inputYUVLayout, inputChromaSubsampling);
                if (inputTexture != null)
                {
                    if (inputTexture is RenderTexture renderTex && renderTex.dimension == TextureDimension.Tex2DArray)
                    {
                        // Handle as Texture2DArray (RenderTexture with dimension set to Tex2DArray)
                        MatRGBComposition.SetFloat("_UseTextureArray", 1f);
                        MatRGBComposition.SetTexture("_MainTexArray", inputTexture);
                        Graphics.Blit(null, rt_rgb, MatRGBComposition);
                    }
                    else
                    {
                        MatRGBComposition.SetFloat("_UseTextureArray", 0f);
                        if (inputTexture is Texture2D)
                        {
                            MatRGBComposition.SetTexture("_Main", inputTexture);
                        }
                        Graphics.Blit(inputTexture, rt_rgb, MatRGBComposition);
                        //Debug.LogWarning($"Unsupported texture type: {inputTexture.GetType()}");
                    }

                    EncodingCountIncrease();
                    updateRenderTextureIndex();
                    if (inputYUVLayout != FMYUVLayout.None)
                    {
                        Graphics.Blit(rt_rgb, rtArray[rt_index], MatRGB2YUV);
                    }
                    else
                    {
                        Graphics.Blit(rt_rgb, rtArray[rt_index]);
                    }
                }

                //RenderTextureToRawTextureData(inputYUVLayout == FMYUVLayout.None ? rt_rgb : rtArray[rt_index], callback, asyncGPUReadback);
                RenderTextureToRawTextureData(rtArray[rt_index], callback, asyncGPUReadback);
            }

            public byte[] Encode(Texture inputTexture, int inputWidth, int inputHeight, FMYUVLayout inputYUVLayout, FMChromaSubsampling inputChromaSubsampling)
            {
                UpdateRTYUV(inputWidth, inputHeight, inputYUVLayout, inputChromaSubsampling);
                if (inputTexture != null)
                {
                    if (inputTexture is RenderTexture renderTex && renderTex.dimension == TextureDimension.Tex2DArray)
                    {
                        // Handle as Texture2DArray (RenderTexture with dimension set to Tex2DArray)
                        MatRGBComposition.SetFloat("_UseTextureArray", 1f);
                        MatRGBComposition.SetTexture("_MainTexArray", inputTexture);
                        Graphics.Blit(null, rt_rgb, MatRGBComposition);
                    }
                    else
                    {
                        MatRGBComposition.SetFloat("_UseTextureArray", 0f);
                        if (inputTexture is Texture2D)
                        {
                            MatRGBComposition.SetTexture("_Main", inputTexture);
                        }
                        Graphics.Blit(inputTexture, rt_rgb, MatRGBComposition);
                        //Debug.LogWarning($"Unsupported texture type: {inputTexture.GetType()}");
                    }

                    EncodingCountIncrease();
                    updateRenderTextureIndex();
                    if (inputYUVLayout != FMYUVLayout.None)
                    {
                        Graphics.Blit(rt_rgb, rtArray[rt_index], MatRGB2YUV);
                    }
                    else
                    {
                        Graphics.Blit(rt_rgb, rtArray[rt_index]);
                    }
                }

                RenderTexture.active = rtArray[rt_index];
                texture2D_yuv.ReadPixels(new Rect(0, 0, rtArray[rt_index].width, rtArray[rt_index].height), 0, 0);
                texture2D_yuv.Apply();
                RenderTexture.active = null;
                //inputRT.Release();
                nativeArrayYUV = texture2D_yuv.GetRawTextureData<byte>();
                FMCoreTools.NativeArrayCopyTo(nativeArrayYUV, ref rawTextureData);
                if (nativeArrayYUV.IsCreated) nativeArrayYUV.Dispose();
                return rawTextureData;
            }
        }
        public class FMYUVDecoder : IDisposable
        {
            ~FMYUVDecoder() { Dispose(); }
            public void Dispose() { }
            public void Close() { Dispose(); }
            public FMYUVDecoder() { }

            private bool Mono = false;
            [Range(0f, 1f)] private float DeNoise = 0f;
            [Range(0f, 1f)] private float Sharpen = 0f;
            [Range(0f, 1f)] private float Dither = 0f;
            [Range(0f, 1f)] private float DitherTimeScale = 1f;

            private FilterMode TargetFilterMode = FilterMode.Point;
            private TextureWrapMode TargetWrapMode = TextureWrapMode.Clamp;

            public void SetMono(bool inputValue) { Mono = inputValue; }
            public void SetSharpen(float inputValue) { Sharpen = inputValue; }
            public void SetDither(float inputValue) { Dither = inputValue; }
            public void SetDitherTimeScale(float inputValue) { DitherTimeScale = inputValue; }
            public void SetDeNoise(float inputValue) { DeNoise = inputValue; }
            public void SetFilterMode(FilterMode inputValue) { TargetFilterMode = inputValue; }
            public void SetWrapMode(TextureWrapMode inputValue) { TargetWrapMode = inputValue; }


            private static Material MatYUV2RGB;
            private void CheckAndCreateMaterial() { if (MatYUV2RGB == null) MatYUV2RGB = new Material(Shader.Find("Hidden/FMConvertYUV2RGB")); }

            private RenderTexture rt_rgb;
            private Texture2D texture2D_yuv;
            private void UpdateRTRGB(int inputWidth, int inputHeight, FMYUVLayout inputYUVLayout, FMChromaSubsampling inputChromaSubsampling, bool inputVerticalFlip)
            {
                if (rt_rgb == null || rt_rgb.width != inputWidth || rt_rgb.height != inputHeight)
                {
                    if (rt_rgb != null)
                    {
                        rt_rgb.Release();
                        UnityEngine.Object.Destroy(rt_rgb);
                        rt_rgb = null;
                    }
                    rt_rgb = new RenderTexture(inputWidth, inputHeight, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                    {
                        //enableRandomWrite = true,  // Allow GPU write access
                        useMipMap = false,         // Disable mipmaps
                        autoGenerateMips = false,   // Avoid automatic mipmap generation
                        filterMode = TargetFilterMode,
                        wrapMode = TargetWrapMode,
                    };
                    rt_rgb.Create();
                }

                TextureFormat _texture2DFormat = TextureFormat.RGB24;
                if (inputYUVLayout == FMYUVLayout.None) _texture2DFormat = TextureFormat.RGBA32;
                if (texture2D_yuv == null || texture2D_yuv.width != inputWidth || texture2D_yuv.height != inputHeight)
                {
                    if (texture2D_yuv != null) UnityEngine.Object.Destroy(texture2D_yuv);
                    texture2D_yuv = new Texture2D(inputWidth, inputHeight, _texture2DFormat, 1, true);
                    texture2D_yuv.filterMode = FilterMode.Point;
                    texture2D_yuv.wrapMode = TextureWrapMode.Clamp;
                    texture2D_yuv.Apply();
                }

                CheckAndCreateMaterial();

                MatYUV2RGB.SetTexture("_MainTex", texture2D_yuv);
                MatYUV2RGB.SetFloat("_VerticalFlip", inputVerticalFlip ? 1f: 0f);

                MatYUV2RGB.SetFloat("_TextureWidth", inputWidth);
                MatYUV2RGB.SetFloat("_TextureHeight", inputHeight);
                MatYUV2RGB.SetFloat("_YUVLayout", (float)inputYUVLayout);
                MatYUV2RGB.SetFloat("_ChromaSubsampling", (float)inputChromaSubsampling);

                MatYUV2RGB.SetFloat("_Mono", Mono ? 1f : 0f);
                MatYUV2RGB.SetFloat("_DeNoise", DeNoise);
                MatYUV2RGB.SetFloat("_Sharpen", Sharpen);
                MatYUV2RGB.SetFloat("_Dither", Dither);
                MatYUV2RGB.SetFloat("_DitherTimeScale", DitherTimeScale);
                rt_rgb.filterMode = TargetFilterMode;
                rt_rgb.wrapMode = TargetWrapMode;
            }

            public void Decode(FMFrameData frameData, FMYUVLayout inputYUVLayout, Action<RenderTexture> callback_renderTexture, bool autoFreeMemory)
            {
                if (frameData.Width <= 0 || frameData.Height <= 0)
                {
                    callback_renderTexture.Invoke(null);
                }
                else
                {
                    bool _success = false;
                    try
                    {
                        if (frameData.YUVNativeArray.IsCreated || frameData.YUVPtr != IntPtr.Zero || frameData.YUVData != null)
                        {
                            UpdateRTRGB(frameData.Width, frameData.Height, inputYUVLayout, frameData.ChromaSubsampling, frameData.VerticalFlip);
                            if (frameData.YUVPtr != IntPtr.Zero)
                            {
                                FMCoreTools.LoadRawTextureData(frameData.YUVPtr, frameData.YUVPtrLength, ref texture2D_yuv, false);
                            }
                            else if (frameData.YUVNativeArray.IsCreated)
                            {
                                FMCoreTools.LoadRawTextureData(frameData.YUVNativeArray, ref texture2D_yuv, false);
                            }
                            else if (frameData.YUVData != null)
                            {
                                texture2D_yuv.LoadRawTextureData(frameData.YUVData);
                                texture2D_yuv.Apply(false, false);
                            }

                            Graphics.Blit(texture2D_yuv, rt_rgb, MatYUV2RGB);
                            _success = true;
                        }
                    }
                    catch { Debug.Log("Failed Decoding YUV..."); }
                    finally { callback_renderTexture.Invoke(_success ? rt_rgb : null); }
                }

                if (autoFreeMemory) frameData.Dispose();
            }
        }


    }
}