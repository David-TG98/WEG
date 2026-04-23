using UnityEngine;
using Wire.Soft;
namespace TechDemo.EletricPanel
{
    public class CableView : MonoBehaviour
    {
        [Header("COMPONENTS")]
        [SerializeField] private CableComponent cableComponent;
        [SerializeField] private LineRenderer lineRenderer;

        [Header("VARIABLES")]
        [SerializeField] private Vector3 offsetP1, offsetP2;

        public void SetPositionTowards(Transform parentTransform, (bool x, bool y, bool z) axisToNeutralize, float gravityMult, Vector3 offset, bool upsideDown, bool isSecondCable, bool setParent)
        {
            //var offP2 = new Vector3(offsetP2.x, offsetP2.y * (upsideDown ? -1 : 1), offsetP2.z);

            transform.SetLocalPositionAndRotation(offset + new Vector3(isSecondCable ? .5f : 0, 0, 0), Quaternion.identity);

            //cableComponent.CablePoint.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            //cableComponent.CablePoint.position += cableComponent.CablePoint.TransformDirection(offP2);

            if (parentTransform != null)
            {
                cableComponent.CablePoint.position = parentTransform.position;

                if (setParent)
                {
                    cableComponent.CablePoint.parent = parentTransform;
                }
            }

            cableComponent.upsideDown = upsideDown;
            cableComponent.gravityMult = gravityMult;

            var dp = cableComponent.CablePoint.localPosition;
            float xRange = SO_CableData.I.localXRange;

            cableComponent.CablePoint.localPosition = new Vector3(
                axisToNeutralize.x ? Random.Range(-xRange, xRange) : dp.x,
                axisToNeutralize.y ? Random.Range(-xRange, xRange) : dp.y,
                axisToNeutralize.z ? Random.Range(-xRange, xRange) : dp.z);

            cableComponent.Render();
        }

        public void SetGradient(Gradient gradient)
        {
            lineRenderer.colorGradient = gradient;
        }

        public void SetLineView(bool view)
        {
            lineRenderer.enabled = view;
        }

        private void OnDisable()
        {
            cableComponent.CablePoint.parent = transform;
        }

        private void OnDestroy()
        {
            Destroy(cableComponent.CablePoint.gameObject);
        }
    }
}