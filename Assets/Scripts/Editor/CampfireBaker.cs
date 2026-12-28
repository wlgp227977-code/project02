using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NotMyCompanion.EditorTools
{
    /// <summary>모닥불 원본 시트를 장면마다 한 장씩, 돌과 장작이 같은 자리에 오게 잘라 저장한다. 원본은 고치지 않는다.</summary>
    internal static class CampfireBaker
    {
        private const string SourcePath = "Assets/Imported/Buildings/캠프파이어애니메이션.png";
        private const string FrameFolder = "Assets/Imported/Buildings/Campfire/";
        private const int Top = 186; // 원본 위쪽에서 잰, 잘라 낼 곳의 위 끝

        // 장면마다 돌이 첫 장면보다 오른쪽으로 밀린 픽셀 수. 장면의 수이기도 하다.
        private static readonly int[] Shifts = { 0, 0, 1, 0, 1, -1, 0, 0 };

        // 원본의 가장자리에 남은 거의 투명한 흰 픽셀이 어두운 바닥에서 점으로 보이므로, 옅은 픽셀은 모두 외곽선의 색으로 바꾼다.
        private const byte FaintAlpha = 40;
        private static readonly Color32 EdgeColor = new Color32(24, 14, 16, 255);

        /// <summary>장면 한 장의 크기.</summary>
        internal static readonly Vector2Int FrameSize = new Vector2Int(276, 316);

        /// <summary>장면을 순서대로 돌려준다. 첫 장면은 그림자를 만들 때 픽셀을 읽을 수 있다.</summary>
        internal static Sprite[] Bake()
        {
            if (!File.Exists(SourcePath))
                throw new InvalidOperationException($"모닥불 시트가 없습니다: {SourcePath}. Assets/Imported 저장소를 먼저 받으세요.");

            Directory.CreateDirectory(FrameFolder);
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                source.LoadImage(File.ReadAllBytes(SourcePath));
                var pixels = source.GetPixels32();
                var sprites = new Sprite[Shifts.Length];
                for (var i = 0; i < sprites.Length; i++)
                {
                    var left = Mathf.RoundToInt(i * source.width / (float)Shifts.Length) + Shifts[i];
                    var path = $"{FrameFolder}Campfire{i + 1}.png";
                    File.WriteAllBytes(path, Cut(pixels, source.width, source.height, left));
                    sprites[i] = BuildingOutlineBaker.ImportSprite(path, i == 0);
                }

                return sprites;
            }
            finally
            {
                Object.DestroyImmediate(source);
            }
        }

        private static byte[] Cut(Color32[] pixels, int width, int height, int left)
        {
            var bottom = height - Top - FrameSize.y; // 픽셀은 아래 줄부터 들어 있다.
            var cut = new Color32[FrameSize.x * FrameSize.y];
            for (var y = 0; y < FrameSize.y; y++)
            for (var x = 0; x < FrameSize.x; x++)
            {
                if (left + x < 0 || left + x >= width) continue;
                var pixel = pixels[(bottom + y) * width + left + x];
                if (pixel.a < FaintAlpha) pixel = new Color32(EdgeColor.r, EdgeColor.g, EdgeColor.b, pixel.a);
                cut[y * FrameSize.x + x] = pixel;
            }

            var frame = new Texture2D(FrameSize.x, FrameSize.y, TextureFormat.RGBA32, false);
            try
            {
                frame.SetPixels32(cut);
                return frame.EncodeToPNG();
            }
            finally
            {
                Object.DestroyImmediate(frame);
            }
        }
    }
}
