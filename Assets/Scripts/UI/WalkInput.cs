using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>방에서 걷는 조작. 이동 키(Player/Move)나, 방 화면의 빈 곳을 누르고 있는 것으로 걷는다. UI나 횃불, 유닛을 누르면 걷지 않는다.</summary>
    public sealed class WalkInput
    {
        private const float DeadZone = 0.2f;

        private readonly InputAction _move = InputSystem.actions.FindAction("Player/Move");
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private bool _isPressed;
        private bool _startedOnUnit; // 유닛에서 누르기 시작했으면 뗄 때까지 걷지 않는다. 걷다가 유닛이 포인터 밑으로 오는 것은 괜찮다.

        /// <summary>오른쪽이면 1, 왼쪽이면 -1, 걷지 않으면 0. 누르기 시작한 곳을 놓치지 않게 걷는 동안 매 프레임 부른다.</summary>
        public int Read()
        {
            var pointer = Pointer.current;
            var isNewPress = pointer != null && pointer.press.isPressed && (!_isPressed || pointer.press.wasPressedThisFrame);
            _isPressed = pointer != null && pointer.press.isPressed;
            var position = _isPressed ? pointer.position.ReadValue() : Vector2.zero;
            if (isNewPress) _startedOnUnit = IsOver(position, hit => hit.gameObject.TryGetComponent<BattleUnitView>(out _));

            var x = _move.ReadValue<Vector2>().x;
            if (Mathf.Abs(x) > DeadZone) return x > 0f ? 1 : -1;

            if (!_isPressed || _startedOnUnit) return 0;
            if (IsOver(position, hit => hit.module is GraphicRaycaster || hit.gameObject.TryGetComponent<StageButton>(out _))) return 0;
            return position.x > Screen.width * 0.5f ? 1 : -1;
        }

        /// <summary>월드의 유닛도 누를 수 있어서 EventSystem.IsPointerOverGameObject로는 UI와 구분되지 않는다.</summary>
        private bool IsOver(Vector2 position, Predicate<RaycastResult> match)
        {
            var events = EventSystem.current;
            if (events == null) return false;
            events.RaycastAll(new PointerEventData(events) { position = position }, _hits);
            return _hits.Exists(match);
        }
    }
}
