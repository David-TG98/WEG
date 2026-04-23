using Components.AppManager;
using UnityEngine.UI;
using UnityEngine;
using TMPro;

public class ValidationResultView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI txt_time;
    [SerializeField] private TextMeshProUGUI txt_generalAccuracy;
    [SerializeField] private Image img_generalFill;
    [SerializeField] private CanvasGroup canvasGroup;

    [SerializeField] private InfoDataConjunt dataConjunt_components;
    [SerializeField] private InfoDataConjunt dataConjunt_cables;

    [System.Serializable]
    private struct InfoDataConjunt
    {
        [SerializeField] private Image img_fill;
        [SerializeField] private TextMeshProUGUI txt_perc;
        [SerializeField] private TextMeshProUGUI[] txt_wrongComponents;

        public float SetValues(ActivityManagerPanelAssembly.ComponentsResult result)
        {
            float diff = (float)result.incorrectComps.Count / (float)result.totalComp;
            img_fill.fillAmount = 1f - diff;
            txt_perc.SetText($"{(100 - diff * 100):0}%");

            for (int i = 0; i < txt_wrongComponents.Length; i++)
            {
                txt_wrongComponents[i].SetText(i < result.incorrectComps.Count ? result.incorrectComps[i] : string.Empty);
            }

            return diff;
        }
    }

    public void InitWitData(ActivityManagerPanelAssembly.ComponentsResult components, ActivityManagerPanelAssembly.ComponentsResult cables, float time)
    {
        float diffComps = dataConjunt_components.SetValues(components);
        float diffCables = dataConjunt_cables.SetValues(cables);
        float totalDiff = (diffComps + diffCables) / 2;

        img_generalFill.fillAmount = 1f - totalDiff;
        txt_generalAccuracy.SetText($"{(100 - totalDiff * 100):0}%");
        txt_time.SetText(time.ToString());
    }

    public void SetView(bool view)
    {
        canvasGroup.blocksRaycasts = view;
        canvasGroup.alpha = view ? 1 : 0;
    }
}