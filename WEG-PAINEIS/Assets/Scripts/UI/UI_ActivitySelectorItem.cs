using DG.Tweening;
using I2.Loc;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UI_ActivitySelectorItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Components")]
    [SerializeField] private Localize descriptionText;
    [SerializeField] private RectTransform cover;
    [SerializeField] private Image back;
    [SerializeField] private Color defaultColor;
    [SerializeField] private Color onHoverColor;
    [SerializeField] private float maxSize;
    [SerializeField] private float duration;
    [SerializeField] private Ease ease;

    [Space(5)]
    [SerializeField] private float returnDuration;
    [SerializeField] private Ease returnEase;

    [Header("Variables")]
    [SerializeField, TextArea(2, 2)] private string _keyDescription;

    private Vector3 defaultSize;
    private Tween colorTween;
    private Tween sizeTween;

    private void Start()
    {
        defaultSize = cover.localScale;
    }

    public void OnEnter()
    {
        colorTween?.Kill();
        colorTween = back.DOColor(onHoverColor, .5f);

        sizeTween?.Kill();
        sizeTween = cover.DOScale(Vector3.one * maxSize, duration).SetEase(ease);

        descriptionText.SetTerm(_keyDescription);
        descriptionText.OnLocalize();
        descriptionText.enabled = true;
        descriptionText.GetComponent<UI_TextTyping>().TypeText();
    }

    public void OnExit()
    {
        colorTween?.Kill();
        colorTween = back.DOColor(defaultColor, .5f);

        sizeTween?.Kill();
        sizeTween = cover.DOScale(defaultSize, returnDuration).SetEase(returnEase);
    }

    void IPointerEnterHandler.OnPointerEnter(PointerEventData eventData)
    {
        OnEnter();
    }

    void IPointerExitHandler.OnPointerExit(PointerEventData eventData)
    {
        OnExit();
    }
}