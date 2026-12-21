using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Data;
using NotMyCompanion.Recruitment;

namespace NotMyCompanion.Core
{
    /// <summary>
    /// 씬과 관계없이 유지되는 게임 진행 상태. 이 객체를 그대로 저장한다.
    /// 필드를 추가하거나 의미를 바꾸면 CurrentVersion을 올리고 MigrateFrom을 고친다.
    /// </summary>
    [Serializable]
    public class GameState
    {
        public const int CurrentVersion = 3;

        public int version = CurrentVersion;
        public int gold;
        public int expeditionCount;

        /// <summary>심사를 기다리는 지원자. 맨 앞이 지금 심사할 지원자다 (최대 GameRules.MaxWaitingApplicants).</summary>
        public List<ApplicantDefinition> waitingApplicants = new List<ApplicantDefinition>();

        /// <summary>버전 2 이하 저장에서 다음 지원자 순번. 변환에만 쓴다.</summary>
        [UnityEngine.SerializeField] private int nextApplicantIndex;

        /// <summary>살아 있는 보유 용병. 사망하거나 처리된 용병은 빠진다.</summary>
        public List<AdventurerData> adventurers = new List<AdventurerData>();

        public static GameState CreateNew()
        {
            return new GameState
            {
                gold = GameRules.StartingGold,
                waitingApplicants = ApplicantFactory.CreateFirstBatch(),
            };
        }

        // ------------------------------------------------------------------
        // 조회
        // ------------------------------------------------------------------

        /// <summary>파티원을 1열부터 순서대로.</summary>
        public IEnumerable<AdventurerData> Party => adventurers.Where(a => a.IsInParty).OrderBy(a => a.partyRank);

        /// <summary>파티에 편성되지 않고 캠프에 남은 용병.</summary>
        public IEnumerable<AdventurerData> CampMembers => adventurers.Where(a => !a.IsInParty);

        public AdventurerData GetAtRank(int rank) => adventurers.FirstOrDefault(a => a.partyRank == rank);

        public bool IsRosterFull => adventurers.Count >= GameRules.MaxRoster;

        // ------------------------------------------------------------------
        // 용병
        // ------------------------------------------------------------------

        public void AddAdventurer(AdventurerData adventurer)
        {
            if (adventurer == null) throw new ArgumentNullException(nameof(adventurer));
            SetRank(adventurer, AdventurerData.NoRank);
            adventurers.Add(adventurer);
        }

        /// <summary>사망·처리된 용병을 보유 목록에서 뺀다.</summary>
        public void RemoveAdventurer(AdventurerData adventurer)
        {
            adventurers.Remove(adventurer);
        }

        // ------------------------------------------------------------------
        // 파티 편성 (기획서 2.3: 4명, 1~4열 한 칸에 한 명)
        // ------------------------------------------------------------------

        /// <summary>
        /// 용병을 지정한 열에 세운다. 그 열에 다른 용병이 있으면,
        /// 옮겨 오는 용병이 파티에 있었을 때는 자리를 맞바꾸고 아니면 그 용병을 캠프로 돌려보낸다.
        /// </summary>
        public void AssignToParty(AdventurerData adventurer, int rank)
        {
            RequireOwned(adventurer);
            if (rank < 1 || rank > GameRules.PartySize)
                throw new ArgumentOutOfRangeException(nameof(rank), rank, $"열은 1~{GameRules.PartySize}이어야 합니다.");
            if (adventurer.condition == AdventurerCondition.Dead)
                throw new InvalidOperationException("사망한 용병은 편성할 수 없습니다.");

            var previousRank = adventurer.partyRank;
            if (previousRank == rank) return;

            var occupant = GetAtRank(rank);
            if (occupant != null)
                SetRank(occupant, previousRank);
            SetRank(adventurer, rank);
        }

        public void RemoveFromParty(AdventurerData adventurer)
        {
            RequireOwned(adventurer);
            SetRank(adventurer, AdventurerData.NoRank);
        }

        // ------------------------------------------------------------------
        // 골드
        // ------------------------------------------------------------------

        public void AddGold(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            gold += amount;
        }

        /// <summary>골드를 잃는다. 0 아래로는 내려가지 않으며, 실제로 잃은 양을 돌려준다.</summary>
        public int LoseGold(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            var lost = Math.Min(amount, gold);
            gold -= lost;
            return lost;
        }

        // ------------------------------------------------------------------
        // 지원자
        // ------------------------------------------------------------------

        /// <summary>지금 심사할 지원자. 대기 지원자가 없으면 null.</summary>
        public ApplicantDefinition CurrentApplicant => waitingApplicants.Count > 0 ? waitingApplicants[0] : null;

