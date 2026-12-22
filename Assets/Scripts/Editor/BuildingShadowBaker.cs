using System.IO;
using UnityEngine;

namespace NotMyCompanion.EditorTools
{
    /// <summary>
    /// 건물이나 모닥불 그림의 밑면 윤곽을 따, 바닥에 깔 그림자 그림을 만든다.
    /// 그림자는 밑면에서 화면 아래로만 번지고 건물 옆으로는 나오지 않는다.
    /// </summary>
    internal static class BuildingShadowBaker
    {
        /// <summary>그림자 그림이 건물 그림보다 사방으로 더 큰 폭 (캔버스 단위).</summary>
        internal const int Margin = 96;

        // 세로 해상도를 더 높게 잡아 그림자가 세로로 납작하게 번진다 (바닥을 비스듬히 내려다보는 시점).
        private const int PixelsPerUnitX = 1;
        private const int PixelsPerUnitY = 2;

        private const float SolidAlpha = 0.5f;
        private const float FootprintDepth = 12f;
        private const float ContactFade = 32f;
        private const float ContactAlpha = 0.85f;
        private const float SpillFade = 70f;
        private const float SpillAlpha = 0.8f;
        private const float SpillLength = 54f; // 건물 앞쪽(화면 아래)으로 번지는 길이
        private const int SpillSteps = 12;

        private const float SideFeather = 10f; // 양옆 가장자리가 건물 폭 안쪽에서 옅어지는 폭
        private const float SideFeatherGrowth = 0.6f; // 아래로 1만큼 내려갈 때 옅어지는 폭이 늘어나는 정도
        private const float LightSideSlant = 0.6f; // 아래로 1만큼 내려갈 때 빛 쪽 가장자리가 안으로 들어가는 정도

        private static readonly Color ShadowColor = new Color(0.02f, 0.01f, 0.03f);

        /// <summary>화면에서 displaySize로 보이는 art의 그림자를 shadowPath에 저장한다. </summary>
        /// <param name="lightSide">빛이 있는 쪽. 왼쪽 -1, 오른쪽 1, 스스로 빛나면 0</param>
        /// <param name="spread">번지는 정도의 배율</param>
        /// <param name="groundTolerance">가장 낮은 곳보다 이만큼 넘게 떠 있는 부분은 땅에 닿지 않은 것으로 본다 (그림 높이 비율)</param>
        internal static Sprite Bake(Texture2D art, string shadowPath, Vector2 displaySize, int lightSide,
            float spread = 1f, float groundTolerance = 0.05f)
        {
            var artWidth = Mathf.RoundToInt(displaySize.x) * PixelsPerUnitX;
            var artHeight = Mathf.RoundToInt(displaySize.y) * PixelsPerUnitY;
            var width = artWidth + Margin * 2 * PixelsPerUnitX;
            var height = artHeight + Margin * 2 * PixelsPerUnitY;

            var (distances, ground) = Footprint(art, artWidth, artHeight, width, height, groundTolerance, FootprintDepth * spread);
            BuildingOutlineBaker.SquaredDistances(distances, width, height);

            var pixels = new Color[width * height];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var contact = Fade(DistanceAt(x, y), ContactFade * spread) * ContactAlpha;
                var spill = 0f;
                for (var i = 1; i <= SpillSteps; i++)
                {
                    var t = (float)i / SpillSteps;
                    var distance = DistanceAt(x, y + Mathf.RoundToInt(SpillLength * spread * PixelsPerUnitY * t));
                    spill = Mathf.Max(spill, Fade(distance, Mathf.Lerp(ContactFade, SpillFade, t) * spread) * SpillAlpha * (1f - 0.6f * t));
                }

                var color = ShadowColor;
                color.a = (1f - (1f - contact) * (1f - spill)) * SideMask(x, y);
                pixels[y * width + x] = color;
            }

            var baked = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                baked.SetPixels(pixels);
                File.WriteAllBytes(shadowPath, baked.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(baked);
            }

            return BuildingOutlineBaker.ImportSprite(shadowPath, false);

            float DistanceAt(int x, int y) => y >= height ? float.MaxValue : Mathf.Sqrt(distances[y * width + x]);

            // 건물이 땅에 닿은 폭 바깥은 0, 안쪽은 1.
            float SideMask(int x, int y)
            {
                var below = Mathf.Max(0f, (float)(ground.yMin - y) / PixelsPerUnitY);
                var feather = SideFeather / spread + below * SideFeatherGrowth;
                var slant = below * LightSideSlant;
                var left = (float)(x - ground.xMin) / PixelsPerUnitX - (lightSide < 0 ? slant : 0f);
                var right = (float)(ground.xMax - x) / PixelsPerUnitX - (lightSide > 0 ? slant : 0f);
                return Mathf.SmoothStep(0f, 1f, left / feather) * Mathf.SmoothStep(0f, 1f, right / feather);
            }
        }

        /// <summary>건물이 땅에 닿은 자리는 0, 나머지는 먼 값으로 채운 칸들과, 땅에 닿은 자리를 감싸는 사각형.</summary>
        private static (float[] grid, RectInt ground) Footprint(Texture2D art, int artWidth, int artHeight, int width, int height, float groundTolerance, float footprintDepth)
        {
            var bottoms = new int[artWidth];
            var lowest = artHeight;
            for (var x = 0; x < artWidth; x++)
            {
                var y = 0;
                while (y < artHeight && art.GetPixelBilinear((x + 0.5f) / artWidth, (y + 0.5f) / artHeight).a < SolidAlpha) y++;
                bottoms[x] = y;
                lowest = Mathf.Min(lowest, y);
            }

            var grid = new float[width * height];
            System.Array.Fill(grid, BuildingOutlineBaker.Far);
            var depth = Mathf.RoundToInt(footprintDepth * PixelsPerUnitY);
            const int marginX = Margin * PixelsPerUnitX;
            const int marginY = Margin * PixelsPerUnitY;
            var first = artWidth;
            var last = 0;
            for (var x = 0; x < artWidth; x++)
            {
                if (bottoms[x] > lowest + artHeight * groundTolerance) continue;
                first = Mathf.Min(first, x);
                last = x;
                for (var y = bottoms[x]; y < bottoms[x] + depth; y++)
                    grid[(y + marginY) * width + x + marginX] = 0f;
            }

            return (grid, new RectInt(first + marginX, lowest + marginY, last - first, depth));
        }

        private static float Fade(float distance, float range)
        {
            var t = Mathf.Clamp01(1f - distance / range);
            return t * t * (3f - 2f * t);
        }
    }
}
