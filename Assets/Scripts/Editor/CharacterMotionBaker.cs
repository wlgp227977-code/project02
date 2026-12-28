using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NotMyCompanion.Combat;
using NotMyCompanion.UI;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NotMyCompanion.EditorTools
{
    /// <summary>
    /// 직업별 idle·walk와 적의 idle 원본 시트에서 장면을 하나씩 떼어, 발바닥과 칸 크기를 맞춘 시트와 외곽선 시트를 만든다. 원본은 고치지 않는다.
    /// 원본은 옆 장면과 칸이 겹치기도 해서 일정한 간격으로 자르면 이웃의 일부가 딸려 온다. 그래서 이어진 픽셀 덩어리로 나눈다.
    /// </summary>
    public static class CharacterMotionBaker
    {
        private const string SourceFolder = "Assets/Imported/character movement/";
        private const string EnemySourceFolder = "Assets/Imported/Enemy movement/";
        private const string SheetFolder = "Assets/Imported/Characters/Movement/";
        private const byte SolidAlpha = 40;
        private const int MinBlobPixels = 300;
        private const int EdgePixels = 2; // 덩어리 둘레의 옅은 픽셀도 옮긴다.
        private const int Padding = 4;
        private const int SheetRows = 2; // 구운 시트의 줄 수
        private const int MaxSheetSize = 4096;

        /// <summary>
        /// 직업, 시트 파일, 시트 안의 줄(0이 위)과 줄 수, 첫 장면의 머리 끝 높이(위쪽에서 잰 픽셀).
        /// 시트마다 인물 크기가 달라서 이 높이로 키를 맞춘다.
        /// 이름에 "수정"이 붙은 시트는 원본 walk의 첫 장면에서 몸통과 다리를 떼어, 두 발이 번갈아 나가게 다시 만든 것이다.
        /// </summary>
        private static readonly (string job, Source idle, Source walk)[] Motions =
        {
            ("Shieldbearer", new Source("방패병 idle.png", 162), new Source("방패병 walk 수정.png", 19)),
            ("Swordsman", new Source("양손검전사 idle.png", 152), new Source("양손검전사 walk 수정.png", 69)),
            ("Spearman", new Source("창병idle walk.png", 50, 0, 2), new Source("창병 walk 수정.png", 37)),
            ("Axeman", new Source("도끼병 idle.png", 196), new Source("도끼병 walk 수정.png", 110)),
            ("Archer", new Source("궁수 idle.png", 140), new Source("궁수 walk 수정.png", 44)),
            ("Crossbowman", new Source("석궁병 idle.png", 166, delay: 1), new Source("석궁병 walk 수정.png", 54)),
            ("Scout", new Source("척후병 idle.png", 139), new Source("척후병 walk 수정.png", 25)),
            ("Herbalist", new Source("약초사 idle.png", 150), new Source("약초사 walk 수정.png", 53)),
            ("Monk", new Source("수도사 idle.png", 163, delay: 1), new Source("수도사 walk 수정.png", 71)),
        };

        /// <summary>적, 시트 파일, 첫 장면의 머리 끝 높이, 용병의 키에 대한 배율 (CharacterArtImporter와 같다). 시트는 3칸씩 두 줄이다.</summary>
        private static readonly (EnemyKind kind, Source idle, float scale)[] EnemyMotions =
        {
            (EnemyKind.SkeletonSoldier, new Source("해골병사 idle.png", 14, columns: 3, rows: 2), 1f),
            (EnemyKind.CoffinBearer, new Source("관짝해골 idle.png", 17, columns: 3, rows: 2), 1f),
            (EnemyKind.SkeletonArcher, new Source("해골궁수 idle.png", 21, columns: 3, rows: 2), 1f),
            (EnemyKind.Wraith, new Source("망령 idle.png", 22, columns: 3, rows: 2, floats: true), 1f),
            (EnemyKind.Gravedigger, new Source("묘지기보스 idle.png", 34, columns: 3, rows: 2), 1.35f), // 비석이 아니라 두건 끝
        };

        private sealed class Source
        {
            public readonly string File;
            public readonly int HeadTop;
            public readonly int Row;
            public readonly int RowCount;

            /// <summary>장면을 뒤로 미루는 수. 숨을 들이쉬는 장면이 다른 직업보다 빠른 시트의 박자를 맞춘다.</summary>
            public readonly int Delay;

            /// <summary>장면이 놓인 칸 수. 구운 시트에서는 언제나 두 줄로 나눈다.</summary>
            public readonly int Columns;
            public readonly int Rows;

            /// <summary>떠 있는 인물인지. 발바닥을 맞추지 않고 원본에서 위아래로 움직인 높이를 지킨다.</summary>
            public readonly bool Floats;

            public int Frames => Columns * Rows;

            public Source(string file, int headTop, int row = 0, int rowCount = 1, int delay = 0, int columns = 8, int rows = 1, bool floats = false)
            {
                File = file;
                HeadTop = headTop;
                Row = row;
                RowCount = rowCount;
                Delay = delay;
                Columns = columns;
                Rows = rows;
                Floats = floats;
            }
        }

        private sealed class Blob
        {
            public readonly List<int> Pixels = new List<int>();
            public int Left = int.MaxValue;
            public int Right = int.MinValue;
            public int Bottom = int.MaxValue;
            public int Top = int.MinValue;
        }

        public static List<PortraitArtSet.MotionEntry> Bake()
        {
            CheckFiles(Motions.SelectMany(m => new[] { m.idle, m.walk }), SourceFolder);
            return Motions.Select(motion => new PortraitArtSet.MotionEntry
            {
                job = motion.job,
                idle = BakeSheet(SourceFolder, motion.idle, motion.job + "Idle", 1f),
                walk = BakeSheet(SourceFolder, motion.walk, motion.job + "Walk", 1f),
            }).ToList();
        }

        public static List<PortraitArtSet.MotionEntry> BakeEnemies()
        {
            CheckFiles(EnemyMotions.Select(m => m.idle), EnemySourceFolder);
            return EnemyMotions.Select(motion => new PortraitArtSet.MotionEntry
            {
                job = motion.kind.ToString(),
                idle = BakeSheet(EnemySourceFolder, motion.idle, motion.kind + "Idle", motion.scale),
                walk = new PortraitArtSet.MotionSheet(),
            }).ToList();
        }

        private static void CheckFiles(IEnumerable<Source> sources, string folder)
        {
            foreach (var source in sources)
            {
                if (!File.Exists(folder + source.File))
                    throw new InvalidOperationException($"움직임 시트가 없습니다: {folder + source.File}. Assets/Imported 저장소를 먼저 받으세요.");
            }

            Directory.CreateDirectory(SheetFolder);
        }

        /// <param name="scale">용병의 키에 대한 배율.</param>
        private static PortraitArtSet.MotionSheet BakeSheet(string folder, Source source, string name, float scale)
        {
            var art = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Texture2D sheet = null;
            Texture2D outlineSheet = null;
            var cells = new List<Texture2D>();
            var outlines = new List<Texture2D>();
            try
            {
                art.LoadImage(File.ReadAllBytes(folder + source.File));
                var pixels = art.GetPixels32();
                int width = art.width, height = art.height;
                var owners = new int[pixels.Length]; // 0은 빈 곳, 덩어리는 1부터
                var blobs = FindFrames(pixels, width, height, owners, source);

                // 원본의 장면 간격은 일정하므로 그 간격을 기준으로 좌우 위치를 지킨다.
                var pitch = width / (float)source.Columns;
                var origins = Enumerable.Range(0, source.Frames).Select(i => Mathf.RoundToInt(i % source.Columns * pitch)).ToArray();
                var anchor = Mathf.RoundToInt((float)blobs.Select((b, i) => (b.Left + b.Right) * 0.5f - origins[i]).Average());
                var left = blobs.Select((b, i) => origins[i] + anchor - b.Left).Max() + Padding;
                var right = blobs.Select((b, i) => b.Right - origins[i] - anchor).Max() + 1 + Padding;
                var cellWidth = RoundUp(left + right, 4);

                // 장면마다 바닥 선이 되는 높이. 서 있으면 저마다의 발바닥, 떠 있으면 가장 낮게 내려온 장면의 아래 끝이다.
                var rowBottoms = Enumerable.Range(0, source.Frames).Select(i => (source.Rows - 1 - i / source.Columns) * height / source.Rows).ToArray();
                var lowest = blobs.Select((b, i) => b.Bottom - rowBottoms[i]).Min();
                var grounds = blobs.Select((b, i) => source.Floats ? rowBottoms[i] + lowest : b.Bottom).ToArray();
                var cellHeight = RoundUp(blobs.Select((b, i) => b.Top - grounds[i]).Max() + 1 + Padding * 2, 4);

                // 첫 장면의 발바닥에서 머리 끝까지가 BodyHeight에 scale을 곱한 키가 되는 배율.
                var pixelsPerDisplay = (height - source.HeadTop - blobs[0].Bottom) / (BattleUnitView.BodyHeight * scale);
                var display = new Vector2(cellWidth, cellHeight) / pixelsPerDisplay;
                for (var i = 0; i < source.Frames; i++)
                {
                    var cell = CopyFrame(pixels, owners, width, height, blobs[i], i, origins[i] + anchor - left, grounds[i] - Padding,
                        cellWidth, cellHeight);
                    cells.Add(cell);
                    outlines.Add(BuildingOutlineBaker.Trace(cell, display));
                }

                var columns = source.Frames / SheetRows;
                sheet = Arrange(cells, source.Delay);
                outlineSheet = Arrange(outlines, source.Delay);
                var sheetPath = $"{SheetFolder}{name}.png";
                var outlinePath = $"{SheetFolder}{name}Outline.png";
                File.WriteAllBytes(sheetPath, sheet.EncodeToPNG());
                File.WriteAllBytes(outlinePath, outlineSheet.EncodeToPNG());

                var pivot = new Vector2(left / (float)cellWidth, Padding / (float)cellHeight);
                var margin = BuildingHoverGlow.OutlineMargin;
                return new PortraitArtSet.MotionSheet
                {
                    columns = columns,
                    rows = SheetRows,
                    sheet = BuildingOutlineBaker.ImportSprite(sheetPath, false, ImportSize(sheet)),
                    outline = BuildingOutlineBaker.ImportSprite(outlinePath, false, ImportSize(outlineSheet)),
                    pivot = pivot,
                    pixelsPerUnit = pixelsPerDisplay * BattleStage.PixelsPerUnit,
                    outlinePivot = new Vector2(
                        (margin + pivot.x * display.x) * BuildingOutlineBaker.PixelsPerUnit / (outlineSheet.width / columns),
                        (margin + pivot.y * display.y) * BuildingOutlineBaker.PixelsPerUnit / (outlineSheet.height / SheetRows)),
                    outlinePixelsPerUnit = BuildingOutlineBaker.PixelsPerUnit * BattleStage.PixelsPerUnit,
                };
            }
            finally
            {
                Object.DestroyImmediate(art);
                if (sheet != null) Object.DestroyImmediate(sheet);
                if (outlineSheet != null) Object.DestroyImmediate(outlineSheet);
                foreach (var texture in cells.Concat(outlines)) Object.DestroyImmediate(texture);
            }
        }

        /// <summary>source의 줄에 있는 장면을 왼쪽부터 찾는다. 장면이 여러 줄이면 위 줄부터 센다. owners에는 픽셀마다 장면 번호 + 1을, 다른 줄의 덩어리는 -1을 적는다.</summary>
        private static List<Blob> FindFrames(Color32[] pixels, int width, int height, int[] owners, Source source)
        {
            var blobs = new List<Blob>();
            var queue = new Stack<int>();
            for (var start = 0; start < pixels.Length; start++)
            {
                if (owners[start] != 0 || pixels[start].a <= SolidAlpha) continue;
                var blob = new Blob();
                owners[start] = -1;
                queue.Push(start);
                while (queue.Count > 0)
                {
                    var index = queue.Pop();
                    int x = index % width, y = index / width;
                    blob.Pixels.Add(index);
                    blob.Left = Mathf.Min(blob.Left, x);
                    blob.Right = Mathf.Max(blob.Right, x);
                    blob.Bottom = Mathf.Min(blob.Bottom, y);
                    blob.Top = Mathf.Max(blob.Top, y);
                    for (var ny = Mathf.Max(0, y - 1); ny <= Mathf.Min(height - 1, y + 1); ny++)
                    for (var nx = Mathf.Max(0, x - 1); nx <= Mathf.Min(width - 1, x + 1); nx++)
                    {
                        var next = ny * width + nx;
                        if (owners[next] != 0 || pixels[next].a <= SolidAlpha) continue;
                        owners[next] = -1;
                        queue.Push(next);
                    }
                }

                var centerFromTop = height - (blob.Bottom + blob.Top) / 2;
                if (blob.Pixels.Count >= MinBlobPixels && centerFromTop * source.RowCount / height == source.Row) blobs.Add(blob);
            }

            if (blobs.Count != source.Frames)
                throw new InvalidOperationException($"{source.File}의 장면이 {source.Frames}개가 아니라 {blobs.Count}개입니다.");
            blobs = blobs.OrderBy(b => (height - (b.Bottom + b.Top) / 2) * source.Rows / height).ThenBy(b => b.Left).ToList(); // 위 줄부터
            for (var i = 0; i < blobs.Count; i++)
                foreach (var pixel in blobs[i].Pixels) owners[pixel] = i + 1;
            return blobs;
        }

        /// <summary>한 장면의 픽셀만 칸에 옮긴다. x0, y0은 칸의 왼쪽 아래에 오는 원본 위치다.</summary>
        private static Texture2D CopyFrame(Color32[] pixels, int[] owners, int width, int height, Blob blob, int frame, int x0, int y0,
            int cellWidth, int cellHeight)
        {
            var cell = new Color32[cellWidth * cellHeight];
            foreach (var index in blob.Pixels)
            {
                int x = index % width, y = index / width;
                for (var ny = Mathf.Max(0, y - EdgePixels); ny <= Mathf.Min(height - 1, y + EdgePixels); ny++)
                for (var nx = Mathf.Max(0, x - EdgePixels); nx <= Mathf.Min(width - 1, x + EdgePixels); nx++)
                {
                    var from = ny * width + nx;
                    if (owners[from] != 0 && owners[from] != frame + 1) continue;
                    if (pixels[from].a > 0) cell[(ny - y0) * cellWidth + nx - x0] = pixels[from];
                }
            }

            var texture = new Texture2D(cellWidth, cellHeight, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(cell);
            texture.Apply();
            return texture;
        }

        /// <summary>장면을 왼쪽 위부터 오른쪽으로, 줄마다 늘어놓는다. 칸의 오른쪽과 위를 조금 비워 압축할 수 있는 크기(4의 배수)로 만든다.</summary>
        private static Texture2D Arrange(List<Texture2D> frames, int delay)
        {
            var columns = frames.Count / SheetRows;
            var width = RoundUp(frames[0].width, columns % 4 == 0 ? 1 : 4);
            var height = RoundUp(frames[0].height, 2);
            if (width * columns > MaxSheetSize || height * SheetRows > MaxSheetSize)
                throw new InvalidOperationException($"시트가 너무 큽니다: {width * columns}x{height * SheetRows}");

            var sheet = new Texture2D(width * columns, height * SheetRows, TextureFormat.RGBA32, false);
            sheet.SetPixels32(new Color32[sheet.width * sheet.height]);
            for (var i = 0; i < frames.Count; i++)
            {
                var slot = (i + delay) % frames.Count;
                sheet.SetPixels32(slot % columns * width, (SheetRows - 1 - slot / columns) * height, frames[i].width, frames[i].height, frames[i].GetPixels32());
            }

            return sheet;
        }

        private static int ImportSize(Texture2D texture) => Mathf.Max(texture.width, texture.height) > 2048 ? MaxSheetSize : 2048;

        private static int RoundUp(int value, int multiple) => (value + multiple - 1) / multiple * multiple;
    }
}
