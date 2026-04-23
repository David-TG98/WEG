using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
namespace TechDemo.EletricPanel
{
    public class ActivitySpawnerView : MonoBehaviour
    {
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private Image img_projectIcon;
        [SerializeField] private ActivitySpawnerOptionView activityOptionView;
        [SerializeField] private CanvasGroup canvasGroup;

        public void SetProjectIcon(Sprite projectIcon)
        {
            img_projectIcon.sprite = projectIcon;
        }

        public void InitWithOptions(ActivitySpawnerData.ActivityConjunt[] activities)
        {
            scrollRect.content.DestroyAllChildren();

            foreach (var activity in activities)
            {
                var ac = Instantiate(activityOptionView, scrollRect.content);
                ac.InitAs(activity.activity);
            }
        }

        public void Hide()
        {
            canvasGroup.DOFade(0, .5f);
            canvasGroup.blocksRaycasts = false;
        }

        public void Show()
        {
            canvasGroup.DOFade(1, .5f);
            canvasGroup.blocksRaycasts = true;
        }
    }
}