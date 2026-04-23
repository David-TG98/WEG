using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Wire.Soft;

namespace TechDemo.EletricPanel
{
    public enum ConnectionType
    {
        Energy,
        Command,
        Grounding,
        HMI,
    }

    public class CableSpawner : MonoBehaviour, IIconDraw, IClickable, IClickableGrip
    {
        #region ICON_DRAW
        public string IconName => "Icon_Wire";
        public bool HasIcon { get; set; } = true;
        #endregion

        [System.Serializable]
        public struct LinkedObjectConnection
        {
            public bool hasObjectLink;
            public string linkedSlotCode;
            public Transform linkedObject;
        }

        [SerializeField] private Outline outline;
        [SerializeField] private string cableSlotCode;
        [SerializeField] private bool setAsParent;
        [SerializeField] private ConnectionType connectionType;
        [SerializeField] private CableOrientation cableOrientation;
        [SerializeField] private bool exclusiveChannel;
        [SerializeField] private Transform targetTransform;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] public LinkedObjectConnection linkedObjectConnection;
        [SerializeField, Range(0, 3)] private float gravityOverride = 1;
        [SerializeField] private Vector3 offsetOverride = Vector3.zero;
        [SerializeField] private List<GameObject> disabledChannels = new List<GameObject>();

        [Header("OVERRIDE")]
        [SerializeField] private bool overrideVariables;
        [SerializeField, IdentLevel(1)] private bool overrideFlip, overrideMirror, overrideUpsideDown;

        [Header("AXIS TO NEUTRALIZE")]
        [SerializeField, IdentLevel(1)] private bool x;
        [SerializeField, IdentLevel(1)] private bool y;
        [SerializeField, IdentLevel(1)] private bool z;

        [Header("CHANNEL SEARCH")]
        [SerializeField, IdentLevel(1)] private bool ignoreChannelsAbove;
        [SerializeField, IdentLevel(1)] private bool ignoreChannelsBelow;

        public static event Action<string> OnHoverEnterEvent = delegate { };
        public static event Action OnHoverExitEvent = delegate { };

        public ConnectionType ConnectionType => connectionType;
        private PanelInteractableComponent panelInteractableComponent;
        private bool hasInit;

        private static CableSpawner SelectedSpawner;
        private readonly List<(CableSpawner linkedComponent, CableComponent cableMesh)> LinkedCablesSpawner = new();

        public string GetCableSlotCode() => cableSlotCode;

        public List<(string, string, CableComponent)> GetLinkedCablesCodes
        {
            get
            {
                List<(string, string, CableComponent)> codes = new();
                int index = 0;
                foreach (var (linkedComponent, _) in LinkedCablesSpawner)
                {
                    if (linkedComponent != null)
                        codes.Add((linkedComponent.cableSlotCode, cableSlotCode, LinkedCablesSpawner[index].cableMesh));
                    index++;
                }
                return codes;
            }
        }

        private void Init()
        {
            if (panelInteractableComponent == null)
                gameObject.TryGetComponentInParent(out panelInteractableComponent);

            if (hasInit)
                return;

            if (panelInteractableComponent != null)
            {
                panelInteractableComponent.OnGrabComponent += UnLinkAll;
            }

            hasInit = true;
        }

        private void OnEnable()
        {
            if (linkedObjectConnection.hasObjectLink)
            {
                linkedObjectConnection.linkedObject.gameObject.SetActive(false);
            }
        }

        [ContextMenu("GetClosestChannel")]
        public void GetClosestChannel()
        {
            if (exclusiveChannel)
                return;

            var canaletas = GameObject.FindGameObjectsWithTag("Canaleta");

            if (canaletas == null || canaletas.Length == 0)
                return;

            Transform closest = canaletas[0].transform;
            float minDistance = Vector3.Distance(transform.position, closest.position);

            for (int i = 1; i < canaletas.Length; i++)
            {
                if (!canaletas[i].activeInHierarchy || disabledChannels.Contains(canaletas[i]))
                    continue;

                if (ignoreChannelsAbove && transform.position.y < canaletas[i].transform.position.y)
                    continue;

                if (ignoreChannelsBelow && transform.position.y > canaletas[i].transform.position.y)
                    continue;

                float distance = Vector3.Distance(transform.position, canaletas[i].transform.position);
                if (distance < minDistance)
                {
                    minDistance = distance;
                    closest = canaletas[i].transform;
                }
            }

            targetTransform = closest;
        }

