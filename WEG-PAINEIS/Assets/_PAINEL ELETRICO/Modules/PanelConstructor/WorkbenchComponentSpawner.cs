using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace TechDemo.EletricPanel
{
    public class WorkbenchComponentSpawner : MonoBehaviour
    {
        [SerializeField] private Transform holder;
        [SerializeField] private float maxLenght;
        [SerializeField] private Vector3 spacing;
        [SerializeField] private Vector3 offset;

        private SO_Activity currenctActivity;
        private Dictionary<SO_Activity, List<GameObject>> activityWithModels = new();
        private Transform lastPanel;

        private void OnEnable()
        {
            ActivitySpawnerController_EletricPanel.OnStartActivity += ActivityController_OnStartActivity;
        }

        private void OnDisable()
        {
            ActivitySpawnerController_EletricPanel.OnStartActivity -= ActivityController_OnStartActivity;
        }

        private void ActivityController_OnStartActivity(SO_Activity activity, Transform painel)
        {
            var components = painel.GetComponentsInChildren<OriginalComponent>().Where(x => !x.GetComponent<PanelInteractableComponent>()).ToArray();
            var foundedParts = SortForBounds(components);

            if (currenctActivity != activity)
            {
                currenctActivity = activity;

                for (int i = 0; i < holder.childCount; i++)
                {
                    if (holder.GetChild(i).TryGetComponent(out PanelInteractableComponent comp))
                    {
                        comp.ExternalReturnToDefaultPosition();
                    }
                    holder.GetChild(i).gameObject.SetActive(false);
                }

                if (lastPanel != null)
                {
                    foreach (var item in lastPanel.GetComponentsInChildren<PanelInteractableComponent>())
                    {
                        item.ExternalReturnToDefaultPosition();
                        item.gameObject.SetActive(false);
                    }
                }
            }


            if (!activityWithModels.ContainsKey(currenctActivity))
                activityWithModels.Add(currenctActivity, new());

            float right = offset.x;
            float forward = offset.z;
            float maxSizeZ = 0;

            for (int i = 0; i < foundedParts.Length; i++)
            {
                GameObject dp = activityWithModels[currenctActivity].Count > i
                    ? activityWithModels[currenctActivity][i]
                    : null;

                if (dp == null)
                {
                    OriginalComponent part = foundedParts[i];
                    var d = part.HandleDuplicationState();
                    activityWithModels[currenctActivity].Add(d);

                    d.SetActive(true);
                    d.transform.SetParent(holder);

                    var bounds = d.GetCombinedWorldBounds();
                    d.transform.localPosition = new Vector3(right + (bounds.size.x / 2), offset.y + (bounds.size.y / 2), forward + (bounds.size.z / 2));
                    right += spacing.x + bounds.size.z;
                    maxSizeZ = Mathf.Max(maxSizeZ, bounds.size.y);

                    //d.transform.forward = holder.up;
                    //Physics.SyncTransforms();

                    if (right >= maxLenght)
                    {
                        right = offset.x;
                        forward += maxSizeZ + spacing.z;
                        maxSizeZ = 0;
                    }
                }
                else
                {
                    dp.SetActive(true);
                    foreach (CableSpawner cable in dp.GetComponentsInChildren<CableSpawner>())
                    {
                        cable.UnLinkAll();
                    }
                    dp.GetComponent<PanelInteractableComponent>().ExternalReturnToDefaultPosition();
                }
            }

            lastPanel = painel;
        }

        private OriginalComponent[] SortForBounds(OriginalComponent[] foundedParts)
        {
            return foundedParts.OrderBy(part =>
            {
                Bounds bounds = part.transform.GetCombinedBounds();
                return bounds.size.x * bounds.size.z;
            }).ToArray();
        }

        private void OnDrawGizmos()
        {
            Gizmos.DrawLine(holder.position + offset, holder.position + holder.right * maxLenght + offset);
        }
    }
}