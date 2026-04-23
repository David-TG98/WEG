using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class UI_TextTyping : MonoBehaviour
{
    [SerializeField] private int mult = 1;

    private TextMeshProUGUI textMeshPro;
    private IEnumerator routine;
    private string targetText;

    private void Start()
    {
        textMeshPro = GetComponent<TextMeshProUGUI>();
    }

    public void SetTypingText(string text)
    {
        if (text.Equals(targetText))
            return;

        if (routine != null)
        {
            StopCoroutine(routine);
        }

        routine = TypeText(text);
        StartCoroutine(routine);
    }

    public void TypeText()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
        }

        routine = TypeText(textMeshPro.text);
        StartCoroutine(routine);
    }

    private IEnumerator TypeText(string text)
    {
        targetText = text;

        yield return null;

        textMeshPro.text = "";

        int n = 0;
        foreach (char letter in text.ToCharArray())
        {
            textMeshPro.text += letter;
            n++;

            if (n >= mult)
            {
                n = 0;
                yield return null;
            }
        }
    }
}