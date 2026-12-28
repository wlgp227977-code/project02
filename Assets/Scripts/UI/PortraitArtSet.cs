using System;
using System.Collections.Generic;
using NotMyCompanion.Combat;
using NotMyCompanion.Data;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 인물 그림 부품의 스프라이트 묶음. 비어 있는 부품은 임시 도형으로 그린다 (무장 그림은 예외로, 없으면 그리지 않는다).
    /// 에셋이 준비되면 이 에셋에 스프라이트를 넣어 교체한다.
    /// 머리·눈 색은 스프라이트에 색을 곱해서 적용하므로 머리·눈 스프라이트는 흰색 계열로 그린다.
    /// </summary>
    [CreateAssetMenu(fileName = "PortraitArtSet", menuName = "Not my Companion/Portrait Art Set")]
    public class PortraitArtSet : ScriptableObject
    {
        /// <summary>공용 그림 묶음의 위치: Assets/Resources/PortraitArtSet.asset</summary>
        public const string ResourcePath = "PortraitArtSet";

        [Serializable]
        public class HairEntry
        {
            public HairStyle style;
            public Sprite sprite;
        }

        [Serializable]
        public class MarkEntry
        {
            public DistinctMark mark;
            public Sprite sprite;
        }

        [Serializable]
        public class ArmorEntry
        {
            /// <summary>직업 이름 (JobCatalog). 예: Shieldbearer</summary>
            public string job;
            public Sprite sprite;
        }

        [Serializable]
        public class FullBodyEntry
        {
            /// <summary>직업 이름 (JobCatalog). 예: Shieldbearer. 적이면 EnemyKind의 이름이다.</summary>
            public string job;
            public Sprite sprite;

            /// <summary>발바닥의 높이. 그림 아래쪽이 0, 위쪽이 1이다.</summary>
            public float feet;

            /// <summary>머리(투구·모자·두건) 끝의 높이. 창이나 깃털처럼 더 높은 장식은 치지 않는다.</summary>
            public float headTop = 1f;

            /// <summary>용병의 키에 대한 배율. 보스처럼 큰 적은 1보다 크다.</summary>
            public float scale = 1f;

            /// <summary>그림 윤곽을 따라 뒤에 까는 외곽선. 그림보다 사방으로 BuildingHoverGlow.OutlineMargin만큼 더 크다.</summary>
            public Sprite outline;
        }

        /// <summary>공격하거나 맞을 때 확대해서 보여 주는 그림 한 장. 크기와 발바닥을 맞추는 값은 전신 그림과 같다.</summary>
        [Serializable]
        public class PoseEntry : FullBodyEntry
        {
            /// <summary>이 그림을 쓰는 스킬 ID. 비어 있으면 그림이 따로 없는 모든 공격에 쓴다. 피격 그림에서는 쓰지 않는다.</summary>
            public string skill;
        }

        /// <summary>움직임 하나의 장면 시트. 모든 칸의 크기가 같고 pivot이 발바닥이라, 장면을 바꿔도 발이 바닥에 붙어 있다.</summary>
        [Serializable]
        public class MotionSheet
        {
            /// <summary>시트의 칸 수. 장면은 왼쪽 위부터 오른쪽으로, 줄마다 이어진다.</summary>
            public int columns;
            public int rows;

            public Sprite sheet;

            /// <summary>칸 안에서 발바닥이 놓이는 곳 (0~1).</summary>
            public Vector2 pivot;

            /// <summary>월드의 1 단위에 들어가는 픽셀 수. 직업과 관계없이 같은 키로 보이게 하는 값이다.</summary>
            public float pixelsPerUnit;

            public Sprite outline;
            public Vector2 outlinePivot;
            public float outlinePixelsPerUnit;
        }

        [Serializable]
        public class MotionEntry
        {
            /// <summary>직업 이름 (JobCatalog)이나 적의 종류 (EnemyKind). 예: Shieldbearer, SkeletonSoldier</summary>
            public string job;
            public MotionSheet idle;

            /// <summary>적은 걷지 않으므로 비어 있다.</summary>
            public MotionSheet walk;
        }

        [Serializable]
        public class BuildEntry
        {
            public BodyBuild build;
            public Sprite sprite;
        }

        public Sprite head;

        /// <summary>흰자, 눈꺼풀, 눈썹.</summary>
        public Sprite eyeWhites;

        /// <summary>두 눈동자. 흰자 밖으로 나가는 부분이 잘린 전체 프레임 그림이다.</summary>
        public Sprite eye;

        public Sprite mouth;

        /// <summary>정체를 드러낸 도플갱어의 괴물 얼굴 전체 그림 (520x640 프레임).</summary>
        public Sprite monster;
        public List<BuildEntry> bodies = new List<BuildEntry>();
        public List<HairEntry> hairs = new List<HairEntry>();
        public List<MarkEntry> marks = new List<MarkEntry>();

        /// <summary>직업별 무장 모습 전체 그림 (폭 520에 맞춰 위쪽 정렬, 비율 유지). 같은 직업이면 같은 그림이다.</summary>
        public List<ArmorEntry> armors = new List<ArmorEntry>();

        /// <summary>던전에 서는 직업별 전신 그림. 오른쪽을 본다. 발바닥에서 머리 끝까지가 같은 키로 보이게 그린다.</summary>
        public List<FullBodyEntry> fullBodies = new List<FullBodyEntry>();

        /// <summary>직업별 idle·walk. 없는 직업은 fullBodies의 정지 그림으로 선다.</summary>
        public List<MotionEntry> motions = new List<MotionEntry>();

        /// <summary>적의 전신 그림. 왼쪽을 본다. 없는 적은 임시 도형으로 그린다.</summary>
        public List<FullBodyEntry> enemyBodies = new List<FullBodyEntry>();

        /// <summary>적의 idle. 없는 적은 enemyBodies의 정지 그림으로 선다.</summary>
        public List<MotionEntry> enemyMotions = new List<MotionEntry>();

        /// <summary>용병과 적의 공격 그림. 용병은 오른쪽, 적은 왼쪽을 본다. 없으면 평소 그림을 확대한다.</summary>
        public List<PoseEntry> attackPoses = new List<PoseEntry>();

        /// <summary>용병과 적의 피격 그림. 없으면 평소 그림을 확대한다.</summary>
        public List<PoseEntry> hitPoses = new List<PoseEntry>();

        public Sprite Body(BodyBuild build) => bodies.Find(e => e.build == build)?.sprite;
        public Sprite Hair(HairStyle style) => hairs.Find(e => e.style == style)?.sprite;
        public Sprite Mark(DistinctMark mark) => marks.Find(e => e.mark == mark)?.sprite;
        public Sprite Armor(string job) => armors.Find(e => e.job == job)?.sprite;
        public FullBodyEntry FullBody(string job) => fullBodies.Find(e => e.job == job && e.sprite != null);
        public MotionEntry Motion(string job) => motions.Find(e => e.job == job && e.idle.sheet != null && e.walk.sheet != null);

        /// <param name="job">직업 이름이나 적의 종류.</param>
        public PoseEntry AttackPose(string job, string skill)
            => attackPoses.Find(e => e.job == job && e.sprite != null && e.skill == skill)
               ?? attackPoses.Find(e => e.job == job && e.sprite != null && string.IsNullOrEmpty(e.skill));

        public PoseEntry HitPose(string job) => hitPoses.Find(e => e.job == job && e.sprite != null);

        public FullBodyEntry EnemyBody(EnemyKind kind) => enemyBodies.Find(e => e.job == kind.ToString() && e.sprite != null);
        public MotionEntry EnemyMotion(EnemyKind kind) => enemyMotions.Find(e => e.job == kind.ToString() && e.idle.sheet != null);
    }
}
