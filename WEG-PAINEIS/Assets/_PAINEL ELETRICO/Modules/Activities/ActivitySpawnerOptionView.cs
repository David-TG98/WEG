using I2.Loc;
using System;
using TMPro;
using UnityEngine;

public class ActivitySpawnerOptionView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI txt_activityName;
    [SerializeField] private GameObject selectionBackground;

    public static event Action<SO_Activity> OnSelectActivity = delegate { };
    private static ActivitySpawnerOptionView CurrentSelectedOptionView;
    private SO_Activity viewedActivity;

    public void InitAs(SO_Activity activity)
    {
        var translation = LocalizationManager.GetTranslation("Project");
        txt_activityName.SetText($"{translation} {activity.id}");
        viewedActivity = activity;
        gameObject.name = $"{activity.id}";

        if (CurrentSelectedOptionView == null)
        {
            OnSelectOption();
        }
    }

    public void OnSelectOption()
    {
        if (CurrentSelectedOptionView == this)
            return;

        if (CurrentSelectedOptionView != null)
        {
            CurrentSelectedOptionView.OnSelect(false);
        }

        CurrentSelectedOptionView = this;
        CurrentSelectedOptionView.OnSelect(true);
        OnSelectActivity?.Invoke(viewedActivity);
    }

    private void OnSelect(bool isSelected)
    {
        selectionBackground.SetActive(isSelected);
    }
}