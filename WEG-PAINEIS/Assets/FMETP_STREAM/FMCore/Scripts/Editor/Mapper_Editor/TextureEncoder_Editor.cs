using System;
using UnityEngine;
using UnityEditor;

using System.Collections.Generic;
using System.Linq;
using FMSolution.Editor;
using FMSolution.FMMedia;

namespace FMSolution.FMETP
{
    [CustomEditor(typeof(TextureEncoder))]
    [CanEditMultipleObjects]
    public class TextureEncoder_Editor : UnityEditor.Editor
    {
        private TextureEncoder TEncoder;

        SerializedProperty ShowLogProp;

        SerializedProperty TextureTypeProp;

        SerializedProperty StreamTextureProp;
        //SerializedProperty StreamRenderTextureProp;
        //SerializedProperty ResolutionScalingProp;
        SerializedProperty ResolutionProp;

        SerializedProperty CropFlipXProp;
        SerializedProperty CropFlipYProp;
        SerializedProperty CropRangeXProp;
        SerializedProperty CropRangeYProp;
        SerializedProperty CropOffsetXProp;
        SerializedProperty CropOffsetYProp;

        SerializedProperty CompressionModeProp;
        SerializedProperty MotionEstimationLevelProp;
        SerializedProperty MediaEncodingPassProp;
        SerializedProperty MediaThreadCountProp;
        SerializedProperty MaxKeyframeIntervalProp;

        SerializedProperty AsyncModeProp;
        SerializedProperty TryHardwareAccelerationProp;
        SerializedProperty GZipModeProp;
        SerializedProperty AsyncGPUReadbackModeProp;

        SerializedProperty QualityProp;
        SerializedProperty ChromaSubsamplingProp;

        SerializedProperty StreamFPSProp;

        SerializedProperty ignoreSimilarTextureProp;
        SerializedProperty similarByteSizeThresholdProp;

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

        private void OnEnable()
        {
            ShowLogProp = serializedObject.FindProperty("ShowLog");
            TextureTypeProp = serializedObject.FindProperty("TextureType");

            StreamTextureProp = serializedObject.FindProperty("StreamTexture");
            //StreamRenderTextureProp = serializedObject.FindProperty("StreamRenderTexture");

            //ResolutionScalingProp = serializedObject.FindProperty("ResolutionScaling");
            ResolutionProp = serializedObject.FindProperty("Resolution");

            CropFlipXProp = serializedObject.FindProperty("CropFlipX");
            CropFlipYProp = serializedObject.FindProperty("CropFlipY");
            CropRangeXProp = serializedObject.FindProperty("CropRangeX");
            CropRangeYProp = serializedObject.FindProperty("CropRangeY");
            CropOffsetXProp = serializedObject.FindProperty("CropOffsetX");
            CropOffsetYProp = serializedObject.FindProperty("CropOffsetY");

            CompressionModeProp = serializedObject.FindProperty("CompressionMode");
            MotionEstimationLevelProp = serializedObject.FindProperty("MotionEstimationLevel");
            MediaEncodingPassProp = serializedObject.FindProperty("MediaEncodingPass");
            MediaThreadCountProp = serializedObject.FindProperty("MediaThreadCount");
            MaxKeyframeIntervalProp = serializedObject.FindProperty("MaxKeyframeInterval");

            AsyncModeProp = serializedObject.FindProperty("AsyncMode");
            TryHardwareAccelerationProp = serializedObject.FindProperty("TryHardwareAcceleration");
            GZipModeProp = serializedObject.FindProperty("GZipMode");
            AsyncGPUReadbackModeProp = serializedObject.FindProperty("AsyncGPUReadbackMode");

            QualityProp = serializedObject.FindProperty("Quality");
            ChromaSubsamplingProp = serializedObject.FindProperty("ChromaSubsampling");

            StreamFPSProp = serializedObject.FindProperty("StreamFPS");

            ignoreSimilarTextureProp = serializedObject.FindProperty("ignoreSimilarTexture");
            similarByteSizeThresholdProp = serializedObject.FindProperty("similarByteSizeThreshold");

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

        private bool drawSuccess = false;
        public override void OnInspectorGUI()
        {
            if (TEncoder == null) TEncoder = (TextureEncoder)target;
            string _outputFormat = TEncoder.OutputFormat.ToString();

            serializedObject.Update();
            GUILayout.BeginVertical("box");
            {
                drawSuccess = FMCoreEditor.DrawHeader("\nFMETP STREAM 6.0\n");
                if (!TEncoder.EditorShowMode || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Mode")) TEncoder.EditorShowMode = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Mode")) TEncoder.EditorShowMode = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(TextureTypeProp);
                    }
                    GUILayout.EndVertical();


                    if (TEncoder.TextureType != FMTextureType.WebcamTexture)
                    {
                        GUILayout.BeginVertical("box");
                        {
                            GUI_HorizontalLayout(StreamTextureProp);
                        }
                        GUILayout.EndVertical();
                    }
                    if (TEncoder.TextureType == FMTextureType.WebcamTexture)
                    {
                        GUILayout.BeginVertical("box");
                        {
                            GUILayout.BeginHorizontal();
                            GUILayout.Label($@"setup webcam texture via:
- SetStreamWebCamTexture()
or, directly call this to stream:
- Action_StreamWebcamTexture()");
                            GUILayout.EndHorizontal();
                        }
                        GUILayout.EndVertical();
                    }

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(ResolutionProp);
                    }
                    GUILayout.EndVertical();

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(CropFlipXProp, "Flip X");
                        GUI_HorizontalLayout(CropFlipYProp, "Flip Y");
                        GUI_HorizontalLayout(CropRangeXProp, "Range X");
                        GUI_HorizontalLayout(CropRangeYProp, "Range Y");
                        GUI_HorizontalLayout(CropOffsetXProp, "Offset X");
                        GUI_HorizontalLayout(CropOffsetYProp, "Offset Y");
                    }
                    GUILayout.EndVertical();
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(2);
            GUILayout.BeginVertical("box");
            {
                if (!TEncoder.EditorShowSettings || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Settings")) TEncoder.EditorShowSettings = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Settings")) TEncoder.EditorShowSettings = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();

