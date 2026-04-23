using Oculus.Interaction;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class KeyboardOutput : MonoBehaviour
{
	[SerializeField] private UnityEvent<string> OnEnterKeyboard;
	[SerializeField] private TextMeshProUGUI outputValue;
	[SerializeField, Min(0)] private int maxChars;

	[SerializeField, Tooltip("Botões que irão adicionar o próprio valor de texto ao keyboard")]
	private List<Button> selfInsertTextButton;

	private void Start()
	{
		foreach (var item in selfInsertTextButton)
		{
			/*item.GetComponent<InteractableUnityEventWrapper>().WhenHover.AddListener(() =>
			{
				item.GetComponent<UIFeedback_JuiceScale>().Juice();
				if (outputValue.text.Length >= maxChars)
					return;
				outputValue.text += item.GetComponentInChildren<TextMeshProUGUI>().text;
			});*/
			item.onClick.AddListener(() =>
			{
				if (outputValue.text.Length >= maxChars)
					return;

				outputValue.text += item.GetComponentInChildren<TextMeshProUGUI>().text;
			});
		}

		outputValue.text = string.Empty;
	}

	public void Enter()
	{
		OnEnterKeyboard?.Invoke(outputValue.text);
	}

	public void Erase()
	{
		if (string.IsNullOrEmpty(outputValue.text) || outputValue.text.Length <= 0)
		{
			return;
		}

		outputValue.text = outputValue.text[0..^1];
	}
}