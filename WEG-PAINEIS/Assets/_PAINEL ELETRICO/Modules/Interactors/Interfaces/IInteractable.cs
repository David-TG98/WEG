using UnityEngine;

namespace TechDemo.EletricPanel
{
    public interface IInteractable : IHoverable
    {
        public void OnInteract(Transform pointer);
        public void UpdatePosition(Transform pointer);
        public void OnRelease();
    }
}