using UnityEngine;
namespace TechDemo.EletricPanel
{
    [SelectionBase]
    public class OriginalComponent : MonoBehaviour, IIconDraw
    {
        string IIconDraw.IconName => "Icon_Gear";
        bool IIconDraw.HasIcon { get; set; } = true;

        [SerializeField] private TypeOfPartConnection _typeOfPartConnection;
        public bool repeatedComponent;

        private Outline outline;
        private bool isDuplicated;
        private GameObject duplicata;

        public Vector3 OriginalPos { get; private set; }
        public Vector3 OriginalRot { get; private set; }
        public Transform OriginalParent { get; private set; }

        private void Start()
        {
            if (_typeOfPartConnection == TypeOfPartConnection.Rail)
            {
                var cables = GetComponentsInChildren<CableSpawner>();
                foreach (var c in cables)
                {
                    c.GetClosestChannel();
                }
            }
        }

        public GameObject HandleDuplicationState()
        {
            if (isDuplicated)
            {
                ReturnToOriginalPosition();

                duplicata.transform.parent = OriginalParent;
                duplicata.transform.localPosition = OriginalPos;
                duplicata.transform.localEulerAngles = OriginalRot;
                duplicata.transform.SetParent(transform.parent);

                gameObject.SetActive(true);
                gameObject.GetComponent<PanelInteractableComponent>().ResetLinkConnections();
                foreach (CableSpawner cable in GetComponentsInChildren<CableSpawner>())
                {
                    cable.UnLinkAll();
                }
                GetComponent<PanelInteractableComponent>().ExternalReturnToDefaultPosition();
                return gameObject;
            }

            OriginalParent = transform.parent;
            OriginalPos = transform.localPosition;
            OriginalRot = transform.localEulerAngles;

            duplicata = Instantiate(gameObject);
            duplicata.transform.SetPositionAndRotation(transform.position, transform.rotation);
            duplicata.transform.localScale = transform.localScale;
            duplicata.transform.SetParent(transform.parent);

            var thisComp = duplicata.GetComponent<OriginalComponent>();

            PanelInteractableComponent panel = _typeOfPartConnection switch
            {
                TypeOfPartConnection.Rail => gameObject.AddComponent<PanelInteractableComponent_Trail>(),
                TypeOfPartConnection.Button => gameObject.AddComponent<PanelInteractableComponent_Button>(),
                _ => gameObject.AddComponent<PanelInteractableComponent>(),
            };

            panel.LinkToOriginal(thisComp);
            thisComp.GetComponent<OriginalComponent>().AfterDuplicate();

            isDuplicated = true;
            return gameObject;
        }

        public void ReturnToOriginalPosition()
        {
            transform.parent = OriginalParent;
            transform.localPosition = OriginalPos;
            transform.localEulerAngles = OriginalRot;
        }

        private void SwitchColliders(bool enabled)
        {
            foreach (var item in gameObject.GetComponents<Collider>())
            {
                item.enabled = enabled;
            }
            foreach (var item in gameObject.GetComponentsInChildren<Collider>())
            {
                item.enabled = enabled;
            }
        }

        private void AfterDuplicate()
        {
            SwitchColliders(false);
            var renderers = GetComponentsInChildren<MeshRenderer>();
            foreach (var r in renderers)
            {
                var mats = r.materials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i].name.Equals("OutlineMask (Instance)") || mats[i].name.Equals("OutlineFill (Instance)"))
                        continue;

                    mats[i] = SO_ProjectConfig.I.defaultInteractablesConfig.invisibleMaterial;
                }
                r.materials = mats;
            }

            if (TryGetComponent(out outline) == false)
            {
                outline = gameObject.AddComponent<Outline>();
            }

            outline.OutlineColor = Color.green;
            outline.enabled = false;

            Canvas[] canvases = GetComponentsInChildren<Canvas>();
            foreach (var c in canvases)
            {
                c.gameObject.SetActive(false);
            }
        }

        public void SetOutline(bool value) => SetOutline(value, Color.yellow);
        public void SetOutline(bool value, Color color)
        {
            if (TryGetComponent(out outline) == false)
            {
                outline = gameObject.AddComponent<Outline>();
            }

            outline.enabled = value;
            outline.OutlineColor = color;
        }

#if UNITY_EDITOR
        [UnityEditor.CustomEditor(typeof(OriginalComponent)), UnityEditor.CanEditMultipleObjects]
        private class Editor_Component : UnityEditor.Editor { }
#endif
    }
}