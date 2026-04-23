using I2.Loc;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Components.Localization
{
	public class LocalizationBehaviour : MonoBehaviour
	{
		[Header("Localization Languages buttons")]//
		[SerializeField] private Button setLanguageChineseButton;
		[SerializeField] private Button setLanguageEnglishButton;
		[SerializeField] private Button setLanguagePortugueseButton;
		[SerializeField] private Button setLanguageSpanishButton;
		[SerializeField] private Button setLanguageTamilButton;
		[Header("Debug")]
		[SerializeField] private bool showLog;

		public UnityAction<string> OnSaveLocalizationLanguage;

		private void Awake()
		{
			setLanguageChineseButton.onClick.AddListener(delegate { ChangeLanguageClick(setLanguageChineseButton.GetComponent<SetLanguage>()._Language); });
			setLanguageEnglishButton.onClick.AddListener(delegate { ChangeLanguageClick(setLanguageEnglishButton.GetComponent<SetLanguage>()._Language); });
			setLanguagePortugueseButton.onClick.AddListener(delegate { ChangeLanguageClick(setLanguagePortugueseButton.GetComponent<SetLanguage>()._Language); });
			setLanguageSpanishButton.onClick.AddListener(delegate { ChangeLanguageClick(setLanguageSpanishButton.GetComponent<SetLanguage>()._Language); });
			setLanguageTamilButton.onClick.AddListener(delegate { ChangeLanguageClick(setLanguageTamilButton.GetComponent<SetLanguage>()._Language); });
		}

		public void Initialize()
		{
			EnableDisableButtons();
		}

		private void ChangeLanguageClick(string language)
		{
			if (!I2.Loc.LocalizationManager.HasLanguage(language))
			{
				if (showLog)
					Debug.Log("Language does not exist!");
				return;
			}
			I2.Loc.LocalizationManager.CurrentLanguage = language;
			OnSaveLocalizationLanguage?.Invoke(language);
			EnableDisableButtons();
		}

		private void EnableDisableButtons()
		{
			setLanguageChineseButton.gameObject.SetActive(I2.Loc.LocalizationManager.CurrentLanguage != setLanguageChineseButton.GetComponent<SetLanguage>()._Language);
			setLanguageEnglishButton.gameObject.SetActive(I2.Loc.LocalizationManager.CurrentLanguage != setLanguageEnglishButton.GetComponent<SetLanguage>()._Language);
			setLanguagePortugueseButton.gameObject.SetActive(I2.Loc.LocalizationManager.CurrentLanguage != setLanguagePortugueseButton.GetComponent<SetLanguage>()._Language);
			setLanguageSpanishButton.gameObject.SetActive(I2.Loc.LocalizationManager.CurrentLanguage != setLanguageSpanishButton.GetComponent<SetLanguage>()._Language);
			setLanguageTamilButton.gameObject.SetActive(I2.Loc.LocalizationManager.CurrentLanguage != setLanguageTamilButton.GetComponent<SetLanguage>()._Language);
		}

		private void OnDestroy()
		{
			setLanguageChineseButton.onClick.RemoveListener(delegate { ChangeLanguageClick(setLanguageChineseButton.GetComponent<SetLanguage>()._Language); });
			setLanguageEnglishButton.onClick.RemoveListener(delegate { ChangeLanguageClick(setLanguageEnglishButton.GetComponent<SetLanguage>()._Language); });
			setLanguagePortugueseButton.onClick.RemoveListener(delegate { ChangeLanguageClick(setLanguagePortugueseButton.GetComponent<SetLanguage>()._Language); });
			setLanguageSpanishButton.onClick.RemoveListener(delegate { ChangeLanguageClick(setLanguageSpanishButton.GetComponent<SetLanguage>()._Language); });
			setLanguageTamilButton.onClick.RemoveListener(delegate { ChangeLanguageClick(setLanguageTamilButton.GetComponent<SetLanguage>()._Language); });
		}
	}
}