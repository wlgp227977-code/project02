using System.Linq;
using NotMyCompanion.Combat;
using NotMyCompanion.Core;

namespace NotMyCompanion.UI
{
    /// <summary>던전 화면에서 스테이지에 마우스를 올리면 보여 주는 간략한 정보. 아직 만들지 않은 스테이지는 잠긴 것으로, 열리지 않은 스테이지는 이름과 여는 방법만 나온다.</summary>
    public static class StageInfoText
    {
        private const string HeadingColor = "#B8AC98";

        /// <param name="number">1번부터.</param>
        public static (string title, string detail) Describe(int number)
        {
            var title = GameText.Get("stage.title", ("number", number));
            var stage = StageCatalog.Find(number);
            if (stage == null) return (title, GameText.Get("stage.locked"));

            if (!GameSession.State.IsUnlocked(stage))
                return ($"{title} · {stage.Name}", GameText.Get("stage.locked.previous", ("number", number - 1)));

            var boss = EnemyCatalog.BossOf(stage);
            var enemies = stage.BattleGroups.Append(stage.BossGroup).SelectMany(EnemyCatalog.LoadGroup)
                .Where(kind => kind != boss).Distinct().Select(EnemyCatalog.NameOf);
            var item = stage.CreateBossReward();
            var note = GameSession.State.HasCleared(stage)
                ? GameText.Get("stage.reward.taken")
                : string.Join(", ", EquipmentCatalog.EffectsOf(item).Select(EquipmentCatalog.TextOf));
            return ($"{title} · {stage.Name}", string.Join("\n", new[]
            {
                Line("stage.boss", EnemyCatalog.NameOf(boss)),
                Line("stage.enemies", string.Join(", ", enemies)),
                Line("stage.rewards", GameText.Get("stage.reward.gold", ("amount", stage.ExpeditionReward))),
                Line("stage.boss_reward", $"{EquipmentArt.ColoredNameOf(item)} ({note})"),
            }));
        }

        private static string Line(string headingKey, string text) => $"<color={HeadingColor}>{GameText.Get(headingKey)}</color>  {text}";
    }
}
