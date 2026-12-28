using System;
using System.IO;
using NotMyCompanion.UI;
using UnityEditor;
using UnityEngine;

namespace NotMyCompanion.EditorTools
{
    /// <summary>
    /// 건물 그림의 투명도에서 윤곽을 따, 마우스를 올렸을 때 그림 뒤에 깔 외곽선 그림을 만든다.
    /// 외곽선 그림은 사방으로 BuildingHoverGlow.OutlineMargin만큼 더 크다.
    /// </summary>
    public static class BuildingOutlineBaker
    {
        internal const float PixelsPerUnit = 2f; // 캔버스 1단위당 외곽선 그림의 픽셀 수
        private const float SolidAlpha = 0.5f;
        internal const float Far = 1e12f;

        /// <summary>그림을 스프라이트로 맞추고, 화면에서 displaySize로 보일 때의 외곽선을 outlinePath에 저장한다.</summary>
        public static (Sprite art, Sprite outline) Bake(string artPath, string outlinePath, Vector2 displaySize)
        {
            if (!File.Exists(artPath))
                throw new InvalidOperationException($"건물 그림이 없습니다: {artPath}. Assets/Imported 저장소를 먼저 받으세요.");

            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Texture2D baked = null;
            try
            {
                source.LoadImage(File.ReadAllBytes(artPath));
                source.wrapMode = TextureWrapMode.Clamp;
                baked = Trace(source, displaySize);
                File.WriteAllBytes(outlinePath, baked.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
                if (baked != null) UnityEngine.Object.DestroyImmediate(baked);
            }

            // 그림자를 만들 때 그림의 픽셀을 읽으므로 Read/Write를 켠다.
            return (ImportSprite(artPath, true), ImportSprite(outlinePath, false));
        }

        internal static Texture2D Trace(Texture2D source, Vector2 displaySize)
        {
            var margin = Mathf.RoundToInt(BuildingHoverGlow.OutlineMargin * PixelsPerUnit);
            var artWidth = Mathf.RoundToInt(displaySize.x * PixelsPerUnit);
            var artHeight = Mathf.RoundToInt(displaySize.y * PixelsPerUnit);
            var width = artWidth + margin * 2;
            var height = artHeight + margin * 2;

            var distances = new float[width * height];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var u = (x - margin + 0.5f) / artWidth;
                var v = (y - margin + 0.5f) / artHeight;
                var solid = u >= 0f && u <= 1f && v >= 0f && v <= 1f && source.GetPixelBilinear(u, v).a >= SolidAlpha;
                distances[y * width + x] = solid ? 0f : Far;
            }

            SquaredDistances(distances, width, height);

            var pixels = new Color[distances.Length];
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = BuildingHoverGlow.OutlineColorAt(Mathf.Sqrt(distances[i]) / PixelsPerUnit, 1f / PixelsPerUnit);

            var result = new Texture2D(width, height, TextureFormat.RGBA32, false);
            result.SetPixels(pixels);
            return result;
        }

        /// <summary>0인 칸까지의 거리 제곱을 가로·세로로 나누어 구한다 (Felzenszwalb 거리 변환).</summary>
        internal static void SquaredDistances(float[] grid, int width, int height)
        {
            for (var x = 0; x < width; x++) TransformLine(grid, x, width, height);
            for (var y = 0; y < height; y++) TransformLine(grid, y * width, 1, width);
        }

        private static void TransformLine(float[] grid, int start, int step, int count)
        {
            var values = new double[count];
            for (var i = 0; i < count; i++) values[i] = grid[start + i * step];

            // 각 칸을 꼭짓점으로 하는 포물선들의 아래쪽 껍질을 구한 뒤 높이를 읽는다.
            var vertices = new int[count];
            var bounds = new double[count + 1];
            var last = 0;
            bounds[0] = double.NegativeInfinity;
            bounds[1] = double.PositiveInfinity;
            for (var q = 1; q < count; q++)
            {
                double crossing;
                while (true)
                {
                    var p = vertices[last];
                    crossing = (values[q] + (double)q * q - values[p] - (double)p * p) / (2.0 * (q - p));
                    if (crossing > bounds[last]) break;
                    last--;
                }

                vertices[++last] = q;
                bounds[last] = crossing;
                bounds[last + 1] = double.PositiveInfinity;
            }

            for (int q = 0, k = 0; q < count; q++)
            {
                while (bounds[k + 1] < q) k++;
                var offset = q - vertices[k];
                grid[start + q * step] = (float)((double)offset * offset + values[vertices[k]]);
            }
        }

        internal static Sprite ImportSprite(string path, bool readable, int maxSize = 2048)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true; // 원본보다 작게 그려도 선이 자글거리지 않게 한다.
            importer.isReadable = readable;
            importer.maxTextureSize = maxSize;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
