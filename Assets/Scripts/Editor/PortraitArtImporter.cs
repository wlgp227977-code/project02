using System;
using System.Collections.Generic;
using System.IO;
using NotMyCompanion.Data;
using NotMyCompanion.UI;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;

namespace NotMyCompanion.EditorTools
{
    /// <summary>
    /// 맨얼굴 부품과 괴물 얼굴 그림을 초상화 틀(520x640)에 맞춰 PortraitArtSet에 넣는다.
    /// 원본 그림은 부품마다 크기와 위치가 조금씩 다르므로, 원본은 고치지 않고 위치를 맞춘 그림을 Fitted 폴더에 따로 만든다.
    /// 부품이 어긋나 보이면 아래 표의 값을 고치고 다시 실행한다.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class PortraitArtImporter
    {
        private const string ArtFolder = "Assets/Imported/Face combinations & doppelganger/";
        private const string FittedFolder = ArtFolder + "Fitted/";
        private const string ArtSetPath = "Assets/Resources/" + PortraitArtSet.ResourcePath + ".asset";

        // 원본 캔버스. 아래 표의 좌표는 모두 이 캔버스의 왼쪽 위에서 잰 픽셀이다.
        private const int SourceWidth = 1122;
        private const int SourceHeight = 1402;

        // 맞춘 그림: 초상화 틀의 2배. 폭을 맞추고 아래쪽에 붙인다 (남는 위쪽은 조금 잘린다).
        private const int Width = (int)PortraitView.Width * 2;
        private const int Height = (int)PortraitView.Height * 2;
        private const float Scale = Width / (float)SourceWidth;
        private const float Top = Height - SourceHeight * Scale;

        private const string HeadFile = "대머리얼굴.png";
        private const string EyeWhitesFile = "흰자와 눈썹.png";

        /// <summary>얼굴 그림의 중심이 캔버스 중심보다 왼쪽에 있어, 얼굴 부품을 모두 이만큼 오른쪽으로 옮긴다.</summary>
        private const float HeadShift = 4f;

        /// <summary>그림 한 장의 배치. 원본의 from이 to에 오도록 옮기고, 그 점을 중심으로 scale만큼 늘린 뒤 시계 반대 방향으로 angle도 돌린다.</summary>
        private readonly struct Fit
        {
            public readonly string file;
            public readonly string output;
            public readonly Vector2 from;
            public readonly Vector2 to;
            public readonly Vector2 scale;
            public readonly float angle;

            public Fit(string file, string output, Vector2 from, Vector2 to, Vector2 scale, float angle = 0f)
            {
                this.file = file;
                this.output = output;
                this.from = from;
                this.to = to;
                this.scale = scale;
                this.angle = angle;
            }

            public Fit(string file, string output, float shift = 0f)
                : this(file, output, Vector2.zero, new Vector2(shift, 0f), Vector2.one)
            {
            }
        }

        private static readonly (BodyBuild build, Fit fit)[] Bodies =
        {
            (BodyBuild.Slim, new Fit("마른몸.png", "BodySlim")),
            (BodyBuild.Average, new Fit("중간몸.png", "BodyAverage")),
            (BodyBuild.Sturdy, new Fit("다부진몸.png", "BodySturdy")),
            (BodyBuild.Large, new Fit("거대한몸.png", "BodyLarge")),
        };

        private static readonly (HairStyle style, Fit fit)[] Hairs =
        {
            (HairStyle.Short, FaceFit("짧은머리.png", "HairShort", 557, 300, 557, 285, 1.05f, 1.05f)),
            (HairStyle.Long, new Fit("긴머리.png", "HairLong", HeadShift)),
            (HairStyle.Shaved, FaceFit("삭발.png", "HairShaved", 558, 262, 558, 290, 0.9f, 0.9f)),
            (HairStyle.Bob, new Fit("단발.png", "HairBob", HeadShift)),
            (HairStyle.Tied, FaceFit("묶은머리.png", "HairTied", 557, 202, 557, 168, 1.1f, 1.08f)),
            (HairStyle.Braided, new Fit("땋은머리.png", "HairBraided", HeadShift)),
            (HairStyle.Bearded, FaceFit("수염.png", "HairBearded", 554, 662, 557, 712, 1.05f, 1.06f)),
        };

        private static readonly (DistinctMark mark, Fit fit)[] Marks =
        {
            (DistinctMark.LeftCheekScar, FaceFit("왼뺨흉터.png", "MarkLeftCheekScar", 672, 525, 655, 630, 0.97f, 0.97f)),
            (DistinctMark.FaceTattoo, FaceFit("문신.png", "MarkFaceTattoo", 429, 543, 445, 618, 1f, 1f)),
            (DistinctMark.CrookedNose, new Fit("휜 코 얼굴.png", "MarkCrookedNose", HeadShift)),
            (DistinctMark.Freckles, FaceFit("주근깨.png", "MarkFreckles", 553, 538, 557, 602, 0.97f, 0.97f)),
            (DistinctMark.Earring, FaceFit("귀걸이.png", "MarkEarring", 759, 615, 803, 695, 0.9f, 0.9f)),
            (DistinctMark.NeckScar, FaceFit("목흉터.png", "MarkNeckScar", 555, 831, 557, 912, 0.75f, 0.75f)),
            (DistinctMark.EyePatch, FaceFit("안대.png", "MarkEyePatch", 463, 524, 431, 524, 0.9f, 0.9f, 22f)), // 끈이 반대쪽 눈을 가리지 않게 기울인다.
        };

        private static readonly Fit Head = new Fit(HeadFile, "Head", HeadShift);
        private static readonly Fit EyeWhites = FaceFit(EyeWhitesFile, "EyeWhites", 561, 508, 557, 522, 0.9f, 0.9f);
        private static readonly Fit Mouth = FaceFit("입.png", "Mouth", 559, 650, 557, 717, 0.9f, 0.9f);
        private static readonly Fit Monster = new Fit("도플갱어.png", "Monster");

        // 눈동자 그림: 정사각형 캔버스에 대한 원의 중심과 반지름의 비율
        private const string IrisFile = "눈동자.png";
        private static readonly Vector2 IrisCenter = new Vector2(0.494f, 0.518f);
        private const float IrisRadius = 0.359f;
        private const float IrisSize = 29f; // 맞춘 그림에서의 눈동자 반지름 (픽셀)
        private const float IrisBrightness = 1.45f; // 색을 곱해도 어두워지지 않게 회색을 흰색 가까이 올린다.

        // 휜 코: 얼굴 그림에서 코 둘레만 타원으로 떼어 낸다 (원본 캔버스 좌표).
        private static readonly Vector2 NoseCenter = new Vector2(558f, 570f);
        private static readonly Vector2 NoseRadius = new Vector2(85f, 125f);
        private const float NoseFeather = 0.85f; // 이 비율부터 가장자리까지 옅어진다.

        private static Fit FaceFit(string file, string output, float fromX, float fromY, float toX, float toY, float scaleX, float scaleY, float angle = 0f)
            => new Fit(file, output, new Vector2(fromX, fromY), new Vector2(toX + HeadShift, toY), new Vector2(scaleX, scaleY), angle);

        [MenuItem("Tools/Not my Companion/6. Import Portrait Art")]
        public static string Import()
        {
            var artSet = AssetDatabase.LoadAssetAtPath<PortraitArtSet>(ArtSetPath);
            if (artSet == null) throw new InvalidOperationException($"그림 묶음이 없습니다: {ArtSetPath}");

            // 하나라도 없으면 아무것도 바꾸지 않는다.
            var fits = new List<Fit> { Head, EyeWhites, Mouth, Monster };
            foreach (var body in Bodies) fits.Add(body.fit);
            foreach (var hair in Hairs) fits.Add(hair.fit);
            foreach (var mark in Marks) fits.Add(mark.fit);
            foreach (var fit in fits) RequireFile(fit.file);
            RequireFile(IrisFile);

            Directory.CreateDirectory(FittedFolder);

            var head = Render(Head);
            artSet.head = Save(Head.output, head);
            var whites = Render(EyeWhites);
            artSet.eyeWhites = Save(EyeWhites.output, whites);
            artSet.eye = Save("Iris", RenderIrises(whites));
            artSet.mouth = Save(Mouth.output, Render(Mouth));
            artSet.monster = Save(Monster.output, Render(Monster));

            artSet.bodies.Clear();
            foreach (var (build, fit) in Bodies)
                artSet.bodies.Add(new PortraitArtSet.BuildEntry { build = build, sprite = Save(fit.output, Render(fit)) });

            artSet.hairs.Clear();
            foreach (var (style, fit) in Hairs)
                artSet.hairs.Add(new PortraitArtSet.HairEntry { style = style, sprite = Save(fit.output, Render(fit)) });

            artSet.marks.Clear();
            foreach (var (mark, fit) in Marks)
            {
                var pixels = Render(fit);
                if (mark == DistinctMark.CrookedNose) KeepNoseOnly(pixels, head);
                if (mark == DistinctMark.EyePatch) ClipTo(pixels, head); // 끈이 머리 밖으로 나가지 않게 한다.
                artSet.marks.Add(new PortraitArtSet.MarkEntry { mark = mark, sprite = Save(fit.output, pixels) });
            }

            EditorUtility.SetDirty(artSet);
            AssetDatabase.SaveAssetIfDirty(artSet);
            return $"Imported {fits.Count + 1} portrait parts.";
        }

        private static void RequireFile(string file)
        {
            if (!File.Exists(ArtFolder + file))
                throw new InvalidOperationException($"초상화 그림이 없습니다: {ArtFolder + file}. Assets/Imported 저장소를 먼저 받으세요.");
        }

        // ------------------------------------------------------------------
        // 픽셀: 배열은 텍스처처럼 아래 줄부터 들어 있다. 좌표(x, y)의 y는 위에서 잰다.
        // ------------------------------------------------------------------

        private static int Index(int x, int y) => (Height - 1 - y) * Width + x;

        /// <summary>맞춘 그림의 픽셀이 원본 캔버스에서 차지하는 자리.</summary>
        private static Vector2 ToCanvas(int x, int y) => new Vector2((x + 0.5f) / Scale, (y + 0.5f - Top) / Scale);

        private static Color[] Render(Fit fit)
        {
            var source = Load(fit.file);
            try
            {
                if (source.width != SourceWidth || source.height != SourceHeight)
                    throw new InvalidOperationException($"{fit.file}의 크기가 {SourceWidth}x{SourceHeight}가 아닙니다: {source.width}x{source.height}");

                var result = new Color[Width * Height];
                float cos = Mathf.Cos(fit.angle * Mathf.Deg2Rad), sin = Mathf.Sin(fit.angle * Mathf.Deg2Rad);
                for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                {
                    var offset = ToCanvas(x, y) - fit.to;
                    var p = new Vector2(offset.x * cos - offset.y * sin, offset.x * sin + offset.y * cos) / fit.scale + fit.from;
                    result[Index(x, y)] = Sample(source, p.x / SourceWidth, p.y / SourceHeight);
                }

                return result;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
            }
        }

        /// <summary>v는 위에서 잰다. 캔버스 밖과 눈에 띄지 않는 얼룩은 투명으로 만든다.</summary>
        private static Color Sample(Texture2D source, float u, float v)
        {
            if (u < 0f || u > 1f || v < 0f || v > 1f) return Color.clear;
            var color = source.GetPixelBilinear(u, 1f - v);
            return color.a < 0.03f ? Color.clear : color;
        }

        /// <summary>흰자 안에만 보이는 두 눈동자. 눈꺼풀에 가려지는 부분은 잘라 낸다.</summary>
        private static Color[] RenderIrises(Color[] whites)
        {
            var source = Load(IrisFile);
            try
            {
                var result = new Color[Width * Height];
                foreach (var (from, to) in new[] { (0, Width / 2), (Width / 2, Width) })
                {
                    var sum = Vector2.zero;
                    var count = 0f;
                    for (var y = 0; y < Height; y++)
                    for (var x = from; x < to; x++)
                    {
                        var weight = Whiteness(whites[Index(x, y)]);
                        sum += new Vector2(x, y) * weight;
                        count += weight;
                    }

                    if (count <= 0f) throw new InvalidOperationException($"흰자를 찾지 못했습니다: {EyeWhitesFile}");
                    var center = sum / count;

                    for (var y = 0; y < Height; y++)
                    for (var x = from; x < to; x++)
                    {
                        var offset = (new Vector2(x, y) - center) / IrisSize;
                        if (offset.sqrMagnitude > 1f) continue;
                        var uv = IrisCenter + offset * IrisRadius;
                        var color = Sample(source, uv.x, uv.y);
                        var gray = Mathf.Clamp01(color.grayscale * IrisBrightness);
                        result[Index(x, y)] = new Color(gray, gray, gray, color.a * Whiteness(whites[Index(x, y)]));
                    }
                }

                return result;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
            }
        }

        private static float Whiteness(Color color) => color.a * Mathf.InverseLerp(0.4f, 0.7f, color.grayscale);

        /// <summary>얼굴 그림에서 코 둘레만 남기고, 살색을 얼굴 바탕에 맞춘다.</summary>
        private static void KeepNoseOnly(Color[] pixels, Color[] head)
        {
            var center = NoseCenter + new Vector2(HeadShift, 0f);
            float Distance(int x, int y) => ((ToCanvas(x, y) - center) / NoseRadius).magnitude;

            Color own = Color.clear, target = Color.clear;
            for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
            {
                var d = Distance(x, y);
                if (d < NoseFeather || d > 1f) continue;
                own += pixels[Index(x, y)];
                target += head[Index(x, y)];
            }

            for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
            {
                var i = Index(x, y);
                var d = Distance(x, y);
                if (d >= 1f)
                {
                    pixels[i] = Color.clear;
                    continue;
                }

                var c = pixels[i];
                pixels[i] = new Color(
                    Mathf.Clamp01(c.r * target.r / own.r),
                    Mathf.Clamp01(c.g * target.g / own.g),
                    Mathf.Clamp01(c.b * target.b / own.b),
                    c.a * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(NoseFeather, 1f, d)));
            }
        }

        private static void ClipTo(Color[] pixels, Color[] mask)
        {
            for (var i = 0; i < pixels.Length; i++) pixels[i].a *= mask[i].a;
        }

        private static Texture2D Load(string file)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(ArtFolder + file));
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        private static Sprite Save(string name, Color[] pixels)
        {
            var path = $"{FittedFolder}{name}.png";
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels(pixels);
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }

            return BuildingOutlineBaker.ImportSprite(path, false);
        }
    }
}
