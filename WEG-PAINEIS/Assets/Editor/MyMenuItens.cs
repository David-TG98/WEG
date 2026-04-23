using UnityEngine;
using UnityEditor;

public static class MyMenuItens
{
    [MenuItem("Tools/SetLanguage/English")]
    private static void SetLanguageEnglish() => OnSetLanguage("English");


    [MenuItem("Tools/SetLanguage/Spanish")]
    private static void SetLanguageSpanish() => OnSetLanguage("Spanish");


    [MenuItem("Tools/SetLanguage/Tâmil")]
    private static void SetLanguageTâmil() => OnSetLanguage("Tamil");


    [MenuItem("Tools/SetLanguage/Chinese")]
    private static void SetLanguageChinese() => OnSetLanguage("Chinese");


    [MenuItem("Tools/SetLanguage/PT-BR")]
    private static void SetLanguage_PTBR() => OnSetLanguage("Portuguese (Brazil)");

    private static void OnSetLanguage(string language)
    {
        I2.Loc.LocalizationManager.CurrentLanguage = language;
        UnityEditor.SceneView.RepaintAll();
    }
}
