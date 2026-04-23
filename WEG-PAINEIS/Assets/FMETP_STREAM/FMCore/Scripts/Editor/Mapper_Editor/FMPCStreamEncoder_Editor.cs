using System;
using UnityEngine;
using UnityEditor;

using System.Collections.Generic;
using System.Linq;
using FMSolution.Editor;
using FMSolution.FMMedia;

namespace FMSolution.FMETP
{
    [CustomEditor(typeof(FMPCStreamEncoder))]
    [CanEditMultipleObjects]
    public class FMPCStreamEncoder_Editor : UnityEditor.Editor
    {
        private FMPCStreamEncoder FMPCEncoder;

        SerializedProperty TargetCameraProp;
        SerializedProperty TargetWidthProp;
        SerializedProperty TargetHeightProp;

        SerializedProperty CompressionModeProp;
        SerializedProperty MotionEstimationLevelProp;
        SerializedProperty MediaEncodingPassProp;
        SerializedProperty MediaThreadCountProp;
        SerializedProperty MaxKeyframeIntervalProp;

        SerializedProperty AsyncModeProp;
        SerializedProperty GZipModeProp;
        SerializedProperty AsyncGPUReadbackModeProp;

        SerializedProperty QualityProp;
        SerializedProperty ChromaSubsamplingProp;

        SerializedProperty StreamFPSProp;

        SerializedProperty ignoreSimilarTextureProp;
        SerializedProperty similarByteSizeThresholdProp;

        SerializedProperty OutputFormatProp;
        SerializedProperty VPXVersionProp;
        SerializedProperty OutputAsChunksProp;
        SerializedProperty OutputChunkSizeProp;
        SerializedProperty OnDataByteReadyEventProp;

        SerializedProperty labelProp;
        SerializedProperty dataLengthProp;

        void OnEnable()
        {
            TargetCameraProp = serializedObject.FindProperty("TargetCamera");
            TargetWidthProp = serializedObject.FindProperty("TargetWidth");
            TargetHeightProp = serializedObject.FindProperty("TargetHeight");

            CompressionModeProp = serializedObject.FindProperty("CompressionMode");
            MotionEstimationLevelProp = serializedObject.FindProperty("MotionEstimationLevel");
            MediaEncodingPassProp = serializedObject.FindProperty("MediaEncodingPass");
            MediaThreadCountProp = serializedObject.FindProperty("MediaThreadCount");
            MaxKeyframeIntervalProp = serializedObject.FindProperty("MaxKeyframeInterval");

            AsyncModeProp = serializedObject.FindProperty("AsyncMode");
            GZipModeProp = serializedObject.FindProperty("GZipMode");
            AsyncGPUReadbackModeProp = serializedObject.FindProperty("AsyncGPUReadbackMode");

            QualityProp = serializedObject.FindProperty("Quality");
            ChromaSubsamplingProp = serializedObject.FindProperty("ChromaSubsampling");

            StreamFPSProp = serializedObject.FindProperty("StreamFPS");

            ignoreSimilarTextureProp = serializedObject.FindProperty("ignoreSimilarTexture");
            similarByteSizeThresholdProp = serializedObject.FindProperty("similarByteSizeThreshold");

            OutputFormatProp = serializedObject.FindProperty("OutputFormat");
            VPXVersionProp = serializedObject.FindProperty("VPXVersion");
            OutputAsChunksProp = serializedObject.FindProperty("OutputAsChunks");
            OutputChunkSizeProp = serializedObject.FindProperty("OutputChunkSize");
            OnDataByteReadyEventProp = serializedObject.FindProperty("OnDataByteReadyEvent");

            labelProp = serializedObject.FindProperty("label");
            dataLengthProp = serializedObject.FindProperty("dataLength");
        }