        public CableComponent Spawn(bool hide = false)
        {
            Init();

            var prefab = SO_CableData.I.GetCableComponent(cableOrientation);
            var gradient = SO_CableData.I.GetWireColorGradient(connectionType);

            CableComponent spawnedComponent = Instantiate(prefab, spawnPoint != null ? spawnPoint : transform);
            spawnedComponent.transform.localPosition = new Vector3(0, -.1f, 0);

            var view = spawnedComponent.GetComponent<CableView>();

            view.SetLineView(!hide);
            view.SetGradient(gradient);

            spawnedComponent.SaveOriginalColor();

            bool upsideDown;
            if (panelInteractableComponent == null)
            {
                if (gameObject.TryGetComponentInParent(out OriginalComponent comp))
                {
                    upsideDown = transform.position.y < comp.transform.position.y;
                }
                else
                    upsideDown = false;
            }
            else
            {
                upsideDown = transform.position.y < panelInteractableComponent.transform.position.y;
            }

            bool isSecondCable = LinkedCablesSpawner.Count > 0;

            if (upsideDown)
            {
                spawnedComponent.upsideDown = true;
            }

            if (overrideVariables)
            {
                spawnedComponent.mirror = overrideMirror;
                spawnedComponent.flip = overrideFlip;
                spawnedComponent.upsideDown = overrideUpsideDown;
                upsideDown = overrideUpsideDown;
            }

            view.SetPositionTowards(targetTransform, (x, y, z), gravityOverride, offsetOverride, upsideDown, isSecondCable, setAsParent);
            return spawnedComponent;
        }

        private void OnDestroy()
        {
            if (panelInteractableComponent == null)
                return;

            panelInteractableComponent.OnGrabComponent -= UnLinkAll;
        }

        public void UnLinkAll()
        {
            for (int i = LinkedCablesSpawner.Count - 1; i >= 0; i--)
            {
                var (linkedComponent, cableMesh) = LinkedCablesSpawner[i];

                if (cableMesh != null)
                    Destroy(cableMesh.gameObject);

                LinkedCablesSpawner.RemoveAt(i);

                if (linkedComponent != null)
                    linkedComponent.DeLink(this);
            }

            if (linkedObjectConnection.linkedObject != null)
            {
                linkedObjectConnection.linkedObject.gameObject.SetActive(false);
            }

            outline.enabled = false;
        }

        public void LinkTo(CableSpawner cableSpawner)
        {
            if (IsLinkedTo(cableSpawner))
            {
                Debug.Log($"{gameObject.name} is already linked");
                return;
            }

            bool hideWireLineRenderer = false;
            if (linkedObjectConnection.hasObjectLink &&
                linkedObjectConnection.linkedObject != null &&
                linkedObjectConnection.linkedSlotCode.Equals(cableSpawner.cableSlotCode))
            {
                linkedObjectConnection.linkedObject.gameObject.SetActive(true);
                hideWireLineRenderer = true;
            }

            CableComponent wire = Spawn(hide: hideWireLineRenderer);

            LinkedCablesSpawner.Add((cableSpawner, wire));
            outline.enabled = false;

            wire.SaveOriginalColor();
            if (ActivitySpawnerController_EletricPanel.CurrentActivityMode == ActivityMode.Practice)
            {
                wire.IsCorrect = Validate(ActivitySpawnerController_EletricPanel.CurrentActivity);
                wire.Activate();
            }
        }

        public void DeLink(CableSpawner source)
        {
            for (int i = LinkedCablesSpawner.Count - 1; i >= 0; i--)
            {
                var (linkedComponent, cableMesh) = LinkedCablesSpawner[i];

                if (!linkedComponent.Equals(source))
                    continue;

                if (cableMesh != null)
                    Destroy(cableMesh.gameObject);

                LinkedCablesSpawner.RemoveAt(i);
                break;
            }

            outline.enabled = false;

            if (linkedObjectConnection.linkedObject != null)
            {
                linkedObjectConnection.linkedObject.gameObject.SetActive(false);
            }
        }

