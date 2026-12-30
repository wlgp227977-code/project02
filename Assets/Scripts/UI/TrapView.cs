using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NotMyCompanion.UI
{
    /// <summary>방에 놓인 함정에서 누르기를 받는다. 누르고 있으면 걷기도 하므로, 떼기를 기다리지 않고 누르는 순간 반응한다.</summary>
    public class TrapView : MonoBehaviour, IPointerDownHandler
    {
        private Action _onPress;

        /// <param name="area">누를 수 있는 범위. 이 오브젝트를 기준으로 한다.</param>
        public void Listen(Bounds area, Action onPress)
        {
            _onPress = onPress;
            var target = gameObject.AddComponent<BoxCollider2D>();
            target.offset = area.center;
            target.size = area.size;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) _onPress();
        }
    }
}
