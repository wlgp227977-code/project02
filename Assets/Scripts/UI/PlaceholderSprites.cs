using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 에셋이 준비되기 전까지 쓰는 임시 도형 스프라이트(원, 둥근 사각형)를 실행 중에 만든다.
    /// </summary>
    public static partial class PlaceholderSprites
    {
        private const int CircleSize = 128;
        private const int RoundedSize = 64;
        private const int RoundedRadius = 16;

        [AutoStaticsCleanup] private static Sprite _circle;
        [AutoStaticsCleanup] private static Sprite _rounded;
        [AutoStaticsCleanup] private static Sprite _roundedFrame;
        [AutoStaticsCleanup] private static Sprite _glow;
        [AutoStaticsCleanup] private static Sprite _circleOutline;
        [AutoStaticsCleanup] private static Sprite _square;
        [AutoStaticsCleanup] private static Sprite _vignette;
        [AutoStaticsCleanup] private static Sprite _shadow;

        private const int FrameThickness = 6;

        /// <summary>Glow 스프라이트의 가장자리에서 빛이 사라지기까지의 폭.</summary>
        public const int GlowRadius = 28;

        public static Sprite Circle => _circle != null ? _circle : _circle = CreateCircle();

        /// <summary>한 변이 월드의 1 단위인 흰 사각형. SpriteRenderer로 색만 칠할 때 쓴다 (UI는 그림 없는 Image면 된다).</summary>
        public static Sprite Square => _square != null ? _square : _square = CreateSquare();

        /// <summary>9-슬라이스 테두리가 있는 둥근 사각형. Image.type = Sliced로 쓴다.</summary>
        public static Sprite Rounded => _rounded != null ? _rounded : _rounded = CreateRounded(false);

        /// <summary>Rounded와 같은 모양의 속이 빈 테두리 (두께 FrameThickness). Image.type = Sliced로 쓴다.</summary>
        public static Sprite RoundedFrame => _roundedFrame != null ? _roundedFrame : _roundedFrame = CreateRounded(true);

        /// <summary>가장자리로 갈수록 부드럽게 사라지는 사각형 빛. Image.type = Sliced로 쓴다.</summary>
        public static Sprite Glow => _glow != null ? _glow : _glow = CreateGlow();

        /// <summary>원 둘레의 빛나는 외곽선. 안쪽은 비어 있다. 원 크기의 CircleOutlineScale배로 놓으면 원에 꼭 맞는다.</summary>
        public static Sprite CircleOutline => _circleOutline != null ? _circleOutline : _circleOutline = CreateCircleOutline();

        public const float CircleOutlineScale = (OutlinedDiameter + BuildingHoverGlow.OutlineMargin * 2f) / OutlinedDiameter;

        private const float OutlinedDiameter = 150f; // 외곽선 굵기의 기준이 되는 원의 지름

        private static Sprite CreateCircleOutline()
        {
            const float pixelsPerUnit = 2f; // 큰 화면에서도 선이 또렷하도록 두 배로 그린다.
            var size = Mathf.RoundToInt(OutlinedDiameter * CircleOutlineScale * pixelsPerUnit);
            var center = Vector2.one * (size * 0.5f);
            var tex = NewTexture(size);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / pixelsPerUnit - OutlinedDiameter * 0.5f;
                var color = BuildingHoverGlow.OutlineColorAt(distance, 1f);
                color.a *= Mathf.Clamp01(distance + 1.5f); // 원의 가장자리와 틈이 생기지 않게 살짝 겹친다.
                tex.SetPixel(x, y, color);
            }

            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "Placeholder Circle Outline";
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        private static Sprite CreateGlow()
        {
            const int size = GlowRadius * 2 + 4;
            var tex = NewTexture(size);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                var inner = new Vector2(Mathf.Clamp(p.x, GlowRadius, size - GlowRadius), Mathf.Clamp(p.y, GlowRadius, size - GlowRadius));
                var alpha = Mathf.Clamp01(1f - Vector2.Distance(p, inner) / GlowRadius);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
            }

            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, Vector4.one * GlowRadius);
            sprite.name = "Placeholder Glow";
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        /// <summary>가운데는 비어 있고 바깥으로 갈수록 짙어지는 사각형. 화면을 어둡게 덮을 때 쓴다.</summary>
        public static Sprite Vignette => _vignette != null ? _vignette : _vignette = CreateVignette();

        private static Sprite CreateVignette()
        {
            const int size = 128;
            var center = Vector2.one * (size * 0.5f);
            var tex = NewTexture(size);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / center.x;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, (distance - 0.25f) / 0.85f)));
            }

            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = "Placeholder Vignette";
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        /// <summary>가운데는 고르게 짙고 가장자리만 흐린 원. 납작하게 늘여 바닥의 그림자로 쓴다.</summary>
        public static Sprite Shadow => _shadow != null ? _shadow : _shadow = CreateShadow();

        private static Sprite CreateShadow()
        {
            const int size = 128;
            var center = Vector2.one * (size * 0.5f);
            var tex = NewTexture(size);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / center.x;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, (distance - 0.55f) / 0.45f)));
            }

            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = "Placeholder Shadow";
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        private static Sprite CreateSquare()
        {
            const int size = 4;
            var tex = NewTexture(size);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
                tex.SetPixel(x, y, Color.white);

            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            sprite.name = "Placeholder Square";
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        private static Sprite CreateCircle()
        {
            var tex = NewTexture(CircleSize);
            var r = CircleSize * 0.5f;
            for (var y = 0; y < CircleSize; y++)
            for (var x = 0; x < CircleSize; x++)
            {
                var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d)));
            }

            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, CircleSize, CircleSize), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "Placeholder Circle";
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        private static Sprite CreateRounded(bool frameOnly)
        {
            var tex = NewTexture(RoundedSize);
            for (var y = 0; y < RoundedSize; y++)
            for (var x = 0; x < RoundedSize; x++)
            {
                var px = x + 0.5f;
                var py = y + 0.5f;
                var cx = Mathf.Clamp(px, RoundedRadius, RoundedSize - RoundedRadius);
                var cy = Mathf.Clamp(py, RoundedRadius, RoundedSize - RoundedRadius);
                var d = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                var alpha = Mathf.Clamp01(RoundedRadius - d);
                // 테두리만: 같은 모서리 중심에서 반지름을 두께만큼 줄인 안쪽을 비운다.
                if (frameOnly) alpha *= 1f - Mathf.Clamp01(RoundedRadius - FrameThickness - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }

            tex.Apply();
            var border = new Vector4(RoundedRadius, RoundedRadius, RoundedRadius, RoundedRadius);
            var sprite = Sprite.Create(tex, new Rect(0, 0, RoundedSize, RoundedSize), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, border);
            sprite.name = frameOnly ? "Placeholder Rounded Frame" : "Placeholder Rounded";
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        private static Texture2D NewTexture(int size)
        {
            return new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
        }
    }
}
