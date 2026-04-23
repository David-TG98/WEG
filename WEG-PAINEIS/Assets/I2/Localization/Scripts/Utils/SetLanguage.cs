using Oculus.Interaction;
using UnityEngine;
using UnityEngine.UI;

namespace I2.Loc
{
	[AddComponentMenu("I2/Localization/SetLanguage Button")]
	public class SetLanguage : MonoBehaviour
	{
		public string _Language;

#if UNITY_EDITOR
		public LanguageSource mSource;
#endif

		private Button button;

		private void Awake()
		{
			button = GetComponent<Button>();
			button.onClick.AddListener(ApplyLanguage);
		}

		public void ApplyLanguage()
		{
			if (LocalizationManager.HasLanguage(_Language))
			{
				LocalizationManager.CurrentLanguage = _Language;
			}
		}

		private void OnDestroy()
		{
			button.onClick.RemoveListener(ApplyLanguage);
		}
	}
}