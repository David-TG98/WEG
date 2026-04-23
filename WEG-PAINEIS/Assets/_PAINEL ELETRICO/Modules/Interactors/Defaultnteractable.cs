using Components.Panels;
using DG.Tweening;
using DG.Tweening.Core;
using DG.Tweening.Plugins.Options;
using UnityEngine;

namespace TechDemo.EletricPanel
{
    [RequireComponent(typeof(Outline))]
    public class DefaultInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private LineBehaviour desiderdLine;

        private Outline outline;
        private Sequence sequence;
        private Vector3 defaultPosition;
        private Quaternion defaultRotation;

        private SO_InteractablesConfig Config => SO_ProjectConfig.I.defaultInteractablesConfig;

        private void Start()
        {
            outline = GetComponent<Outline>();
            outline.enabled = false;

            defaultPosition = transform.position;
            defaultRotation = transform.rotation;
        }

        public void OnInteract(Transform pointer)
        {
            sequence?.Kill();
            sequence = DOTween.Sequence();

            sequence.Append(MovementTween(pointer));
            sequence.Join(RotationTween());
            sequence.Play();
        }

        public void OnRelease()
        {
            if (IsInCorrectPosition())
            {
                LinkToCorrectPosition();
                return;
            }

            sequence?.Kill();
            sequence = DOTween.Sequence();

            sequence.Append(transform.DOMove(defaultPosition, Config.duration).SetEase(Config.ease));
            sequence.Join(transform.DORotateQuaternion(defaultRotation, Config.duration).SetEase(Config.ease));
            sequence.Play();

            desiderdLine.SetOutline(false);
            outline.enabled = false;
            outline.OutlineColor = Color.yellow;
        }

        private TweenerCore<float, float, FloatOptions> MovementTween(Transform pointer)
        {
            float value = 0;
            float valueTo = 1;

            return DOTween.To(() => value, x => value = x, valueTo, Config.duration).OnUpdate(() =>
            {
                transform.position = Vector3.Lerp(transform.position, DesiredPos(pointer), value);

            }).SetEase(Config.ease);
        }

        private TweenerCore<float, float, FloatOptions> RotationTween()
        {
            float value = 0;
            float valueTo = 1;

            return DOTween.To(() => value, x => value = x, valueTo, Config.duration).OnUpdate(() =>
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, desiderdLine.transform.rotation, value);

            }).SetEase(Config.ease);
        }

        public void OnPointerEnter()
        {
            outline.enabled = true;
        }

        public void OnPointerExit()
        {
            outline.enabled = false;
        }
        public void OnHoverUpdate(RaycastHit raycastHit) { }
        public void UpdatePosition(Transform pointer)
        {
            if (sequence.IsPlaying())
                return;

            transform.SetPositionAndRotation(DesiredPos(pointer), desiderdLine.transform.rotation);

            VerifyCorrectPosition();
        }

        private void Update()
        {
            VerifyCorrectPosition();
        }

        private void VerifyCorrectPosition()
        {
            if (IsInCorrectPosition())
            {
                outline.enabled = true;
                outline.OutlineColor = Color.green;

                desiderdLine.SetOutline(true);
            }
            else
            {
                outline.enabled = false;
                desiderdLine.SetOutline(false);
            }
        }

        private bool IsInCorrectPosition() => Vector3.Distance(transform.position, desiderdLine.Collider.ClosestPoint(transform.position)) < Config.detectionRange;

        private Vector3 DesiredPos(Transform pointer)
        {
            return pointer.position + Config.forwardDistance * transform.GetCombinedBounds().extents.magnitude * pointer.forward;
        }

        private void LinkToCorrectPosition()
        {
            desiderdLine.SetOutline(true);
            outline.enabled = true;
            outline.OutlineColor = Color.green;

            sequence?.Kill();
            sequence = DOTween.Sequence();

            sequence.Append(transform.DOMove(desiderdLine.transform.position, Config.duration).SetEase(Config.ease));
            sequence.Append(transform.DORotateQuaternion(desiderdLine.transform.rotation, Config.duration).SetEase(Config.ease));
            sequence.Play();
        }

        public void OnHoverEnter() { }
        public void OnHoverExit() { }
    }
}