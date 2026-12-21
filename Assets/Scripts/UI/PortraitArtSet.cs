using System;
using System.Collections.Generic;
using NotMyCompanion.Data;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 인물 그림 부품의 스프라이트 묶음. 비어 있는 부품은 임시 도형으로 그린다.
    /// 에셋이 준비되면 이 에셋에 스프라이트를 넣어 교체한다.
    /// 머리·눈 색은 스프라이트에 색을 곱해서 적용하므로 머리·눈 스프라이트는 흰색 계열로 그린다.
    /// </summary>
    [CreateAssetMenu(fileName = "PortraitArtSet", menuName = "Not my Companion/Portrait Art Set")]
    public class PortraitArtSet : ScriptableObject
    {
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
        public class BuildEntry
        {
            public BodyBuild build;
            public Sprite sprite;
        }

        public Sprite head;
        public Sprite eye;

        /// <summary>정체를 드러낸 도플갱어의 괴물 얼굴 전체 그림 (520x640 프레임).</summary>
        public Sprite monster;
        public List<BuildEntry> bodies = new List<BuildEntry>();
        public List<HairEntry> hairs = new List<HairEntry>();
        public List<MarkEntry> marks = new List<MarkEntry>();

        /// <summary>직업별 무장 모습 전체 그림 (520x640 프레임). 같은 직업이면 같은 그림이다.</summary>
        public List<ArmorEntry> armors = new List<ArmorEntry>();

        public Sprite Body(BodyBuild build) => bodies.Find(e => e.build == build)?.sprite;
        public Sprite Hair(HairStyle style) => hairs.Find(e => e.style == style)?.sprite;
        public Sprite Mark(DistinctMark mark) => marks.Find(e => e.mark == mark)?.sprite;
        public Sprite Armor(string job) => armors.Find(e => e.job == job)?.sprite;
    }
}
