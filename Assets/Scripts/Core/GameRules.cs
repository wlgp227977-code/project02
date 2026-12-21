namespace NotMyCompanion.Core
{
    /// <summary>
    /// 1차 빌드 규칙 수치. 모두 임시값이며 기획서와 함께 바꾼다
    /// (game-design.md 2.2 보충 규칙, 4.2 A 피해 규칙, 4.3 캠프 규칙).
    /// </summary>
    public static class GameRules
    {
        public const int PartySize = 4;

        public const int StartingGold = 500;
        public const int ExpeditionReward = 100;

        /// <summary>습격한 도플갱어 1명당 잃는 골드 비율.</summary>
        public const float RaidGoldLossPerDoppelganger = 0.10f;

        public const int FirstApplicantCount = 5;
        public const int ApplicantsPerExpedition = 2;
        public const int MaxWaitingApplicants = 8;

        /// <summary>보유 용병 최대 인원. 가득 찬 상태에서 고용하면 기존 용병 한 명과 교체한다.</summary>
        public const int MaxRoster = 20;
        public const float NewApplicantDoppelgangerChance = 0.30f;
    }
}
