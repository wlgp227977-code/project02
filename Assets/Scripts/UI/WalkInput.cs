using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>방에서 걷는 조작. 이동 키(Player/Move)나, UI와 횃불이 아닌 방 화면을 누르고 있는 것으로 걷는다.</summary>
    public sealed class WalkInput
    {
        private const float DeadZone = 0.2f;

        private readonly InputAction _move = InputSystem.actions.FindAction("Player/Move");
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();

        /// <summary>오른쪽이면 1, 왼쪽이면 -1, 걷지 않으면 0.</summary>
        public int Read()
        {
            var x = _move.ReadValue<Vector2>().x;
            if (Mathf.Abs(x) > DeadZone) return x > 0f ? 1 : -1;

            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.isPressed) return 0;
            var position = pointer.position.ReadValue();
            if (IsOverControl(position)) return 0;
            return position.x > Screen.width * 0.5f ? 1 : -1;
        }

        /// <summary>월드의 유닛도 누를 수 있어서 EventSystem.IsPointerOverGameObject로는 UI와 구분되지 않는다.</summary>
        private bool IsOverControl(Vector2 position)
        {
            var events = EventSystem.current;
            if (events == null) return false;
            events.RaycastAll(new PointerEventData(events) { position = position }, _hits);
            return _hits.Exists(hit => hit.module is GraphicRaycaster || hit.gameObject.TryGetComponent<StageButton>(out _));
        }
    }
}
