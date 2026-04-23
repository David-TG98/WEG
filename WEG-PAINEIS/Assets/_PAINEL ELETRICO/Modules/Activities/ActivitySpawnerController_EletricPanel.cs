using Components.AppManager;
using System;
using UnityEngine;
using UnityEngine.Events;

namespace TechDemo.EletricPanel
{
    public class ActivitySpawnerController_EletricPanel : MonoBehaviour
    {
        [SerializeField] private ActivitySpawnerView view;
        [SerializeField] private ActivitySpawnerData data;
        [SerializeField] private UnityEvent onStartActivity;

        public static SO_Activity CurrentActivity;
        public static event Action<SO_Activity, Transform> OnStartActivity = delegate { };
        public static event Action OnFinishActivity = delegate { };
        public static ActivityMode CurrentActivityMode;
        private GameObject currentPanel;

        private void OnEnable()
        {
            if (SO_ProjectConfig.I.offlineBuild == false)
            {
                //gameObject.SetActive(false);
                GetComponent<Canvas>().enabled = false;
                return;
            }

            ActivitySpawnerOptionView.OnSelectActivity += ActivitySpawnerOptionView_OnSelectActivity;
            ActivityManagerPanelAssembly.OnShowResult += ActivityManagerPanelAssembly_OnShowResult;

            view.InitWithOptions(data.ActivityConjuntData);
        }

        private void OnDisable()
        {
            ActivitySpawnerOptionView.OnSelectActivity -= ActivitySpawnerOptionView_OnSelectActivity;
            ActivityManagerPanelAssembly.OnShowResult -= ActivityManagerPanelAssembly_OnShowResult;
        }

        private void ActivitySpawnerOptionView_OnSelectActivity(SO_Activity ctx)
        {
            CurrentActivity = ctx;
        }

        private void DisableAllActivities()
        {
            if (currentPanel != null)
            {
                currentPanel.SetActive(false);
            }
        }

        //Button callbacks
        [Button("Init")]
        public void InitActivity()
        {
            DisableAllActivities();

            for (int i = 0; i < data.ActivityConjuntData.Length; i++)
            {
                if (data.ActivityConjuntData[i].activity.id != CurrentActivity.id)
                    continue;

                currentPanel = data.ActivityConjuntData[i].activityObj;
                currentPanel.SetActive(true);

                OnStartActivity?.Invoke(CurrentActivity, currentPanel.transform);
                break;
            }

            onStartActivity?.Invoke();
            view.SetProjectIcon(CurrentActivity.projectIcon);
            view.Hide();

            var env = currentPanel.GetComponent<CableHolderUtility>().enviroment;
            data.Obj_pallet.SetActive(env == CableHolderUtility.Enviroment.pallet);
            //data.Obj_workbench.SetActive(env == CableHolderUtility.Enviroment.workbench);
        }

        [Button("Finish")]
        public void FinishActivity()
        {
            view.Show();
            OnFinishActivity?.Invoke();
        }

        public void SetMode(int mode)
        {
            CurrentActivityMode = (ActivityMode)mode;
        }

        private void ActivityManagerPanelAssembly_OnShowResult(ActivityManagerPanelAssembly.ComponentsResult components, ActivityManagerPanelAssembly.ComponentsResult cables, float totalTimer)
        {
            view.Show();
        }
    }
    public enum ActivityMode
    {
        Practice = 0,
        Exam = 1
    }
}