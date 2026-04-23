using System.Collections.Generic;
using UnityEngine;

namespace TechDemo.EletricPanel
{

public class ComponentHolder_Button : MonoBehaviour, IIconDraw
{
    [field: SerializeField] public bool AnyPosition { get; private set; }

    public string IconName => "Icon_Active";
    public bool HasIcon { get; set; } = true;

    [HideInInspector] public List<PanelInteractableComponent_Button> buttonComponents = new List<PanelInteractableComponent_Button>();
    private List<Transform> linkedSlots = new List<Transform>();

    private void OnEnable()
    {
        //buttonComponents.Clear();
        linkedSlots.Clear();
    }

    public void AddAs(PanelInteractableComponent_Button buttonComponent)
    {
        buttonComponents.Add(buttonComponent);
    }

    public void AddLinkedSlot(Transform linkedSlot)
    {
        linkedSlots.Add(linkedSlot);
    }

    public void RemoveLinkedSlot(Transform linkedSlot)
    {
        if (!linkedSlots.Contains(linkedSlot))
            return;

        linkedSlots.Remove(linkedSlot);
    }

    public bool SlotIsAlreadyLinked(Transform linkSlot)
    {
        return linkedSlots.Contains(linkSlot);
    }
}
}