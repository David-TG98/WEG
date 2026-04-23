using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class SimulateClick : MonoBehaviour
{
    [Button("Simulate Click")]
    public void Simulate()
    {
        GetComponent<Button>().onClick?.Invoke();
    }
}