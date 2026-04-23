using UnityEngine;
using TechDemo.EletricPanel;

namespace Wire.Soft
{
    public class CableComponent : MonoBehaviour, IComponentValidationBaseBehaviour
	{
        public bool IsCorrect { get; set; }
		[field: SerializeField] public Transform CablePoint { get; private set; }
        [SerializeField] private LineRenderer line;

        // Cable config
        [SerializeField] private float cableLength = 0.5f;
        [SerializeField] private int totalSegments = 5;
        [SerializeField] private float segmentsPerUnit = 2f;
        [SerializeField] private bool validate;

        public bool flip;
        public bool mirror;
        public bool upsideDown;

        [SerializeField] private Vector3[] gravity;
        private int segments = 0;

        private CableParticle[] points;

        private Color32 originalStartColor;
        private Color32 originalEndColor;
        public float gravityMult = 1;

		private void Start()
        {
            InitCableParticles();
            InitLineRenderer();
            ComponentPlacementTracker.AddComponent(this);
		}

        private void Update()
        {
            RenderCable();
        }

        public void SaveOriginalColor()
        {
            originalStartColor = line.startColor;
            originalEndColor = line.endColor;
        }

        public void Activate()
        {
            if (ActivitySpawnerController_EletricPanel.CurrentActivityMode == ActivityMode.Practice)
            {
                line.startColor = IsCorrect ? Color.green : Color.red;
                line.endColor = IsCorrect ? Color.green : Color.red;
                return;
            }
            Neutralize();
        }

        public void Deactivate()
        {
            Neutralize();
		}

		public void Neutralize()
        {
            if (!line)
                return;

            line.startColor = originalStartColor;
            line.endColor = originalEndColor;
        }

        /*public void SetStartLine(Color32 color) => line.startColor = color;
        public void SetEndLine(Color32 color) => line.endColor = color;*/

        [Button("Render")]
        public void Render()
        {
            InitCableParticles();
            InitLineRenderer();

            for (int verletIdx = 0; verletIdx < SO_CableData.I.verletIterations; verletIdx++)
            {
                VerletIntegrate();
                SolveConstraints();
            }

            RenderCable();
        }

        private void FixedUpdate()
        {
            for (int verletIdx = 0; verletIdx < SO_CableData.I.verletIterations; verletIdx++)
            {
                VerletIntegrate();
                SolveConstraints();
            }
        }

        private void InitCableParticles()
        {
            // Calculate segments to use
            if (totalSegments > 0)
                segments = totalSegments;
            else
                segments = Mathf.Clamp(Mathf.CeilToInt(cableLength * segmentsPerUnit), 1, int.MaxValue);

            Vector3 cableDirection = (transform.position - CablePoint.position).normalized;
            float initialSegmentLength = cableLength / segments;
            points = new CableParticle[segments + 1];

            // Foreach point
            for (int pointIdx = 0; pointIdx <= segments; pointIdx++)
            {
                // Initial position
                Vector3 initialPosition = CablePoint.position + (cableDirection * (initialSegmentLength * pointIdx));
                points[pointIdx] = new CableParticle(initialPosition);
            }

            // Bind start and end particles with their respective gameobjects
            CableParticle start = points[0];
            CableParticle end = points[segments];

            start.Bind(CablePoint);
            end.Bind(transform);
        }
        private void InitLineRenderer()
        {
            line.positionCount = segments + 1;
        }
        private void RenderCable()
        {
            for (int pointIdx = 0; pointIdx < segments + 1; pointIdx++)
            {
                line.SetPosition(pointIdx, points[pointIdx].Position);
            }
        }
        private void VerletIntegrate()
        {
            float dt = Time.fixedDeltaTime * Time.fixedDeltaTime;

            for (int i = 0; i < points.Length; i++)
            {
                CableParticle particle = points[i];
                Vector3 g =  gravity.Length > 0 ? gravity[Mathf.Clamp(i, 0, gravity.Length - 1)] * dt : Physics.gravity;
                g.y *= gravityMult;

                if (upsideDown)
                {
                    g.y *= -1;
                }

                if (mirror)
                {
                    g.z *= -1;
                }

                if (flip)
                {
                    g.x *= -1;
                }

                particle.UpdateVerlet(g, SO_CableData.I.drag);
            }
        }
        private void SolveConstraints()
        {
            // For each solver iteration..
            for (int iterationIdx = 0; iterationIdx < SO_CableData.I.solverIterations; iterationIdx++)
            {
                SolveDistanceConstraint();
            }
        }
        private void SolveDistanceConstraint()
        {
            float segmentLength = cableLength / segments;
            for (int SegIdx = 0; SegIdx < segments; SegIdx++)
            {
                CableParticle particleA = points[SegIdx];
                CableParticle particleB = points[SegIdx + 1];

                // Solve for this pair of particles
                SolveDistanceConstraint(particleA, particleB, segmentLength);
            }
        }
        private void SolveDistanceConstraint(CableParticle particleA, CableParticle particleB, float segmentLength)
        {
            // Find current vector between particles
            Vector3 delta = particleB.Position - particleA.Position;
            // 
            float currentDistance = delta.magnitude;
            float errorFactor = (currentDistance - segmentLength) / currentDistance;

            // Only move free particles to satisfy constraints
            if (particleA.IsFree() && particleB.IsFree())
            {
                particleA.Position += errorFactor * 0.5f * delta;
                particleB.Position -= errorFactor * 0.5f * delta;
            }
            else if (particleA.IsFree())
            {
                particleA.Position += errorFactor * delta;
            }
            else if (particleB.IsFree())
            {
                particleB.Position -= errorFactor * delta;
            }
        }


        [SerializeField] private float gizmoLenght;
        private void OnDrawGizmos()
        {
            for (int i = 0; i < line.positionCount; i++)
            {
                Gizmos.DrawLine(line.GetPosition(i), line.GetPosition(i) + transform.TransformDirection(gravity[Mathf.Clamp(i, 0, gravity.Length - 1)]) * gizmoLenght);
            }

            if (!validate || Application.isPlaying)
                return;

            InitCableParticles();
            InitLineRenderer();
            RenderCable();
        }

		private void OnDestroy()
		{
			ComponentPlacementTracker.RemoveComponent(this);
		}
	}
}