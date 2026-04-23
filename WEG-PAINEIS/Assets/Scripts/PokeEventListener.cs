using Oculus.Interaction;
using UnityEngine;

public class PokeEventListener : MonoBehaviour
{
    [SerializeField] private PokeInteractable pokeInteractable;
    private void Start()
    {
        pokeInteractable.WhenInteractorViewAdded += PokeInteractable_WhenInteractorViewAdded;
        pokeInteractable.WhenInteractorViewRemoved += PokeInteractable_WhenInteractorViewRemoved;
        pokeInteractable.WhenPointerEventRaised += PokeInteractable_WhenPointerEventRaised;
        pokeInteractable.WhenSelectingInteractorViewAdded += PokeInteractable_WhenSelectingInteractorViewAdded;
        pokeInteractable.WhenSelectingInteractorViewRemoved += PokeInteractable_WhenSelectingInteractorViewRemoved;
        pokeInteractable.WhenStateChanged += PokeInteractable_WhenStateChanged;
    }

    private void PokeInteractable_WhenStateChanged(InteractableStateChangeArgs obj)
    {
        //Debug.Log("PokeInteractable_WhenStateChanged");
        Debug.Log(obj.NewState);
    }

    private void PokeInteractable_WhenSelectingInteractorViewRemoved(IInteractorView obj)
    {
        //Debug.Log("PokeInteractable_WhenSelectingInteractorViewRemoved");
        Debug.Log(obj.State);
        Debug.Log(obj.Identifier);
    }

    private void PokeInteractable_WhenSelectingInteractorViewAdded(IInteractorView obj)
    {
        //Debug.Log("PokeInteractable_WhenSelectingInteractorViewAdded");
        Debug.Log(obj.State);
        Debug.Log(obj.Identifier);
    }

    private void PokeInteractable_WhenPointerEventRaised(PointerEvent obj)
    {
        //Debug.Log("PokeInteractable_WhenPointerEventRaised");
        Debug.Log(obj.EventId);
        Debug.Log(obj.Pose);
        Debug.Log(obj.Type);
    }

    private void PokeInteractable_WhenInteractorViewRemoved(IInteractorView obj)
    {
        ////Debug.Log("PokeInteractable_WhenInteractorViewRemoved");
        Debug.Log(obj.State);
        Debug.Log(obj.Identifier);
    }

    private void PokeInteractable_WhenInteractorViewAdded(IInteractorView obj)
    {
        //Debug.Log("PokeInteractable_WhenInteractorViewAdded");
        Debug.Log(obj.State);
        Debug.Log(obj.Identifier);
    }
}
