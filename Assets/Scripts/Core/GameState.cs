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
        public const int CurrentVersion = 18;

        public int version = CurrentVersion;
        public int gold;
        public int expeditionCount;

        /// <summary>며칠째인지 (1부터). 탐험을 한 번 다녀오거나 캠프에서 하룻밤을 보내면 하루가 지난다.</summary>
        public int day = 1;

        /// <summary>치료소를 업그레이드한 횟수.</summary>
        public int infirmaryUpgrades;

        /// <summary>심사를 기다리는 지원자. 맨 앞이 지금 심사할 지원자다 (최대 GameRules.MaxWaitingApplicants).</summary>
        public List<ApplicantDefinition> waitingApplicants = new List<ApplicantDefinition>();

        /// <summary>버전 2 이하 저장에서 다음 지원자 순번. 변환에만 쓴다.</summary>
        [UnityEngine.SerializeField] private int nextApplicantIndex;

        /// <summary>살아 있는 보유 용병. 사망하거나 처리된 용병은 빠진다.</summary>
        public List<AdventurerData> adventurers = new List<AdventurerData>();

        /// <summary>캠프 인벤토리의 장착 아이템. 얻은 순서다 (최대 GameRules.MaxEquipment).</summary>
        public List<EquipmentItem> equipment = new List<EquipmentItem>();

        /// <summary>보스를 한 번이라도 쓰러뜨린 스테이지의 번호. 스테이지의 유물은 처음 한 번만 준다.</summary>
        public List<int> clearedStages = new List<int>();

        /// <summary>버전 17 이하 저장에서 스테이지 1의 유물을 받았는지. 변환에만 쓴다.</summary>
        [UnityEngine.SerializeField] private bool isStageRewardTaken;

        /// <summary>상점에 진열된 물건. GameRules.ShopGoodsCount개다.</summary>
        public List<ShopGoods> shopGoods = new List<ShopGoods>();

        /// <summary>지금 진열된 물건이 들어온 날.</summary>
        public int shopStockDay;

        public static GameState CreateNew()
        {
            var state = new GameState
            {
                gold = GameRules.StartingGold,
                waitingApplicants = ApplicantFactory.CreateFirstBatch(),
            };
            state.RestockShop(new Random());
            return state;
        }

        // ------------------------------------------------------------------
        // 조회
        // ------------------------------------------------------------------

        /// <summary>파티원을 1열부터 순서대로.</summary>
        public IEnumerable<AdventurerData> Party => adventurers.Where(a => a.IsInParty).OrderBy(a => a.partyRank);

        /// <summary>파티에 편성되지 않고 캠프에 남은 용병.</summary>
        public IEnumerable<AdventurerData> CampMembers => adventurers.Where(a => !a.IsInParty);

        public AdventurerData GetAtRank(int rank) => adventurers.FirstOrDefault(a => a.partyRank == rank);

        public AdventurerData GetAtInfirmarySlot(int slot) => adventurers.FirstOrDefault(a => a.infirmarySlot == slot);

        /// <summary>지금 열려 있는 치료소 칸 수. 1번 칸부터 차례로 열린다.</summary>
        public int OpenInfirmarySlots => Math.Min(GameRules.InfirmarySlots, GameRules.StartingInfirmarySlots + infirmaryUpgrades);

        public bool IsRosterFull => adventurers.Count >= GameRules.MaxRoster;

        // ------------------------------------------------------------------
        // 용병
        // ------------------------------------------------------------------

        public void AddAdventurer(AdventurerData adventurer)
        {
            if (adventurer == null) throw new ArgumentNullException(nameof(adventurer));
            SetRank(adventurer, AdventurerData.NoRank);
            adventurer.infirmarySlot = AdventurerData.NoInfirmarySlot;
            adventurers.Add(adventurer);
        }

        /// <summary>사망·처리·해고된 용병을 보유 목록에서 뺀다. 장착했던 아이템은 인벤토리로 돌아온다. 던전에서 파티가 전멸했으면 뒤이어 LoseEquipment로 잃는다. 가득 차서 넘친 것도 잃지 않고, 자리가 나면 칸에 보인다.</summary>
        public void RemoveAdventurer(AdventurerData adventurer)
        {
            if (!adventurers.Remove(adventurer)) return;
            equipment.AddRange(adventurer.equipped);
            adventurer.equipped.Clear();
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
        // 치료소
        // ------------------------------------------------------------------

        /// <summary>
        /// 용병을 치료소의 지정한 칸에 넣는다. 파티에 있던 용병은 파티에서 빠진다. 그 칸에 다른 용병이 있으면,
        /// 옮겨 오는 용병이 치료소에 있었을 때는 자리를 맞바꾸고 아니면 그 용병을 캠프로 돌려보낸다.
        /// </summary>
        public void AssignToInfirmary(AdventurerData adventurer, int slot)
        {
            RequireOwned(adventurer);
            if (slot < 1 || slot > OpenInfirmarySlots)
                throw new ArgumentOutOfRangeException(nameof(slot), slot, $"열려 있는 칸은 1~{OpenInfirmarySlots}입니다.");

            var previousSlot = adventurer.infirmarySlot;
            if (previousSlot == slot) return;

            var occupant = GetAtInfirmarySlot(slot);
            if (occupant != null)
                occupant.infirmarySlot = previousSlot;
            SetRank(adventurer, AdventurerData.NoRank);
            adventurer.infirmarySlot = slot;
        }

        /// <summary>하루가 지났을 때 캠프에서 쉰 용병(치료소 포함)의 스트레스를 덜어 낸다. 실제로 줄어든 용병과 양을 돌려준다.</summary>
        public static List<CampRest> Rest(IEnumerable<AdventurerData> members)
        {
            var rested = new List<CampRest>();
            foreach (var member in members)
            {
                var wasCollapsed = member.isCollapsed;
                var amount = member.RelieveStress(GameRules.CampStressRelief + member.Bonus[EquipmentStat.CampRest]);
                if (amount > 0) rested.Add(new CampRest(member, amount, wasCollapsed && !member.isCollapsed));
            }
            return rested;
        }

        /// <summary>하루가 지났을 때 치료소의 용병을 회복시킨다. 실제로 회복한 용병과 회복량을 돌려준다.</summary>
        public List<InfirmaryHealing> HealInfirmaryPatients()
        {
            var healed = new List<InfirmaryHealing>();
            foreach (var patient in adventurers.Where(a => a.IsInInfirmary).OrderBy(a => a.infirmarySlot))
            {
                var amount = patient.InfirmaryHealAmount;
                if (amount <= 0) continue;
                patient.health += amount;
                healed.Add(new InfirmaryHealing(patient, amount));
            }
            return healed;
        }

        public bool IsInfirmaryFullyUpgraded => OpenInfirmarySlots >= GameRules.InfirmarySlots;

        /// <summary>다음 치료소 업그레이드 비용. 반올림한 값이 아니라 첫 비용에서 바로 계산해 오차가 쌓이지 않는다.</summary>
        public int InfirmaryUpgradeCost
        {
            get
            {
                var cost = GameRules.InfirmaryUpgradeBaseCost * Math.Pow(GameRules.InfirmaryUpgradeCostGrowth, infirmaryUpgrades);
                var rounded = (int)Math.Round(cost / GameRules.UpgradeCostStep, MidpointRounding.AwayFromZero) * GameRules.UpgradeCostStep;
                return Math.Min(rounded, GameRules.InfirmaryUpgradeMaxCost);
            }
        }

        public bool CanUpgradeInfirmary => !IsInfirmaryFullyUpgraded && gold >= InfirmaryUpgradeCost;

        /// <summary>골드를 내고 치료소를 업그레이드해 한 칸을 더 연다. 골드가 모자라거나 모든 칸이 열려 있으면 false.</summary>
        public bool UpgradeInfirmary()
        {
            if (!CanUpgradeInfirmary) return false;
            LoseGold(InfirmaryUpgradeCost);
            infirmaryUpgrades++;
            return true;
        }

        public void RemoveFromInfirmary(AdventurerData adventurer)
        {
            RequireOwned(adventurer);
            adventurer.infirmarySlot = AdventurerData.NoInfirmarySlot;
        }

        // ------------------------------------------------------------------
        // 훈련소
        // ------------------------------------------------------------------

        /// <summary>용병이 그 스킬을 가지고 있고, 더 강화할 수 있으며, 골드가 충분한지.</summary>
        public bool CanUpgradeSkill(AdventurerData adventurer, string skillId)
        {
            RequireOwned(adventurer);
            var upgrades = adventurer.UpgradesOf(skillId);
            return upgrades < GameRules.MaxSkillUpgrades && gold >= GameRules.SkillUpgradeCost(upgrades)
                && adventurer.Skills.Any(skill => skill.Info.Id == skillId);
        }

        /// <summary>골드를 내고 스킬을 한 단계 강화한다. 강화할 수 없으면 골드를 내지 않고 false.</summary>
        public bool UpgradeSkill(AdventurerData adventurer, string skillId)
        {
            if (!CanUpgradeSkill(adventurer, skillId)) return false;
            LoseGold(GameRules.SkillUpgradeCost(adventurer.UpgradesOf(skillId)));
            var training = adventurer.training.Find(each => each.skillId == skillId);
            if (training == null) adventurer.training.Add(training = new SkillTraining { skillId = skillId });
            training.upgrades++;
            return true;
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
        // 보급품. 산 것은 탐험(DungeonRun)이 가지고 있고 여기에는 저장하지 않는다.
        // ------------------------------------------------------------------

        /// <param name="order">종류마다 사려는 개수. SupplyKind의 번호 순서다.</param>
        public static int CostOf(IReadOnlyList<int> order) => SupplyCatalog.All.Sum(kind => SupplyCatalog.PriceOf(kind) * order[(int)kind]);

        /// <summary>골드가 충분하고 종류마다 최대 개수를 넘지 않는지. 아무것도 사지 않는 주문도 된다.</summary>
        public bool CanBuySupplies(IReadOnlyList<int> order)
            => CostOf(order) <= gold && order.All(amount => amount >= 0 && amount <= GameRules.MaxSupplyCount);

        /// <summary>주문한 만큼 골드를 낸다. 살 수 없는 주문이면 내지 않고 false.</summary>
        public bool PayForSupplies(IReadOnlyList<int> order)
        {
            if (!CanBuySupplies(order)) return false;
            LoseGold(CostOf(order));
            return true;
        }

        // ------------------------------------------------------------------
        // 캠프 상점과 장착 아이템
        // ------------------------------------------------------------------

        public bool IsEquipmentFull => equipment.Count >= GameRules.MaxEquipment;

        /// <summary>상점의 물건이 바뀔 때까지 남은 날.</summary>
        public int DaysUntilRestock => shopStockDay + GameRules.ShopRestockDays - day;

        /// <summary>때가 되었으면 상점의 물건을 모두 바꾼다. 날짜가 바뀔 때마다 부른다.</summary>
        public void RestockShopIfDue(Random rng)
        {
            if (DaysUntilRestock <= 0) RestockShop(rng);
        }

        private void RestockShop(Random rng)
        {
            shopGoods = EquipmentCatalog.RollShopGoods(rng);
            shopStockDay = day;
        }

        /// <param name="index">shopGoods에서의 번호.</param>
        public bool CanBuyEquipment(int index)
            => !shopGoods[index].isSold && !IsEquipmentFull && gold >= EquipmentCatalog.PriceOf(shopGoods[index].item);

        /// <summary>골드를 내고 진열된 물건을 사서 인벤토리에 넣는다. 살 수 없으면 골드를 내지 않고 false.</summary>
        public bool BuyEquipment(int index)
        {
            if (!CanBuyEquipment(index)) return false;
            var goods = shopGoods[index];
            LoseGold(EquipmentCatalog.PriceOf(goods.item));
            goods.isSold = true;
            equipment.Add(new EquipmentItem { id = goods.item.id, rarity = goods.item.rarity });
            return true;
        }

        /// <summary>가진 장착 아이템을 팔고, 받은 골드를 돌려준다.</summary>
        /// <param name="index">equipment에서의 번호.</param>
        public int SellEquipment(int index)
        {
            var price = EquipmentCatalog.SellPriceOf(equipment[index]);
            equipment.RemoveAt(index);
            AddGold(price);
            return price;
        }

        /// <summary>대장간에서 강화할 수 있는 등급이고 골드가 충분한지.</summary>
        public bool CanUpgradeEquipment(EquipmentItem item)
            => !EquipmentCatalog.IsMaxRarity(item) && gold >= GameRules.EquipmentUpgradeCost(item.rarity);

        /// <summary>골드를 내고 아이템을 다음 등급으로 강화해 본다. 실패하면 아이템은 그대로이고 다음 확률이 오른다.</summary>
        /// <param name="item">인벤토리에 있거나 보유 용병이 장착한 아이템.</param>
        /// <returns>성공했는지.</returns>
        public bool UpgradeEquipment(EquipmentItem item, Random rng)
        {
            var wearer = WearerOf(item);
            if (wearer == null && !equipment.Contains(item)) throw new ArgumentException("가진 아이템이 아닙니다.", nameof(item));
            if (!CanUpgradeEquipment(item)) throw new InvalidOperationException("강화할 수 없는 아이템입니다.");

            LoseGold(GameRules.EquipmentUpgradeCost(item.rarity));
            if (rng.Next(100) >= EquipmentCatalog.UpgradeChanceOf(item))
            {
                item.upgradeFailures++;
                return false;
            }

            if (wearer == null) Improve();
            else ChangeEquipped(wearer, _ => Improve());
            return true;

            void Improve()
            {
                item.rarity++;
                item.upgradeFailures = 0;
            }
        }

        /// <summary>그 아이템을 장착한 용병. 없으면 null.</summary>
        public AdventurerData WearerOf(EquipmentItem item) => adventurers.FirstOrDefault(a => a.equipped.Contains(item));

        /// <summary>인벤토리에서 바로 그 아이템들을 없애고, 없앤 수를 돌려준다. 이름과 등급이 같은 다른 아이템은 남는다.</summary>
        public int LoseEquipment(IEnumerable<EquipmentItem> items) => items.Count(equipment.Remove);

        /// <summary>그 스테이지의 보스를 한 번이라도 쓰러뜨렸는지.</summary>
        public bool HasCleared(Stage stage) => clearedStages.Contains(stage.Number);

        /// <summary>들어갈 수 있는 스테이지인지. 앞 스테이지의 보스를 한 번 쓰러뜨리면 열린다.</summary>
        public bool IsUnlocked(Stage stage) => stage.Number == 1 || clearedStages.Contains(stage.Number - 1);

        /// <summary>스테이지의 보스를 쓰러뜨린 것을 기록하고, 처음이면 보상을 인벤토리에 넣는다. 이미 받았으면 null. 가득 차서 넘친 것도 잃지 않고, 자리가 나면 칸에 보인다.</summary>
        public EquipmentItem AddBossReward(Stage stage)
        {
            if (HasCleared(stage)) return null;
            clearedStages.Add(stage.Number);
            var item = stage.CreateBossReward();
            equipment.Add(item);
            return item;
        }

        /// <summary>인벤토리의 아이템을 용병에게 장착한다.</summary>
        /// <param name="index">equipment에서의 번호.</param>
        /// <param name="replaced">자리를 내주고 인벤토리로 돌아올, 장착하고 있던 같은 종류의 아이템. 빈자리에 넣으면 null.</param>
        public void Equip(AdventurerData adventurer, int index, EquipmentItem replaced)
        {
            var item = equipment[index];
            var kind = EquipmentCatalog.KindOf(item);
            if (replaced == null)
            {
                if (adventurer.equipped.Count(each => EquipmentCatalog.KindOf(each) == kind) >= EquipmentCatalog.SlotsOf(kind))
                    throw new InvalidOperationException("장착할 빈자리가 없습니다.");
                equipment.RemoveAt(index);
                ChangeEquipped(adventurer, equipped => equipped.Add(item));
                return;
            }

            var slot = adventurer.equipped.IndexOf(replaced);
            if (slot < 0 || EquipmentCatalog.KindOf(replaced) != kind) throw new ArgumentException("바꿀 수 없는 아이템입니다.", nameof(replaced));
            equipment[index] = replaced;
            ChangeEquipped(adventurer, equipped => equipped[slot] = item);
        }

        /// <summary>장착한 아이템을 인벤토리로 돌려놓는다. 인벤토리가 가득 찼으면 그대로 두고 false.</summary>
        public bool Unequip(AdventurerData adventurer, EquipmentItem item)
        {
            if (IsEquipmentFull || !adventurer.equipped.Contains(item)) return false;
            ChangeEquipped(adventurer, equipped => equipped.Remove(item));
            equipment.Add(item);
            return true;
        }

        /// <summary>최대 체력이 바뀌면 체력도 같은 만큼 바꿔, 잃은 체력은 그대로 둔다. 1보다 내려가지는 않는다.</summary>
        private static void ChangeEquipped(AdventurerData adventurer, Action<List<EquipmentItem>> change)
        {
            var before = adventurer.MaxHealth;
            change(adventurer.equipped);
            adventurer.health = Math.Max(1, adventurer.health + adventurer.MaxHealth - before);
        }

        /// <summary>진열된 물건과 그 수, 들어온 날이 규칙에 맞는지.</summary>
        private bool IsShopValid()
            => shopGoods != null && shopGoods.Count == GameRules.ShopGoodsCount
               && shopGoods.All(goods => goods != null && EquipmentCatalog.IsValid(goods.item))
               && shopStockDay <= day && DaysUntilRestock > 0;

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
        /// 하루가 지나면 새 지원자를 남은 대기 지원자 뒤에 더한다 (기획서 2.2).
        /// 대기 지원자가 최대 인원을 넘지 않을 만큼만 더하고, 더한 인원을 돌려준다.
        /// </summary>
        public int AddNewApplicants(Random rng)
        {
            var count = Math.Min(GameRules.ApplicantsPerExpedition, GameRules.MaxWaitingApplicants - waitingApplicants.Count);
            if (count <= 0) return 0;

            waitingApplicants.AddRange(ApplicantFactory.CreateBatch(rng, count, UsedNames(), UsedLooks()));
            return count;
        }

        /// <summary>도플갱어 지원자 1명을 대기 목록 두 번째에 넣는다 (치트용). 대기 지원자가 없으면 첫 번째가 된다. 대기 지원자가 가득 차 있으면 false.</summary>
        /// <remarks>jumbledFace면 눈·코·입이 뒤죽박죽인 도플갱어, 아니면 다른 불일치가 있는 도플갱어다.</remarks>
        public bool AddDoppelgangerApplicant(Random rng, bool jumbledFace = false)
        {
            if (waitingApplicants.Count >= GameRules.MaxWaitingApplicants) return false;
            waitingApplicants.Insert(Math.Min(1, waitingApplicants.Count),
                ApplicantFactory.CreateRandom(rng, true, UsedNames(), UsedLooks(), jumbledFace));
            return true;
        }

        /// <summary>보유 용병과 대기 지원자가 쓰고 있는 이름.</summary>
        private HashSet<string> UsedNames()
            => new HashSet<string>(
                adventurers.Select(a => a.displayIdentity?.name)
                    .Concat(waitingApplicants.Select(a => a.submittedDocuments?.name))
                    .Where(n => !string.IsNullOrEmpty(n)));

        /// <summary>보유 용병과 대기 지원자가 쓰고 있는 얼굴 (AppearanceInfo.LookKey).</summary>
        private HashSet<string> UsedLooks()
        {
            var looks = new HashSet<string>(adventurers.Where(a => a?.appearance != null).Select(a => a.appearance.LookKey));
            foreach (var applicant in waitingApplicants.Where(a => a != null))
            {
                if (applicant.visibleAppearance != null) looks.Add(applicant.visibleAppearance.LookKey);
            }
            return looks;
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

            // 버전 4: 버전 3까지 한국어였던 이름·직업·소속·출신지를 영어로 바꾸던 단계. 변환 코드는 지웠으므로
            // 버전 3 이하의 저장은 그 글자가 한국어로 남는다 (게임 진행에는 지장 없음).

            if (savedVersion < 5)
                RemoveDuplicateLooks();

            // 버전 6: 치료소 칸(infirmarySlot)과 업그레이드 횟수(infirmaryUpgrades) 추가. 이전 저장에는 없어 0으로 읽히므로 바꿀 것이 없다.

            if (savedVersion < 7 && adventurers != null)
            {
                // 버전 6까지는 체력이 없었다. 모두 가득 찬 상태로 시작한다.
                foreach (var adventurer in adventurers)
                    if (adventurer != null) adventurer.health = adventurer.MaxHealth;
            }

            // 버전 8: 부상 상태(condition)를 없앴다. 이전 저장의 부상은 읽지 않고 버리며, 체력은 그대로 둔다.

            if (savedVersion < 9)
            {
                // 버전 8까지는 소속과 출신지를 화면에 보이는 영어 이름으로 저장했다.
                foreach (var adventurer in adventurers ?? new List<AdventurerData>())
                    IdentityCatalog.ConvertNamesToIds(adventurer?.displayIdentity);
                foreach (var applicant in waitingApplicants ?? new List<ApplicantDefinition>())
                {
                    if (applicant == null) continue;
                    IdentityCatalog.ConvertNamesToIds(applicant.actualIdentity);
                    IdentityCatalog.ConvertNamesToIds(applicant.submittedDocuments);
                    IdentityCatalog.ConvertNamesToIds(applicant.idCard?.identity);
                    IdentityCatalog.ConvertNamesToIds(applicant.rosterRecord?.identity);
                }
            }

            // 버전 10: 스트레스(stress) 추가. 이전 저장에는 없어 0으로 읽히므로 바꿀 것이 없다.

            // 버전 11: 붕괴(isCollapsed) 추가. 이전 저장에는 없어 false로 읽힌다. 스트레스가 이미 최대인 용병은 다음에 스트레스를 받을 때 판정한다.

            // 버전 12: 날짜(day) 추가. 그때까지 다녀온 탐험의 횟수만큼 지난 것으로 친다.
            if (savedVersion < 12) day = Math.Max(0, expeditionCount) + 1;

            // 버전 13: 스킬 강화(training) 추가. 이전 저장에는 없어 강화하지 않은 것으로 읽히므로 바꿀 것이 없다.

            // 버전 14: 장착 아이템(equipment)과 상점의 물건(shopGoods, shopStockDay) 추가. 이전 저장에는 물건이 없어 Normalize가 새로 진열한다.

            // 버전 15: 용병이 장착한 아이템(equipped) 추가. 이전 저장에는 없어 장착하지 않은 것으로 읽힌다.

            // 버전 16: 스테이지의 유물을 받았는지(isStageRewardTaken) 추가. 이전 저장에는 없어 받지 않은 것으로 읽힌다.

            // 버전 17: 장착 아이템마다 강화에 실패한 횟수(upgradeFailures) 추가. 이전 저장에는 없어 0으로 읽힌다.

            if (savedVersion < 18)
            {
                // 버전 17까지는 스테이지 1의 유물을 받았는지만 저장했다.
                clearedStages = new List<int>();
                if (isStageRewardTaken) clearedStages.Add(1);
                isStageRewardTaken = false;
            }

            version = CurrentVersion;
        }

        /// <summary>
        /// 버전 4까지는 같은 기본 용병이 여러 번 나와 같은 얼굴의 사람이 함께 있을 수 있었다.
        /// 보유 용병은 앞사람을 남기고 뒷사람의 생김새를 겹치지 않는 기본 용병의 생김새로 바꾼다 (직업은 그대로).
        /// 대기 지원자는 서류와 생김새를 함께 맞춰야 하므로, 겹치는 지원자를 같은 정체의 새 지원자로 바꾼다.
        /// </summary>
        private void RemoveDuplicateLooks()
        {
            // 바꿀 얼굴은 보유 용병 누구와도 겹치지 않게 고른다 (뒤에 있는 사람의 얼굴과도).
            var roster = (adventurers ?? new List<AdventurerData>()).Where(a => a?.appearance != null).ToList();
            var taken = new HashSet<string>(roster.Select(a => a.appearance.LookKey));
            var looks = new HashSet<string>();
            foreach (var adventurer in roster)
            {
                if (looks.Add(adventurer.appearance.LookKey)) continue;

                var replacement = ApplicantFactory.FreeAppearance(adventurer.displayIdentity?.job, taken);
                if (replacement == null) continue;
                adventurer.appearance = replacement;
                looks.Add(replacement.LookKey);
                taken.Add(replacement.LookKey);
            }

            if (waitingApplicants == null) return;
            var rng = new Random();
            var usedNames = new HashSet<string>(
                (adventurers ?? new List<AdventurerData>()).Select(a => a?.displayIdentity?.name)
                    .Concat(waitingApplicants.Select(a => a?.submittedDocuments?.name))
                    .Where(n => !string.IsNullOrEmpty(n)));
            for (var i = 0; i < waitingApplicants.Count; i++)
            {
                var applicant = waitingApplicants[i];
                if (applicant?.visibleAppearance == null) continue;
                var applicantLooks = new[] { applicant.visibleAppearance.LookKey }
                    .Where(k => k != null).Distinct().ToArray();
                if (!applicantLooks.Any(looks.Contains))
                {
                    looks.UnionWith(applicantLooks);
                    continue;
                }

                waitingApplicants[i] = ApplicantFactory.CreateRandom(
                    rng, applicant.trueIdentity == TrueIdentity.Doppelganger, usedNames, looks);
            }
        }

        /// <summary>
        /// 저장 파일이 어긋나 있어도 규칙에 맞게 고친다:
        /// 빈 항목 제거, 모르거나 자리보다 많은 장착 아이템 제거, 체력을 1~최대로 맞춤, 스트레스를 0~최대로 맞춤(도플갱어는 0), 스트레스가 낮으면 붕괴 해제, 스킬 강화를 0~최대로 맞춤, 범위 밖이거나 겹친 열·치료소 칸(닫힌 칸 포함) 해제, 소속을 열과 맞춤, 골드 음수 방지, 모르는 장착 아이템 제거, 강화에 실패한 횟수를 0~100으로 맞춤, 겹친 스테이지 기록 제거, 어긋난 상점의 물건을 새로 진열.
        /// </summary>
        public void Normalize()
        {
            if (adventurers == null) adventurers = new List<AdventurerData>();
            if (waitingApplicants == null) waitingApplicants = new List<ApplicantDefinition>();
            waitingApplicants.RemoveAll(a => a == null);
            adventurers.RemoveAll(a => a == null);

            infirmaryUpgrades = Math.Max(0, Math.Min(infirmaryUpgrades, GameRules.InfirmarySlots - GameRules.StartingInfirmarySlots));

            var taken = new HashSet<int>();
            var takenBeds = new HashSet<int>();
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

                adventurer.training = (adventurer.training ?? new List<SkillTraining>())
                    .Where(each => each != null && !string.IsNullOrEmpty(each.skillId) && each.upgrades > 0)
                    .GroupBy(each => each.skillId).Select(same => same.First()).ToList();
                foreach (var each in adventurer.training) each.upgrades = Math.Min(each.upgrades, GameRules.MaxSkillUpgrades);

                // 최대 체력이 장착 아이템에 따라 달라지므로 체력보다 먼저 고친다.
                adventurer.equipped = (adventurer.equipped ?? new List<EquipmentItem>()).Where(EquipmentCatalog.IsValid)
                    .GroupBy(EquipmentCatalog.KindOf).SelectMany(same => same.Take(EquipmentCatalog.SlotsOf(same.Key))).ToList();
                adventurer.health = Math.Max(1, Math.Min(adventurer.health, adventurer.MaxHealth));
                adventurer.stress = adventurer.IsDoppelganger ? 0 : Math.Max(0, Math.Min(adventurer.stress, GameRules.MaxStress));
                adventurer.isCollapsed &= adventurer.stress > GameRules.CalmStress;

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

                // 파티에 있으면 SetRank가 치료소 칸을 이미 비웠다.
                var bed = adventurer.infirmarySlot;
                if (bed < 1 || bed > OpenInfirmarySlots || !takenBeds.Add(bed))
                    adventurer.infirmarySlot = AdventurerData.NoInfirmarySlot;
            }

            if (gold < 0) gold = 0;
            if (expeditionCount < 0) expeditionCount = 0;
            if (day < 1) day = 1;

            clearedStages = (clearedStages ?? new List<int>()).Where(number => number > 0).Distinct().ToList();

            if (equipment == null) equipment = new List<EquipmentItem>();
            equipment.RemoveAll(item => !EquipmentCatalog.IsValid(item));
            foreach (var item in equipment.Concat(adventurers.SelectMany(a => a.equipped)))
                item.upgradeFailures = Math.Max(0, Math.Min(item.upgradeFailures, 100));
            if (!IsShopValid()) RestockShop(new Random());
        }

        /// <summary>열과 소속(캠프/파티)을 항상 함께 바꾼다. 도플갱어는 이 소속으로 습격형/잠입형이 갈린다 (기획서 4.2). 파티에 서면 치료소에서 나온다.</summary>
        private static void SetRank(AdventurerData adventurer, int rank)
        {
            adventurer.partyRank = rank;
            adventurer.location = rank == AdventurerData.NoRank ? AdventurerLocation.Camp : AdventurerLocation.Party;
            if (rank != AdventurerData.NoRank) adventurer.infirmarySlot = AdventurerData.NoInfirmarySlot;
        }

        private void RequireOwned(AdventurerData adventurer)
        {
            if (adventurer == null) throw new ArgumentNullException(nameof(adventurer));
            if (!adventurers.Contains(adventurer))
                throw new InvalidOperationException("보유 용병이 아닙니다.");
        }
    }
}