        /// <summary>고용·거절이 끝난 지원자를 대기 목록에서 뺀다.</summary>
        public void RemoveApplicant(ApplicantDefinition applicant)
        {
            waitingApplicants.Remove(applicant);
        }

        /// <summary>
        /// 탐험을 다녀온 뒤 새 지원자를 남은 대기 지원자 뒤에 더한다 (기획서 2.2).
        /// 대기 지원자가 최대 인원을 넘지 않을 만큼만 더하고, 더한 인원을 돌려준다.
        /// </summary>
        public int AddNewApplicants(Random rng)
        {
            var count = Math.Min(GameRules.ApplicantsPerExpedition, GameRules.MaxWaitingApplicants - waitingApplicants.Count);
            if (count <= 0) return 0;

            var usedNames = new HashSet<string>(
                adventurers.Select(a => a.displayIdentity?.name)
                    .Concat(waitingApplicants.Select(a => a.submittedDocuments?.name))
                    .Where(n => !string.IsNullOrEmpty(n)));
            waitingApplicants.AddRange(ApplicantFactory.CreateBatch(rng, count, usedNames));
            return count;
        }

        // ------------------------------------------------------------------
        // 불러온 뒤 정리
        // ------------------------------------------------------------------

        /// <summary>이전 버전 저장을 현재 구조로 바꾼다.</summary>
        public void MigrateFrom(int savedVersion)
        {
            if (savedVersion < 2)
            {
                // 버전 1(M1)에는 골드가 없었다.
                gold = GameRules.StartingGold;
            }

            if (savedVersion < 3)
            {
                // 버전 2까지는 M1 고정 지원자 8명을 순번으로 심사했다.
                // 첫 모집 5명 중 그 순번에 아직 닿지 않은 지원자만 대기 지원자로 남긴다.
                waitingApplicants = ApplicantFactory.CreateFirstBatch()
                    .Where(a => ApplicantFactory.FirstBatchLegacyIndex(a.id) >= nextApplicantIndex)
                    .ToList();
                nextApplicantIndex = 0;
            }

            version = CurrentVersion;
        }

        /// <summary>
        /// 저장 파일이 어긋나 있어도 규칙에 맞게 고친다:
        /// 빈 항목·사망자 제거, 범위 밖이거나 겹친 열 해제, 소속을 열과 맞춤, 골드 음수 방지.
        /// </summary>
        public void Normalize()
        {
            if (adventurers == null) adventurers = new List<AdventurerData>();
            if (waitingApplicants == null) waitingApplicants = new List<ApplicantDefinition>();
            waitingApplicants.RemoveAll(a => a == null);
            adventurers.RemoveAll(a => a == null || a.condition == AdventurerCondition.Dead);

            var taken = new HashSet<int>();
            var ids = new HashSet<string>();
            foreach (var adventurer in adventurers)
            {
                // 화면과 파티 편성은 id로 용병을 찾으므로 비었거나 겹친 id는 새로 만든다.
                if (string.IsNullOrEmpty(adventurer.id) || !ids.Add(adventurer.id))
                {
                    adventurer.id = Guid.NewGuid().ToString("N");
                    ids.Add(adventurer.id);
                }

                if (adventurer.displayIdentity == null) adventurer.displayIdentity = new IdentityInfo();
                if (adventurer.appearance == null) adventurer.appearance = new AppearanceInfo();

                // 잠입 상태와 정체 공개는 도플갱어에게만 의미가 있다 (기획서 4.3).
                if (adventurer.IsDoppelganger)
                {
                    adventurer.infiltration = InfiltrationState.Infiltrating;
                }
                else
                {
                    adventurer.infiltration = InfiltrationState.None;
                    adventurer.isExposed = false;
                }

                var rank = adventurer.partyRank;
                var valid = rank >= 1 && rank <= GameRules.PartySize && taken.Add(rank);
                SetRank(adventurer, valid ? rank : AdventurerData.NoRank);
            }

            if (gold < 0) gold = 0;
            if (expeditionCount < 0) expeditionCount = 0;
        }

        /// <summary>열과 소속(캠프/파티)을 항상 함께 바꾼다. 도플갱어는 이 소속으로 습격형/잠입형이 갈린다 (기획서 4.2).</summary>
        private static void SetRank(AdventurerData adventurer, int rank)
        {
            adventurer.partyRank = rank;
            adventurer.location = rank == AdventurerData.NoRank ? AdventurerLocation.Camp : AdventurerLocation.Party;
        }

        private void RequireOwned(AdventurerData adventurer)
        {
            if (adventurer == null) throw new ArgumentNullException(nameof(adventurer));
            if (!adventurers.Contains(adventurer))
                throw new InvalidOperationException("보유 용병이 아닙니다.");
        }
    }
}
