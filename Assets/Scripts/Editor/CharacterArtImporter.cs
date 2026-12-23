using System;
using System.IO;
using NotMyCompanion.Data;
using NotMyCompanion.UI;
using UnityEditor;
using UnityEngine;

namespace NotMyCompanion.EditorTools
{
    /// <summary>던전에 서는 직업별 전신 그림을 스프라이트로 맞추고 PortraitArtSet에 넣는다. 그림 파일은 고치지 않고, 공격받을 때 보여 줄 외곽선 그림을 따로 만든다.</summary>
    public static class CharacterArtImporter
    {
        private const string ArtFolder = "Assets/Imported/Characters/";
        private const string OutlineFolder = ArtFolder + "Outlines/";
        private const string ArtSetPath = "Assets/Resources/" + PortraitArtSet.ResourcePath + ".asset";
        private const byte SolidAlpha = 40;

        /// <summary>
        /// 직업, 그림 파일, 머리(투구·모자·두건) 끝의 높이. 높이는 그림 위쪽에서 잰 픽셀이다.
        /// 창, 깃털 장식, 뿔, 등불처럼 머리보다 높은 장식은 키에 넣지 않으므로 그림에서 자동으로 잴 수 없다.
        /// </summary>
        private static readonly (string job, string file, int headTop)[] Characters =
        {
            ("Shieldbearer", "방패병.png", 64),
            ("Spearman", "창병.png", 240),
            ("Swordsman", "양손검.png", 100),
            ("Axeman", "도끼병.png", 32),
            ("Archer", "궁수.png", 104),
            ("Crossbowman", "석궁병.png", 68),
            ("Scout", "척후병.png", 168),
            ("Herbalist", "약초사.png", 140),
            ("Monk", "수도사.png", 140),
        };

        [MenuItem("Tools/Not my Companion/5. Import Character Art")]
        public static string Import()
        {
            var artSet = AssetDatabase.LoadAssetAtPath<PortraitArtSet>(ArtSetPath);
            if (artSet == null) throw new InvalidOperationException($"그림 묶음이 없습니다: {ArtSetPath}");
            foreach (var character in Characters)
            {
                if (JobCatalog.GetRole(character.job) == MercenaryRole.Unknown)
                    throw new InvalidOperationException($"없는 직업입니다: {character.job}");
                if (!File.Exists(ArtFolder + character.file))
                    throw new InvalidOperationException($"캐릭터 그림이 없습니다: {ArtFolder + character.file}. Assets/Imported 저장소를 먼저 받으세요.");
            }

            Directory.CreateDirectory(OutlineFolder);
            artSet.fullBodies.Clear();
            foreach (var (job, file, headTop) in Characters)
            {
                var (feet, height) = MeasureFeet(ArtFolder + file);
                var body = new PortraitArtSet.FullBodyEntry
                {
                    job = job,
                    sprite = BuildingOutlineBaker.ImportSprite(ArtFolder + file, false),
                    feet = feet / (float)height,
                    headTop = (height - headTop) / (float)height,
                };
                body.outline = BuildingOutlineBaker.Bake(ArtFolder + file, $"{OutlineFolder}{job}Outline.png", BattleUnitView.BodySize(body)).outline;
                body.sprite = BuildingOutlineBaker.ImportSprite(ArtFolder + file, false); // 외곽선을 만들며 켜진 Read/Write를 다시 끈다.
                artSet.fullBodies.Add(body);
            }

            EditorUtility.SetDirty(artSet);
            AssetDatabase.SaveAssetIfDirty(artSet);
            return $"Imported {Characters.Length} characters.";
        }

        /// <summary>그림 아래쪽에서 발바닥까지의 픽셀 수와 그림 높이.</summary>
        private static (int feet, int height) MeasureFeet(string path)
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                source.LoadImage(File.ReadAllBytes(path));
                var pixels = source.GetPixels32();
                var first = Array.FindIndex(pixels, p => p.a > SolidAlpha); // 픽셀은 아래 줄부터 들어 있다.
                if (first < 0) throw new InvalidOperationException($"빈 그림입니다: {path}");
                return (first / source.width, source.height);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
            }
        }
    }
}
