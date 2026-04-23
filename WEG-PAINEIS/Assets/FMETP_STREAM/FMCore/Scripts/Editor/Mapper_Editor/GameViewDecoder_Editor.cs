using System;
using UnityEngine;
using UnityEditor;
using FMSolution.Editor;
using FMSolution.FMMedia;

namespace FMSolution.FMETP
{
    [CustomEditor(typeof(GameViewDecoder))]
    [CanEditMultipleObjects]
    public class GameViewDecoder_Editor : UnityEditor.Editor
    {
        private GameViewDecoder GVDecoder;

        SerializedProperty ShowLogProp;

        SerializedProperty MediaThreadCountProp;
        SerializedProperty AsyncModeProp;
        SerializedProperty TryHardwareAccelerationProp;
        SerializedProperty GZipModeProp;
        SerializedProperty DecoderDelayProp;

        SerializedProperty MonoProp;
        SerializedProperty DeNoiseProp;
        SerializedProperty SharpenProp;
        SerializedProperty DitherProp;
        SerializedProperty DitherTimeScaleProp;

        SerializedProperty DecodedFilterModeProp;
        SerializedProperty DecodedWrapModeProp;

        SerializedProperty OnReceivedTextureEventProp;
        SerializedProperty OnReceivedDesktopFrameRectEventProp;

        SerializedProperty PreviewTypeProp;
        SerializedProperty PreviewRawImageProp;
        SerializedProperty PreviewMeshRendererProp;

        SerializedProperty labelProp;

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

        private void OnEnable()
        {
            ShowLogProp = serializedObject.FindProperty("ShowLog");
            MediaThreadCountProp = serializedObject.FindProperty("MediaThreadCount");
            AsyncModeProp = serializedObject.FindProperty("AsyncMode");
            TryHardwareAccelerationProp = serializedObject.FindProperty("TryHardwareAcceleration");

            GZipModeProp = serializedObject.FindProperty("GZipMode");
            DecoderDelayProp = serializedObject.FindProperty("DecoderDelay");

            MonoProp = serializedObject.FindProperty("Mono");
            DeNoiseProp = serializedObject.FindProperty("DeNoise");
            SharpenProp = serializedObject.FindProperty("Sharpen");
            DitherProp = serializedObject.FindProperty("Dither");
            DitherTimeScaleProp = serializedObject.FindProperty("DitherTimeScale");

            DecodedFilterModeProp = serializedObject.FindProperty("DecodedFilterMode");
            DecodedWrapModeProp = serializedObject.FindProperty("DecodedWrapMode");

            OnReceivedTextureEventProp = serializedObject.FindProperty("OnReceivedTextureEvent");
            OnReceivedDesktopFrameRectEventProp = serializedObject.FindProperty("OnReceivedDesktopFrameRectEvent");

            PreviewTypeProp = serializedObject.FindProperty("PreviewType");
            PreviewRawImageProp = serializedObject.FindProperty("PreviewRawImage");
            PreviewMeshRendererProp = serializedObject.FindProperty("PreviewMeshRenderer");

            labelProp = serializedObject.FindProperty("label");
        }

