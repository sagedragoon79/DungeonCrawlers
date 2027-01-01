using UnityEngine;
using UnityEngine.EventSystems;

namespace DungeonCrawlers.Game
{
    /// <summary>Tells the menus that a mouse or a finger is on this button, so that it gets the focus there.</summary>
    public sealed class FocusOnPoint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Menus Menus { get; set; }

        public void OnPointerEnter(PointerEventData eventData) => Menus.PointedAt = gameObject;

        public void OnPointerExit(PointerEventData eventData) => Leave();

        /// <summary>Nobody tells a hidden button that the pointer has left.</summary>
        private void OnDisable() => Leave();

        private void Leave()
        {
            if (Menus != null && Menus.PointedAt == gameObject) Menus.PointedAt = null;
        }
    }
}