        private bool drawSuccess = false;
        public override void OnInspectorGUI()
        {
            if (FMPCEncoder == null) FMPCEncoder = (FMPCStreamEncoder)target;
            string _outputFormat = FMPCEncoder.OutputFormat.ToString();

            serializedObject.Update();

            GUILayout.Space(10);
            GUILayout.BeginVertical("box");
            {
                drawSuccess = FMCoreEditor.DrawHeader("\nFMETP STREAM 6\n");
                if (!FMPCEncoder.EditorShowSettings || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Settings")) FMPCEncoder.EditorShowSettings = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Settings")) FMPCEncoder.EditorShowSettings = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                    GUILayout.BeginVertical("box");
                    {
                        GUILayout.BeginHorizontal();
                        EditorGUILayout.PropertyField(TargetCameraProp, new GUIContent("TargetCamera"));
                        GUILayout.EndHorizontal();

                        if (FMPCEncoder.TargetCamera == null)
                        {
                            //GUILayout.BeginVertical("box");
                            {
                                GUIStyle style = new GUIStyle();
                                style.normal.textColor = Color.red;

                                GUILayout.BeginHorizontal();
                                GUILayout.Label(" Target Camera cannot be null", style);
                                GUILayout.EndHorizontal();

                            }
                            //GUILayout.EndVertical();
                        }

                        GUILayout.BeginVertical("box");
                        {
                            GUILayout.BeginHorizontal();
                            EditorGUILayout.PropertyField(TargetWidthProp, new GUIContent("Sample Width"));
                            GUILayout.EndHorizontal();

                            GUILayout.BeginHorizontal();
                            EditorGUILayout.PropertyField(TargetHeightProp, new GUIContent("Sample Height"));
                            GUILayout.EndHorizontal();

                            GUILayout.BeginHorizontal();
                            GUILayout.Label("Sample Count: " + (FMPCEncoder.TargetWidth * FMPCEncoder.TargetHeight / 2).ToString());
                            GUILayout.EndHorizontal();
                        }
                        GUILayout.EndVertical();
                    }
                    GUILayout.EndVertical();

                    GUILayout.BeginVertical("box");
                    {
                        GUILayout.BeginHorizontal();
                        EditorGUILayout.PropertyField(QualityProp, new GUIContent("Quality"));
                        GUILayout.EndHorizontal();

                        GUILayout.BeginHorizontal();
                        EditorGUILayout.PropertyField(StreamFPSProp, new GUIContent("StreamFPS"));
                        GUILayout.EndHorizontal();
                    }
                    GUILayout.EndVertical();

                    GUILayout.BeginVertical("box");
                    {
                        GUILayout.BeginHorizontal();
                        EditorGUILayout.PropertyField(AsyncGPUReadbackModeProp, new GUIContent("AsyncGPUReadback"));
                        GUILayout.EndHorizontal();
                    }
                    GUILayout.EndVertical();

                    GUILayout.BeginVertical("box");
                    {
                        GUILayout.BeginHorizontal();
                        EditorGUILayout.PropertyField(AsyncModeProp, new GUIContent("Async Mode"));
                        GUILayout.EndHorizontal();
                    }
                    GUILayout.EndVertical();

                    GUILayout.BeginVertical("box");
                    {
                        GUILayout.BeginHorizontal();
                        EditorGUILayout.PropertyField(ChromaSubsamplingProp, new GUIContent("Chroma Subsampling"));
                        GUILayout.EndHorizontal();
                    }
                    GUILayout.EndVertical();

                    if (_outputFormat.Contains("MJPEG"))
                    {
                        GUILayout.BeginVertical("box");
                        {
                            GUILayout.BeginHorizontal();
                            EditorGUILayout.PropertyField(CompressionModeProp, new GUIContent("Compression Mode"));
                            GUILayout.EndHorizontal();
                        }
                        GUILayout.EndVertical();
                    }
                    else if (_outputFormat.Contains("VPX") || _outputFormat.Contains("AVC"))
                    {
                        GUILayout.BeginVertical("box");
                        {
                            GUILayout.BeginHorizontal();
                            EditorGUILayout.PropertyField(MaxKeyframeIntervalProp, new GUIContent("Max Keyframe Interval"));
                            GUILayout.EndHorizontal();
                        }
                        GUILayout.EndVertical();
                        GUILayout.BeginVertical("box");
                        {
                            GUILayout.BeginHorizontal();
                            EditorGUILayout.PropertyField(MotionEstimationLevelProp, new GUIContent("Motion Estimation Level"));
                            GUILayout.EndHorizontal();
                        }
                        GUILayout.EndVertical();
                        GUILayout.BeginVertical("box");
                        {
                            GUILayout.BeginHorizontal();
                            EditorGUILayout.PropertyField(MediaEncodingPassProp, new GUIContent("Media Encoding Pass"));
                            GUILayout.EndHorizontal();
                        }
                        GUILayout.EndVertical();
                        GUILayout.BeginVertical("box");
                        {
                            GUILayout.BeginHorizontal();
                            EditorGUILayout.PropertyField(MediaThreadCountProp, new GUIContent("Media Thread Count"));
                            GUILayout.EndHorizontal();
                        }
                        GUILayout.EndVertical();
                    }

                    GUILayout.BeginVertical("box");
                    {
                        GUILayout.BeginHorizontal();
                        EditorGUILayout.PropertyField(GZipModeProp, new GUIContent("GZip Mode", $@"Reduce network traffic by GZip
-None: Not Apply GZip
-LowLatency: Apply GZip in current Thread(Sync)
-Balance: Apply GZip in current Thread(Async)
-HighPerformance: Apply GZip in other Thread(Async)"));

                        GUILayout.EndHorizontal();
                    }
                    GUILayout.EndVertical();
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(2);
            GUILayout.BeginVertical("box");
            {
                if (!FMPCEncoder.EditorShowNetworking || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Networking")) FMPCEncoder.EditorShowNetworking = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Networking")) FMPCEncoder.EditorShowNetworking = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                    GUILayout.BeginVertical("box");
                    {
                        GUILayout.BeginHorizontal();
                        EditorGUILayout.PropertyField(ignoreSimilarTextureProp, new GUIContent("Ignore Similar Texture"));
                        GUILayout.EndHorizontal();

                        if (FMPCEncoder.ignoreSimilarTexture)
                        { 
                            GUILayout.BeginHorizontal();
                            EditorGUILayout.PropertyField(similarByteSizeThresholdProp, new GUIContent("Similar Byte Size Threshold"));
                            GUILayout.EndHorizontal();
                        }
                    }
                    GUILayout.EndVertical();
                }
            }
            GUILayout.EndVertical();

            GUILayout.BeginVertical("box");
            {
                if (!FMPCEncoder.EditorShowEncoded || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Encoded")) FMPCEncoder.EditorShowEncoded = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Encoded")) FMPCEncoder.EditorShowEncoded = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();

                    GUILayout.BeginVertical("box");
                    {
                        GUILayout.BeginHorizontal();
                        EditorGUILayout.PropertyField(OutputFormatProp, new GUIContent("Output Format"));
                        GUILayout.EndHorizontal();

                        if (_outputFormat.Contains("VPX"))
                        {
                            GUILayout.BeginHorizontal();
                            EditorGUILayout.PropertyField(VPXVersionProp, new GUIContent("Version"));
                            GUILayout.EndHorizontal();
                        }

                        if (_outputFormat.Contains("FM") || _outputFormat.Contains("MJPEG"))
                        {
                            GUILayout.BeginHorizontal();
                            EditorGUILayout.PropertyField(OutputAsChunksProp, new GUIContent("Output As Chunks", "Split the data into small chunks, and recommended for UDP stream"));
                            GUILayout.EndHorizontal();
                            if (FMPCEncoder.OutputAsChunks)
                            {
                                GUILayout.BeginHorizontal();
                                EditorGUILayout.PropertyField(OutputChunkSizeProp, new GUIContent("Output Chunk Size"));
                                GUILayout.EndHorizontal();
                            }
                        }
                    }
                    GUILayout.EndVertical();

                    GUILayout.BeginVertical("box");
                    {
                        GUILayout.BeginHorizontal();
                        if (_outputFormat.Contains("FM"))
                        {
                            EditorGUILayout.PropertyField(OnDataByteReadyEventProp, new GUIContent("OnDataByteReadyEvent"));
                        }
                        GUILayout.EndHorizontal();
                    }
                    GUILayout.EndVertical();
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(10);
            GUILayout.BeginVertical("box");
            {
                if (!FMPCEncoder.EditorShowPairing || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Pair Encoder & Decoder ")) FMPCEncoder.EditorShowPairing = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Pair Encoder & Decoder ")) FMPCEncoder.EditorShowPairing = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                    GUILayout.BeginVertical("box");
                    {
                        GUILayout.BeginHorizontal();
                        EditorGUILayout.PropertyField(labelProp, new GUIContent("label"));
                        GUILayout.EndHorizontal();

                        GUILayout.BeginHorizontal();
                        EditorGUILayout.PropertyField(dataLengthProp, new GUIContent("Encoded Size(byte)"));
                        GUILayout.EndHorizontal();
                    }
                    GUILayout.EndVertical();
                }
            }
            GUILayout.EndVertical();

            serializedObject.ApplyModifiedProperties();
        }
    }
}