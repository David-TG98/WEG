using UnityEngine;

public class CenterPivot : MonoBehaviour
{
    [Button("Center Pivot")]
    public void CenterObjectPivot()
    {
#if UNITY_EDITOR
        Vector3 combinedCenter = Vector3.zero;
        int totalVertexCount = 0;

        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>();
        foreach (MeshFilter meshFilter in meshFilters)
        {
            Mesh mesh = meshFilter.sharedMesh;
            combinedCenter += meshFilter.transform.TransformPoint(mesh.bounds.center) * mesh.vertexCount;
            totalVertexCount += mesh.vertexCount;
        }

        if (totalVertexCount == 0)
        {
            Debug.LogWarning("No meshes found on the GameObject or its children.");
            return;
        }

        combinedCenter /= totalVertexCount;
        Vector3 offset = combinedCenter - transform.position;
        transform.position = combinedCenter;
        foreach (Transform child in transform)
        {
            child.position -= offset;
            UnityEditor.EditorUtility.SetDirty(child.transform);
        }

        UnityEditor.EditorUtility.SetDirty(transform);
        UnityEditor.AssetDatabase.SaveAssets();

        DestroyImmediate(this);
#endif
    }
}