                    GUILayout.BeginHorizontal();
                    GUILayout.Label("(supported format: RGB24, RGBA32)");
                    GUILayout.EndHorizontal();

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(StreamFPSProp);
                        GUI_HorizontalLayout(QualityProp);

                        if (_outputFormat.Contains("VPX") || _outputFormat.Contains("AV1") || _outputFormat.Contains("AVC"))
                        {
                            int _gvWidth = (int)TEncoder.Resolution.x;
                            int _gvHeight = (int)TEncoder.Resolution.y;
                            //if (TEncoder.CaptureMode == FMMediaCaptureMode.MainCam || TEncoder.CaptureMode == FMMediaCaptureMode.FullScreen)
                            //{
                            //    _gvWidth = (int)(TEncoder.Resolution.x * TEncoder.ResolutionScaling);
                            //    _gvHeight = (int)(TEncoder.Resolution.y * TEncoder.ResolutionScaling);
                            //}
                            int _defaultPadSize = 8;
                            _gvWidth = Mathf.FloorToInt(_gvWidth / _defaultPadSize) * _defaultPadSize;
                            _gvHeight = Mathf.FloorToInt(_gvHeight / _defaultPadSize) * _defaultPadSize;

                            int _bitrate = 0;
                            if (_outputFormat.Contains("VPX")) _bitrate = FMMediaCore.GetVPXBitrate(_gvWidth, _gvHeight, (int)TEncoder.StreamFPS, ((float)TEncoder.Quality / 100f), TEncoder.VPXVersion);
                            if (_outputFormat.Contains("AV1")) _bitrate = FMMediaCore.GetAV1Bitrate(_gvWidth, _gvHeight, (int)TEncoder.StreamFPS, ((float)TEncoder.Quality / 100f));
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
                if (!TEncoder.EditorShowNetworking || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Networking")) TEncoder.EditorShowNetworking = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Networking")) TEncoder.EditorShowNetworking = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(ignoreSimilarTextureProp);
                        if (TEncoder.ignoreSimilarTexture) GUI_HorizontalLayout(similarByteSizeThresholdProp);
                    }
                    GUILayout.EndVertical();
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(2);
            GUILayout.BeginVertical("box");
            {
                if (!TEncoder.EditorShowEncoded || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Encoded")) TEncoder.EditorShowEncoded = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Encoded")) TEncoder.EditorShowEncoded = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(OutputFormatProp);

                        if (_outputFormat.Contains("VPX")) GUI_HorizontalLayout(VPXVersionProp);
                        if (_outputFormat.Contains("FM") || _outputFormat.Contains("MJPEG"))
                        {
                            GUI_HorizontalLayout(OutputAsChunksProp, "Output As Chunks", "Split the data into small chunks, and recommended for UDP stream");
                            if (TEncoder.OutputAsChunks) GUI_HorizontalLayout(OutputChunkSizeProp, "Output Chunk Size");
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
                            switch (TEncoder.OutputFormat)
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
                if (TEncoder.GetStreamTexture() != null)
                {
                    _previewTab = " ( " + TEncoder.GetStreamWidth() + " x " + TEncoder.GetStreamHeight() + " ) ";
                }

                if (!TEncoder.EditorShowPreview || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Preview" + _previewTab)) TEncoder.EditorShowPreview = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Preview" + _previewTab)) TEncoder.EditorShowPreview = false;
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
                        if (TEncoder.GetStreamTexture() != null) GUI.DrawTexture(r, TEncoder.GetStreamTexture(), ScaleMode.ScaleToFit);
                    }
                    GUILayout.EndVertical();


                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(PreviewTypeProp, "Preview Type");
                        switch (TEncoder.PreviewType)
                        {
                            case FMMediaFramePreviewType.None: break;
                            case FMMediaFramePreviewType.RawImage: GUI_HorizontalLayout(PreviewRawImageProp, "- RawImage"); break;
                            case FMMediaFramePreviewType.MeshRenderer: GUI_HorizontalLayout(PreviewMeshRendererProp, "- MeshRenderer"); break;
                        }

                        if (TEncoder.PreviewType != FMMediaFramePreviewType.None)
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
                if (!TEncoder.EditorShowPairing || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Pair Encoder & Decoder ")) TEncoder.EditorShowPairing = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Pair Encoder & Decoder ")) TEncoder.EditorShowPairing = false;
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