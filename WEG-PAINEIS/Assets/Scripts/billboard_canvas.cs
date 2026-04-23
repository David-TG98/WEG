using UnityEngine;

public class BillboardCanvas : MonoBehaviour
{
    public bool faceAway = false;
    public bool lockYAxis = false;
    [Range(0f, 10f)]
    public float rotationSpeed = 0f;

    private Transform cameraTransform;

    void Start()
    {
        cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        Vector3 directionToCamera = cameraTransform.position - transform.position;

        if (faceAway)
            directionToCamera = -directionToCamera;

        if (lockYAxis)
            directionToCamera.y = 0;

        Quaternion targetRotation = Quaternion.LookRotation(directionToCamera);

        if (rotationSpeed > 0)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation,
                rotationSpeed * Time.deltaTime);
        }
        else
        {
            transform.rotation = targetRotation;
        }
    }
}