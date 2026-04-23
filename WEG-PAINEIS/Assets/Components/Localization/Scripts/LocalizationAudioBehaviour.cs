using I2.Loc;
using System;
using UnityEngine;
using WebSocketSharp;

namespace Components.Localization
{
	[RequireComponent(typeof(Localize))]
	[RequireComponent(typeof(AudioSource))]
	public class LocalizationAudioBehaviour : MonoBehaviour
	{
		private Localize localize;
		private AudioSource _audioSource;
		public AudioSource AudioSource
		{
			get => _audioSource;
		}
		[SerializeField] private bool playOnAwake;
		[SerializeField]
		private bool showDebug;

		private void Awake()
		{
			localize = GetComponent<Localize>();
			_audioSource = GetComponent<AudioSource>();
		}

		private void Start()
		{
			if (playOnAwake)
				Play();
		}

		public void OnLocalize()
		{
			try
			{
				TermData loc = I2.Loc.LocalizationManager.GetTermData(localize.Term);
				if (loc.Languages[I2.Loc.LocalizationManager.GetAllLanguages().IndexOf(I2.Loc.LocalizationManager.CurrentLanguage)].IsNullOrEmpty())
					_audioSource.Stop();
				else
					_audioSource.Play();
			}
			catch (Exception e)
			{
				if (showDebug)
					Debug.Log(e.Message);
			}
		}

		public void Play()
		{
			TermData loc = I2.Loc.LocalizationManager.GetTermData(localize.Term);
			if (!loc.Languages[I2.Loc.LocalizationManager.GetAllLanguages().IndexOf(I2.Loc.LocalizationManager.CurrentLanguage)].IsNullOrEmpty())
				_audioSource.Play();
		}
	}
}