using UnityEngine;
using DG.Tweening;

public class UIUtility_FadeCanvasGroup : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    private Tween tween;

    public void FadeIn()
    {
        tween?.Kill();
        tween = canvasGroup.DOFade(1, 1);
    }

    public void FadeOut()
    {
        tween?.Kill();
        tween = canvasGroup.DOFade(0, 1);
    }
}
