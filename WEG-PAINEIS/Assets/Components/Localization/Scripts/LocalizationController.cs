using UnityEngine;
using UnityEngine.Events;

namespace Components.Localization
{
	public class LocalizationController : MonoBehaviour
	{
		[SerializeField] private LocalizationBehaviour localizationBehaviour;

		public UnityAction<string> SaveLocalizationLanguage;

		private void Awake()
		{
			if(localizationBehaviour)
				localizationBehaviour.OnSaveLocalizationLanguage += SaveLocalizationLanguageFromBehaviour;
		}

		public void Initialize()
		{
			if (localizationBehaviour)
				localizationBehaviour.Initialize();
		}

		private void SaveLocalizationLanguageFromBehaviour(string language)
		{
			SaveLocalizationLanguage?.Invoke(language);
		}

		private void OnDestroy()
		{
			if (localizationBehaviour)
				localizationBehaviour.OnSaveLocalizationLanguage -= SaveLocalizationLanguageFromBehaviour;
		}
	}
}