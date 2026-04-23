using I2.Loc;
using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Components.Localization
{
	public class LocalizationManager : MonoBehaviour
	{
		[Header("Controller")]
		[SerializeField] private LocalizationController localizationController;
		[Header("Player Prefs")]
		[SerializeField] private string localizationKey = "Localization";
		[Header("Localization parameters file")]
		[SerializeField] private string fileName;
		[SerializeField] private LanguageSourceAsset languageSource;
		[SerializeField] private string encodingString;
		[Header("Debug")]
		[SerializeField] private bool showLog;

		private void Awake()
		{
			if (localizationController != null)
				localizationController.SaveLocalizationLanguage += SaveLocalizationLanguage;
			LoadLocalizationParametersFromFile();
			if (localizationController != null)
				localizationController.Initialize();
		}

		public bool LoadLocalizationParametersFromFile()
		{
			string path = Path.Combine(Application.persistentDataPath, fileName);
			try
			{
				Encoding encoding = Encoding.GetEncoding(encodingString);
				string cvsString = LocalizationReader.ReadCSVfile(path, encoding);
				string error = languageSource.mSource.Import_CSV(string.Empty, cvsString, eSpreadsheetUpdateMode.Replace, ';');
				if (!string.IsNullOrEmpty(error))
				{
					if (showLog)
						Debug.Log(error);
					return false;
				}
				I2.Loc.LocalizationManager.LocalizeAll();
				return true;
			}
			catch (Exception e)
			{
				if (showLog)
					Debug.Log(e.Message);
			}
			return false;
		}

		public void SaveLocalizationLanguage(string language)
		{
			PlayerPrefs.SetString(localizationKey, language);
			PlayerPrefs.Save();
		}

		private void OnDestroy()
		{
			if (localizationController != null)
				localizationController.SaveLocalizationLanguage -= SaveLocalizationLanguage;
		}
	}
}