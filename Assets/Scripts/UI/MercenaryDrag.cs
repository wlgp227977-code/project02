using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>용병을 끌어 옮길 수 있는 화면(캠프, 던전의 파티 구성). CampDragItem과 CampDropTarget이 부모에서 찾아 부른다.</summary>
    public interface IMercenaryDragOwner
    {
        void BeginDrag(string adventurerId, PointerEventData eventData);
        void MoveDrag(PointerEventData eventData);
        void EndDrag();
        void DropOn(CampDropZone zone, int number);
        void HoverTarget(CampDropZone zone, int number, bool entered);

        /// <summary>오른쪽 클릭으로 용병을 지금 자리에서 뺀다.</summary>
        void SendToCamp(string adventurerId);
    }

    /// <summary>끌고 있는 용병 한 명과, 마우스를 따라다니는 그림.</summary>
    public sealed class MercenaryDrag
    {
        private static readonly Color BackColor = new Color(0.36f, 0.25f, 0.17f, 0.9f);
        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);

        private readonly RectTransform _layer;
        private RectTransform _ghost;

        /// <summary>끌고 있는 용병의 id. 끌고 있지 않으면 null.</summary>
        public string AdventurerId { get; private set; }

        /// <param name="layer">그림을 올려 둘 영역.</param>
        public MercenaryDrag(RectTransform layer)
        {
            _layer = layer;
        }

        /// <summary>
        /// 끌던 줄이 사라지거나 게임 창 밖에서 버튼을 떼면 OnEndDrag가 오지 않아 끌던 그림이 화면에 남는다.
        /// 놓기(OnDrop)는 Update에서 먼저 처리되므로 LateUpdate에서 확인하고, true면 취소한다.
        /// </summary>
        public bool IsAbandoned
        {
            get
            {
                if (AdventurerId == null) return false;
                var pointer = Pointer.current;
                return pointer == null || !pointer.press.isPressed;
            }
        }

        public void Begin(AdventurerData adventurer, PointerEventData eventData)
        {
            Cancel();
            AdventurerId = adventurer.id;
            // 끌다가 제자리에 놓아도 클릭으로 처리되지 않게 한다.
            eventData.eligibleForClick = false;

            _ghost = NewUi("DragGhost", _layer);
            _ghost.sizeDelta = new Vector2(300f, 110f);
            var back = _ghost.gameObject.AddComponent<Image>();
            back.sprite = PlaceholderSprites.Rounded;
            back.type = Image.Type.Sliced;
            back.color = BackColor;
            back.raycastTarget = false;
            var face = FaceThumbnail.CreateArmored(_ghost, 90f, adventurer.displayIdentity.job);
            face.anchorMin = face.anchorMax = new Vector2(0f, 0.5f);
            face.pivot = new Vector2(0f, 0.5f);
            face.anchoredPosition = new Vector2(10f, 0f);

            var name = NewUi("Name", _ghost).gameObject.AddComponent<TextMeshProUGUI>();
            name.text = adventurer.displayIdentity.NameText;
            name.fontSize = 30f;
            name.color = LightText;
            name.fontStyle = FontStyles.Bold;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            name.raycastTarget = false;
            name.rectTransform.anchorMin = Vector2.zero;
            name.rectTransform.anchorMax = Vector2.one;
            name.rectTransform.offsetMin = new Vector2(112f, 0f);
            name.rectTransform.offsetMax = new Vector2(-10f, 0f);
            name.alignment = TextAlignmentOptions.Left;

            Move(eventData);
        }

        public void Move(PointerEventData eventData)
        {
            if (_ghost == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _layer, eventData.position, eventData.pressEventCamera, out var local);
            _ghost.anchoredPosition = local;
        }

        public void Cancel()
        {
            AdventurerId = null;
            if (_ghost != null) Object.Destroy(_ghost.gameObject);
            _ghost = null;
        }

        private static RectTransform NewUi(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }
    }
}
