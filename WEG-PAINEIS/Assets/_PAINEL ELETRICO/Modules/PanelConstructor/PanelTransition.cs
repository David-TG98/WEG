using UnityEngine;
using DG.Tweening;
using UnityEngine.Events;

public class PanelTransition : MonoBehaviour
{
    private Sequence sequence;

    [SerializeField] private float targetLocalY;
    [SerializeField] private float durationPos;
    [SerializeField] private Ease easePos;

    [SerializeField] private float interval;
    [SerializeField] private float durationRot;
    [SerializeField] private Ease easeRot;

    [SerializeField] private Vector3 fromLocalPosition;
    [SerializeField] private Vector3 fromRotation;
    [SerializeField] private Vector3 targetRotation;

    [SerializeField] private UnityEvent onFinishTween;

    [Button("Reset Position")]
    private void ResetPosition()
    {
        transform.localPosition = fromLocalPosition;
        transform.localEulerAngles = fromRotation;
    }

    [Button("Do Move")]
    private void DoMove()
    {
        sequence?.Kill();
        sequence = DOTween.Sequence();

        sequence.Append(transform.DOLocalMoveY(targetLocalY, durationPos).SetEase(easePos));
        sequence.AppendInterval(interval);
        sequence.Insert(interval, transform.DOLocalRotate(targetRotation, durationRot).SetEase(easeRot));

        sequence.OnComplete(() => onFinishTween?.Invoke());

        sequence.Play();
    }
}