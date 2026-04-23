using System.Collections;
using UnityEngine;

#pragma warning disable IDE0044 // Adicionar modificador somente leitura
public class UIFeedback_JuiceScale : MonoBehaviour
{
    private enum VectorTarget { deltaSize, localScale }
    private enum TransformType { rect, standard }

    [SerializeField] private TransformType transformType = TransformType.rect;
    [SerializeField] private VectorTarget vectorTarget = VectorTarget.deltaSize;
    [SerializeField] private bool juiceOnEnabled = false;
    [Space]
    [SerializeField] private float mag = 150;
    [SerializeField] private float speed = 20;
    [SerializeField] private float lostMagSpeed = 100;

    private Vector2 sizeDelta;
    private Vector3 localScale;
    private readonly Vector3 v = new Vector3(1,1,0);

    private RectTransform rect;

    private bool isJuicing;
    private bool init = false;

    private void OnEnable()
    {
        if (!init)
            Init();

        if (juiceOnEnabled == false)
            return;

        Juice();
    }

    private void Init()
    {
        if (TryGetComponent(out rect))
        {
            sizeDelta = rect.sizeDelta;
            localScale = rect.localScale;
        }
        else
        {
            localScale = transform.localScale;
        }

        init = true;
    }

#if UNITY_EDITOR
    [ContextMenu("Juice")]
#endif
    public void Juice()
    {
        isJuicing = false;
        StopAllCoroutines();
        StartCoroutine(OnJuice());
    }

    private IEnumerator OnJuice()
    {
        float sin;
        float mag = this.mag;
        float time = 0;

        isJuicing = true;

        while (true && gameObject.activeSelf && mag > 0 && isJuicing)
        {
            time += Time.deltaTime;
            sin = Mathf.Sin(time * speed) * mag;

            switch (vectorTarget)
            {
                case VectorTarget.deltaSize:
                    rect.sizeDelta = sizeDelta + Vector2.one * sin;
                    break;

                case VectorTarget.localScale:
                    switch (transformType)
                    {
                        case TransformType.rect:
                            rect.localScale = localScale + v * sin;
                            break;
                        case TransformType.standard:
                            transform.localScale = localScale + v * sin;
                            break;
                    }
                    break;
            }

            mag -= lostMagSpeed * Time.deltaTime;
            yield return null;
        }

        switch (transformType)
        {
            case TransformType.rect:
                rect.sizeDelta = sizeDelta;
                rect.localScale = localScale;
                break;
            case TransformType.standard:
                transform.localScale = localScale;
                break;
        }

        isJuicing = false;
    }
}