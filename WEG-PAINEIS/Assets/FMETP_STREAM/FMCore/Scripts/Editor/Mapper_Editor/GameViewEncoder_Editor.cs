using System;
using UnityEngine;
using UnityEditor;
using FMSolution.Editor;

using System.Collections.Generic;
using System.Linq;
using FMSolution.FMMedia;

namespace FMSolution.FMETP
{
    [CustomEditor(typeof(GameViewEncoder))]
    [CanEditMultipleObjects]
    public class GameViewEncoder_Editor : UnityEditor.Editor
    {
        private GameViewEncoder GVEncoder;

        SerializedProperty ShowLogProp;
        SerializedProperty CaptureModeProp;

        SerializedProperty ResolutionScalingProp;

        SerializedProperty MainCamProp;
        SerializedProperty RenderCamProp;
        SerializedProperty ResolutionProp;
        SerializedProperty MatchScreenAspectProp;

        SerializedProperty FMDesktopShowAdvancedOptionsProp;
        SerializedProperty FMDesktopShowCursorProp;
        SerializedProperty FMDesktopSupportHiDPIProp;
        SerializedProperty FMDesktopAsyncCaptureProp;
        SerializedProperty SupportNativeTextureProp;

        SerializedProperty FMDesktopFlipXProp;
        SerializedProperty FMDesktopFlipYProp;
        SerializedProperty FMDesktopTargetDisplayProp;

        SerializedProperty FMDesktopRangeXProp;
        SerializedProperty FMDesktopRangeYProp;
        SerializedProperty FMDesktopOffsetXProp;
        SerializedProperty FMDesktopOffsetYProp;
        SerializedProperty FMDesktopRotationAngleProp;
        SerializedProperty FMDesktopTextureFormatProp;

        SerializedProperty CompressionModeProp;
        SerializedProperty MotionEstimationLevelProp;
        SerializedProperty MediaEncodingPassProp;
        SerializedProperty MediaThreadCountProp;
        SerializedProperty MaxKeyframeIntervalProp;

        SerializedProperty AsyncModeProp;
        SerializedProperty TryHardwareAccelerationProp;
        SerializedProperty GZipModeProp;
        SerializedProperty AsyncGPUReadbackModeProp;

        SerializedProperty PanoramaModeProp;
        SerializedProperty CubemapResolutionProp;

        SerializedProperty QualityProp;
        SerializedProperty ChromaSubsamplingProp;

        SerializedProperty StreamFPSProp;

        SerializedProperty ignoreSimilarTextureProp;
        SerializedProperty similarByteSizeThresholdProp;

#if !FM_WEBCAM_DISABLED || POLYSPATIAL_ENABLE_WEBCAM
        SerializedProperty EnableMixedRealityProp;
        SerializedProperty MixedRealityDefaultWebcamProp;
        SerializedProperty MixedRealityTargetCamIDProp;
        SerializedProperty MixedRealityUseFrontCamProp;
        SerializedProperty MixedRealityRequestResolutionProp;

        SerializedProperty MixedRealityFlipXProp;
        SerializedProperty MixedRealityFlipYProp;
        SerializedProperty MixedRealityScaleXProp;
        SerializedProperty MixedRealityScaleYProp;
        SerializedProperty MixedRealityOffsetXProp;
        SerializedProperty MixedRealityOffsetYProp;
#endif
        SerializedProperty ShowAdvancedViewSettingsProp;
        SerializedProperty ViewFlipXProp;
        SerializedProperty ViewFlipYProp;
        SerializedProperty ViewScaleXProp;
        SerializedProperty ViewScaleYProp;
        SerializedProperty ViewOffsetXProp;
        SerializedProperty ViewOffsetYProp;

        SerializedProperty PreviewSourceProp;
        SerializedProperty PreviewTypeProp;
        SerializedProperty PreviewRawImageProp;
        SerializedProperty PreviewMeshRendererProp;

        SerializedProperty OutputFormatProp;
        SerializedProperty VPXVersionProp;
        SerializedProperty OutputAsChunksProp;
        SerializedProperty OutputChunkSizeProp;
        SerializedProperty OnDataByteReadyEventProp;
        SerializedProperty OnRawMJPEGReadyEventProp;
        SerializedProperty OnRawYUVReadyEventProp;
        SerializedProperty OnRawRGB24ReadyEventProp;
        SerializedProperty OnRawVPXReadyEventProp;
        SerializedProperty OnRawAV1ReadyEventProp;
        SerializedProperty OnRawAVCReadyEventProp;

