using DG.Tweening;
using UnityEngine;

[CreateAssetMenu(fileName = "SO_InteractablesConfig", menuName = "ScriptableObjects/SO_InteractablesConfig")]
public class SO_InteractablesConfig : ScriptableObject
{
    public float duration;
    public Ease ease;
    public float detectionRange;
    public float forwardDistance;
    public float trailObjectDistanceTreshold;
    public Material invisibleMaterial;
}