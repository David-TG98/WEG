using DG.Tweening;
using UnityEngine;

namespace TechDemo.EletricPanel
{
    public class PanelInteractableComponent_Trail : PanelInteractableComponent
    {
        private static readonly Collider[] result = new Collider[1];
        private const float size = 0.05f;

        private CableSpawner[] cableSpawnerComponents;
        [SerializeField, ReadOnly] private ComponentHolder_Trail correctTrailComponent;
        [SerializeField, ReadOnly] private ComponentHolder_Trail currentTrailComponent;

        protected override void Start()
        {
            base.Start();
            UpdateCableComponentsTransformTarget();
        }
        public override void LinkToOriginal(OriginalComponent originalT)
        {
            base.LinkToOriginal(originalT);

            correctTrailComponent = originalT.GetComponentInParent<ComponentHolder_Trail>(includeInactive: true);
            cableSpawnerComponents = GetComponentsInChildren<CableSpawner>();
        }

        public override void UpdatePosition(Transform pointer)
        {
            if (sequence != null && sequence.IsActive() && sequence.IsPlaying())
                return;

            transform.SetPositionAndRotation(DesiredPos(pointer), staticCloneObj.transform.rotation);

            if (IsInTrailArea(out Transform trail))
            {
                staticCloneObj.transform.SetParent(trail);
                staticCloneObj.transform.localPosition = correctLocalPosition;
            }

            SetOriginalObjectToYZPosition();

            bool canBePositioned = CanBePositioned(out Transform _);

            if (IsCloseFromOriginalObject())
            {
                var originalObjOutlineColor = canBePositioned ? Color.yellow : Color.red;
                staticCloneObj.SetOutline(true, originalObjOutlineColor);
            }
            else
            {
                staticCloneObj.SetOutline(false);
            }

            IsCorrect = canBePositioned && IsCorrectConnection(trail);

            if (outlineView)
            {
                outlineView.Activate();
            }
            //outline.OutlineColor = canBePositioned ? (IsCorrectConnection(trail) ? Color.green : Color.red) : Color.yellow;
        }

        private bool IsCorrectConnection(Transform trail)
        {
            if (trail == null || !CanInteract)
            {
                return false;
            }

            if (trail.gameObject.GetInstanceID() == correctTrailComponent.gameObject.GetInstanceID())
            {
                if (correctTrailComponent.ValidateTransform(transform))
                {
                    var originalComponent = GetComponent<OriginalComponent>();
                    var p1 = transform.position;
                    var p2 = originalComponent.OriginalParent.TransformPoint(originalComponent.OriginalPos);

                    if (Vector3.Distance(p1, p2) <= (SO_ProjectConfig.I.trailComponentRange / size))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool CanBePositioned(out Transform trail)
        {
            trail = null;
            if (!CanInteract)
                return false;

            isOverlappingAnotherComponent = IsOverlappingAnotherComponent();
            isCloseFromOriginalObject = IsCloseFromOriginalObject();
            originalObjIsOnTrail = OriginalObjIsOnTrail(out trail);

            return isCloseFromOriginalObject && isOverlappingAnotherComponent == false && originalObjIsOnTrail;
        }

        public bool isCloseFromOriginalObject;
        public bool isOverlappingAnotherComponent;
        public bool originalObjIsOnTrail;

        private void SetOriginalObjectToYZPosition()
        {
            Vector3 convertedLocalPos = staticCloneObj.transform.parent.InverseTransformPoint(transform.position);
            staticCloneObj.transform.localPosition = new Vector3(staticCloneObj.transform.localPosition.x, staticCloneObj.transform.localPosition.y, convertedLocalPos.z);
        }

        private bool IsCloseFromOriginalObject()
        {
            if (!CanInteract)
                return false;

            return Vector3.Distance(staticCloneObj.transform.position, transform.position) < Config.detectionRange;
        }

        public override void OnRelease()
        {
            if (!CanInteract)
            {
                ReturnToDefaultPosition();
                return;
            }

            if (CanBePositioned(out Transform trail))
            {
                currentTrailComponent = trail.GetComponentInParent<ComponentHolder_Trail>();
                currentTrailComponent.AddComponentLink(transform);
                UpdateCableComponentsTransformTarget();
                LinkToPosition(correctPosition: false);

                return;
            }

            if (currentTrailComponent != null)
            {
                currentTrailComponent.RemoveComponentLink(transform);
                currentTrailComponent = null;
            }

            ReturnToDefaultPosition();
        }

        private bool OriginalObjIsOnTrail(out Transform trail)
        {
            var t = staticCloneObj.transform;
            var startPos = t.position - t.forward * 0.2f;

            if (Physics.RaycastNonAlloc(startPos, t.forward, hit, 0.4f, SO_ProjectConfig.I.layerMask_Trail) > 0)
            {
                trail = hit[0].transform;
                return true;
            }

            trail = null;
            return false;
        }

        private bool IsInTrailArea(out Transform trail)
        {
            if (Physics.OverlapSphereNonAlloc(transform.position - transform.forward * size, size, result, SO_ProjectConfig.I.layerMask_Trail) > 0)
            {
                trail = result[0].transform;
                return true;
            }

            trail = null;
            return false;
        }

        private void UpdateCableComponentsTransformTarget()
        {
            foreach (var item in cableSpawnerComponents)
            {
                item.GetClosestChannel();
            }
        }

        private bool IsOverlappingAnotherComponent()
        {
            var bounds = transform.GetColliderBounds();

            var t = staticCloneObj.transform;
            var startPos = t.position - t.forward * 0.1f;

            return CheckRay(t.right * bounds.size.x / 2) || CheckRay(-t.right * bounds.size.x / 2) || CheckRay(Vector3.zero);

            bool CheckRay(Vector3 offset)
            {
                int n = Physics.RaycastNonAlloc(startPos + offset, t.forward, hit, 0.1f, SO_ProjectConfig.I.layerMask_Components);

                if (n > 0)
                {
                    if (hit[0].transform.gameObject.TryGetComponentInParent(out PanelInteractableComponent hittedComp))
                    {
                        if (hittedComp.Equals(this))
                        {
                            return false;
                        }
                    }

                    return true;
                }

                return false;
            }
        }
    }
}