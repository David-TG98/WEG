using DG.Tweening;
using I2.Loc;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ActivityCanvasView : MonoBehaviour
{
    [SerializeField] private Image blueprintImage;
    [SerializeField] private RectTransform blueprintRect;
    [SerializeField] private TextMeshProUGUI txt_activityName;
    [SerializeField] private CanvasGroup canvasGroup;

    public void SetBlueprintImage(Sprite blueprint)
    {
        blueprintImage.sprite = blueprint;
        blueprintRect.localScale = Vector3.one;
    }

    public Vector2 CurrentBlueprintSize => blueprintRect.localScale;

    public void IncreaseBlueprintSize(Vector2 size)
    {
        blueprintRect.localScale = size;
    }

    public void SetActivityName(int id)
    {
        var translation = LocalizationManager.GetTranslation("Project");
        txt_activityName.SetText($"{translation} {id}");
    }

    public void Fade(bool fadeIn)
    {
        if (fadeIn)
            canvasGroup.DOFade(1, 1);
        else
            canvasGroup.alpha = 0;
    }
}