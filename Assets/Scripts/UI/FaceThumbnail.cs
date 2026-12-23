using NotMyCompanion.Data;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>초상화를 줄여 머리 부분만 보이게 자른 정사각형 얼굴. 용병 목록과 파티 칸에서 쓴다.</summary>
    public static class FaceThumbnail
    {
        private static readonly Color BackColor = new Color(0.11f, 0.08f, 0.07f);

        // 초상화(520x640)에서 얼굴 중심 높이
        private const float FaceCenterY = 450f;
        private const float BareFaceCenterY = 415f;

        /// <summary>맨얼굴 섬네일.</summary>
        public static RectTransform Create(Transform parent, float size, AppearanceInfo appearance)
            => Create(parent, size, view => view.Show(appearance), BareFaceCenterY);

        /// <summary>직업별 무장 섬네일 (캠프의 보유 용병).</summary>
        public static RectTransform CreateArmored(Transform parent, float size, string job)
            => Create(parent, size, view => view.ShowArmored(job));

        /// <summary>정체를 드러낸 도플갱어의 괴물 얼굴 섬네일 (습격 범인 공개).</summary>
        public static RectTransform CreateMonster(Transform parent, float size)
            => Create(parent, size, view => view.ShowMonster());

        private static RectTransform Create(Transform parent, float size, System.Action<PortraitView> draw,
            float faceCenterY = FaceCenterY)
        {
            var face = new GameObject("Face", typeof(RectTransform)).GetComponent<RectTransform>();
            face.SetParent(parent, false);
            face.sizeDelta = new Vector2(size, size);
            var back = face.gameObject.AddComponent<Image>();
            back.color = BackColor;
            back.raycastTarget = false;
            face.gameObject.AddComponent<RectMask2D>();

            var scale = size / 343f;
            var portraitRect = new GameObject("Portrait", typeof(RectTransform)).GetComponent<RectTransform>();
            portraitRect.SetParent(face, false);
            portraitRect.anchorMin = portraitRect.anchorMax = new Vector2(0.5f, 0f);
            portraitRect.pivot = new Vector2(0.5f, 0f);
            portraitRect.sizeDelta = new Vector2(PortraitView.Width, PortraitView.Height);
            portraitRect.localScale = Vector3.one * scale;
            portraitRect.anchoredPosition = new Vector2(0f, size * 0.5f - faceCenterY * scale);
            draw(portraitRect.gameObject.AddComponent<PortraitView>());
            foreach (var graphic in portraitRect.GetComponentsInChildren<Graphic>())
                graphic.raycastTarget = false;

            return face;
        }
    }
}
