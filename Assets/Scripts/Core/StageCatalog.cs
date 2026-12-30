using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Data;
using Unity.Scripting.LifecycleManagement;

namespace NotMyCompanion.Core
{
    /// <summary>방의 배경.</summary>
    public enum Scenery
    {
        /// <summary>기둥과 횃불이 늘어선 묘지의 석실.</summary>
        Crypt,

        /// <summary>나무와 덤불이 우거진 밤의 숲길.</summary>
        Forest,
    }

    /// <summary>던전 스테이지 하나의 지도 크기, 나오는 무리, 보상 (docs/stage-themes.md, 임시값).</summary>
    public sealed class Stage
    {
        /// <summary>1번부터. 저장과 스트링 테이블의 키(stage.{번호}.name)에 쓴다.</summary>
        public int Number { get; internal set; }

        /// <summary>지도를 놓는 바둑판의 크기.</summary>
        public int Columns { get; internal set; }
        public int Rows { get; internal set; }

        /// <summary>입구와 마지막 전투를 넣은 방의 수.</summary>
        public int RoomCount { get; internal set; }

        /// <summary>입구에서 마지막 전투까지 가장 짧은 길의 최소 이동 횟수. 입구를 넣어 이보다 하나 많은 방을 지나야 마지막 전투에 닿는다.</summary>
        public int MinFinalDistance { get; internal set; }

        /// <summary>마지막 전투까지 가면서 피할 수 없는 일반 전투의 최소 횟수.</summary>
        public int MinForcedBattles { get; internal set; }

        /// <summary>일반 전투 방마다 하나씩 나오는 무리. EnemyGroupData 에셋의 이름이다.</summary>
        public IReadOnlyList<string> BattleGroups { get; internal set; }

        /// <summary>마지막 전투에 나오는 보스 무리. EnemyGroupData 에셋의 이름이다.</summary>
        public string BossGroup { get; internal set; }

        /// <summary>탐험을 마치고 돌아오면 받는 골드.</summary>
        public int ExpeditionReward { get; internal set; }

        /// <summary>보스를 처음 쓰러뜨리면 유물 등급으로 얻는 아이템의 ID (docs/equipment.md 7장).</summary>
        public string BossRewardId { get; internal set; }

        /// <summary>가득 찬 불빛이 다 타는 데 걸리는 시간 (초). 긴 스테이지일수록 오래간다.</summary>
        public float TorchBurnSeconds { get; internal set; }

        /// <summary>방의 배경.</summary>
        public Scenery Scenery { get; internal set; }

        internal Stage() { }

        public string Name => GameText.Get($"stage.{Number}.name");

        /// <summary>보스를 처음 쓰러뜨린 보상을 새로 만든다.</summary>
        public EquipmentItem CreateBossReward() => new EquipmentItem { id = BossRewardId, rarity = EquipmentRarity.Relic };
    }

    /// <summary>만들어져 있는 스테이지의 목록.</summary>
    public static class StageCatalog
    {
        /// <summary>1번부터 순서대로.</summary>
        [NoAutoStaticsCleanup]
        public static readonly IReadOnlyList<Stage> All = new[]
        {
            new Stage
            {
                Number = 1,
                Columns = 4,
                Rows = 3,
                RoomCount = 6,
                MinFinalDistance = 4,
                MinForcedBattles = 1,
                BattleGroups = new[] { "Small", "Guarded" },
                BossGroup = "Boss",
                ExpeditionReward = 100,
                BossRewardId = "BoneCharm",
                TorchBurnSeconds = 180f,
                Scenery = Scenery.Crypt,
            },
            new Stage
            {
                Number = 2,
                Columns = 5,
                Rows = 3,
                RoomCount = 9,
                MinFinalDistance = 6,
                MinForcedBattles = 2,
                BattleGroups = new[] { "BanditLookout", "BanditRoadblock", "BanditRitual", "BanditElite" },
                BossGroup = "BanditBoss",
                ExpeditionReward = 150,
                BossRewardId = "SilverRing",
                TorchBurnSeconds = 270f,
                Scenery = Scenery.Forest,
            },
        };

        public static Stage First => All[0];

        /// <summary>방이 가장 많은 스테이지의 방의 수. 지도 화면은 이만큼의 방을 만들어 둔다.</summary>
        public static int MaxRoomCount => All.Max(stage => stage.RoomCount);

        /// <summary>아직 만들지 않은 스테이지면 null.</summary>
        /// <param name="number">1번부터.</param>
        public static Stage Find(int number) => All.FirstOrDefault(stage => stage.Number == number);
    }
}
