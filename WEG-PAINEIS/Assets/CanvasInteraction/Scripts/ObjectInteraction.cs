using UnityEngine;

public class ObjectInteraction : MonoBehaviour
{
    [SerializeField] private bool IsActive = true;
    [SerializeField] private Vector3 offset = new Vector3(0, 0.01f, 0.07f);

    [Space(10)]
    [SerializeField] private OVRInput.Controller buttonController;

    private LineRenderer lineRenderer;
    private const float maxDistance = 100;

    private void OnEnable()
    {
        lineRenderer = GetComponent<LineRenderer>();
        HandTracker.OnActiveControllerChange += HandTracker_OnActiveControllerChange;
    }
    private void OnDisable()
    {
        HandTracker.OnActiveControllerChange -= HandTracker_OnActiveControllerChange;
    }

    private void HandTracker_OnActiveControllerChange(OVRInput.Controller ctx1, Transform ctx2)
    {
        IsActive = ctx1 == buttonController;
    }

    private void Update()
    {
        DrawRay();
    }

    private void DrawRay()
    {
        lineRenderer.enabled = IsActive;

        if (!IsActive)
            return;

        float distance = maxDistance;
        if (SendRaycast(out RaycastHit hit))
        {
            distance = hit.distance;
        }

        lineRenderer.SetPosition(0, StartPos());
        lineRenderer.SetPosition(1, StartPos() + (transform.forward * distance));
    }

    Vector3 StartPos() => transform.TransformPoint(offset);

    private bool SendRaycast(out RaycastHit hitObject)
    {
        Ray ray = new Ray(StartPos(), transform.forward);
        bool hasHit = Physics.Raycast(ray, out hitObject, maxDistance);

        return hasHit;
    }
}