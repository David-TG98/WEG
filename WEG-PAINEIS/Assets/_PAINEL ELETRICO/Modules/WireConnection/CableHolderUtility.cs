using System.Collections.Generic;
using UnityEngine;

namespace TechDemo.EletricPanel
{
    public class CableHolderUtility : MonoBehaviour
    {
        [SerializeField] private SO_Activity activity;
        [SerializeField] public Enviroment enviroment;
        public enum Enviroment { pallet, workbench, nothing }

#if UNITY_EDITOR
        public void RenameAllCableComponents()
        {
            var components = GetComponentsInChildren<CableSpawner>(includeInactive: true);
            foreach (var component in components)
            {
                component.gameObject.name = component.GetCableSlotCode();
                UnityEditor.EditorUtility.SetDirty(component.gameObject);
            }
            Debug.Log($"Renamed {components.Length} cable components");
        }

        public void SpawnAll()
        {
            if (!Application.isPlaying)
                return;

            var components = GetComponentsInChildren<CableSpawner>(includeInactive: true);
            foreach (var component in components)
            {
                if (component.linkedObjectConnection.hasObjectLink)
                {
                    component.linkedObjectConnection.linkedObject.gameObject.SetActive(true);
                    component.Spawn(hide: true);
                }
                else
                {
                    component.Spawn();
                }
            }
            Debug.Log($"Spawned {components.Length} cables");
        }

        public void Validate(ref List<string> foundedCodes, ref List<string> missingCodes)
        {
            if (activity == null)
            {
                Debug.Log("Activity ScriptableObject is not assigned!");
                return;
            }

            var components = GetComponentsInChildren<CableSpawner>(includeInactive: true);

            foreach (var connection in activity.cableConnections)
            {
                // Check inCode
                bool inCodeFound = false;
                foreach (var component in components)
                {
                    var cableSlotCode = component.GetCableSlotCode();
                    if (cableSlotCode.Equals(connection.inCode))
                    {
                        inCodeFound = true;
                        if (!foundedCodes.Contains(connection.inCode))
                        {
                            foundedCodes.Add(connection.inCode);
                        }
                        break;
                    }
                }
                if (!inCodeFound && !missingCodes.Contains(connection.inCode))
                {
                    missingCodes.Add(connection.inCode);
                }

                // Check outCode
                bool outCodeFound = false;
                foreach (var component in components)
                {
                    var cableSlotCode = component.GetCableSlotCode();
                    if (cableSlotCode.Equals(connection.outCode))
                    {
                        outCodeFound = true;
                        if (!foundedCodes.Contains(connection.outCode))
                        {
                            foundedCodes.Add(connection.outCode);
                        }
                        break;
                    }
                }
                if (!outCodeFound && !missingCodes.Contains(connection.outCode))
                {
                    missingCodes.Add(connection.outCode);
                }
            }

            //Debug.Log($"Validation complete: {foundedCodes.Count} found, {missingCodes.Count} missing");
        }
#endif
    }
}