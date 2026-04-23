using DG.Tweening;
using System.Linq;
using UnityEngine;

namespace TechDemo.EletricPanel
{
    public class PanelInteractableComponent_Button : PanelInteractableComponent
    {
        private ComponentHolder_Button componentHolder;
        private PanelInteractableComponent_Button closestButton;
        private OriginalComponent correctButton;

        public override void LinkToOriginal(OriginalComponent originalT)
        {
            base.LinkToOriginal(originalT);
            correctButton = originalT;

            componentHolder = originalT.transform.GetComponentInParent<ComponentHolder_Button>(includeInactive: true);
            if (componentHolder != null)
            {
                componentHolder.AddAs(this);
            }
        }

        public override void OnInteract(Transform pointer)
        {
            base.OnInteract(pointer);

            if (closestButton == null)
                return;

            componentHolder.RemoveLinkedSlot(closestButton.staticCloneObj.transform);
        }

        public override void UpdatePosition(Transform pointer)
        {
            if (sequence != null && sequence.IsActive() && sequence.IsPlaying())
                return;

            transform.SetPositionAndRotation(DesiredPos(pointer), staticCloneObj.transform.rotation);

            bool isCloseFromAnyButtonSlot = IsCloseFromAnyButtonSlot(out PanelInteractableComponent_Button currentClosestSlot);
            if (isCloseFromAnyButtonSlot)
            {
                if (closestButton != null && closestButton != currentClosestSlot)
                {
                    closestButton.staticCloneObj.SetOutline(false);
                }

                closestButton = currentClosestSlot;

                //staticCloneObj.transform.position = closestButton.staticCloneObj.transform.position;

                var isCorrectConnection = IsCorrectConnection();
                currentClosestSlot.staticCloneObj.SetOutline(true,
                    ActivitySpawnerController_EletricPanel.CurrentActivityMode == ActivityMode.Practice ? (isCorrectConnection ? Color.green : Color.red) : Color.yellow);
            }
            else if (closestButton != null)
            {
                //staticCloneObj.transform.localPosition = correctLocalPosition;
                closestButton.staticCloneObj.SetOutline(false);

                closestButton = null;
            }
        }

        public override void OnRelease()
        {
            if (closestButton != null && CanInteract)
            {
                IsCorrect = IsCorrectConnection();

                LinkToTransform(closestButton.staticCloneObj.transform);
                componentHolder.AddLinkedSlot(closestButton.staticCloneObj.transform);
            }
            else
            {
                ReturnToDefaultPosition();
            }
        }

        private bool IsCorrectConnection()
        {
            if (closestButton == null)
                return false;

            if (componentHolder.AnyPosition)
                return true;
            else
            {
                if (staticCloneObj.repeatedComponent)
                {
                    if (staticCloneObj.name.Equals(closestButton.staticCloneObj.name))
                        return true;
                }
            }


            return closestButton.staticCloneObj.transform == correctButton.transform;
        }

        private bool IsCloseFromAnyButtonSlot(out PanelInteractableComponent_Button button)
        {
            button = null;
            if (!CanInteract || componentHolder == null)
            {
                Debug.LogError("COMPONENT HOLDER IS NULL");
                return false;
            }

            staticCloneObj.transform.localPosition = correctLocalPosition;
            var sortedButtons = componentHolder.buttonComponents.OrderBy(btn => Vector3.Distance(transform.position, btn.staticCloneObj.transform.position)).ToList();

            foreach (PanelInteractableComponent_Button btn in sortedButtons)
            {
                if (componentHolder.SlotIsAlreadyLinked(btn.staticCloneObj.transform))
                {
                    continue;
                }

                var isInRange = Vector3.Distance(transform.position, btn.staticCloneObj.transform.position) <= Config.detectionRange;

                if (!isInRange)
                    continue;

                button = btn;
                return true;
            }

            return false;
        }
    }
}