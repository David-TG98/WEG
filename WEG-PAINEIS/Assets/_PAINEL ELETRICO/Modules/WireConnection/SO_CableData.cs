using UnityEngine;
using Wire.Soft;

namespace TechDemo.EletricPanel
{

    [CreateAssetMenu(fileName = "CableData", menuName = "ScriptableObjects/SO_CableData")]
    public class SO_CableData : SO_Singleton<SO_CableData>
    {
        public CableComponent prefab_verticalCShape;
        public CableComponent prefab_horizontalCShape;
        public CableComponent prefab_sShape;
        public CableComponent prefab_sShape2;
        public CableComponent prefab_barraVA;
        public CableComponent prefab_horizontalArc;
        public CableComponent prefab_horizontalArc2;

        public float localXRange;
        public Material invisibleMaterial;

        [SerializeField] private WireColorGradient[] wireColorGradients;
        public float drag;
        public int verletIterations = 1;
        public int solverIterations = 1;

        public Gradient GetWireColorGradient(ConnectionType connectionType)
        {
            foreach (var component in wireColorGradients)
            {
                if (component.connectionType == connectionType)
                {
                    return component.gradient;
                }
            }

            return null;
        }

        public CableComponent GetCableComponent(CableOrientation cableFormat)
        {
            return cableFormat switch
            {
                CableOrientation.verticalCShape => prefab_verticalCShape,
                CableOrientation.horizontalCShape => prefab_horizontalCShape,
                CableOrientation.sShape => prefab_sShape,
                CableOrientation.sShape2 => prefab_sShape2,
                CableOrientation.barraVA => prefab_barraVA,
                CableOrientation.horizontalArc => prefab_horizontalArc,
                CableOrientation.horizontalArc2 => prefab_horizontalArc2,
                _ => prefab_horizontalCShape,
            };
        }

        [System.Serializable]
        private class WireColorGradient
        {
            public ConnectionType connectionType;
            public Gradient gradient;
        }
    }

    public enum CableOrientation
    {
        verticalCShape,
        horizontalCShape,
        sShape,
        sShape2,
        barraVA,
        horizontalArc,
        horizontalArc2
    }
}