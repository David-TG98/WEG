using System.Collections;
using UnityEngine;
using System;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

#pragma warning disable IDE0044 // Adicionar modificador somente leitura
public class UIUtility_JuiceScale : MonoBehaviour
{
    private enum VectorTarget { deltaSize, localScale }
    private enum TransformType { rect, standard }

    [SerializeField] private TransformType transformType = TransformType.rect;
    [SerializeField] private VectorTarget vectorTarget = VectorTarget.deltaSize;
    [SerializeField] private bool abs;
    [Space]
    [SerializeField] private float mag = .5f;
    [SerializeField] private float speed = 20;
    [SerializeField] private float lostMagSpeed = 1;
    [SerializeField] private bool autoAddAsButtonCallback;

    private Vector2 sizeDelta;
    private Vector3 localScale;
    private readonly Vector3 v = new Vector3(1, 1, 0);

    private RectTransform rect;

    private bool isJuicing;
    private bool init = false;

    private void OnDisable()
    {
        StopAllCoroutines();
        ReturnToDefaultSize();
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

    private void Awake()
    {
        if (autoAddAsButtonCallback)
        {
            if (TryGetComponent(out Button btn))
            {
                btn.onClick.AddListener(GenericJuice);
                Init();
            }
        }
    }

    public void Juice(Action onFinish = default)
    {
        if (!init)
            Init();

        isJuicing = false;
        StopAllCoroutines();

        if (gameObject.activeInHierarchy && this.enabled)
            StartCoroutine(OnJuice(onFinish));
    }

    /// <summary>
    /// Para callbacks de botão
    /// </summary>
    public void GenericJuice() => Juice(default);

    private IEnumerator OnJuice(Action onFinish = default)
    {
        float sin;
        float mag = this.mag;
        float time = 0;

        isJuicing = true;

        while (gameObject.activeSelf && mag > 0 && isJuicing)
        {
            time += Time.deltaTime;

            sin = Mathf.Sin(time * speed) * mag;

            if (abs)
                sin = Mathf.Abs(sin);

            switch (vectorTarget)
            {
                case VectorTarget.deltaSize:
                    if(rect)
                        rect.sizeDelta = sizeDelta + Vector2.one * sin;
                    break;

                case VectorTarget.localScale:
                    switch (transformType)
                    {
                        case TransformType.rect:
                            if(rect)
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

#if UNITY_EDITOR
        if (Application.isPlaying == false)
            yield break;
#endif

        ReturnToDefaultSize();
        onFinish?.Invoke();
    }

    private void ReturnToDefaultSize()
    {
        if (!init)
            Init();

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

#if UNITY_EDITOR
[CustomEditor(typeof(UIUtility_JuiceScale)), CanEditMultipleObjects]
public class UIFeedback_JuiceScale_Editor : Editor
{
    public override void OnInspectorGUI()
    {
        UIUtility_JuiceScale script = target as UIUtility_JuiceScale;

        base.OnInspectorGUI();

        if (GUILayout.Button("Juice"))
        {
            script.Juice();
        }
    }
}
#endif