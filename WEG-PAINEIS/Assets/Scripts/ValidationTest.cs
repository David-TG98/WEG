using System.Collections.Generic;
using UnityEngine;
namespace TechDemo.EletricPanel
{
    public class ValidationTest : MonoBehaviour
    {
        [Button("Validate")]
        private void Validate()
        {
            var panels = GetComponentsInChildren<CableHolderUtility>(includeInactive: true);

            foreach (var panel in panels)
            {
                Debug.Log($"Validating {panel.name}");
                var cableComponents = panel.GetComponentsInChildren<CableSpawner>(includeInactive: true);
                List<string> cables = new List<string>();

                foreach (var c in cableComponents)
                {
                    if (cables.Contains(c.GetCableSlotCode()))
                    {
                        Debug.Log($"{panel.name}/{c.GetCableSlotCode()} is duplicated".PaintText("red"));
                    }

                    if (c.gameObject.layer != 6)
                    {
                        Debug.Log($"{panel.name}/{c.GetCableSlotCode()} is in the wrong layer".PaintText("red"));
                    }

                    cables.Add(c.GetCableSlotCode());
                }

                var originalComponents = panel.GetComponentsInChildren<OriginalComponent>(includeInactive: true);
                foreach (var oc in originalComponents)
                {
                    if (oc.gameObject.layer != 7)
                    {
                        Debug.Log($"{panel.name}/{oc.name} is in the wrong layer".PaintText("red"));
                    }

                    if (oc.GetComponentsInChildren<Collider>().Length == 0)
                    {
                        Debug.Log($"{panel.name}/{oc.name} has no collider".PaintText("red"));
                    }
                }
            }
        }
    }
}