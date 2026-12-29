using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>캠프 가운데에 여는 창(치료소, 용병 상세)을 화면에 맞춘다.</summary>
    public static class CampPanelFit
    {
        private const float RosterWidth = 430f;
        private const float EdgeMargin = 10f;

        /// <summary>화면 비율이 달라 자리가 모자라면 목록과 화면 위쪽, 왼쪽을 넘지 않게 창을 줄인다. 창의 기준점은 아래쪽 가운데여야 한다.</summary>
        public static void Fit(RectTransform panel)
        {
            var screen = ((RectTransform)panel.GetComponentInParent<Canvas>().transform).rect;
            var bottom = ((RectTransform)panel.parent).anchoredPosition.y + panel.anchoredPosition.y;
            var heightRoom = screen.height - bottom - EdgeMargin;
            var rightRoom = screen.width / 2f - RosterWidth - EdgeMargin - panel.anchoredPosition.x;
            var leftRoom = screen.width / 2f - EdgeMargin + panel.anchoredPosition.x;
            var scale = Mathf.Min(1f, heightRoom / panel.sizeDelta.y, Mathf.Min(leftRoom, rightRoom) / (panel.sizeDelta.x / 2f));
            panel.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
