using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;

public class UIFeedback_TXTColorHightlight : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Color hightlightColor = Color.yellow;
    private Color defaultColor;
    private TextMeshProUGUI txt;

    private void Start()
    {
        txt = GetComponentInChildren<TextMeshProUGUI>();
        defaultColor = txt.color;
    }

    void IPointerEnterHandler.OnPointerEnter(PointerEventData eventData)
    {
        txt.color = hightlightColor;
    }

    void IPointerExitHandler.OnPointerExit(PointerEventData eventData)
    {
        txt.color = defaultColor;
    }
}