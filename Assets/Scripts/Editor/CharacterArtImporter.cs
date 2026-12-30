using System;
using System.Collections.Generic;
using System.IO;
using NotMyCompanion.Combat;
using NotMyCompanion.Data;
using NotMyCompanion.UI;
using UnityEditor;
using UnityEngine;

namespace NotMyCompanion.EditorTools
{
    /// <summary>던전에 서는 직업과 적의 전신 그림을 스프라이트로 맞추고 PortraitArtSet에 넣는다. 그림 파일은 고치지 않고, 공격받을 때 보여 줄 외곽선 그림을 따로 만든다.</summary>
    public static class CharacterArtImporter
    {
        private const string ArtFolder = "Assets/Imported/Characters/";
        private const string EnemyFolder = "Assets/Imported/Enemies/";
        private const string EnemyPoseFolder = "Assets/Imported/Enemy movement/";
        private const string PortraitFolder = "Assets/Imported/Portraits/";
        private const string OutlineFolder = ArtFolder + "Outlines/";
        private const string ArtSetPath = "Assets/Resources/" + PortraitArtSet.ResourcePath + ".asset";
        private const byte SolidAlpha = 40;

        /// <summary>
        /// 직업, 그림 파일, 머리(투구·모자·두건) 끝의 높이. 높이는 그림 위쪽에서 잰 픽셀이다.
        /// 창, 깃털 장식, 뿔, 등불처럼 머리보다 높은 장식은 키에 넣지 않으므로 그림에서 자동으로 잴 수 없다.
        /// </summary>
        private static readonly (string job, string file, int headTop)[] Characters =
        {
            ("Shieldbearer", "방패병.png", 30),
            ("Spearman", "창병.png", 283),
            ("Swordsman", "양손검.png", 128),
            ("Axeman", "도끼병.png", 22),
            ("Archer", "궁수.png", 14),
            ("Crossbowman", "석궁병.png", 36),
            ("Scout", "척후병.png", 90),
            ("Herbalist", "약초사.png", 49),
            ("Monk", "수도사.png", 95),
        };

        /// <summary>적, 그림 파일, 머리 끝의 높이(위쪽에서 잰 픽셀), 용병의 키에 대한 배율.</summary>
        private static readonly (EnemyKind kind, string file, int headTop, float scale)[] Enemies =
        {
            (EnemyKind.SkeletonSoldier, "Stage1/해골병사.png", 80, 1f),
            (EnemyKind.CoffinBearer, "Stage1/관짝망자.png", 97, 1f),
            (EnemyKind.SkeletonArcher, "Stage1/해골궁수.png", 97, 1f),
            (EnemyKind.Wraith, "Stage1/망령.png", 80, 1f),
            (EnemyKind.Gravedigger, "Stage1/1스테이지보스.png", 38, 1.35f),
            (EnemyKind.Grave, "Stage1/묘비.png", 152, 0.85f),
            (EnemyKind.DartShooter, "Stage2/독침도적.png", 115, 1f),
            (EnemyKind.MaceBrute, "Stage2/철퇴돼지.png", 118, 1.1f),
            (EnemyKind.StealthBandit, "Stage2/은신도적.png", 188, 0.9f), // 웅크린 자세
            (EnemyKind.FakeShaman, "Stage2/사이비샤먼.png", 234, 0.92f), // 지팡이가 아니라 두건 끝. 구부정한 자세
            (EnemyKind.BanditChief, "Stage2/도적두목.png", 14, 1.35f),
        };

        /// <summary>적과 피격 그림 파일. 없는 적은 맞아도 평소 그림을 보여 준다. 평소 그림과 같은 크기로 그린 그림이어야 한다.</summary>
        private static readonly (EnemyKind kind, string file)[] EnemyHitPoses =
        {
            (EnemyKind.SkeletonSoldier, "해골병사 피격.png"),
            (EnemyKind.SkeletonArcher, "해골궁수 피격.png"),
            (EnemyKind.Wraith, "망령 피격.png"),
        };

