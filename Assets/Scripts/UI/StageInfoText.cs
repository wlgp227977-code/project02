using System.Linq;
using NotMyCompanion.Combat;
using NotMyCompanion.Core;

namespace NotMyCompanion.UI
{
    /// <summary>던전 화면에서 스테이지에 마우스를 올리면 보여 주는 간략한 정보. 1번 스테이지만 만들어져 있어 나머지는 잠긴 것으로 나온다.</summary>
    public static class StageInfoText
    {
        private const string HeadingColor = "#B8AC98";

        /// <param name="number">1번부터.</param>
        public static (string title, string detail) Describe(int number)
        {
            var title = GameText.Get("stage.title", ("number", number));
            if (number != 1) return (title, GameText.Get("stage.locked"));

            var boss = EnemyCatalog.StageBoss;
            var enemies = EnemyCatalog.SmallGroup.Concat(EnemyCatalog.GuardedGroup).Concat(EnemyCatalog.BossGroup)
                .Where(kind => kind != boss).Distinct().Select(EnemyCatalog.NameOf);
            var item = EquipmentCatalog.StageReward;
            var note = GameSession.State.isStageRewardTaken
                ? GameText.Get("stage.reward.taken")
                : string.Join(", ", EquipmentCatalog.EffectsOf(item).Select(EquipmentCatalog.TextOf));
            return ($"{title} · {GameText.Get("stage.1.name")}", string.Join("\n", new[]
            {
                Line("stage.boss", EnemyCatalog.NameOf(boss)),
                Line("stage.enemies", string.Join(", ", enemies)),
                Line("stage.rewards", GameText.Get("stage.reward.gold", ("amount", GameRules.ExpeditionReward))),
                Line("stage.boss_reward", $"{EquipmentArt.ColoredNameOf(item)} ({note})"),
            }));
        }

        private static string Line(string headingKey, string text) => $"<color={HeadingColor}>{GameText.Get(headingKey)}</color>  {text}";
    }
}
