using I2.Loc;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CustomMaterialLocalizer : MonoBehaviour
{
    [System.Serializable]
    private struct LanguageMat
    {
        public string language;
        public Material material;
    }

    [SerializeField] private MeshRenderer meshRenderer;
    [SerializeField] private List<LanguageMat> languageMats = new();

    private void OnEnable()
    {
        LocalizationManager.OnLocalizeEvent += LocalizationManager_OnLocalizeEvent;
        LocalizationManager_OnLocalizeEvent();
    }

    [Button("GET ALL NAMES")]
    private void GetAllNames()
    {
        foreach (var item in LocalizationManager.GetAllLanguages())
        {
            languageMats.Add(new LanguageMat()
            {
                language = item
            });
        }
    }


    private void LocalizationManager_OnLocalizeEvent()
    {
        foreach (LanguageMat item in languageMats)
        {
            if(item.language == LocalizationManager.CurrentLanguage)
            {
                meshRenderer.material = item.material;
                break;
            }
        }
    }

    private void OnDisable()
    {
        LocalizationManager.OnLocalizeEvent -= LocalizationManager_OnLocalizeEvent;
    }
}