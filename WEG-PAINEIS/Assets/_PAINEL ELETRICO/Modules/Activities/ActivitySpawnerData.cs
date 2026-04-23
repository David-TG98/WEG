using System;
using UnityEngine;

public class ActivitySpawnerData : MonoBehaviour
{
    [Serializable]
    public struct ActivityConjunt
    {
        public SO_Activity activity;
        public GameObject activityObj;
        public string activityId;
    }

    [field: SerializeField] public GameObject Obj_pallet { get; private set; }
    //[field: SerializeField] public GameObject Obj_workbench { get; private set; }
    [field: SerializeField] public ActivityConjunt[] ActivityConjuntData { get; private set; }
}