        private bool IsLinkedTo(CableSpawner target)
        {
            foreach (var (linkedComponent, _) in LinkedCablesSpawner)
            {
                if (linkedComponent.Equals(target))
                    return true;
            }
            return false;
        }

        public void OnGripClick()
        {
            Init();

            if (LinkedCablesSpawner.Count == 0 || IsAvailableToSpawn() == false)
                return;

            var (linkedComponent, _) = LinkedCablesSpawner[^1];

            // Remove validation connection if needed
            // ValidateActivityManager.Instance.RemoveConnection(firstConnection.linkedComponent.cableSlotCode, cableSlotCode);

            DeLink(linkedComponent);
            linkedComponent.DeLink(this);
        }

        public void OnClick()
        {
            Init();

            if (LinkedCablesSpawner.Count >= 2 || IsAvailableToSpawn() == false)
                return;

            if (SelectedSpawner == null)
            {
                SelectedSpawner = this;
                outline.enabled = true;
                outline.OutlineColor = Color.green;
                return;
            }

            outline.enabled = false;

            if (SelectedSpawner == this)
            {
                SelectedSpawner = null;
                return;
            }

            if (SelectedSpawner.LinkedCablesSpawner.Count >= 2)
                return;

            if (SelectedSpawner.IsLinkedTo(this))
            {
                SelectedSpawner = null;
                return;
            }

            SelectedSpawner.LinkTo(this);
            LinkTo(SelectedSpawner);

            SelectedSpawner = null;
        }

        private bool IsAvailableToSpawn()
        {
            if (panelInteractableComponent != null)
            {
                return panelInteractableComponent.IsLinked;
            }

            return true;
        }

        public void OnHoverEnter()
        {
            Init();

            if (IsAvailableToSpawn() == false)
                return;

            OnHoverEnterEvent?.Invoke(cableSlotCode);

            if (SelectedSpawner == this || InteractionModeController.CurrentInteractionMode != InteractionModeController.InteractionMode.Wire)
            {
                return;
            }

            outline.enabled = true;

            if (LinkedCablesSpawner.Count == 0)
            {
                outline.OutlineColor = Color.yellow;
                return;
            }

            foreach (var (linkedComponent, _) in LinkedCablesSpawner)
            {
                if (linkedComponent != null)
                {
                    linkedComponent.outline.enabled = true;
                    linkedComponent.outline.OutlineColor = Color.red;
                }
            }

            outline.OutlineColor = Color.red;
        }

        public void OnHoverExit()
        {
            Init();

            if (IsAvailableToSpawn() == false)
                return;

            OnHoverExitEvent?.Invoke();

            if (SelectedSpawner == this)
                return;

            foreach (var (linkedComponent, _) in LinkedCablesSpawner)
            {
                if (linkedComponent != null)
                    linkedComponent.outline.enabled = false;
            }

            outline.enabled = false;
        }

        public void ChangeTargetTransform(Transform newTransform)
        {
            targetTransform = newTransform;
        }

        public void OnHoverUpdate(RaycastHit raycastHit) { }

        public bool Validate(SO_Activity activity)
        {
            foreach (var cc in activity.cableConnections)
            {
                foreach ((CableSpawner linkedComponent, _) in LinkedCablesSpawner)
                {
                    if (cc.inCode.Equals(cableSlotCode) && cc.outCode.Equals(linkedComponent.cableSlotCode) ||
                        cc.outCode.Equals(cableSlotCode) && cc.inCode.Equals(linkedComponent.cableSlotCode))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

#if UNITY_EDITOR

        [ContextMenu("ForceSpawn")]
        private void ForceSpawn()
        {
            Spawn();
        }

        [ContextMenu("DeSpawnAll")]
        private void DeSpawn()
        {
            var c = GetComponentsInChildren<CableComponent>();

            foreach (var item in c)
            {
                Destroy(item.gameObject);
            }
        }

        [UnityEditor.CustomEditor(typeof(CableSpawner)), UnityEditor.CanEditMultipleObjects]
        private class CableSpawner_Editor : UnityEditor.Editor { }
#endif
    }
}