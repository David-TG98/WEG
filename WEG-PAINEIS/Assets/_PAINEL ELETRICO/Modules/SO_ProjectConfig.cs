using UnityEngine;

[CreateAssetMenu(fileName = "SO_ProjectConfig", menuName = "ScriptableObjects/SO_ProjectConfig")]
public class SO_ProjectConfig : SO_Singleton<SO_ProjectConfig>
{
    public SO_InteractablesConfig defaultInteractablesConfig;
    public LayerMask layerMask_Components;
    public LayerMask layerMask_Trail;
    public bool offlineBuild;
    public float trailComponentRange;
}