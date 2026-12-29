using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NotMyCompanion.UI
{
    /// <summary>월드에 놓여 누를 수 있는 물건 (횃불). 누르고 있어도 걷지 않는다 (WalkInput).</summary>
    public class StageButton : MonoBehaviour, IPointerDownHandler
    {
        private Action _onPress;

        /// <param name="area">누를 수 있는 범위. 이 오브젝트를 기준으로 한다.</param>
        public void Listen(Rect area, Action onPress)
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
