using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NotMyCompanion.UI
{
    /// <summary>마우스가 올라오고(true) 나가는(false) 것을 알린다.</summary>
    public class PointerHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public event Action<bool> Changed;

        public void OnPointerEnter(PointerEventData eventData) => Changed?.Invoke(true);

        public void OnPointerExit(PointerEventData eventData) => Changed?.Invoke(false);
    }
}
