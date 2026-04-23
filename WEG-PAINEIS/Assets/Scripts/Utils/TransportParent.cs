using UnityEngine;

public class TransportParent : MonoBehaviour
{
    [SerializeField] private Transform newParent;

    [Button("Warp parent")]
    private void WarpParent()
    {
        transform.GetLocalPositionAndRotation(out Vector3 localPos, out Quaternion localRot);


        transform.SetParent(newParent);
        transform.SetLocalPositionAndRotation(localPos, localRot);
    }
}
