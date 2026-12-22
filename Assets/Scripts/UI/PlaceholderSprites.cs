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

        private const int FrameThickness = 6;

        /// <summary>Glow 스프라이트의 가장자리에서 빛이 사라지기까지의 폭.</summary>
        public const int GlowRadius = 28;

        public static Sprite Circle => _circle != null ? _circle : _circle = CreateCircle();

        /// <summary>9-슬라이스 테두리가 있는 둥근 사각형. Image.type = Sliced로 쓴다.</summary>
        public static Sprite Rounded => _rounded != null ? _rounded : _rounded = CreateRounded(false);

        /// <summary>Rounded와 같은 모양의 속이 빈 테두리 (두께 FrameThickness). Image.type = Sliced로 쓴다.</summary>
        public static Sprite RoundedFrame => _roundedFrame != null ? _roundedFrame : _roundedFrame = CreateRounded(true);

        /// <summary>가장자리로 갈수록 부드럽게 사라지는 사각형 빛. Image.type = Sliced로 쓴다.</summary>
        public static Sprite Glow => _glow != null ? _glow : _glow = CreateGlow();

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
