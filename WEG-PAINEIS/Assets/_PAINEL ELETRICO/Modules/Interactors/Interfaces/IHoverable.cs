using UnityEngine;

namespace TechDemo.EletricPanel
{
    public interface IHoverable
    {
        public void OnHoverEnter();
        public void OnHoverExit();
        public void OnHoverUpdate(RaycastHit raycastHit);
    }
}