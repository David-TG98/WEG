using System.Collections.Generic;
using UnityEngine;

public class EndlessPool : MonoBehaviour
{
    [SerializeField] private GameObject m_prefab;
    [SerializeField] private List<Transform> defaultPool;
    [SerializeField] private int initialPoolN;
    [SerializeField] private float radius;

    private void Start()
    {
        for (int i = 0; i < initialPoolN; ++i)
        {
            CreateNew();
        }
    }

    private void Update()
    {
        foreach (Transform t in defaultPool)
        {
            if (Vector3.Distance(transform.position, t.position) > radius)
            {
                defaultPool.Remove(t);
                CreateNew();
                return;
            }
        }
    }

    private void CreateNew()
    {
        var p = Instantiate(m_prefab, transform);
        p.transform.localPosition = Random.insideUnitSphere * (radius / 2);
        p.transform.eulerAngles = new Vector3(Random.Range(0, 360), Random.Range(0, 360), Random.Range(0, 360));
        defaultPool.Add(p.transform);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(transform.position, radius);
    }
#endif
}