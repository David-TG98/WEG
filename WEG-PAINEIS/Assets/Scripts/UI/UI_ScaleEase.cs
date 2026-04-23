using UnityEngine;
using DG.Tweening;

public class UI_ScaleEase : MonoBehaviour
{
    private RectTransform rect;
    private Vector3 defaultSize;
    private Tween tween;

    [SerializeField] private float duration;
    [SerializeField] private Vector3 mag;

    [SerializeField] private Ease easeIn;
    [SerializeField] private Ease easeOut;

    private void Start()
    {
        rect = GetComponent<RectTransform>();
        defaultSize = rect.localScale;
    }


    [Button("Scale In")]
    public void ScaleIn()
    {
        tween?.Kill();
        tween = rect.DOScale(mag, duration).SetEase(easeIn);
    }

    [Button("Scale Out")]
    public void ScaleOut()
    {
        tween?.Kill();
        tween = rect.DOScale(defaultSize, duration).SetEase(easeOut);
    }
}