        private bool drawSuccess = false;
        public override void OnInspectorGUI()
        {
            if (GVDecoder == null) GVDecoder = (GameViewDecoder)target;

            serializedObject.Update();

            GUILayout.Space(2);
            GUILayout.BeginVertical("box");
            {
                drawSuccess = FMCoreEditor.DrawHeader("\nFMETP STREAM 6\n");
                if (!GVDecoder.EditorShowSettings || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Settings")) GVDecoder.EditorShowSettings = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Settings")) GVDecoder.EditorShowSettings = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(AsyncModeProp);
                        GUI_HorizontalLayout(TryHardwareAccelerationProp);
                        GUI_HorizontalLayout(MediaThreadCountProp);
                        GUI_HorizontalLayout(GZipModeProp, "GZip Mode", "Decode Gzip when needed\n -LowLatency: Apply GZip in current Thread(Sync)\n -Balance: Apply GZip in current Thread(Async)\n -HighPerformance: Apply GZip in other Thread(Async)");
                    }
                    GUILayout.EndVertical();
                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(DecoderDelayProp, "Delay Decode (sec)");
                    }
                    GUILayout.EndVertical();
                }
            }
            GUILayout.EndVertical();

            GUILayout.BeginVertical("box");
            {
                if (!GVDecoder.EditorShowDecoded || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Decoded")) GVDecoder.EditorShowDecoded = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Decoded")) GVDecoder.EditorShowDecoded = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();

                    GUILayout.BeginVertical("box");
                    {
                        GUILayout.BeginVertical("box");
                        {
                            GUI_HorizontalLayout(DecodedFilterModeProp, "Filter Mode");
                            GUI_HorizontalLayout(DecodedWrapModeProp, "Wrap Mode");
                        }
                        GUILayout.EndVertical();

                        GUILayout.BeginVertical("box");
                        {
                            GUI_HorizontalLayout(MonoProp);
                            GUI_HorizontalLayout(DeNoiseProp);
                            GUI_HorizontalLayout(SharpenProp);
                            GUI_HorizontalLayout(DitherProp);
                            GUI_HorizontalLayout(DitherTimeScaleProp);
                        }
                        GUILayout.EndVertical();
                    }
                    GUILayout.EndVertical();

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(OnReceivedTextureEventProp);
                    }
                    GUILayout.EndVertical();
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(2);
            GUILayout.BeginVertical("box");
            {
                string _previewTab = "";
                if (GVDecoder.GetReceivedTexture() != null)
                {
                    _previewTab = " ( " + GVDecoder.GetReceivedTexture().width + " x " + GVDecoder.GetReceivedTexture().height + " ) ";
                }

                if (!GVDecoder.EditorShowPreview || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button($@"+ Preview {_previewTab}")) GVDecoder.EditorShowPreview = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button($@"- Preview {_previewTab}")) GVDecoder.EditorShowPreview = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();

                    GUILayout.BeginVertical("box");
                    {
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
                            if (GVDecoder.GetReceivedTexture() != null) GUI.DrawTexture(r, GVDecoder.GetReceivedTexture(), ScaleMode.ScaleToFit);
                        }
                        GUILayout.EndVertical();

                    }
                    GUILayout.EndVertical();

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(PreviewTypeProp, "Preview Type");
                        switch (GVDecoder.PreviewType)
                        {
                            case FMMediaFramePreviewType.None: break;
                            case FMMediaFramePreviewType.RawImage: GUI_HorizontalLayout(PreviewRawImageProp, "- RawImage"); break;
                            case FMMediaFramePreviewType.MeshRenderer: GUI_HorizontalLayout(PreviewMeshRendererProp, "- MeshRenderer"); break;
                        }
                    }
                    GUILayout.EndVertical();
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(2);
            GUILayout.BeginVertical("box");
            {
                if (!GVDecoder.EditorShowDesktopFrameInfo || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Remote Desktop (info)")) GVDecoder.EditorShowDesktopFrameInfo = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Remote Desktop (info)")) GVDecoder.EditorShowDesktopFrameInfo = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();

                    GUILayout.BeginVertical("box");
                    {
                        if (GVDecoder.IsDesktopFrame)
                        {
                            {
                                GUILayout.BeginHorizontal();
                                GUIStyle style = new GUIStyle();
                                style.normal.textColor = Color.green;
                                GUILayout.Label("= Remote Desktop Frame: Yes", style);
                                GUILayout.EndHorizontal();
                            }

                            {
                                GUILayout.BeginHorizontal();
                                GUIStyle style = new GUIStyle();
                                style.normal.textColor = Color.white;
                                GUILayout.Label("= Offset (" + GVDecoder.GetFMDesktopFrameRect.x + ", " + GVDecoder.GetFMDesktopFrameRect.y + ") Resolution (" + GVDecoder.GetFMDesktopFrameRect.width + ", " + GVDecoder.GetFMDesktopFrameRect.height + ")", style);
                                GUILayout.EndHorizontal();
                            }
                        }
                        else
                        {
                            {
                                GUILayout.BeginHorizontal();
                                GUIStyle style = new GUIStyle();
                                style.normal.textColor = Color.red;
                                GUILayout.Label("= Remote Desktop Frame: Unknown / Not Detected", style);
                                GUILayout.EndHorizontal();
                            }

                            {
                                GUILayout.BeginHorizontal();
                                GUIStyle style = new GUIStyle();
                                style.normal.textColor = Color.grey;
                                GUILayout.Label("= Offset (" + GVDecoder.GetFMDesktopFrameRect.x + ", " + GVDecoder.GetFMDesktopFrameRect.y + ") Resolution (" + GVDecoder.GetFMDesktopFrameRect.width + ", " + GVDecoder.GetFMDesktopFrameRect.height + ")", style);
                                GUILayout.EndHorizontal();
                            }
                        }

                        {
                            GUILayout.BeginHorizontal();
                            GUIStyle style = new GUIStyle();
                            style.normal.textColor = Color.yellow;
                            GUILayout.Label("* Will be invoked when the Remote Desktop Frame is detected", style);
                            GUILayout.EndHorizontal();
                        }
                    }
                    GUILayout.EndVertical();

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(OnReceivedDesktopFrameRectEventProp);
                    }
                    GUILayout.EndVertical();
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(2);
            GUILayout.BeginVertical("box");
            {
                if (!GVDecoder.EditorShowPairing  || !drawSuccess)
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("+ Pair Encoder & Decoder")) GVDecoder.EditorShowPairing = true;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUI.skin.button.alignment = TextAnchor.MiddleLeft;
                    if (GUILayout.Button("- Pair Encoder & Decoder")) GVDecoder.EditorShowPairing = false;
                    GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                    GUILayout.EndHorizontal();

                    GUILayout.BeginVertical("box");
                    {
                        GUI_HorizontalLayout(labelProp);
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