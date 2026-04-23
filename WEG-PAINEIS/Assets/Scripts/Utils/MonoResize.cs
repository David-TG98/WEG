using UnityEngine;

public class MonoResize : MonoBehaviour
{
    [SerializeField] private Vector3 desiredScale;

    private void OnEnable()
    {
        Resize();
    }

    [Button("Resize")]
    private void Resize()
    {
        Vector3 parentScale = transform.parent.lossyScale;

        transform.localScale = new Vector3(
            desiredScale.x / parentScale.x,
            desiredScale.y / parentScale.y,
            desiredScale.z / parentScale.z
        );
    }
}