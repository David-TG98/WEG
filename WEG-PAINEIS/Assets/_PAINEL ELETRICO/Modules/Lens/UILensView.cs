using UnityEngine;
using DG.Tweening;

public class UILensView : MonoBehaviour
{
    [SerializeField] private RectTransform lensTransform;
    [SerializeField] private LayerMask layerMask;

    private Tween _tween;
    private RaycastHit[] hit = new RaycastHit[1];

    public void IncreaseSize()
    {
        _tween?.Kill();
        _tween = lensTransform.DOScale(1.1f, .25f);
    }

    public void DecreaseSize()
    {
        _tween?.Kill();
        _tween = lensTransform.DOScale(1, .25f);
    }

    public void UpdatePosition(Vector3 point)
    {
        var z = lensTransform.localPosition.z;
        lensTransform.position = point;
        lensTransform.localPosition = new Vector3(lensTransform.localPosition.x, lensTransform.localPosition.y, z);
    }

    public void IncreasePosition(Vector2 direction, float magnitude)
    {
        if (Physics.RaycastNonAlloc(lensTransform.position + lensTransform.TransformDirection(direction * 0.01f), lensTransform.forward, hit, 1, layerMask) == 0)
        {
            //Vai estar fora do quadro
            return;
        }

        lensTransform.localPosition += (Vector3)direction * magnitude;
    }
}