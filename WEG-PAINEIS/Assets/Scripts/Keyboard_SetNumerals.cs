using Oculus.Interaction;
using UnityEngine;
using TMPro;
using System;

public class Keyboard_SetNumerals : MonoBehaviour
{
    [SerializeField] private GameObject numeralsHolder;
    [SerializeField] private TextMeshProUGUI outputText;
    public event Action<string> OnOutputtextChange = delegate { };

    private void Start()
    {
        SetNumeralsCallback();
        ClearOutputText();
    }


    [ContextMenu("SetNumerals")]
    private void SetNumerals()
    {
        var buttons = numeralsHolder.GetComponentsInChildren<TextMeshProUGUI>();
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].text = (i + 1).ToString();
        }
    }

    private void SetNumeralsCallback()
    {
        var buttons = numeralsHolder.GetComponentsInChildren<InteractableUnityEventWrapper>();
        for (int i = 0; i < buttons.Length; i++)
        {
            string text = buttons[i].GetComponentInChildren<TextMeshProUGUI>().text;
            buttons[i].WhenHover.AddListener(() => { SetText(outputText.text + text); });
        }
    }

    public void ClearOutputText() => SetText(string.Empty);
    public void BackspaceOutputText()
    {
        int textLenght = outputText.text.Length;

        if (textLenght <= 0)
            return;

        SetText(outputText.text.Remove(textLenght - 1));
    }

    private void SetText(string result)
    {
        outputText.text = result;
        OnOutputtextChange?.Invoke(result);
    }
}