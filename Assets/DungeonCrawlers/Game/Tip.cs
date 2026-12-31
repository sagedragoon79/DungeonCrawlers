using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace DungeonCrawlers.Game
{
    /// <summary>An explanation of the button it is on. A mouse has to rest there, a finger has to stay down.</summary>
    public sealed class Tip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        /// <summary>Asked for whenever it shows, because most buttons change. Empty for nothing to say.</summary>
        public Func<string> Words { get; set; }
        public TipBox Box { get; set; }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!IsTouch(eventData)) Box.Await(this, TipBox.HoverSeconds);
        }

        public void OnPointerExit(PointerEventData eventData) => Box.Leave(this, IsTouch(eventData));

        public void OnPointerDown(PointerEventData eventData)
        {
            Box.Hide();
            if (IsTouch(eventData)) Box.Await(this, TipBox.HoldSeconds);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (IsTouch(eventData)) Box.Release(this);
        }

        private static bool IsTouch(PointerEventData eventData) => eventData is ExtendedPointerEventData { pointerType: UIPointerType.Touch };
    }
}
