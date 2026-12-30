using System;
using System.Collections.Generic;
using NotMyCompanion.Core;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>방의 배경마다 쓰는 그림. 'Import Stage Backgrounds' 메뉴로 채운다.</summary>
    public class SceneryArtSet : ScriptableObject
    {
        /// <summary>그림 묶음의 위치: Assets/Resources/SceneryArtSet.asset</summary>
        public const string ResourcePath = "SceneryArtSet";

        /// <summary>방에 놓는 물건 하나. 그림의 크기와 기준점은 그림의 임포트 설정에 있다. 위치와 크기는 월드 단위다.</summary>
        [Serializable]
        public class Prop
        {
            public Sprite sprite;
            [Tooltip("그림에 곱하는 밝기. 배경과 어울리게 낮춘다.")]
            [Range(0f, 1f)] public float brightness = 1f;
            [Tooltip("기준점에서 잰 그림자의 가운데")]
            public Vector2 shadowCenter;
            [Tooltip("가장자리가 흐려지므로 물건의 밑면보다 넓게 잡는다.")]
            public Vector2 shadowSize;
        }

        [Serializable]
        public class Entry
        {
            public Scenery scenery;
            [Tooltip("좌우로 이어지는 벽과 바닥")]
            public Sprite picture;
            [Tooltip("그림의 위쪽 끝에서 바닥이 시작하는 곳까지의 픽셀")]
            public int floorLine;
            [Tooltip("그림이 닿지 않는 화면 아래쪽의 바닥색")]
            public Color floorColor;
            public Sprite closedDoor;
            public Sprite openDoor;
            public Prop closedChest;
            public Prop openChest;
            [Tooltip("아직 밟지 않은 함정")]
            public Prop trap;
            [Tooltip("밟아서 작동한 함정")]
            public Prop sprungTrap;
            [Tooltip("제단 역할을 하는 물건")]
            public Prop altar;
            [Tooltip("조사하지 않은 제단에 감도는 빛")]
            public Color altarGlow;
            [Tooltip("제단의 밑면에서 빛의 가운데까지의 높이 (월드 단위)")]
            public float altarGlowHeight;

            public bool IsReady => picture != null && closedDoor != null && openDoor != null
                && closedChest.sprite != null && openChest.sprite != null && trap.sprite != null && sprungTrap.sprite != null && altar.sprite != null;
        }

        public List<Entry> entries = new List<Entry>();

        /// <summary>그림이 준비되지 않았으면 null.</summary>
        public static Entry Find(Scenery scenery)
        {
            var set = Resources.Load<SceneryArtSet>(ResourcePath);
            var entry = set == null ? null : set.entries.Find(each => each.scenery == scenery);
            if (entry != null && entry.IsReady) return entry;
            Debug.LogError($"{scenery} 배경 그림이 없습니다. Assets/Imported 저장소를 받고 'Import Stage Backgrounds'를 실행하세요.");
            return null;
        }
    }
}
