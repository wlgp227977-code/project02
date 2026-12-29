namespace NotMyCompanion.Core
{
    /// <summary>
    /// 1차 빌드 규칙 수치. 모두 임시값이며 기획서와 함께 바꾼다
    /// (game-design.md 2.2 보충 규칙, 4.2 A 피해 규칙, 4.3 캠프 규칙).
    /// </summary>
    public static class GameRules
    {
        public const int PartySize = 4;

        /// <summary>치료소 칸 수 (3칸씩 3줄).</summary>
        public const int InfirmarySlots = 9;

        /// <summary>업그레이드하기 전에 열려 있는 치료소 칸 수. 업그레이드할 때마다 한 칸씩 더 열린다.</summary>
        public const int StartingInfirmarySlots = 3;

        /// <summary>치료소에 있는 용병이 탐험 1회 동안 회복하는 체력.</summary>
        public const int InfirmaryHealPerExpedition = 50;

        /// <summary>치료소 첫 업그레이드 비용 (임시값).</summary>
        public const int InfirmaryUpgradeBaseCost = 200;

        /// <summary>치료소를 업그레이드할 때마다 다음 비용이 커지는 배율.</summary>
        public const double InfirmaryUpgradeCostGrowth = 1.5;

        /// <summary>치료소 업그레이드 1회 비용의 상한.</summary>
        public const int InfirmaryUpgradeMaxCost = 1000;

        /// <summary>업그레이드 비용은 이 단위로 반올림한다.</summary>
        public const int UpgradeCostStep = 10;

        /// <summary>체력 막대 한 칸이 나타내는 체력.</summary>
        public const int HealthPerCell = 10;

        /// <summary>스트레스의 최댓값. 용병은 0에서 시작한다.</summary>
        public const int MaxStress = 200;

        /// <summary>스트레스가 이 값 이하로 내려가면 붕괴가 풀린다. 각성한 용병의 스트레스도 이 값이 된다.</summary>
        public const int CalmStress = 100;

        /// <summary>파티에 들지 않고 캠프에서 쉰 용병이 탐험 1회마다 덜어 내는 스트레스 (임시값).</summary>
        public const int CampStressRelief = 30;

        /// <summary>종류마다 탐험에 가져갈 수 있는 보급품의 최대 개수 (임시값).</summary>
        public const int MaxSupplyCount = 9;

        // 보급품의 가격과 효과 (임시값). 탐험 보상 100골드로 한 번 챙기고도 남게 싸다.
        public const int TorchPrice = 5;
        public const int FoodPrice = 10;
        public const int BandagePrice = 10;
        public const int AntidotePrice = 10;

        /// <summary>가득 찬 불빛이 다 타는 데 걸리는 시간 (초).</summary>
        public const float TorchBurnSeconds = 180f;

        /// <summary>횃불 하나가 더하는 밝기 (최대 100).</summary>
        public const int TorchBrightness = 50;

        /// <summary>밝기가 이 값 이하면 어두운 것으로 친다 (최대 100). 어두울 때의 효과는 CombatRules에 있다.</summary>
        public const int DarkLevel = 50;

        /// <summary>어두운 방에서 파티의 스트레스가 한 번 오르는 간격 (초).</summary>
        public const float DarkStressSeconds = 10f;

        /// <summary>식량 하나가 회복하는 체력.</summary>
        public const int FoodHeal = 15;

        public const int StartingGold = 500;
        public const int ExpeditionReward = 100;

        /// <summary>습격한 도플갱어 1명당 잃는 골드 비율.</summary>
        public const float RaidGoldLossPerDoppelganger = 0.10f;

        /// <summary>도플갱어 1명의 습격이 용병에게서 깎는 체력 (최대 체력 대비).</summary>
        public const float RaidHealthLoss = 0.5f;

        public const int FirstApplicantCount = 5;
        public const int ApplicantsPerExpedition = 2;
        public const int MaxWaitingApplicants = 8;

        /// <summary>보유 용병 최대 인원. 가득 찬 상태에서 고용하면 기존 용병 한 명과 교체한다.</summary>
        public const int MaxRoster = 20;
        public const float NewApplicantDoppelgangerChance = 0.30f;

        /// <summary>새 지원자가 눈·코·입이 뒤죽박죽인 도플갱어일 확률. 도플갱어 확률에 포함된다.</summary>
        public const float NewApplicantJumbledFaceChance = 0.05f;

        /// <summary>도플갱어 가운데 생김새(뒤죽박죽 얼굴 포함)가 단서인 비율. 나머지는 서류가 단서다.</summary>
        public const float DoppelgangerAppearanceClueShare = 0.35f;

        /// <summary>새로 오는 진짜 용병의 직업·소속·출신지 중 하나가 서류끼리 다를 확률.</summary>
        public const float HumanDocumentMismatchChance = 0.30f;

        /// <summary>직업·소속·출신지의 불일치를 짚었을 때, 해명하는 대신 바로 보유 용병을 지인으로 대는 지원자의 비율. 사람과 도플갱어가 같다.</summary>
        public const float AcquaintanceClaimChance = 0.35f;

        /// <summary>직접 해명한 지원자 가운데, 더 증명할 방법이 있냐고 물으면 지인을 대는 비율. 나머지는 증명할 방법이 없다고 한다.</summary>
        public const float AcquaintanceProofChance = 0.5f;
    }
}
