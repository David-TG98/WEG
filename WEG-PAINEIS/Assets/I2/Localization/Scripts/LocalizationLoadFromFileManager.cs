using System;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;

namespace I2.Loc
{
	public class LocalizationLoadFromFileManager : MonoBehaviour
	{
		[SerializeField] private string _fileName;
		[SerializeField] private LanguageSourceAsset _languageSource;
		[SerializeField] private string _encoding;
		[SerializeField] private TextMeshProUGUI _output;
		[SerializeField] private bool _loadOnWakeUp;

		private void Awake()
		{
			if (_loadOnWakeUp)
				ReadCSVFile();
		}

		public void ReadCSVFile()
		{
			string path = Path.Combine(Application.persistentDataPath, _fileName);
			try
			{
				_output.text = "Trying to read file";
				Encoding encoding = Encoding.GetEncoding(_encoding);
				_output.text = "Done encoding";
				string cvsString = LocalizationReader.ReadCSVfile(path, encoding);
				_output.text = "Done reading";
				string error = _languageSource.mSource.Import_CSV(string.Empty, cvsString, eSpreadsheetUpdateMode.Replace, ';');
				_output.text = "Done importing";
				if (!string.IsNullOrEmpty(error))
					_output.text = error;
				else
				{
					_output.text = "Done!";
					LocalizationManager.LocalizeAll();
				}
			}
			catch (Exception e)
			{
				_output.text = e.Message;
			}
		}
	}
}