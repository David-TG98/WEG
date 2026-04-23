using Components.AppManager;
using UnityEngine;

namespace TechDemo.EletricPanel
{
    public class ActivityCanvasController : MonoBehaviour
    {
        [SerializeField] private ActivityCanvasView view;
        [SerializeField] private float maxSizeValue;
        [SerializeField] private float increaseSizeVelocity;

        private SO_Activity currentActivity;
        private int currentSelectedBlueprint;

        private void OnEnable()
        {
            view.Fade(fadeIn: false);

            ActivitySpawnerController_EletricPanel.OnStartActivity += ActivityController_OnStartActivity;
            ActivitySpawnerController_EletricPanel.OnFinishActivity += ActivitySpawnerController_OnFinishActivity;
            ActivityManagerPanelAssembly.OnShowResult += ActivityManagerPanelAssembly_OnShowResult;
        }

        private void OnDisable()
        {
            ActivitySpawnerController_EletricPanel.OnStartActivity -= ActivityController_OnStartActivity;
            ActivitySpawnerController_EletricPanel.OnFinishActivity -= ActivitySpawnerController_OnFinishActivity;
            ActivityManagerPanelAssembly.OnShowResult -= ActivityManagerPanelAssembly_OnShowResult;
        }

        private void ActivityController_OnStartActivity(SO_Activity activity, Transform painel)
        {
            view.Fade(fadeIn: true);

            currentActivity = activity;
            currentSelectedBlueprint = 0;

            view.SetActivityName(activity.id);
            view.SetBlueprintImage(activity.blueprints[currentSelectedBlueprint]);
        }

        private void Update()
        {
            GetForAxis(OVRInput.Axis2D.PrimaryThumbstick);
            GetForAxis(OVRInput.Axis2D.SecondaryThumbstick);

            void GetForAxis(OVRInput.Axis2D axis2D)
            {
                Vector2 thumbstickValue = OVRInput.Get(axis2D, OVRInput.Controller.LTouch);

                if (thumbstickValue == Vector2.zero)
                    return;

                Vector2 curSize = view.CurrentBlueprintSize;
                Vector2 desiredSize = curSize + (increaseSizeVelocity * thumbstickValue.y * Time.deltaTime * Vector2.one);

                if (desiredSize.x >= maxSizeValue)
                    desiredSize = Vector2.one * maxSizeValue;
                else if (desiredSize.x <= 1)
                    desiredSize = Vector2.one;

                view.IncreaseBlueprintSize(desiredSize);
            }
        }

        public void ChangeBlueprint(bool next)
        {
            if (!currentActivity)
                return;

            currentSelectedBlueprint += next ? 1 : -1;

            if (currentSelectedBlueprint < 0)
                currentSelectedBlueprint = currentActivity.blueprints.Length - 1;
            else if (currentSelectedBlueprint >= currentActivity.blueprints.Length)
                currentSelectedBlueprint = 0;

            view.SetBlueprintImage(currentActivity.blueprints[currentSelectedBlueprint]);
        }

        private void ActivityManagerPanelAssembly_OnShowResult(ActivityManagerPanelAssembly.ComponentsResult components, ActivityManagerPanelAssembly.ComponentsResult cables, float totalTimer)
        {
            view.Fade(fadeIn: false);
        }

        private void ActivitySpawnerController_OnFinishActivity()
        {
            view.Fade(fadeIn: false);
        }
    }
}