        SerializedProperty labelProp;
        SerializedProperty dataLengthProp;

        private string SplitCamelCase(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            System.Text.StringBuilder result = new System.Text.StringBuilder();

            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];

                // Insert space before uppercase letters that aren't part of a known acronym
                if (i > 0 && char.IsUpper(c) && (char.IsLower(input[i - 1]) || (i + 1 < input.Length && char.IsLower(input[i + 1]))))
                {
                    result.Append(' ');
                }

                result.Append(c);
            }

            return result.ToString();
        }

        private void GUI_HorizontalLayout(SerializedProperty prop)
        {
            GUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(prop, new GUIContent(SplitCamelCase(prop.propertyPath)));
            GUILayout.EndHorizontal();
        }
        private void GUI_HorizontalLayout(SerializedProperty prop, string content, string tooltip = "")
        {
            GUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(prop, new GUIContent(content, tooltip));
            GUILayout.EndHorizontal();
        }

        void OnEnable()
        {
            ShowLogProp = serializedObject.FindProperty("ShowLog");
            CaptureModeProp = serializedObject.FindProperty("CaptureMode");

            ResolutionScalingProp = serializedObject.FindProperty("ResolutionScaling");
            MainCamProp = serializedObject.FindProperty("MainCam");
            RenderCamProp = serializedObject.FindProperty("RenderCam");
            ResolutionProp = serializedObject.FindProperty("Resolution");
            MatchScreenAspectProp = serializedObject.FindProperty("MatchScreenAspect");

            FMDesktopShowAdvancedOptionsProp = serializedObject.FindProperty("FMDesktopShowAdvancedOptions");
            FMDesktopShowCursorProp = serializedObject.FindProperty("FMDesktopShowCursor");
            FMDesktopSupportHiDPIProp = serializedObject.FindProperty("FMDesktopSupportHiDPI");
            FMDesktopAsyncCaptureProp = serializedObject.FindProperty("FMDesktopAsyncCapture");
            SupportNativeTextureProp = serializedObject.FindProperty("SupportNativeTexture");

            FMDesktopFlipXProp = serializedObject.FindProperty("FMDesktopFlipX");
            FMDesktopFlipYProp = serializedObject.FindProperty("FMDesktopFlipY");

            FMDesktopTargetDisplayProp = serializedObject.FindProperty("FMDesktopTargetDisplay");
            FMDesktopRangeXProp = serializedObject.FindProperty("FMDesktopRangeX");
            FMDesktopRangeYProp = serializedObject.FindProperty("FMDesktopRangeY");
            FMDesktopOffsetXProp = serializedObject.FindProperty("FMDesktopOffsetX");
            FMDesktopOffsetYProp = serializedObject.FindProperty("FMDesktopOffsetY");
            FMDesktopRotationAngleProp = serializedObject.FindProperty("FMDesktopRotationAngle");
            FMDesktopTextureFormatProp = serializedObject.FindProperty("FMDesktopTextureFormat");

            CompressionModeProp = serializedObject.FindProperty("CompressionMode");
            MotionEstimationLevelProp = serializedObject.FindProperty("MotionEstimationLevel");
            MediaEncodingPassProp = serializedObject.FindProperty("MediaEncodingPass");
            MediaThreadCountProp = serializedObject.FindProperty("MediaThreadCount");
            MaxKeyframeIntervalProp = serializedObject.FindProperty("MaxKeyframeInterval");

            AsyncModeProp = serializedObject.FindProperty("AsyncMode");
            TryHardwareAccelerationProp = serializedObject.FindProperty("TryHardwareAcceleration");
            GZipModeProp = serializedObject.FindProperty("GZipMode");
            AsyncGPUReadbackModeProp = serializedObject.FindProperty("AsyncGPUReadbackMode");

            PanoramaModeProp = serializedObject.FindProperty("PanoramaMode");
            CubemapResolutionProp = serializedObject.FindProperty("CubemapResolution");

            QualityProp = serializedObject.FindProperty("Quality");
            ChromaSubsamplingProp = serializedObject.FindProperty("ChromaSubsampling");

            StreamFPSProp = serializedObject.FindProperty("StreamFPS");

            ignoreSimilarTextureProp = serializedObject.FindProperty("ignoreSimilarTexture");
            similarByteSizeThresholdProp = serializedObject.FindProperty("similarByteSizeThreshold");

#if !FM_WEBCAM_DISABLED || POLYSPATIAL_ENABLE_WEBCAM
            EnableMixedRealityProp = serializedObject.FindProperty("EnableMixedReality");
            MixedRealityDefaultWebcamProp = serializedObject.FindProperty("MixedRealityDefaultWebcam");
            MixedRealityTargetCamIDProp = serializedObject.FindProperty("MixedRealityTargetCamID");
            MixedRealityUseFrontCamProp = serializedObject.FindProperty("MixedRealityUseFrontCam");
            MixedRealityRequestResolutionProp = serializedObject.FindProperty("MixedRealityRequestResolution");

            MixedRealityFlipXProp = serializedObject.FindProperty("MixedRealityFlipX");
            MixedRealityFlipYProp = serializedObject.FindProperty("MixedRealityFlipY");
            MixedRealityScaleXProp = serializedObject.FindProperty("MixedRealityScaleX");
            MixedRealityScaleYProp = serializedObject.FindProperty("MixedRealityScaleY");
            MixedRealityOffsetXProp = serializedObject.FindProperty("MixedRealityOffsetX");
            MixedRealityOffsetYProp = serializedObject.FindProperty("MixedRealityOffsetY");
#endif
            ShowAdvancedViewSettingsProp = serializedObject.FindProperty("ShowAdvancedViewSettings");
            ViewFlipXProp = serializedObject.FindProperty("ViewFlipX");
            ViewFlipYProp = serializedObject.FindProperty("ViewFlipY");
            ViewScaleXProp = serializedObject.FindProperty("ViewScaleX");
            ViewScaleYProp = serializedObject.FindProperty("ViewScaleY");
            ViewOffsetXProp = serializedObject.FindProperty("ViewOffsetX");
            ViewOffsetYProp = serializedObject.FindProperty("ViewOffsetY");

            PreviewSourceProp = serializedObject.FindProperty("PreviewSource");
            PreviewTypeProp = serializedObject.FindProperty("PreviewType");
            PreviewRawImageProp = serializedObject.FindProperty("PreviewRawImage");
            PreviewMeshRendererProp = serializedObject.FindProperty("PreviewMeshRenderer");

            OutputFormatProp = serializedObject.FindProperty("OutputFormat");
            VPXVersionProp = serializedObject.FindProperty("VPXVersion");
            OutputAsChunksProp = serializedObject.FindProperty("OutputAsChunks");
            OutputChunkSizeProp = serializedObject.FindProperty("OutputChunkSize");
            OnDataByteReadyEventProp = serializedObject.FindProperty("OnDataByteReadyEvent");
            OnRawMJPEGReadyEventProp = serializedObject.FindProperty("OnRawMJPEGReadyEvent");
            OnRawYUVReadyEventProp = serializedObject.FindProperty("OnRawYUVReadyEvent");
            OnRawRGB24ReadyEventProp = serializedObject.FindProperty("OnRawRGB24ReadyEvent");
            OnRawVPXReadyEventProp = serializedObject.FindProperty("OnRawVPXReadyEvent");
            OnRawAV1ReadyEventProp = serializedObject.FindProperty("OnRawAV1ReadyEvent");
            OnRawAVCReadyEventProp = serializedObject.FindProperty("OnRawAVCReadyEvent");

            labelProp = serializedObject.FindProperty("label");
            dataLengthProp = serializedObject.FindProperty("dataLength");
        }

        private void GUILayoutLabel(string inputString, Color inputColor)
        {
            GUIStyle style = new GUIStyle();
            style.normal.textColor = inputColor;
            GUILayout.Label(inputString, style);
        }

        private bool drawSuccess = false;
        private bool init = true;
        public override void OnInspectorGUI()
        {
            if (GVEncoder == null) GVEncoder = (GameViewEncoder)target;
            string _outputFormat = GVEncoder.OutputFormat.ToString();

            serializedObject.Update();

            GUILayout.Space(2);
            GUILayout.BeginVertical("box");
            {
                drawSuccess = FMCoreEditor.DrawHeader("\nFMETP STREAM 6\n");
                {
                    GUILayout.BeginHorizontal();
                    //GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button($@"Render Pipeline ( Click to Update )")) FMCoreEditor.CheckScriptingDefineSymbols();
                    //GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();

                    GUILayout.BeginVertical("box");
                    {
                        GUILayout.BeginHorizontal();
                        GUIStyle style = new GUIStyle();
                        style.alignment = TextAnchor.MiddleCenter;
                        style.normal.textColor = Color.yellow;
                        GUILayout.Label($@"Current Preset ( {FMCoreEditor.GetCurrentPipelinePreset()} )" + "\n", style);
                        GUILayout.EndHorizontal();
                    }
                    GUILayout.EndVertical();
                }

                GUILayout.Space(5);
                if (!GVEncoder.EditorShowMode || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Mode")) GVEncoder.EditorShowMode = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Mode")) GVEncoder.EditorShowMode = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(CaptureModeProp);
                        GUILayout.BeginHorizontal();
                        switch (GVEncoder.CaptureMode)
                        {
                            case FMMediaCaptureMode.MainCam: GUILayoutLabel("* Capture camera with screen aspect", Color.yellow); break;
                            case FMMediaCaptureMode.RenderCam: GUILayoutLabel("* Render texture with free aspect", Color.yellow); break;
                            case FMMediaCaptureMode.FullScreen: GUILayoutLabel("* Capture full screen with UI Canvas", Color.yellow); break;
                            case FMMediaCaptureMode.Desktop:
                                if (Application.platform == RuntimePlatform.WindowsEditor
                                    || Application.platform == RuntimePlatform.OSXEditor
                                    || Application.platform == RuntimePlatform.LinuxEditor
                                    || Application.platform == RuntimePlatform.WindowsPlayer
                                    || Application.platform == RuntimePlatform.OSXPlayer
                                    || Application.platform == RuntimePlatform.LinuxPlayer)
                                {
                                    GUILayoutLabel("* Capture System OS Desktop(Windows, Mac OS)", Color.yellow);
                                }
                                else
                                {
                                    GUILayoutLabel("* Capture System OS Desktop(Windows, Mac OS only)", Color.red);
                                }
                                break;
                        }
                        GUILayout.EndHorizontal();
                    }
                    GUILayout.EndVertical();

                    if (GVEncoder.CaptureMode == FMMediaCaptureMode.Desktop)
                    {
                        //Add symbol for render pipeline
                        //Action_SetSymbol();

                        GUI_HorizontalLayout(FMDesktopShowAdvancedOptionsProp, " - Advanced Options");

                        if (GVEncoder.FMDesktopShowAdvancedOptions)
                        {
                            GUILayout.BeginVertical("box");
                            {
                                GUI_HorizontalLayout(FMDesktopTargetDisplayProp, "Target Display" + " (Count: " + GVEncoder.FMDesktopMonitorCount + ")");
                                if (GVEncoder.FMDesktopFrameWidth > 0 && GVEncoder.FMDesktopFrameHeight > 0)
                                {
                                    GUILayout.BeginHorizontal();
                                    GUILayout.Label("= System Offset (" + GVEncoder.FMDesktopMonitorOffsetX + ", " + GVEncoder.FMDesktopMonitorOffsetY + ") Resolution (" + GVEncoder.FMDesktopFrameWidth + ", " + GVEncoder.FMDesktopFrameHeight + ")" + " Stride: " + GVEncoder.FMDesktopFrameStride);
                                    GUILayout.EndHorizontal();
                                }

                                GUI_HorizontalLayout(FMDesktopShowCursorProp, "Show Cursor");
                                GUI_HorizontalLayout(FMDesktopSupportHiDPIProp, "Support HiDPI (Mac OSX)");
                                GUI_HorizontalLayout(SupportNativeTextureProp, "Support ExternalTexture");
                                GUI_HorizontalLayout(FMDesktopAsyncCaptureProp, "Async Capture");
                            }
                            GUILayout.EndVertical();

                            GUILayout.BeginVertical("box");
                            {
                                GUI_HorizontalLayout(FMDesktopFlipXProp, "Flip X");
                                GUI_HorizontalLayout(FMDesktopFlipYProp, "Flip Y");

                                GUI_HorizontalLayout(FMDesktopRangeXProp, "Range X");
                                GUI_HorizontalLayout(FMDesktopRangeYProp, "Range Y");
                                GUI_HorizontalLayout(FMDesktopOffsetXProp, "Offset X");
                                GUI_HorizontalLayout(FMDesktopOffsetYProp, "Offset Y");
                                GUI_HorizontalLayout(FMDesktopRotationAngleProp, "Rotation Angle");
                                GUI_HorizontalLayout(FMDesktopTextureFormatProp, "Texture Format");
                            }
                            GUILayout.EndVertical();
                        }
                    }

                    if (GVEncoder.CaptureMode == FMMediaCaptureMode.MainCam || GVEncoder.CaptureMode == FMMediaCaptureMode.RenderCam)
                    {
                        GUI_HorizontalLayout(ShowAdvancedViewSettingsProp, " - Advanced View Settings");
                        if (GVEncoder.ShowAdvancedViewSettings)
                        {
                            GUILayout.BeginVertical("box");
                            {
                                GUI_HorizontalLayout(ViewScaleXProp, " View Scale X");
                                GUI_HorizontalLayout(ViewScaleYProp, " View Scale Y");
                                GUI_HorizontalLayout(ViewOffsetXProp, " View Offset X");
                                GUI_HorizontalLayout(ViewOffsetYProp, " View Offset Y");
                                GUI_HorizontalLayout(ViewFlipXProp, " View Flip X");
                                GUI_HorizontalLayout(ViewFlipYProp, " View Flip Y");
                            }
                            GUILayout.EndVertical();
                        }
                    }

                    if (GVEncoder.CaptureMode == FMMediaCaptureMode.MainCam)
                    {
                        //Add symbol for render pipeline
                        //Action_SetSymbol();

                        if (GVEncoder.MainCam == null)
                        {
                            if (GVEncoder.MainCam == null) GVEncoder.MainCam = GVEncoder.gameObject.GetComponent<Camera>();
                            //if (GVEncoder.MainCam == null) GVEncoder.MainCam = GVEncoder.gameObject.AddComponent<Camera>();
                        }
                        else
                        {
                            //if (GVEncoder.MainCam != GVEncoder.gameObject.GetComponent<Camera>()) GVEncoder.MainCam = null;

                            if (GVEncoder.MainCam == null) GVEncoder.MainCam = GVEncoder.gameObject.GetComponent<Camera>();
                            //if (GVEncoder.MainCam == null) GVEncoder.MainCam = GVEncoder.gameObject.AddComponent<Camera>();
                        }
#if !FM_WEBCAM_DISABLED || POLYSPATIAL_ENABLE_WEBCAM

                        GUI_HorizontalLayout(EnableMixedRealityProp, " - Webcam for Mixed Reality");
                        if (GVEncoder.EnableMixedReality)
                        {
                            GUILayout.BeginVertical("box");
                            {
                                GUI_HorizontalLayout(MixedRealityDefaultWebcamProp, " MixedRealityDefaultWebcam");
                                if (GVEncoder.MixedRealityDefaultWebcam)
                                {
                                    //GUILayout.BeginVertical("box");
                                    {
                                        GUI_HorizontalLayout(MixedRealityTargetCamIDProp, " Target Cam ID");
                                        GUI_HorizontalLayout(MixedRealityUseFrontCamProp, " Use Front Cam");
                                        GUI_HorizontalLayout(MixedRealityRequestResolutionProp, " Request Resolution");
                                    }
                                    //GUILayout.EndVertical();
                                }
                                else
                                {
                                    GUILayoutLabel(" * assign WebCamTexture via script: Action_SetWebcamTexture()", Color.yellow);
                                }
                            }
                            GUILayout.EndVertical();

                            GUILayout.BeginVertical("box");
                            {
                                GUI_HorizontalLayout(MixedRealityScaleXProp, " MR Scale X");
                                GUI_HorizontalLayout(MixedRealityScaleYProp, " MR Scale Y");
                                GUI_HorizontalLayout(MixedRealityOffsetXProp, " MR Offset X");
                                GUI_HorizontalLayout(MixedRealityOffsetYProp, " MR Offset Y");
                                GUI_HorizontalLayout(MixedRealityFlipXProp, " MR Flip X");
                                GUI_HorizontalLayout(MixedRealityFlipYProp, " MR Flip Y");
                            }
                            GUILayout.EndVertical();


#if !FM_WEBCAM_DISABLED || POLYSPATIAL_ENABLE_WEBCAM
                            if (GVEncoder.WebcamTexture != null)
                            {
                                GUILayout.Label("Preview " + GVEncoder.WebcamTexture.GetType().ToString() + " ( " + GVEncoder.WebcamTexture.width + " x " + GVEncoder.WebcamTexture.height + " ) ");
                            }
                            else
                            {
                                GUILayout.Label("Preview (Empty)");
                            }

                            GUILayout.BeginVertical("box");
                            {
                                const float maxLogoWidth = 430.0f;
                                EditorGUILayout.Separator();
                                float w = EditorGUIUtility.currentViewWidth;
                                Rect r = new Rect();
                                r.width = Math.Min(w - 40.0f, maxLogoWidth);
                                r.height = r.width / 4.886f;
                                Rect r2 = GUILayoutUtility.GetRect(r.width, r.height);
                                r.x = r2.x;
                                r.y = r2.y;
                                if (GVEncoder.WebcamTexture != null) GUI.DrawTexture(r, GVEncoder.WebcamTexture, ScaleMode.ScaleToFit);
                            }
                            GUILayout.EndVertical();
#endif
                        }

#endif
                    }
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(2);
            GUILayout.BeginVertical("box");
            {
                if (!GVEncoder.EditorShowSettings || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Settings")) GVEncoder.EditorShowSettings = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Settings")) GVEncoder.EditorShowSettings = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();

                    if (GVEncoder.CaptureMode == FMMediaCaptureMode.MainCam)
                    {
                        GUILayout.BeginVertical("box");
                        {
                            GUI_HorizontalLayout(MainCamProp);
                            if (GVEncoder.MainCam == null)
                            {
                                //GUILayout.BeginVertical("box");
                                {
                                    GUILayout.BeginHorizontal();
                                    GUILayoutLabel("* Main Camera cannot be null", Color.red);
                                    GUILayout.EndHorizontal();

                                }
                                //GUILayout.EndVertical();
                            }

                            GUI_HorizontalLayout(ResolutionProp, "Resolution Maximum");
                            GUI_HorizontalLayout(ResolutionScalingProp, "Resolution Scaling");
                        }
                        GUILayout.EndVertical();
                    }
                    else if (GVEncoder.CaptureMode == FMMediaCaptureMode.RenderCam)
                    {
                        GUILayout.BeginVertical("box");
                        {
                            GUI_HorizontalLayout(RenderCamProp);

                            if (GVEncoder.RenderCam == null)
                            {
                                //GUILayout.BeginVertical("box");
                                {
                                    GUILayout.BeginHorizontal();
                                    GUILayoutLabel("* Render Camera cannot be null", Color.red);
                                    GUILayout.EndHorizontal();

                                }
                                //GUILayout.EndVertical();
                            }

                            GUI_HorizontalLayout(ResolutionProp);
                            GUI_HorizontalLayout(MatchScreenAspectProp);
                            GUI_HorizontalLayout(PanoramaModeProp, "Panorama Mode", "Render 360 view as Panorama");
                            if (GVEncoder.PanoramaMode) GUI_HorizontalLayout(CubemapResolutionProp);
                        }
                        GUILayout.EndVertical();
                    }
                    else if (GVEncoder.CaptureMode == FMMediaCaptureMode.FullScreen)
                    {
                        GUILayout.BeginVertical("box");
                        {
                            GUI_HorizontalLayout(ResolutionScalingProp);
                            GUI_HorizontalLayout(ResolutionProp, "Resolution Maximum");
                        }
                        GUILayout.EndVertical();
                    }
                    else if (GVEncoder.CaptureMode == FMMediaCaptureMode.Desktop)
                    {
                        GUILayout.BeginVertical("box");
                        {
                            GUI_HorizontalLayout(ResolutionProp);
                            GUI_HorizontalLayout(MatchScreenAspectProp);
                        }
                        GUILayout.EndVertical();
                    }

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(StreamFPSProp);
                        GUI_HorizontalLayout(QualityProp);

                        if (_outputFormat.Contains("VPX") || _outputFormat.Contains("AV1") || _outputFormat.Contains("AVC"))
                        {
                            int _gvWidth = (int)GVEncoder.Resolution.x;
                            int _gvHeight = (int)GVEncoder.Resolution.y;
                            if (GVEncoder.CaptureMode == FMMediaCaptureMode.MainCam || GVEncoder.CaptureMode == FMMediaCaptureMode.FullScreen)
                            {
                                _gvWidth = (int)(GVEncoder.Resolution.x * GVEncoder.ResolutionScaling);
                                _gvHeight = (int)(GVEncoder.Resolution.y * GVEncoder.ResolutionScaling);
                            }
                            int _defaultPadSize = 8;
                            _gvWidth = Mathf.FloorToInt(_gvWidth / _defaultPadSize) * _defaultPadSize;
                            _gvHeight = Mathf.FloorToInt(_gvHeight / _defaultPadSize) * _defaultPadSize;

                            int _bitrate = 0;
                            if (_outputFormat.Contains("VPX")) _bitrate = FMMediaCore.GetVPXBitrate(_gvWidth, _gvHeight, (int)GVEncoder.StreamFPS, ((float)GVEncoder.Quality / 100f), GVEncoder.VPXVersion);
                            if (_outputFormat.Contains("AV1")) _bitrate = FMMediaCore.GetAV1Bitrate(_gvWidth, _gvHeight, (int)GVEncoder.StreamFPS, ((float)GVEncoder.Quality / 100f));
                            if (_outputFormat.Contains("AVC")) _bitrate = FMMediaCore.GetAVCBitrate(_gvWidth, _gvHeight, (int)GVEncoder.StreamFPS, ((float)GVEncoder.Quality / 100f));
                            int _kbps = Mathf.CeilToInt(((float)_bitrate) / 1000f);
                            string _bitrateStr = $@"* Target Resolution: {_gvWidth} x {_gvHeight} | Estimated Bandwidth(VPX): ~{_kbps} kbps";
                            {
                                //GUIStyle style = new GUIStyle();
                                //style.normal.textColor = Color.white;

                                GUILayout.BeginHorizontal();
                                //GUILayout.Label($@"{_bitrateStr}", style);
                                GUILayout.Label($@"{_bitrateStr}");
                                GUILayout.EndHorizontal();
                            }
                        }
                    }
                    GUILayout.EndVertical();

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(AsyncGPUReadbackModeProp);
                    }
                    GUILayout.EndVertical();

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(AsyncModeProp);
                        GUI_HorizontalLayout(TryHardwareAccelerationProp);
                    }
                    GUILayout.EndVertical();

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(ChromaSubsamplingProp);
                    }
                    GUILayout.EndVertical();

                    if (_outputFormat.Contains("MJPEG"))
                    {
                        GUILayout.BeginVertical("box");
                        {
                            GUI_HorizontalLayout(CompressionModeProp);
                        }
                        GUILayout.EndVertical();
                    }
                    else if (_outputFormat.Contains("VPX") || _outputFormat.Contains("AV1") || _outputFormat.Contains("AVC"))
                    {
                        GUILayout.BeginVertical("box");
                        {
                            GUI_HorizontalLayout(MaxKeyframeIntervalProp);
                        }
                        GUILayout.EndVertical();
                        GUILayout.BeginVertical("box");
                        {
                            GUI_HorizontalLayout(MotionEstimationLevelProp);
                        }
                        GUILayout.EndVertical();
                        //GUILayout.BeginVertical("box");
                        //{
                        //    GUILayout.BeginHorizontal();
                        //    EditorGUILayout.PropertyField(MediaEncodingPassProp, new GUIContent("Media Encoding Pass"));
                        //    GUILayout.EndHorizontal();
                        //}
                        //GUILayout.EndVertical();
                        GUILayout.BeginVertical("box");
                        {
                            GUI_HorizontalLayout(MediaThreadCountProp);
                        }
                        GUILayout.EndVertical();
                    }

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(GZipModeProp, "GZip Mode", $@"Reduce network traffic by GZip
-None: Not Apply GZip
-LowLatency: Apply GZip in current Thread(Sync)
-Balance: Apply GZip in current Thread(Async)
-HighPerformance: Apply GZip in other Thread(Async)");
                    }
                    GUILayout.EndVertical();
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(2);
            GUILayout.BeginVertical("box");
            {
                if (!GVEncoder.EditorShowEncoded || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Encoded")) GVEncoder.EditorShowEncoded = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Encoded")) GVEncoder.EditorShowEncoded = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(OutputFormatProp);

                        if (_outputFormat.Contains("VPX")) GUI_HorizontalLayout(VPXVersionProp);
                        if (_outputFormat.Contains("FM") || _outputFormat.Contains("MJPEG"))
                        {
                            GUI_HorizontalLayout(OutputAsChunksProp, "Output As Chunks", "Split the data into small chunks, and recommended for UDP stream");
                            if (GVEncoder.OutputAsChunks) GUI_HorizontalLayout(OutputChunkSizeProp, "Output Chunk Size");
                        }
                    }
                    GUILayout.EndVertical();

                    GUILayout.BeginVertical("box");
                    {
                        if (_outputFormat.Contains("FM"))
                        {
                            GUI_HorizontalLayout(OnDataByteReadyEventProp);
                        }
                        else
                        {
                            switch (GVEncoder.OutputFormat)
                            {
                                case FMMediaFrameFormat.MJPEG: GUI_HorizontalLayout(OnRawMJPEGReadyEventProp); break;
                                case FMMediaFrameFormat.YUV: GUI_HorizontalLayout(OnRawYUVReadyEventProp); break;
                                case FMMediaFrameFormat.RGBA: GUI_HorizontalLayout(OnRawRGB24ReadyEventProp); break;
                                case FMMediaFrameFormat.VPX: GUI_HorizontalLayout(OnRawVPXReadyEventProp); break;
                                case FMMediaFrameFormat.AV1: GUI_HorizontalLayout(OnRawAV1ReadyEventProp); break;
#if FMMEDIA_ADDON
                                case FMMediaFrameFormat.AVC: GUI_HorizontalLayout(OnRawAVCReadyEventProp); break;
#endif
                            }
                        }
                    }
                    GUILayout.EndVertical();
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(2);
            GUILayout.BeginVertical("box");
            {
                string _previewTab = "";
                if (GVEncoder.GetStreamTexture() != null)
                {
                    _previewTab = " ( " + GVEncoder.GetStreamWidth() + " x " + GVEncoder.GetStreamHeight() + " ) ";
                }

                if (!GVEncoder.EditorShowPreview || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Preview" + _previewTab)) GVEncoder.EditorShowPreview = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Preview" + _previewTab)) GVEncoder.EditorShowPreview = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();

                    GUILayout.BeginVertical("box");
                    {
                        const float maxLogoWidth = 430.0f;
                        EditorGUILayout.Separator();
                        float w = EditorGUIUtility.currentViewWidth;
                        Rect r = new Rect();
                        r.width = Math.Min(w - 40.0f, maxLogoWidth);
                        r.height = r.width / 4.886f;
                        Rect r2 = GUILayoutUtility.GetRect(r.width, r.height);
                        r.x = r2.x;
                        r.y = r2.y;
                        if (GVEncoder.GetStreamTexture() != null) GUI.DrawTexture(r, GVEncoder.GetStreamTexture(), ScaleMode.ScaleToFit);
                    }
                    GUILayout.EndVertical();


                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(PreviewTypeProp, "Preview Type");
                        switch (GVEncoder.PreviewType)
                        {
                            case FMMediaFramePreviewType.None: break;
                            case FMMediaFramePreviewType.RawImage: GUI_HorizontalLayout(PreviewRawImageProp, "- RawImage"); break;
                            case FMMediaFramePreviewType.MeshRenderer: GUI_HorizontalLayout(PreviewMeshRendererProp, "- MeshRenderer"); break;
                        }

                        if (GVEncoder.PreviewType != FMMediaFramePreviewType.None)
                        {
                            GUI_HorizontalLayout(PreviewSourceProp, "Preview Source", $@"
- RawFrame: display the source input(recommend)
- Buffered: copy a buffer via Graphics.Blit(), may resolve the flickering issue.(not recommended)
");
                        }
                    }
                    GUILayout.EndVertical();
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(2);
            GUILayout.BeginVertical("box");
            {
                if (!GVEncoder.EditorShowNetworking || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Networking")) GVEncoder.EditorShowNetworking = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Networking")) GVEncoder.EditorShowNetworking = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(ignoreSimilarTextureProp);
                        if (GVEncoder.ignoreSimilarTexture) GUI_HorizontalLayout(similarByteSizeThresholdProp);
                    }
                    GUILayout.EndVertical();
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(2);
            GUILayout.BeginVertical("box");
            {
                if (!GVEncoder.EditorShowPairing || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Pair Encoder & Decoder ")) GVEncoder.EditorShowPairing = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Pair Encoder & Decoder ")) GVEncoder.EditorShowPairing = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(labelProp);
                        if (!_outputFormat.Contains("FM"))
                        {
                            GUIStyle style = new GUIStyle();
                            style.normal.textColor = Color.red;

                            GUILayout.BeginHorizontal();
                            GUILayout.Label($@"* label for ""FM"" Output Format ", style);
                            GUILayout.EndHorizontal();
                        }

                        GUI_HorizontalLayout(dataLengthProp, "Encoded Size(byte)");
                    }
                    GUILayout.EndVertical();
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(2);
            GUILayout.BeginVertical("box");
            {
                GUILayout.BeginVertical("box");
                {
                    GUI_HorizontalLayout(ShowLogProp, "ShowLog");
                }
                GUILayout.EndVertical();
            }
            GUILayout.EndVertical();

            serializedObject.ApplyModifiedProperties();
        }
    }
}