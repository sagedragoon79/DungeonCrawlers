using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DungeonCrawlers.Game
{
    /// <summary>Reacts the moment it is touched. A normal button waits for the finger to lift, which feels late in a fight.</summary>
    public sealed class PressButton : MonoBehaviour, IPointerDownHandler
    {
        public event Action Pressed;

        public void OnPointerDown(PointerEventData eventData) => Pressed?.Invoke();
    }
}