        /// <summary>
        /// 직업, 전신 그림 파일, 초상화 파일, 얼굴(투구·모자·두건까지)의 중심(왼쪽 위에서 잰 픽셀), 잘라 낼 정사각형의 한 변.
        /// 변이 작을수록 얼굴이 크게 보인다. 압축할 수 있게 4의 배수로 한다.
        /// </summary>
        private static readonly (string job, string file, string portrait, int faceX, int faceY, int size)[] Portraits =
        {
            ("Shieldbearer", "방패병.png", "방패병 portrait.png", 518, 188, 552),
            ("Spearman", "창병.png", "창병 portrait.png", 462, 415, 512),
            ("Swordsman", "양손검.png", "양손검 초상화.png", 680, 270, 620),
            ("Axeman", "도끼병.png", "도끼병 초상화.png", 533, 190, 600),
            ("Archer", "궁수.png", "궁수 초상화.png", 480, 185, 600),
            ("Crossbowman", "석궁병.png", "석궁병 초상화.png", 440, 215, 660),
            ("Scout", "척후병.png", "척후병 초상화.png", 505, 215, 472),
            ("Herbalist", "약초사.png", "약초사 초상화.png", 541, 235, 720),
            ("Monk", "수도사.png", "수도사 초상화.png", 475, 228, 480),
        };

        /// <summary>초상화의 위쪽 끝에서 얼굴 중심까지의 비율. 목록의 작은 얼굴(FaceThumbnail)이 이 높이를 가운데에 둔다.</summary>
        private const float PortraitFaceHeight = 190f / 520f;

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
                artSet.fullBodies.Add(ImportBody(job, ArtFolder + file, headTop, 1f));
            }
            artSet.motions = CharacterMotionBaker.Bake();

