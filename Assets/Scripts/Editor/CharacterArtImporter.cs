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
        private const string PoseFolder = "Assets/Imported/character movement/";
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
        /// 직업, 스킬 ID, 공격 그림 파일, 바닥에서 발까지 떠 있는 높이(그림의 픽셀). 그림이 없는 스킬은 평소 그림을 보여 준다.
        /// 평소 그림과 같은 크기로 그린 그림이어야 한다.
        /// </summary>
        private static readonly (string job, string skill, string file, int lift)[] AttackPoses =
        {
            ("Archer", "ArrowStab", "궁수 화살찌르기.png", 0),
            ("Archer", "ShootArrow", "궁수 활쏘기.png", 0),
            ("Archer", "FallBack", "궁수 백스텝.png", 90), // 뒤로 뛰어오른 자세
            ("Axeman", "AxeThrow", "도끼병 도끼던지기.png", 0),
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
                artSet.fullBodies.Add(ImportBody(job, ArtFolder + file, headTop, 1f));
            }
            artSet.motions = CharacterMotionBaker.Bake();

            EditorUtility.SetDirty(artSet);
            AssetDatabase.SaveAssetIfDirty(artSet);
            return $"Imported {Characters.Length} characters. {ImportAttackPoses()}"; // 공격 그림의 크기는 평소 그림에 맞추므로 함께 다시 넣는다.
        }

        /// <summary>용병의 공격 그림만 넣는다. 평소 그림을 먼저 넣어야 한다.</summary>
        [MenuItem("Tools/Not my Companion/11. Import Attack Poses")]
        public static string ImportAttackPoses()
        {
            var artSet = AssetDatabase.LoadAssetAtPath<PortraitArtSet>(ArtSetPath);
            if (artSet == null) throw new InvalidOperationException($"그림 묶음이 없습니다: {ArtSetPath}");
            var poses = new List<PortraitArtSet.PoseEntry>();
            foreach (var (job, skill, file, lift) in AttackPoses)
            {
                if (!File.Exists(PoseFolder + file))
                    throw new InvalidOperationException($"공격 그림이 없습니다: {PoseFolder + file}. Assets/Imported 저장소를 먼저 받으세요.");
                var body = artSet.FullBody(job);
                if (body == null) throw new InvalidOperationException($"평소 그림을 먼저 넣으세요: {job}");
                poses.Add(ImportPose(body, PoseFolder + file, skill, lift));
            }

            artSet.attackPoses.RemoveAll(pose => !Enum.TryParse<EnemyKind>(pose.job, out _)); // 적의 공격 그림은 남긴다.
            artSet.attackPoses.AddRange(poses);
            EditorUtility.SetDirty(artSet);
            AssetDatabase.SaveAssetIfDirty(artSet);
            return $"Imported {poses.Count} attack poses.";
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
        /// <param name="lift">뛰어오른 자세처럼 발이 바닥에서 떠 있는 높이(그림의 픽셀).</param>
        private static PortraitArtSet.PoseEntry ImportPose(PortraitArtSet.FullBodyEntry body, string path, string skill = "", int lift = 0)
        {
            var (feet, height) = MeasureFeet(path);
            feet -= lift;
            var bodyPixels = (body.headTop - body.feet) * body.sprite.rect.height;
            return new PortraitArtSet.PoseEntry
            {
                job = body.job,
                skill = skill,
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
