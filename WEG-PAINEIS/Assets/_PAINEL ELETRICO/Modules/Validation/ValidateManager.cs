using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Wire.Soft;
namespace TechDemo.EletricPanel
{
    public class ValidateManager : MonoBehaviour
    {
        public static List<string> correctParts = new();
        public static List<string> incorrectParts = new();
        public static List<(string, string)> correctConnections = new();
        public static List<(string, string)> incorrectConnections = new();
        public static bool IsInValidation { get; set; }

        [Button("Validate")]
        public static void Validate(bool practice)
        {
            IsInValidation = true;

            PanelInteractableComponent[] components = FindObjectsByType<PanelInteractableComponent>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            (List<(string, string)>, List<(string, string)>) cableValidation = VerifyCableConnections(
                ActivitySpawnerController_EletricPanel.CurrentActivity, practice);

            correctParts = new();
            incorrectParts = new();

            foreach (PanelInteractableComponent item in components)
            {
                if (item.IsCorrect)
                    correctParts.Add(item.name);
                else
                    incorrectParts.Add(item.name);

                if (practice)
                    item.ActivateOutline();
            }

            correctConnections = cableValidation.Item1;
            incorrectConnections = cableValidation.Item2;

            IsInValidation = false;
        }

        public static void ResetValidation()
        {
            PanelInteractableComponent[] components = FindObjectsByType<PanelInteractableComponent>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            foreach (PanelInteractableComponent item in components)
            {
                item.DeactivateOutline();
            }

            ResetCableValidations();
            ComponentPlacementTracker.UpdateLastComponentValidation();

            IsInValidation = false;
        }

        public static List<(string, string, CableComponent)> GetAllCables()
        {
            return FindObjectsByType<CableSpawner>(FindObjectsSortMode.None)
                .SelectMany(x => x.GetLinkedCablesCodes)
                .ToList();
        }

        public static void ResetCableValidations()
        {
            foreach (var item in GetAllCables())
            {
                item.Item3.Neutralize();
            }
        }

        public static (List<(string, string)>, List<(string, string)>) VerifyCableConnections(SO_Activity activity, bool validate)
        {
            List<(string, string, CableComponent)> cables = GetAllCables();
            cables = cables.Where(x => !string.IsNullOrEmpty(x.Item1) && !string.IsNullOrEmpty(x.Item2)).ToList();

            List<(string, string)> correctConnections = new();
            List<(string, string)> incorrectConnections = new();
            List<(string, string)> missingConnections = new();

            // Check each cable against expected connections
            for (int i = 0; i < cables.Count; i++)
            {
                bool correct = false;
                for (int j = 0; j < activity.cableConnections.Count; j++)
                {
                    if ((cables[i].Item1 == activity.cableConnections[j].inCode && cables[i].Item2 == activity.cableConnections[j].outCode)
                        || (cables[i].Item2 == activity.cableConnections[j].inCode && cables[i].Item1 == activity.cableConnections[j].outCode))
                    {
                        if (validate)
                            cables[i].Item3.IsCorrect = true;
                        correctConnections.Add((activity.cableConnections[j].inCode, activity.cableConnections[j].outCode));
                        correct = true;
                        break;
                    }
                }
                if (!correct)
                {
                    if (validate)
                        cables[i].Item3.IsCorrect = false;
                    incorrectConnections.Add((cables[i].Item1, cables[i].Item2));
                }
                cables[i].Item3.Activate();
            }

            // Check for missing expected connections
            for (int i = 0; i < activity.cableConnections.Count; i++)
            {
                bool found = false;
                for (int j = 0; j < cables.Count; j++)
                {
                    if ((cables[j].Item1 == activity.cableConnections[i].inCode && cables[j].Item2 == activity.cableConnections[i].outCode)
                        || (cables[j].Item2 == activity.cableConnections[i].inCode && cables[j].Item1 == activity.cableConnections[i].outCode))
                    {
                        found = true;
                        break;
                    }
                }
                if (!found)
                    missingConnections.Add((activity.cableConnections[i].inCode, activity.cableConnections[i].outCode));
            }

            List<(string, string)> allIncorrect = new();
            allIncorrect.AddRange(incorrectConnections);
            allIncorrect.AddRange(missingConnections);

            return (correctConnections, allIncorrect);
        }
    }
}