            EditorUtility.SetDirty(artSet);
            AssetDatabase.SaveAssetIfDirty(artSet);
            return $"Imported {Characters.Length} characters.";
        }

        /// <summary>전신 그림에서 얼굴 둘레를 잘라 무장한 초상화를 만든다. 전신 그림은 고치지 않는다.</summary>
        [MenuItem("Tools/Not my Companion/11. Import Mercenary Portraits")]
        public static string ImportPortraits()
        {
            var artSet = AssetDatabase.LoadAssetAtPath<PortraitArtSet>(ArtSetPath);
            if (artSet == null) throw new InvalidOperationException($"그림 묶음이 없습니다: {ArtSetPath}");
            foreach (var portrait in Portraits)
            {
                if (!File.Exists(ArtFolder + portrait.file))
                    throw new InvalidOperationException($"캐릭터 그림이 없습니다: {ArtFolder + portrait.file}. Assets/Imported 저장소를 먼저 받으세요.");
            }

            Directory.CreateDirectory(PortraitFolder);
            artSet.armors.Clear();
            foreach (var (job, file, portrait, faceX, faceY, size) in Portraits)
            {
                var top = faceY - Mathf.RoundToInt(size * PortraitFaceHeight);
                Crop(ArtFolder + file, PortraitFolder + portrait, faceX - size / 2, top, size);
                artSet.armors.Add(new PortraitArtSet.ArmorEntry { job = job, sprite = BuildingOutlineBaker.ImportSprite(PortraitFolder + portrait, false) });
            }

            EditorUtility.SetDirty(artSet);
            AssetDatabase.SaveAssetIfDirty(artSet);
            return $"Imported {Portraits.Length} portraits.";
        }

        /// <summary>왼쪽 위가 (left, top)인 정사각형을 잘라 저장한다. 그림 밖은 투명하게 둔다.</summary>
        private static void Crop(string path, string outputPath, int left, int top, int size)
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var result = new Texture2D(size, size, TextureFormat.RGBA32, false);
            try
            {
                source.LoadImage(File.ReadAllBytes(path));
                var from = source.GetPixels32();
                var to = new Color32[size * size];
                var bottom = source.height - top - size; // 텍스처는 아래 줄부터 센다.
                for (var y = Mathf.Max(0, -bottom); y < Mathf.Min(size, source.height - bottom); y++)
                for (var x = Mathf.Max(0, -left); x < Mathf.Min(size, source.width - left); x++)
                    to[y * size + x] = from[(bottom + y) * source.width + left + x];
                result.SetPixels32(to);
                File.WriteAllBytes(outputPath, result.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
                UnityEngine.Object.DestroyImmediate(result);
            }
        }

        /// <summary>적의 전신 그림만 넣는다. 용병의 그림은 건드리지 않는다.</summary>
        [MenuItem("Tools/Not my Companion/9. Import Enemy Art")]
        public static string ImportEnemies()
        {
            var artSet = AssetDatabase.LoadAssetAtPath<PortraitArtSet>(ArtSetPath);
            if (artSet == null) throw new InvalidOperationException($"그림 묶음이 없습니다: {ArtSetPath}");
            foreach (var enemy in Enemies)
            {
                if (!File.Exists(EnemyFolder + enemy.file))
                    throw new InvalidOperationException($"적 그림이 없습니다: {EnemyFolder + enemy.file}. Assets/Imported 저장소를 먼저 받으세요.");
            }

            Directory.CreateDirectory(OutlineFolder);
            artSet.enemyBodies.Clear();
            foreach (var (kind, file, headTop, scale) in Enemies)
                artSet.enemyBodies.Add(ImportBody(kind.ToString(), EnemyFolder + file, headTop, scale));
            artSet.enemyMotions = CharacterMotionBaker.BakeEnemies();

            EditorUtility.SetDirty(artSet);
            AssetDatabase.SaveAssetIfDirty(artSet);
            return $"Imported {Enemies.Length} enemies. {ImportEnemyHitPoses()}"; // 피격 그림의 크기는 평소 그림에 맞추므로 함께 다시 넣는다.
        }

        /// <summary>적의 피격 그림만 넣는다. 평소 그림을 먼저 넣어야 한다.</summary>
        [MenuItem("Tools/Not my Companion/10. Import Enemy Hit Poses")]
        public static string ImportEnemyHitPoses()
        {
            var artSet = AssetDatabase.LoadAssetAtPath<PortraitArtSet>(ArtSetPath);
            if (artSet == null) throw new InvalidOperationException($"그림 묶음이 없습니다: {ArtSetPath}");
            var poses = new List<PortraitArtSet.PoseEntry>();
            foreach (var (kind, file) in EnemyHitPoses)
            {
                if (!File.Exists(EnemyPoseFolder + file))
                    throw new InvalidOperationException($"피격 그림이 없습니다: {EnemyPoseFolder + file}. Assets/Imported 저장소를 먼저 받으세요.");
                var body = artSet.EnemyBody(kind);
                if (body == null) throw new InvalidOperationException($"평소 그림을 먼저 넣으세요: {kind}");
                poses.Add(ImportPose(body, EnemyPoseFolder + file));
            }

            artSet.hitPoses.RemoveAll(pose => Enum.TryParse<EnemyKind>(pose.job, out _)); // 용병의 피격 그림은 남긴다.
            artSet.hitPoses.AddRange(poses);
            EditorUtility.SetDirty(artSet);
            AssetDatabase.SaveAssetIfDirty(artSet);
            return $"Imported {poses.Count} hit poses.";
        }

        /// <summary>
        /// 자세가 달라지면 머리의 높이도 달라지므로 키를 재지 않는다.
        /// 평소 그림과 같은 배율(픽셀당 크기)로 그려 몸집이 그대로 보이게 한다.
        /// </summary>
        private static PortraitArtSet.PoseEntry ImportPose(PortraitArtSet.FullBodyEntry body, string path)
        {
            var (feet, height) = MeasureFeet(path);
            var bodyPixels = (body.headTop - body.feet) * body.sprite.rect.height;
            return new PortraitArtSet.PoseEntry
            {
                job = body.job,
                sprite = BuildingOutlineBaker.ImportSprite(path, false),
                feet = feet / (float)height,
                headTop = (feet + bodyPixels) / height,
                scale = body.scale,
            };
        }

        private static PortraitArtSet.FullBodyEntry ImportBody(string id, string path, int headTop, float scale)
        {
            var (feet, height) = MeasureFeet(path);
            var body = new PortraitArtSet.FullBodyEntry
            {
                job = id,
                sprite = BuildingOutlineBaker.ImportSprite(path, false),
                feet = feet / (float)height,
                headTop = (height - headTop) / (float)height,
                scale = scale,
            };
            body.outline = BuildingOutlineBaker.Bake(path, $"{OutlineFolder}{id}Outline.png", BattleUnitView.BodySize(body)).outline;
            body.sprite = BuildingOutlineBaker.ImportSprite(path, false); // 외곽선을 만들며 켜진 Read/Write를 다시 끈다.
            return body;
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
