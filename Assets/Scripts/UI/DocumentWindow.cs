using System;
using System.Collections.Generic;
using NotMyCompanion.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 펼쳐 본 서류 한 장. 여러 장을 동시에 펼칠 수 있고,
    /// 누르면 맨 앞으로 오며 제목줄을 끌어 옮길 수 있다. 본문의 항목(링크)은 가리키면 밝아지고, 눌러 고를 수 있다.
    /// </summary>
    public class DocumentWindow : MonoBehaviour, IPointerDownHandler, IPointerClickHandler, IPointerMoveHandler,
        IPointerExitHandler, IBeginDragHandler, IDragHandler
    {
        [SerializeField] private InspectionTarget target;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        /// <summary>기록된 생김새로 그리는 초상화. 초상화가 없는 서류는 비워 둔다.</summary>
        [SerializeField] private PortraitView portrait;
        [SerializeField] private Button closeButton;
        [SerializeField] private RectTransform dragHandle;

        private const string HoverMark = "<mark=#C08A2E40>";
        private const float PickPaddingX = 9f;
        private const float PickPaddingY = 2f;

        private RectTransform _rect;
        private Canvas _canvas;
        private bool _dragging;
        private string _body = string.Empty;
        private string _hoveredEntry;
        private string _selectedEntry;
        /// <summary>고른 항목을 두르는 붉은 외곽선. 줄이 바뀌거나 여러 번 나오면 칸마다 하나씩이다.</summary>
        private readonly List<RectTransform> _pickedBoxes = new();
        private readonly List<Image> _pickedFrames = new();
        private bool _pickedBoxesDirty;

        public InspectionTarget Target => target;
        public bool IsOpen => gameObject.activeSelf;

        public event Action<DocumentWindow> Closed;

        /// <summary>본문의 항목을 눌렀다.</summary>
        public event Action<DocumentWindow, EntryKey> EntryClicked;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _canvas = GetComponentInParent<Canvas>();
            closeButton.onClick.AddListener(Close);
        }

        /// <summary>appearance가 null이면 초상화 자리를 빈 채로 둔다.</summary>
        public void Open(string title, string body, AppearanceInfo appearance = null)
        {
            _hoveredEntry = null;
            SetText(title, body);
            if (portrait != null)
            {
                portrait.gameObject.SetActive(appearance != null);
                if (appearance != null) portrait.Show(appearance);
            }

            gameObject.SetActive(true);
            KeepInsideHorizontally();
            BringToFront();
        }

        /// <summary>펼친 채로 글자만 바꾼다. 강조한 항목은 그대로 둔다.</summary>
        public void SetText(string title, string body)
        {
            titleText.text = title;
            _body = body;
            RefreshBody();
        }

        /// <summary>좁은 화면(4:3 등)에서도 닫기 버튼이 보이도록, 펼칠 때 창을 화면 가로 안쪽으로 들인다.</summary>
        private void KeepInsideHorizontally()
        {
            var rect = (RectTransform)transform;
            var limit = Mathf.Max(0f, (((RectTransform)rect.parent).rect.width - rect.rect.width * rect.localScale.x) * 0.5f);
            var pos = rect.anchoredPosition;
            pos.x = Mathf.Clamp(pos.x, -limit, limit);
            rect.anchoredPosition = pos;
        }

        public void Close()
        {
            if (!IsOpen) return;
            gameObject.SetActive(false);
            Closed?.Invoke(this);
        }

        public void BringToFront() => transform.SetAsLastSibling();

        public void OnPointerDown(PointerEventData eventData) => BringToFront();

        /// <summary>고른 항목에 붉은 외곽선을 두른다. null이면 없앤다.</summary>
        public void SetSelectedEntry(EntryKey? entry)
        {
            _selectedEntry = entry?.Id;
            RefreshBody();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.dragging || eventData.button != PointerEventData.InputButton.Left) return;
            if (EntryKey.TryParse(EntryAt(eventData.position, eventData.pressEventCamera), out var entry))
                EntryClicked?.Invoke(this, entry);
        }

        public void OnPointerMove(PointerEventData eventData) => SetHoveredEntry(EntryAt(eventData.position, eventData.enterEventCamera));

        public void OnPointerExit(PointerEventData eventData) => SetHoveredEntry(null);

        private void SetHoveredEntry(string entry)
        {
            if (_hoveredEntry == entry) return;
            _hoveredEntry = entry;
            RefreshBody();
        }

        private string EntryAt(Vector2 screenPosition, Camera eventCamera)
        {
            var index = TMP_TextUtilities.FindIntersectingLink(bodyText, screenPosition, eventCamera);
            return index < 0 ? null : bodyText.textInfo.linkInfo[index].GetLinkID();
        }

        private void RefreshBody()
        {
            bodyText.text = _hoveredEntry != _selectedEntry ? Highlight(_body, _hoveredEntry, HoverMark) : _body;
            _pickedBoxesDirty = true; // 창이 꺼져 있으면 글자 위치를 알 수 없어, 켜진 뒤에 놓는다.
        }

        private void LateUpdate() => GetPickedBoxes();

        /// <summary>고른 항목의 외곽선들. 창이 닫혀 있거나 고른 항목이 없으면 비어 있다.</summary>
        public IReadOnlyList<RectTransform> GetPickedBoxes()
        {
            if (!IsOpen) return Array.Empty<RectTransform>();
            if (!_pickedBoxesDirty) return _pickedBoxes;

            _pickedBoxesDirty = false;
            _pickedBoxes.Clear();
            if (_selectedEntry != null)
            {
                bodyText.ForceMeshUpdate();
                var info = bodyText.textInfo;
                for (var i = 0; i < info.linkCount; i++)
                    if (info.linkInfo[i].GetLinkID() == _selectedEntry) AddPickedBoxes(info, info.linkInfo[i]);
            }

            for (var i = _pickedBoxes.Count; i < _pickedFrames.Count; i++) _pickedFrames[i].gameObject.SetActive(false);
            return _pickedBoxes;
        }

        /// <summary>링크가 걸친 줄마다 외곽선을 하나씩 두른다.</summary>
        private void AddPickedBoxes(TMP_TextInfo info, TMP_LinkInfo link)
        {
            var line = -1;
            float left = 0f, right = 0f;
            for (var i = link.linkTextfirstCharacterIndex; i < link.linkTextfirstCharacterIndex + link.linkTextLength; i++)
            {
                var character = info.characterInfo[i];
                if (!character.isVisible) continue;
                if (character.lineNumber != line)
                {
                    if (line >= 0) AddPickedBox(info.lineInfo[line], left, right);
                    line = character.lineNumber;
                    left = character.origin;
                }

                right = character.xAdvance;
            }

            if (line >= 0) AddPickedBox(info.lineInfo[line], left, right);
        }

        private void AddPickedBox(TMP_LineInfo line, float left, float right)
        {
            if (_pickedBoxes.Count == _pickedFrames.Count) _pickedFrames.Add(CreatePickedFrame());
            var frame = _pickedFrames[_pickedBoxes.Count];
            var rect = frame.rectTransform;
            rect.localPosition = new Vector3((left + right) * 0.5f, (line.ascender + line.descender) * 0.5f);
            rect.sizeDelta = new Vector2(right - left + PickPaddingX * 2f, line.ascender - line.descender + PickPaddingY * 2f);
            frame.gameObject.SetActive(true);
            _pickedBoxes.Add(rect);
        }

        private Image CreatePickedFrame()
        {
            var rect = (RectTransform)new GameObject("PickedFrame", typeof(RectTransform)).transform;
            rect.SetParent(bodyText.transform, false); // 글자 위치를 그대로 쓴다.
            var frame = rect.gameObject.AddComponent<Image>();
            frame.sprite = PlaceholderSprites.RoundedFrame;
            frame.type = Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier = 1.3f;
            frame.color = PickedEntryLine.PickColor;
            frame.raycastTarget = false;
            return frame;
        }

        /// <summary>항목의 링크 안쪽을 형광펜으로 칠한다. 지원서에는 같은 항목이 두 번 나올 수 있다.</summary>
        private static string Highlight(string text, string entry, string mark)
        {
            const string close = "</link>";
            if (entry == null) return text;

            var open = $"<link=\"{entry}\">";
            for (var at = text.IndexOf(open, StringComparison.Ordinal); at >= 0;)
            {
                var start = at + open.Length;
                var end = text.IndexOf(close, start, StringComparison.Ordinal);
                if (end < 0) break;
                text = text.Insert(end, "</mark>").Insert(start, mark);
                at = text.IndexOf(open, end + mark.Length, StringComparison.Ordinal);
            }

            return text;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _dragging = RectTransformUtility.RectangleContainsScreenPoint(dragHandle, eventData.pressPosition, eventData.pressEventCamera);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging) return;

            var scale = _canvas != null ? _canvas.scaleFactor : 1f;
            _rect.anchoredPosition += eventData.delta / scale;
            ClampToParent();
        }

        private void ClampToParent()
        {
            var parent = (RectTransform)_rect.parent;
            var half = parent.rect.size * 0.5f;
            var size = _rect.rect.size * _rect.localScale.x;
            var pos = _rect.anchoredPosition;
            // 창이 화면 밖으로 완전히 나가지 않도록, 제목줄 일부가 항상 보이게 제한한다.
            pos.x = Mathf.Clamp(pos.x, -half.x - size.x * 0.4f, half.x + size.x * 0.4f);
            pos.y = Mathf.Clamp(pos.y, -half.y + size.y * 0.5f - 20f, half.y - size.y * 0.5f);
            _rect.anchoredPosition = pos;
        }
    }
}
