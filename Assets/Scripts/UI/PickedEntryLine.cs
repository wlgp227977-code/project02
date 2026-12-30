using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>두 서류에서 짚은 항목의 외곽선끼리 잇는 꺾은선. 창을 끌면 따라가고, 한쪽 창이 닫히면 보이지 않는다.</summary>
    public class PickedEntryLine : MonoBehaviour
    {
        /// <summary>고른 항목의 외곽선과 연결선의 색.</summary>
        public static readonly Color PickColor = new Color(0.90f, 0.10f, 0.08f);

        private const float Thickness = 5f;
        private const int SegmentCount = 3;

        private readonly RectTransform[] _lines = new RectTransform[SegmentCount];
        private DocumentWindow _first;
        private DocumentWindow _second;

        /// <summary>숨긴 채로 만든다. documentLayer 바로 앞에 그린다.</summary>
        public static PickedEntryLine Create(Transform documentLayer)
        {
            var go = new GameObject("PickedEntryLine", typeof(RectTransform));
            go.SetActive(false);
            var rect = (RectTransform)go.transform;
            rect.SetParent(documentLayer.parent, false);
            rect.SetSiblingIndex(documentLayer.GetSiblingIndex() + 1);

            var line = go.AddComponent<PickedEntryLine>();
            for (var i = 0; i < SegmentCount; i++) line._lines[i] = Segment(rect);
            return line;
        }

        public void Show(DocumentWindow first, DocumentWindow second)
        {
            _first = first;
            _second = second;
            gameObject.SetActive(true);
            Refresh();
        }

        public void Hide() => gameObject.SetActive(false);

        private void LateUpdate() => Refresh();

        private void Refresh()
        {
            var found = TryFindClosest(out var a, out var b);
            var horizontal = found && (a.xMax < b.xMin || b.xMax < a.xMin);
            // 외곽선끼리 겹치면 이을 틈이 없다.
            var visible = horizontal || found && (a.yMax < b.yMin || b.yMax < a.yMin);
            for (var i = 0; i < SegmentCount; i++)
            {
                _lines[i].gameObject.SetActive(visible);
            }

            if (!visible) return;

            // 마주 보는 변의 가운데에서 나와 중간에서 한 번 꺾는다.
            Vector2 start, end, corner1, corner2;
            if (horizontal)
            {
                var aIsLeft = a.xMax < b.xMin;
                start = new Vector2(aIsLeft ? a.xMax : a.xMin, a.center.y);
                end = new Vector2(aIsLeft ? b.xMin : b.xMax, b.center.y);
                var middle = (start.x + end.x) * 0.5f;
                corner1 = new Vector2(middle, start.y);
                corner2 = new Vector2(middle, end.y);
            }
            else
            {
                var aIsBelow = a.yMax < b.yMin;
                start = new Vector2(a.center.x, aIsBelow ? a.yMax : a.yMin);
                end = new Vector2(b.center.x, aIsBelow ? b.yMin : b.yMax);
                var middle = (start.y + end.y) * 0.5f;
                corner1 = new Vector2(start.x, middle);
                corner2 = new Vector2(end.x, middle);
            }

            Place(0, start, corner1);
            Place(1, corner1, corner2);
            Place(2, corner2, end);
        }

        /// <summary>지원서에서는 한 항목이 여러 칸일 수 있어 가장 가까운 두 칸을 고른다.</summary>
        private bool TryFindClosest(out Rect a, out Rect b)
        {
            a = b = default;
            var best = float.MaxValue;
            foreach (var first in _first.GetPickedBoxes())
            foreach (var second in _second.GetPickedBoxes())
            {
                var firstRect = ToLocal(first);
                var secondRect = ToLocal(second);
                var distance = (firstRect.center - secondRect.center).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                a = firstRect;
                b = secondRect;
            }

            return best < float.MaxValue;
        }

        private Rect ToLocal(RectTransform box)
        {
            var rect = box.rect;
            Vector2 min = transform.InverseTransformPoint(box.TransformPoint(rect.min));
            Vector2 max = transform.InverseTransformPoint(box.TransformPoint(rect.max));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>가로나 세로로 곧은 한 토막. 꺾이는 곳이 비지 않게 굵기의 절반만큼 양 끝을 늘린다.</summary>
        private void Place(int index, Vector2 from, Vector2 to)
        {
            var size = new Vector2(Mathf.Abs(to.x - from.x), Mathf.Abs(to.y - from.y)) + Vector2.one * Thickness;
            _lines[index].localPosition = (from + to) * 0.5f;
            _lines[index].sizeDelta = size;
        }

        private static RectTransform Segment(Transform parent)
        {
            var rect = (RectTransform)new GameObject("Line", typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = PickColor;
            image.raycastTarget = false;
            return rect;
        }
    }
}
