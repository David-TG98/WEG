using Components.AppManager;
using UnityEngine;
namespace TechDemo.EletricPanel
{
    public class ValidationResultController : MonoBehaviour
    {
        [SerializeField] private ValidationResultView view;

        private void Awake()
        {
            ActivityManagerPanelAssembly.OnShowResult += ShowValidationResult;
            ActivitySpawnerController_EletricPanel.OnStartActivity += ActivitySpawnerController_OnStartActivity;

            view.SetView(false);
        }

        private void ActivitySpawnerController_OnStartActivity(SO_Activity arg1, Transform arg2)
        {
            view.SetView(false);
        }

        private void OnDestroy()
        {
            ActivityManagerPanelAssembly.OnShowResult -= ShowValidationResult;
            ActivitySpawnerController_EletricPanel.OnStartActivity -= ActivitySpawnerController_OnStartActivity;
        }

        private void ShowValidationResult(ActivityManagerPanelAssembly.ComponentsResult components, ActivityManagerPanelAssembly.ComponentsResult cables, float time)
        {
            view.SetView(true);
            view.InitWitData(components, cables, time);
        }
    }
}