using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Combat;
using NotMyCompanion.Core;
using NotMyCompanion.Data;
using NotMyCompanion.Dungeon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>전투에서 누른 용병에게 쓰는 스트레스 치트.</summary>
    public enum StressCheat
    {
        Add,
        Awaken,
        Collapse,
    }

    /// <summary>
    /// 탐험 화면. 위쪽에 지금 있는 방을 보여 주고, 적이 있으면 그 자리에서 전투한다. 규칙은 Battle이 계산하고, 여기서는 플레이어의 조작을 받아 넘기고 결과를 순서대로 보여 준다.
    /// 스킬을 누르면 설명과 닿는 대상이 표시되고, 표시된 대상을 누르면 실행한다.
    /// </summary>
    public class BattleView : MonoBehaviour
    {
        // 1열은 화면 가운데 쪽, 4열은 바깥쪽에 선다. 용병이 왼쪽이다.
        // 유닛은 월드에 서므로 거리는 월드 단위다 (1 단위 = 캔버스의 100).
        private const float FirstRankX = 1.4f;

        private const float EnemyThinkTime = 0.45f;
        private const float SkillNameTime = 0.35f;
        private const float EnemySkillNameTime = 0.8f; // 누구를 노리는지 알아볼 시간을 준다.
        private const float HitTime = 0.35f;
        private const float StatusTime = 0.4f;
        private const float StressTime = 0.6f;
        private const float ResolveTime = 1.4f;
        private const float SkipTime = 0.9f;
        private const float CoverTime = 0.7f;
        private const float HungerTime = 1f;
        private const float RevealTime = 1.4f;
        private const float PhaseTime = 1.4f;
        private const float BurialTime = 1.4f;
        private const float VanishTime = 0.6f;
        private const float HealTime = 0.6f; // 초록 외곽선이 눈에 들어올 시간을 준다.
        private const float FloatTime = 0.9f;
        private const float SlideTime = 0.25f;
        private const float EnemyRemoveTime = 0.5f;
        private const float DeathTime = 0.5f;

        /// <summary>방의 왼쪽 끝.</summary>
        public const float RoomStart = 0f;

        /// <summary>적을 만나는 곳. 조사할 물건을 막 지나, 물건이 아군과 적 사이의 빈 곳에 온다.</summary>
        public const float EncounterPosition = 11f;

        /// <summary>나가는 문 앞. 방에 놓인 물건과 함정을 모두 지난 곳이다.</summary>
        public const float NearDoor = 14f;

        private const float DoorPosition = BattleStage.ScrollLength + BattleStage.DoorX + FirstRankX; // 1열이 나가는 문에 닿는 곳
        private const float CurioPosition = EncounterPosition - BattleStage.CurioX; // 물건 앞에 멈추는 곳. 걷는 길의 가운데쯤이다.

        private const float TrapPause = 0.7f; // 함정을 밟고 멈칫하는 시간
        private const float TalkTime = 1.6f; // 말풍선 하나를 보여 주는 시간
        private const float ResultTime = 1.6f; // 물건이나 함정의 결과를 읽을 시간. 그 전에는 전투를 시작하지 않는다.

        internal const float WalkSpeed = 3.2f; // 1초에 걷는 거리
        private const float DoorFadeTime = 0.25f;
        private const float AppearTime = 0.6f;
        private const float AppearDistance = 2.5f;
        private const float AppearPause = 0.5f;
        private const float HitShake = 0.08f;
        private const float CriticalShake = 0.16f;
        private const float ClosedAlpha = 0.35f; // 고를 수 없는 동안의 조작 버튼

        [Tooltip("유닛과 배경이 놓이는 월드. 이 화면과 함께 켜고 끈다")]
        [SerializeField] private BattleStage stage;
        [SerializeField] private RectTransform turnOrderArea;
        [SerializeField] private TMP_Text roundText;
        [SerializeField] private TMP_Text messageText;

        [Header("조작")]
        [SerializeField] private CanvasGroup commands;
        [Tooltip("지금 보여 주는 용병의 얼굴과 능력치")]
        [SerializeField] private MemberPanel memberPanel;

        [Tooltip("왼쪽부터 순서대로")]
        [SerializeField] private Button[] skillButtons = new Button[0];
        [SerializeField] private TMP_Text[] skillLabels = new TMP_Text[0];
        [SerializeField] private SkillTooltip skillTooltip;
        [SerializeField] private Button forwardButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button fleeButton;
        [SerializeField] private TMP_Text fleeLabel;
        [SerializeField] private Button passButton;

        [Header("방에서 만난 물건")]
        [Tooltip("조사할지 지나칠지 고르는 동안에만 켠다")]
        [SerializeField] private GameObject curioChoice;
        [Tooltip("스킬 4칸. 조사할지 고르는 동안에는 같은 자리에 선택지가 나온다")]
        [SerializeField] private GameObject skillArea;
        [SerializeField] private Button inspectButton;
        [SerializeField] private Button passByButton;

        [Header("결과")]
        [SerializeField] private BattleResultPanel resultPanel;
        [Tooltip("지도와 번갈아 보는 아이템 칸")]
        [SerializeField] private InventoryView inventory;
        [Tooltip("전투 중에 지도 자리에 나오는 적의 세부정보")]
        [SerializeField] private EnemyPanel enemyPanel;

        private static readonly Color SkillColor = new Color(0.40f, 0.30f, 0.21f);
        private static readonly Color SelectedSkillColor = new Color(0.66f, 0.43f, 0.18f);
        private static readonly Color UnusableSkillColor = new Color(0.16f, 0.13f, 0.12f);
        private static readonly Color LightText = new Color(0.95f, 0.91f, 0.83f);
        private static readonly Color UnusableText = new Color(0.50f, 0.46f, 0.42f);
        private static readonly Color AllyChipColor = new Color(0.22f, 0.32f, 0.26f);
        private static readonly Color EnemyChipColor = new Color(0.36f, 0.15f, 0.15f);
        private static readonly Color DamageText = new Color(0.95f, 0.36f, 0.26f);
        private static readonly Color CriticalText = new Color(1f, 0.74f, 0.26f);
        private static readonly Color HealText = new Color(0.56f, 0.86f, 0.50f);
        private static readonly Color StressText = new Color(0.80f, 0.66f, 1f);

        // 화면에 서 있는 순서. 연출을 하나씩 보여 주는 동안에는 Battle의 대열보다 늦게 바뀐다.
        private readonly List<BattleUnitView> _allies = new List<BattleUnitView>();
        private readonly List<BattleUnitView> _enemies = new List<BattleUnitView>();

        // 언어가 바뀌면 글자를 다시 쓰도록 보여 주고 있는 값을 기억한다. 연출 중에는 Battle의 값이 화면보다 앞서 있다.
        private readonly List<(CombatUnit unit, TMP_Text label)> _turnLabels = new List<(CombatUnit unit, TMP_Text label)>();
        private int _round;
        private int _fleeChance;
        private CombatUnit _member; // 왼쪽 아래에 보여 주는 용병
        private BattleUnitView _enemy; // 오른쪽 아래에 보여 주는 적

        private System.Random _rng;
        private Battle _battle;
        private CombatSkill _selected;
        private int _hoveredSkill = -1; // 가리키고 있는 스킬 칸. 없으면 -1
        private SupplyKind? _supply; // 골라서 쓸 대상을 기다리는 보급품
        private TorchLight _light;
        private bool _drawnDark; // 스킬과 명중률을 어두운 상태로 그렸는지
        private Action _onUseTorch;
        private bool _awaitingInput;
        private bool _winRequested;
        private bool _loseRequested;

        // 치트로 죽이거나 스트레스를 올릴 대상 고르기
        private const int CheatStress = 100;
        private bool _isPicking;
        private StressCheat? _stressCheat; // 죽일 대상을 고를 때는 null
        private readonly Queue<(CombatUnit unit, StressCheat cheat)> _stressRequests = new Queue<(CombatUnit unit, StressCheat cheat)>();
        private bool _picksAlly;
        private CombatUnit _picked;
        private CombatUnit _killRequested;
        private bool _halveRequested; // 치트로 보스의 체력을 깎는다.

        private float _roomPosition; // 방의 왼쪽 끝에서 걸어온 거리
        private Scenery _scenery;
        private bool _isWalking; // 아직 나가는 문을 지나지 않았다.
        private Curio _curio; // 지금 방에 놓인 물건. 없으면 null
        private Func<IReadOnlyList<MemberChange>> _onInspect;
        private Trap _trap; // 지금 방에서 아직 작동하는 함정. 없으면 null
        private Func<IReadOnlyList<MemberChange>> _onTrapSprung;
        private Action _onTrapDisarmed;
        private Coroutine _talk; // 지금 나누는 대화. 없으면 null
        private SpeechBubble _bubble;
        private float _resultUntil; // 이때까지 방에서 일어난 일을 보여 준다 (Time.time).

        private BattleEvent _attack; // 지금 보여 주는 행동이 상대를 노린 스킬이면 그 SkillUsed. 아니면 null

        private IReadOnlyList<BattleEvent> _pending;
        private Func<Battle, BattleReport> _onEnded;
        private Action _onClosed;

        private void Awake()
        {
            for (var i = 0; i < skillButtons.Length; i++)
            {
                var index = i;
                skillButtons[i].onClick.AddListener(() => OnSkillClicked(index));
                skillButtons[i].gameObject.AddComponent<PointerHover>().Changed += isOver =>
                {
                    if (isOver) _hoveredSkill = index;
                    else if (_hoveredSkill == index) _hoveredSkill = -1;
                    RedrawInfo();
                };
            }

            forwardButton.onClick.AddListener(() => Act(() => _battle.Move(-1)));
            backButton.onClick.AddListener(() => Act(() => _battle.Move(1)));
            fleeButton.onClick.AddListener(() => Act(() => _battle.TryFlee()));
            passButton.onClick.AddListener(() => Act(() => _battle.Pass()));
            inspectButton.onClick.AddListener(() => ChooseCurio(true));
            passByButton.onClick.AddListener(() => ChooseCurio(false));
        }

        private void OnEnable() => GameSettings.LanguageChanged += RefreshTexts;

        private void OnDisable() => GameSettings.LanguageChanged -= RefreshTexts;

        /// <summary>언어가 바뀌었을 때 보이는 글자를 다시 쓴다. 진행 중인 행동의 글과 떠오르는 글자는 곧 사라지므로 그대로 둔다.</summary>
        private void RefreshTexts()
        {
            foreach (var view in AllViews()) view.RefreshTexts();
            ShowMember(_member);
            if (_battle == null)
            {
                RedrawRoom(); // 방의 이름과 설명은 DungeonView가 다시 넣는다.
                return;
            }

            ShowRound(_round);
            foreach (var (unit, label) in _turnLabels) label.text = unit.Name;
            ShowFleeChance(_fleeChance);
            if (_awaitingInput) RedrawSkills();
        }

        /// <summary>행동을 고르는 사이에 어두워지거나 횃불을 붙이면 명중률을 다시 보여 준다.</summary>
        private void Update()
        {
            if (_awaitingInput && _light.IsDark != _drawnDark) RedrawSkills();
        }

        private void ShowRound(int round)
        {
            _round = round;
            roundText.text = GameText.Get("battle.round", ("round", round));
        }

        /// <summary>왼쪽 아래에 이 용병의 능력치와 스킬을 보여 준다. 방에서는 체력과 스트레스가 보유 용병에게 바로 반영되므로 그쪽을 본다.</summary>
        private void ShowMember(CombatUnit unit)
        {
            _member = unit;
            memberPanel.Show(unit, _battle == null ? unit.Adventurer.health : unit.Health, _battle == null ? unit.Adventurer.stress : unit.Stress);
            for (var i = 0; i < skillLabels.Length; i++) skillLabels[i].text = i < unit.Skills.Count ? unit.Skills[i].Info.Name : "-";
        }

        /// <summary>대열이 바뀌어도 보던 용병을 이어서 보여 준다. 없으면 맨 앞 용병을 보여 준다.</summary>
        private void KeepMember()
        {
            var view = _allies.Find(each => each.Unit.Adventurer == _member?.Adventurer);
            ShowMember((view != null ? view : _allies[0]).Unit);
        }

        /// <summary>오른쪽 아래에 이 적의 세부정보를 보여 준다. 체력과 효과는 연출에 맞춰 따라 바뀐다.</summary>
        private void ShowEnemy(BattleUnitView view)
        {
            if (_enemy != null) _enemy.Changed -= RedrawEnemy;
            _enemy = view;
            _enemy.Changed += RedrawEnemy;
            RedrawEnemy();
        }

        private void RedrawEnemy() => enemyPanel.Show(_enemy.Unit, _enemy.ShownHealth, FirstRankOf(_enemy), _enemy.ShownStatuses);

        /// <summary>대열이 바뀌어도 보던 적을 이어서 보여 준다. 없으면 맨 앞의 적을 보여 준다. 적이 모두 사라졌으면 마지막에 보던 내용을 남겨 둔다.</summary>
        private void KeepEnemy()
        {
            var foes = AllViews().Where(IsFoe).ToList();
            if (foes.Count == 0) return;
            if (foes.Contains(_enemy)) RedrawEnemy();
            else ShowEnemy(foes.Find(view => !view.IsAlly) is BattleUnitView first ? first : foes[0]);
        }

        /// <summary>싸워야 하는 상대인지. 정체를 드러낸 도플갱어는 아군 쪽에 서 있어도 상대다.</summary>
        private static bool IsFoe(BattleUnitView view) => !view.IsAlly || view.Unit.IsRevealed;

        private void ShowFleeChance(int chance)
        {
            _fleeChance = chance;
            fleeLabel.text = GameText.Get("battle.flee", ("chance", chance));
        }

        /// <summary>
        /// 전투를 시작한다. 승패가 정해지는 순간 onEnded로 끝난 전투를 넘겨 결과를 받고,
        /// 플레이어가 결과 창을 닫으면 onClosed를 부른다.
        /// </summary>
        public void Begin(IEnumerable<CombatUnit> allies, IEnumerable<CombatUnit> enemies,
            Func<Battle, BattleReport> onEnded, Action onClosed)
        {
            Open();
            ClearUnits();

            _onEnded = onEnded;
            _onClosed = onClosed;
            _rng = new System.Random();
            _battle = new Battle(allies, enemies, _rng, () => _light.IsDark);
            _winRequested = false;
            _loseRequested = false;
            _killRequested = null;
            _halveRequested = false;
            _stressRequests.Clear();
            CancelPick();
            foreach (var unit in _battle.Allies) AddUnit(unit, true);
            foreach (var unit in _battle.Enemies) AddUnit(unit, false);
            PlaceUnits();
            KeepMember();
            KeepEnemy();
            enemyPanel.SetInBattle(true);
            _isWalking = false;
            _roomPosition = EncounterPosition;
            stage.ScrollTo(_roomPosition);

            resultPanel.Hide();
            ShowRound(_battle.Round);
            ShowFleeChance(_battle.FleeChance);
            messageText.text = "";
            CloseCommands();
            StartCoroutine(Run());
        }

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>전투가 끝나고 결과 창을 보고 있는지.</summary>
        public bool IsShowingResult => resultPanel.IsOpen;

        /// <summary>전투에서 보급품을 하나 쓰면 부른다. 효과는 Battle이 낸다.</summary>
        public Action<SupplyKind> OnSupplySpent { get; set; }

        /// <summary>방에서 용병에게 식량을 먹이면 부른다. 바뀐 체력을 돌려받는다.</summary>
        public Func<AdventurerData, MemberChange> OnFed { get; set; }

        /// <summary>새 탐험의 불빛과 아이템을 보여 준다. 방이나 전투를 연 뒤에 부른다.</summary>
        /// <param name="onUseTorch">위쪽의 횃불이나 인벤토리의 횃불을 누르면 부른다.</param>
        public void ShowExpedition(TorchLight light, SupplyBag supplies, Action onUseTorch)
        {
            _light = light;
            _onUseTorch = onUseTorch;
            stage.Light.Show(light, supplies, onUseTorch);
            inventory.Show(supplies, CanSelectSupply, OnSupplyPressed);
        }

        /// <summary>전투가 없는 방을 보여 주고 있는지. 전투가 끝나도 결과 창을 닫을 때까지는 아니다.</summary>
        public bool IsShowingRoom => IsOpen && _battle == null;

        public bool CanWinNow => _battle != null && _battle.Outcome == BattleOutcome.Ongoing && !_winRequested && !_loseRequested;

        /// <summary>치트: 진행 중인 행동의 연출이 끝나는 대로 승리한다.</summary>
        public void WinNow() => _winRequested = CanWinNow;

        /// <summary>치트: 진행 중인 행동의 연출이 끝나는 대로 파티가 전멸한다.</summary>
        public void LoseNow() => _loseRequested = CanWinNow;

        public bool CanHalveBossHealth => CanWinNow && !_halveRequested && _battle.CanHalveBossHealth;

        /// <summary>치트: 진행 중인 행동의 연출이 끝나는 대로 보스의 남은 체력을 절반 깎는다.</summary>
        public void HalveBossHealth() => _halveRequested = CanHalveBossHealth;

        /// <summary>치트로 죽일 대상을 이쪽에서 고를 수 있는지. 정체를 드러낸 도플갱어는 아군 쪽에 선다.</summary>
        public bool CanKill(bool ally)
            => CanWinNow && _killRequested == null && (ally ? _battle.Allies : _battle.Enemies).Count > 0;

        public bool IsPickingKill(bool ally) => _isPicking && _stressCheat == null && _picksAlly == ally;
        public bool HasKillPick => _isPicking && _picked != null;

        /// <summary>
        /// 치트 버튼을 누를 때마다 부른다. 처음에는 대상을 고를 수 있게 하고, 대상을 고른 뒤에는 진행 중인 연출이 끝나는 대로 죽인다.
        /// 아무도 고르지 않고 다시 부르면 취소한다.
        /// </summary>
        public void ToggleKill(bool ally)
        {
            if (!CanKill(ally)) return;
            if (!IsPickingKill(ally))
            {
                _isPicking = true;
                _stressCheat = null;
                _picksAlly = ally;
                _picked = null;
                RedrawPicks();
                return;
            }

            _killRequested = _picked;
            CancelPick();
        }

        public bool CanAddStress => CanWinNow && _battle.Allies.Count > 0;
        public bool IsPickingStress(StressCheat cheat) => _isPicking && _stressCheat == cheat;

        /// <summary>치트 버튼을 누를 때마다 켜고 끈다. 켜져 있는 동안 아군을 누를 때마다 진행 중인 연출이 끝나는 대로 스트레스가 오르거나 각성하거나 붕괴한다.</summary>
        public void ToggleStress(StressCheat cheat)
        {
            if (!CanAddStress) return;
            if (IsPickingStress(cheat))
            {
                CancelPick();
                return;
            }

            _isPicking = _picksAlly = true;
            _stressCheat = cheat;
            _picked = null;
            RedrawPicks();
        }

        public void CancelPick()
        {
            if (!_isPicking) return;
            _isPicking = false;
            _picked = null;
            RedrawPicks();
        }

        private void RedrawPicks()
        {
            foreach (var view in AllViews())
                view.ShowPick(_isPicking && view.IsAlly == _picksAlly, _picked != null && view.Unit == _picked);
        }

        private void Open()
        {
            gameObject.SetActive(true);
            stage.gameObject.SetActive(true);
            StopAllCoroutines();
            _supply = null;
            stage.HideBlur(); // 공격 연출 도중에 치트로 다른 방에 갔을 수 있다.
            ShowCurioChoice(false); // 고르는 도중에 치트로 전투를 시작했을 수 있다.
        }

        /// <summary>유닛을 세운다. 나중에 세운 유닛이 겹치는 곳에서 앞에 보인다.</summary>
        private void AddUnit(CombatUnit unit, bool isAlly)
        {
            var side = isAlly ? _allies : _enemies;
            side.Add(CreateView(unit, isAlly));
        }

        private BattleUnitView CreateView(CombatUnit unit, bool isAlly)
            => BattleUnitView.Create(stage.Units, unit, isAlly, _allies.Count + _enemies.Count, OnUnitClicked);

        /// <summary>화면이 바뀌는 동안에는 걷지 못하게 끈다.</summary>
        public bool CanWalk { get; set; }

        /// <summary>
        /// 방에 파티만 세우고 오른쪽으로 걷게 한다. 조작 버튼은 감춘다.
        /// 적이 있으면 만나는 곳에서, 없으면 모두 나가는 문을 지난 뒤에 onArrived를 부른다.
        /// </summary>
        /// <param name="start">걷기 시작하는 곳: RoomStart, EncounterPosition, NearDoor.</param>
        /// <param name="room">조사하지 않은 물건 앞에 닿으면 멈춰서 조사할지 묻는다. 함정은 닿기 전에 누르면 해제되고, 아니면 밟는다.</param>
        /// <param name="onInspect">조사하기로 했을 때 부른다. 체력이나 스트레스가 바뀐 용병을 돌려받는다.</param>
        /// <param name="onTrapSprung">함정을 밟았을 때 부른다. 체력이나 스트레스가 바뀐 용병을 돌려받는다.</param>
        public void ShowRoom(IEnumerable<CombatUnit> party, string title, string message, float start, DungeonRoom room,
            Func<IReadOnlyList<MemberChange>> onInspect, Func<IReadOnlyList<MemberChange>> onTrapSprung, Action onTrapDisarmed, Action onArrived)
        {
            Open();
            ClearUnits();
            ClearTurnOrder();
            _battle = null;
            enemyPanel.SetInBattle(false);
            foreach (var unit in party) AddUnit(unit, true);
            PlaceUnits();

            resultPanel.Hide();
            CloseCommands();
            commands.interactable = false; // 흐린 버튼에 키보드로 닿지 않게 한다.
            ShowFleeChance(CombatRules.FleeChance);
            KeepMember();
            foreach (var button in skillButtons) button.image.color = SkillColor;
            foreach (var label in skillLabels) label.color = LightText;
            SetRoomText(title, message);
            ShowRoomObjects(room);
            _onInspect = onInspect;
            _onTrapSprung = onTrapSprung;
            _onTrapDisarmed = onTrapDisarmed;
            _isWalking = true;
            _roomPosition = start;
            PlaceParty();
            RedrawRoom();
            StartCoroutine(WalkRoom(room.HasEnemies, onArrived));
        }

        private IEnumerator WalkRoom(bool hasEnemies, Action onArrived)
        {
            var walkInput = new WalkInput();
            var goal = hasEnemies ? EncounterPosition : DoorPosition;
            while (_roomPosition < goal)
            {
                var input = walkInput.Read();
                var direction = CanWalk && !IsChoosingWhoEats() ? input : 0;
                var next = Mathf.Clamp(_roomPosition + direction * WalkSpeed * Time.deltaTime, RoomStart, goal);
                foreach (var view in _allies)
                {
                    if (Mathf.Approximately(next, _roomPosition)) view.Stand();
                    else view.Walk(next > _roomPosition);
                }

                var meetsCurio = _curio != null && Reaches(CurioPosition);
                var stepsOnTrap = _trap != null && Reaches(_trap.Position + FirstRankX);
                if (meetsCurio) next = CurioPosition;
                else if (stepsOnTrap) next = _trap.Position + FirstRankX;
                _roomPosition = next;
                PlaceParty();
                if (meetsCurio) AskCurio();
                else if (stepsOnTrap) yield return StepOnTrap();
                yield return null;
                while (curioChoice.activeSelf) yield return null;

                bool Reaches(float position) => _roomPosition < position && next >= position;
            }

            if (!hasEnemies) yield return PassDoor();
            else if (Time.time < _resultUntil)
            {
                foreach (var view in _allies) view.Stand();
                while (Time.time < _resultUntil) yield return null;
            }

            while (!CanWalk) yield return null; // 화면이 바뀌는 중이면 전투를 시작하지 않는다. 방을 나가면 여기서 멈춘다.
            _isWalking = false;
            _supply = null;
            RedrawRoom();
            onArrived();
        }

        /// <summary>스테이지에 맞는 방의 배경을 준비한다. 첫 방을 보여 주기 전에 부른다.</summary>
        public void SetScenery(Scenery scenery)
        {
            _scenery = scenery;
            stage.SetScenery(scenery);
        }

        /// <summary>물건의 이름과 설명을 찾는 키. 숲에서는 여신상이 제단을 대신한다.</summary>
        private string CurioTextKey => _curio.Kind == CurioKind.Altar && _scenery == Scenery.Forest ? "curio.Statue" : $"curio.{_curio.Kind}";

        /// <summary>나가는 문을 닫고, 방에 놓인 물건과 함정을 보여 준다. 조사한 물건과 끝난 함정은 사라졌으므로 보이지 않는다.</summary>
        public void ShowRoomObjects(DungeonRoom room)
        {
            _curio = room.Curio == null || room.Curio.IsUsed ? null : room.Curio;
            _trap = room.Trap == null || room.Trap.State != TrapState.Armed ? null : room.Trap;
            stage.ShowCurio(_curio, CurioPosition);
            stage.ShowTrap(_trap, DisarmTrap);
            stage.SetExitOpen(false);
        }

        /// <summary>방을 걷는 동안 파티가 차례로 말한다. 나누던 대화가 있으면 끊는다. 전투가 시작되거나 방을 나가면 멈춘다.</summary>
        /// <param name="delay">첫마디까지 기다리는 시간.</param>
        public void Say(IReadOnlyList<TalkLine> lines, float delay)
        {
            if (lines.Count == 0) return;
            if (_talk != null) StopCoroutine(_talk);
            if (_bubble != null) Destroy(_bubble.gameObject);
            _talk = StartCoroutine(Talk(lines, delay));
        }

        private IEnumerator Talk(IReadOnlyList<TalkLine> lines, float delay)
        {
            yield return new WaitForSeconds(delay);
            foreach (var line in lines)
            {
                var speaker = ViewOf(line.Speaker);
                if (speaker == null || !speaker.gameObject.activeSelf) break; // 이미 문을 지났다.
                _bubble = SpeechBubble.Create(speaker.transform, () => line.Listener == null
                    ? GameText.Get(line.Key)
                    : GameText.Get(line.Key, ("name", ViewOf(line.Listener).Unit.Name)), TalkTime);
                while (_bubble != null) yield return null;
            }

            _talk = null;
        }

        private BattleUnitView ViewOf(AdventurerData adventurer) => _allies.Find(each => each.Unit.Adventurer == adventurer);

        /// <summary>물건 앞에 멈춰 조사할지 묻는다. 고를 때까지 걷지 못한다.</summary>
        private void AskCurio()
        {
            foreach (var view in _allies) view.Stand();
            _supply = null;
            ShowCurioChoice(true);
            RedrawRoom();
        }

        private void ShowCurioChoice(bool shown)
        {
            curioChoice.SetActive(shown);
            skillArea.SetActive(!shown);
        }

        /// <summary>지나친 물건은 되돌아가서 다시 다가가면 또 묻는다.</summary>
        private void ChooseCurio(bool inspects)
        {
            if (!CanWalk || !curioChoice.activeSelf) return; // 화면이 바뀌는 중이다.
            ShowCurioChoice(false);
            RedrawRoom();
            if (!inspects) return;

            if (_curio.Kind == CurioKind.Chest) SoundPlayer.Play(SoundEffect.OpenChest);
            ShowChanges(_onInspect());
            stage.ShowCurio(_curio, CurioPosition); // 조사한 뒤의 모습으로 바꾼 다음 사라지게 한다.
            stage.FadeCurio();
            _curio = null;
            _resultUntil = Time.time + ResultTime;
        }

        /// <summary>밟기 전에 함정을 눌렀다.</summary>
        private void DisarmTrap()
        {
            if (!CanWalk || !_isWalking || _trap == null) return; // 화면이 바뀌는 중이거나 이미 끝난 함정이다.
            _onTrapDisarmed();
            FinishTrap();
        }

        private IEnumerator StepOnTrap()
        {
            SoundPlayer.Play(SoundEffect.SpringTrap);
            foreach (var view in _allies) view.Stand();
            ShowChanges(_onTrapSprung());
            FinishTrap();
            yield return new WaitForSeconds(TrapPause);
        }

        /// <summary>끝난 모습으로 바꾼 다음 사라지게 한다.</summary>
        private void FinishTrap()
        {
            stage.ShowTrap(_trap, null);
            _trap = null;
            _resultUntil = Time.time + ResultTime;
        }

        public void ShowChanges(IEnumerable<MemberChange> changes)
        {
            foreach (var change in changes)
            {
                var view = ViewOf(change.Adventurer);
                view.SetHealth(change.Adventurer.health);
                view.SetStress(change.Adventurer.stress);
                if (!view.gameObject.activeSelf) continue; // 이미 문을 지났다.
                if (change.Health != 0) view.ShowFloat(change.Health.ToString("+0;-0"), change.Health > 0 ? HealText : DamageText, 40f, FloatTime);
                FloatStress(view, change.Stress);
            }

            ShowMember(_member);
        }

        /// <summary>문을 열고, 대열을 지키며 앞사람부터 차례로 문 안으로 사라진다.</summary>
        private IEnumerator PassDoor()
        {
            stage.SetExitOpen(true);
            SoundPlayer.Play(SoundEffect.OpenDoor);
            var passed = 0;
            foreach (var view in _allies) view.Walk(true);
            while (passed < _allies.Count)
            {
                _roomPosition += WalkSpeed * Time.deltaTime;
                PlaceParty();
                while (passed < _allies.Count && _allies[passed].transform.localPosition.x >= BattleStage.DoorX)
                    StartCoroutine(_allies[passed++].FadeOut(DoorFadeTime));
                yield return null;
            }

            yield return new WaitForSeconds(DoorFadeTime + 0.1f);
            foreach (var view in _allies) view.gameObject.SetActive(false);
        }

        /// <summary>방이 다 흐를 때까지는 방을 움직이고, 그 뒤에는 파티가 화면의 문으로 다가간다. 문을 지난 사람은 문에 머문다.</summary>
        private void PlaceParty()
        {
            stage.ScrollTo(Mathf.Min(_roomPosition, BattleStage.ScrollLength));
            var offset = Mathf.Max(0f, _roomPosition - BattleStage.ScrollLength);
            foreach (var view in _allies)
            {
                var position = HomeOf(view);
                position.x = Mathf.Min(position.x + offset, BattleStage.DoorX);
                view.transform.localPosition = position;
            }
        }

        /// <summary>적이 오른쪽에서 다가오며 나타난다.</summary>
        private IEnumerator Appear()
        {
            messageText.text = GameText.Get("battle.enemies_appear");
            foreach (var view in _enemies)
            {
                var home = HomeOf(view);
                view.transform.localPosition = home + Vector3.right * AppearDistance;
                StartCoroutine(view.FadeIn(AppearTime));
                StartCoroutine(WorldTween.Move(view.transform, home, AppearTime));
            }

            yield return new WaitForSeconds(AppearTime + AppearPause);
            messageText.text = "";
        }

        public void SetRoomText(string title, string message)
        {
            roundText.text = title;
            messageText.text = message;
        }

        /// <summary>방에서 고른 보급품과 대상 표시, 설명 창을 다시 그린다.</summary>
        private void RedrawRoom()
        {
            RedrawSupplies();
            foreach (var view in _allies) view.ClearTarget();
            if (_supply.HasValue) MarkReceivers(_supply.Value);
            RedrawInfo();
        }

        public void Close()
        {
            StopAllCoroutines();
            stage.HideBlur();
            ClearUnits();
            ShowCurioChoice(false);
            _battle = null;
            enemyPanel.SetInBattle(false);
            stage.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        private IEnumerator Run()
        {
            yield return Appear();
            BattleReport report = null;
            while (_battle.Outcome == BattleOutcome.Ongoing)
            {
                if (_winRequested)
                {
                    _battle.WinNow();
                    report = _onEnded(_battle);
                    yield return RemoveEnemies();
                    break;
                }

                if (_loseRequested)
                {
                    _battle.LoseNow();
                    report = _onEnded(_battle);
                    yield return Leave(new List<BattleUnitView>(_allies), EnemyRemoveTime);
                    break;
                }

                if (_picked != null && _battle.RankOf(_picked) == 0)
                {
                    _picked = null; // 고른 뒤에 다른 이유로 죽었다.
                    RedrawPicks();
                }

                if (_killRequested != null)
                {
                    var target = _killRequested;
                    _killRequested = null;
                    if (_battle.RankOf(target) == 0) continue;
                    _pending = _battle.KillNow(target);
                    if (_battle.Outcome != BattleOutcome.Ongoing) report = _onEnded(_battle);
                    ViewOf(target).SetHealth(0);
                    yield return PlayAll(_pending);
                    messageText.text = "";
                    continue;
                }

                if (_stressRequests.Count > 0)
                {
                    var (target, cheat) = _stressRequests.Dequeue();
                    if (_battle.RankOf(target) == 0) continue;
                    _pending = cheat == StressCheat.Add
                        ? _battle.AddStressNow(target, CheatStress)
                        : _battle.ResolveNow(target, cheat == StressCheat.Awaken);
                    yield return PlayAll(_pending);
                    messageText.text = "";
                    continue;
                }

                if (_halveRequested)
                {
                    _halveRequested = false;
                    _pending = _battle.HalveBossHealth();
                    yield return PlayAll(_pending);
                    messageText.text = "";
                    continue;
                }

                var unit = _battle.Current;
                ShowTurnOrder();
                foreach (var view in AllViews())
                {
                    view.SetCurrent(view.Unit == unit);
                    view.SetStatuses(view.Unit.Statuses); // 연출 없이 끝난 효과도 여기서 지워진다.
                }

                _pending = null;
                if (_battle.IsControllable(unit))
                {
                    OpenCommands(unit);
                    while (_pending == null && !_winRequested && !_loseRequested && _killRequested == null && !_halveRequested && _stressRequests.Count == 0) yield return null;
                    CloseCommands();
                    if (_pending == null) continue;
                }
                else
                {
                    if (_battle.IsAlly(unit)) ShowMember(unit);
                    else KeepMember(); // 적의 차례에는 마지막에 보던 용병을 남겨 둔다.
                    yield return new WaitForSeconds(EnemyThinkTime);
                    _pending = unit.IsActingOut ? _battle.TakeCollapsedTurn()
                        : _battle.IsAlly(unit) ? _battle.TakeDoppelgangerTurn() : EnemyBrain.TakeTurn(_battle, _rng);
                }

                // 마지막 연출을 보는 동안 게임을 꺼도 결과가 남도록 먼저 넘긴다.
                if (_battle.Outcome != BattleOutcome.Ongoing) report = _onEnded(_battle);

                yield return PlayAll(_pending);
                foreach (var view in AllViews()) view.ClearTarget(); // 공격과 회복의 표시를 지운다.
                messageText.text = "";
            }

            CancelPick();
            foreach (var view in AllViews()) view.SetCurrent(false);
            ClearTurnOrder();
            resultPanel.Show(_battle.Outcome, _battle.EnemiesDefeated, _battle.EarnedGold, report, _onClosed);
        }

        // ------------------------------------------------------------------
        // 조작
        // ------------------------------------------------------------------

        private void OpenCommands(CombatUnit unit)
        {
            _awaitingInput = true;
            _selected = null;
            _supply = null;
            commands.alpha = 1f;
            commands.interactable = true;
            commands.blocksRaycasts = true;
            ShowMember(unit);
            forwardButton.interactable = _battle.CanMove(unit, -1);
            backButton.interactable = _battle.CanMove(unit, 1);
            ShowFleeChance(_battle.FleeChance);
            RedrawSkills();
        }

        private void CloseCommands()
        {
            _awaitingInput = false;
            _selected = null;
            _supply = null;
            RedrawSupplies();
            commands.alpha = ClosedAlpha;
            commands.blocksRaycasts = false;
            _hoveredSkill = -1;
            RedrawInfo();
            foreach (var view in AllViews()) view.ClearTarget();
        }

        private void OnSkillClicked(int index)
        {
            if (!_awaitingInput) return;
            var skills = _battle.Current.Skills;
            if (index >= skills.Count) return;
            _selected = _selected == skills[index] ? null : skills[index]; // 다시 누르면 취소
            _supply = null;
            RedrawSkills();
        }

        /// <summary>지금 고를 수 있는 보급품인지. 횃불은 언제든 쓴다. 출혈과 독은 전투가 끝나면 사라지므로 방에서는 식량만 쓴다.</summary>
        private bool CanSelectSupply(SupplyKind kind)
        {
            if (kind == SupplyKind.Torch) return !_light.IsFull && !IsShowingResult;
            return _battle != null ? _awaitingInput : _isWalking && kind == SupplyKind.Food;
        }

        private void OnSupplyPressed(SupplyKind kind)
        {
            if (kind == SupplyKind.Torch)
            {
                _onUseTorch(); // 대상을 고르지 않는다.
                return;
            }

            if (!CanSelectSupply(kind) || _battle == null && !CanWalk) return; // 화면이 바뀌는 중이다.
            _supply = _supply == kind ? null : kind; // 다시 누르면 취소
            _selected = null;
            if (_battle != null) RedrawSkills();
            else RedrawRoom();
        }

        /// <summary>골라 둔 보급품을 누른 용병에게 쓴다. 전투에서도 차례는 넘어가지 않는다.</summary>
        private void UseSupply(SupplyKind kind, CombatUnit target)
        {
            if (!CanReceive(kind, target)) return;
            if (_battle != null)
            {
                Act(() =>
                {
                    var events = _battle.UseSupply(kind, target);
                    OnSupplySpent(kind);
                    return events;
                });
                return;
            }

            if (!CanWalk) return;
            _supply = null;
            ShowChanges(new[] { OnFed(target.Adventurer) });
            RedrawRoom();
        }

        /// <summary>방에서는 체력이 보유 용병에게 바로 반영되므로 그쪽을 본다.</summary>
        private bool CanReceive(SupplyKind kind, CombatUnit unit)
            => _battle != null ? _battle.CanReceive(kind, unit) : kind == SupplyKind.Food && unit.Adventurer.health < unit.MaxHealth;

        /// <summary>방에서 먹일 용병을 누르는 동안에는 걷지 않는다. 다친 용병이 없으면 고를 것도 없으므로 막지 않는다.</summary>
        private bool IsChoosingWhoEats() => _supply.HasValue && _allies.Exists(view => CanReceive(_supply.Value, view.Unit));

        private void RedrawSupplies() => inventory.Select(_supply);

        /// <summary>고른 보급품을 쓸 수 있는 용병을 표시한다.</summary>
        private void MarkReceivers(SupplyKind kind)
        {
            foreach (var view in _allies)
                if (CanReceive(kind, view.Unit)) view.MarkTarget(null);
        }

        private void OnUnitClicked(BattleUnitView view)
        {
            if (_isPicking)
            {
                if (view.IsAlly != _picksAlly || _battle.RankOf(view.Unit) == 0) return;
                if (_stressCheat.HasValue)
                {
                    _stressRequests.Enqueue((view.Unit, _stressCheat.Value));
                    return;
                }

                _picked = _picked == view.Unit ? null : view.Unit; // 다시 누르면 취소
                RedrawPicks();
                return;
            }

            // 스킬로 노린 적도 보여 주되, 스킬이나 보급품을 고르지 않고 눌렀을 때만 인벤토리를 덮는다.
            if (_battle != null && IsFoe(view))
            {
                ShowEnemy(view);
                if (_selected == null && !_supply.HasValue) enemyPanel.Open();
            }

            if (_supply.HasValue)
            {
                UseSupply(_supply.Value, view.Unit);
                return;
            }

            if (_battle == null)
            {
                ShowMember(view.Unit);
                return;
            }

            if (!_awaitingInput || _selected == null) return;
            foreach (var target in _battle.GetTargets(_battle.Current, _selected))
            {
                if (target != view.Unit) continue;
                var skill = _selected;
                Act(() => _battle.UseSkill(skill, skill.NeedsTargetChoice ? target : null));
                return;
            }
        }

        private void Act(Func<IReadOnlyList<BattleEvent>> action)
        {
            if (!_awaitingInput) return;
            _awaitingInput = false;
            _pending = action();
        }

        private void RedrawSkills()
        {
            _drawnDark = _light.IsDark;
            var unit = _battle.Current;
            for (var i = 0; i < skillButtons.Length; i++)
            {
                var skill = i < unit.Skills.Count ? unit.Skills[i] : null;
                var usable = skill != null && _battle.CanUse(unit, skill);
                // 쓸 수 없는 스킬도 눌러서 설명과 이유를 볼 수 있다.
                skillButtons[i].interactable = skill != null;
                skillButtons[i].image.color = skill != null && skill == _selected ? SelectedSkillColor
                    : usable ? SkillColor : UnusableSkillColor;
                skillLabels[i].color = usable ? LightText : UnusableText;
            }

            RedrawInfo();
            RedrawSupplies();
            foreach (var view in AllViews()) view.ClearTarget();
            if (_supply.HasValue) MarkReceivers(_supply.Value);
            if (_selected == null) return;
            foreach (var target in _battle.GetTargets(unit, _selected))
                ViewOf(target).MarkTarget(_selected.TargetsEnemies ? _battle.HitChance(unit, _selected, target) : (int?)null);
        }

        /// <summary>
        /// 반투명한 설명 창을 지금 상태에 맞춘다: 가리킨 스킬의 수치, 고른 보급품, 쓸 수 없는 스킬을 고른 이유, 조사할 물건, 묻힌 용병 경고 순서다.
        /// 알릴 것이 없으면 감춘다.
        /// </summary>
        private void RedrawInfo()
        {
            var unit = _awaitingInput ? _battle.Current : null;
            if (unit != null && _hoveredSkill >= 0 && _hoveredSkill < unit.Skills.Count)
            {
                // 피해에는 지금 걸린 버프와 디버프가, 명중에는 지금 불빛이 들어간다.
                var skill = unit.Skills[_hoveredSkill];
                var detail = SkillDetailText.BuildCompact(skill, unit.Stats, unit.DamageMultiplier(StatusKind.DamageDealt), _battle.AccuracyOf(unit, skill));
                var problem = ProblemOf(unit, skill);
                skillTooltip.Show(skill.Info.Name, problem == null ? detail : $"{detail}\n{problem}");
            }
            else if (_supply.HasValue)
            {
                var kind = _supply.Value;
                var guide = _allies.Exists(view => CanReceive(kind, view.Unit))
                    ? GameText.Get("supply.choose_target") : Warning(GameText.Get($"supply.{kind}.no_target"));
                skillTooltip.Show(SupplyCatalog.NameOf(kind), $"{SupplyCatalog.DescriptionOf(kind)}\n{guide}");
            }
            else if (unit != null && _selected != null && ProblemOf(unit, _selected) is string reason)
                skillTooltip.Show(_selected.Info.Name, reason);
            else if (_battle == null && curioChoice.activeSelf)
                skillTooltip.Show(GameText.Get($"{CurioTextKey}.name"), GameText.Get($"{CurioTextKey}.description"));
            else if (unit != null && _selected == null && _battle.Enemies.FirstOrDefault(enemy => enemy.IsGrave) is CombatUnit grave)
                skillTooltip.Show("", Warning(GameText.Get("battle.hint.buried", ("name", grave.Buried.Name))));
            else skillTooltip.Hide();
        }

        /// <summary>지금 쓸 수 없는 이유. 쓸 수 있으면 null.</summary>
        private string ProblemOf(CombatUnit unit, CombatSkill skill)
        {
            if (!skill.HasEffect) return Warning(GameText.Get("battle.guide.unavailable"));
            if (!_battle.CanUseFrom(unit, skill))
                return Warning(RankText("battle.guide.use_rank", skill.FirstUseRank, skill.LastUseRank));
            if (!skill.TargetsEnemies && !_battle.CanUse(unit, skill)) return Warning(GameText.Get("battle.guide.no_ally"));
            if (!_battle.CanUse(unit, skill) && _battle.Enemies.Any(enemy => enemy.IsStealthed && skill.Reaches(_battle.RankOf(enemy))))
                return Warning(GameText.Get("battle.guide.enemy_hidden"));
            if (!_battle.CanUse(unit, skill))
                return Warning(RankText("battle.guide.no_enemy_rank", skill.FirstTargetRank, skill.LastTargetRank));
            return null;
        }

        private static string Warning(string text) => $"<color=#EE7361>{text}</color>";

        /// <summary>열이 하나면 key, 여러 열이면 key에 s를 붙인 글자를 쓴다.</summary>
        private static string RankText(string key, int first, int last)
            => first == last ? GameText.Get(key, ("rank", first)) : GameText.Get(key + "s", ("first", first), ("last", last));

        // ------------------------------------------------------------------
        // 연출
        // ------------------------------------------------------------------

        /// <summary>일어난 순서대로 보여 준다. 한 스킬이 여러 명에게 닿은 결과는 모두에게 한꺼번에 보여 준다.</summary>
        private IEnumerator PlayAll(IReadOnlyList<BattleEvent> events)
        {
            _attack = null;
            for (var i = 0; i < events.Count;)
            {
                if (IsStress(events[i].Type))
                {
                    var changes = events.Skip(i).TakeWhile(each => IsStress(each.Type)).ToList();
                    i += changes.Count;
                    yield return PlayStress(changes);
                    continue;
                }

                if (!IsSkillResult(events[i].Type))
                {
                    yield return Play(events[i++]);
                    continue;
                }

                // 죽음, 스트레스, 배고픔은 대상의 결과 사이에 끼어 있으므로 함께 모았다가 뒤에 보여 준다.
                var results = new List<BattleEvent>();
                var deaths = new List<BattleEvent>();
                var stresses = new List<BattleEvent>();
                var hungers = new List<BattleEvent>();
                for (; i < events.Count; i++)
                {
                    if (IsSkillResult(events[i].Type)) results.Add(events[i]);
                    else if (events[i].Type == BattleEventType.Died) deaths.Add(events[i]);
                    else if (IsStress(events[i].Type)) stresses.Add(events[i]);
                    else if (events[i].Type == BattleEventType.Hungered) hungers.Add(events[i]);
                    else break;
                }

                yield return PlayResults(results);
                if (deaths.Count > 0) yield return PlayDeaths(deaths);
                if (stresses.Count > 0) yield return PlayStress(stresses);
                yield return PlayInOrder(hungers);
            }
        }

        /// <summary>스킬의 결과를 대상 모두에게 한꺼번에 보여 준다. 상대를 노린 스킬이면 확대해서 보여 준다.</summary>
        private IEnumerator PlayResults(List<BattleEvent> results)
        {
            var closeup = CreateCloseup(results);
            if (closeup != null)
            {
                yield return closeup.Open();
                if (_attack.Unit.Enemy is EnemyKind enemy) SoundPlayer.PlayAttack(enemy);
                yield return closeup.Strike(results.Where(result => result.Type != BattleEventType.Missed).Select(result => ViewOf(result.Unit)).ToHashSet());
            }

            yield return PlayTogether(results.GroupBy(result => result.Unit).Select(PlayInOrder));
            if (closeup != null) yield return closeup.Close();
        }

        private AttackCloseup CreateCloseup(List<BattleEvent> results)
        {
            var attacker = _attack == null ? null : ViewOf(_attack.Unit);
            if (attacker == null) return null;
            var others = results.Where(result => result.Unit != _attack.Unit).GroupBy(result => ViewOf(result.Unit)).ToList();
            // 공격이 맞거나 빗나갔거나, 상대편에게 효과가 걸렸으면 노린 대상이다. 나머지는 함께 도움을 받은 같은 편이다.
            var struck = others.Where(group => group.Key.IsAlly != attacker.IsAlly || group.Any(result => IsAttackResult(result.Type)))
                .Select(group => group.Key).ToList();
            if (struck.Count == 0) return null;
            return new AttackCloseup(stage, attacker, struck, others.Select(group => group.Key).Except(struck), _attack.Skill, HomeOf);
        }

        /// <summary>스트레스의 변화이거나 그 때문에 이어진 일인지.</summary>
        private static bool IsStress(BattleEventType type)
            => type == BattleEventType.StressChanged || type == BattleEventType.Collapsed
               || type == BattleEventType.Awakened || type == BattleEventType.Calmed;

        /// <summary>
        /// 스트레스의 변화와 그 때문에 이어진 일을 보여 준다.
        /// 각성과 붕괴는 동료의 스트레스도 바꾸므로, 그때마다 끊어서 그 용병을 본 뒤에 동료의 변화가 나오게 한다.
        /// </summary>
        private IEnumerator PlayStress(List<BattleEvent> changes)
        {
            for (var start = 0; start < changes.Count;)
            {
                var resolve = changes.FindIndex(start, change => change.Type == BattleEventType.Awakened || change.Type == BattleEventType.Collapsed);
                var end = resolve < 0 ? changes.Count : resolve + 1;
                yield return PlayStressTogether(changes.GetRange(start, end - start));
                start = end;
            }
        }

        /// <summary>
        /// 여러 용병의 스트레스 변화를 한꺼번에 보여 주고, 이어서 붕괴하거나 각성한 용병을 한 명씩 보여 준다.
        /// 한 명에게 여러 번 일어난 변화는 합쳐서 보여 준다.
        /// </summary>
        private IEnumerator PlayStressTogether(List<BattleEvent> changes)
        {
            var isShown = false;
            foreach (var group in changes.GroupBy(change => change.Unit))
            {
                var view = ViewOf(group.Key);
                if (view == null) continue; // 스트레스를 받은 뒤 같은 공격에 죽었거나 묻혔다.
                // 각성하면 스트레스가 내려가므로, 그 전에 가득 찬 막대를 먼저 보여 준다.
                view.SetStress(group.Any(change => change.Type == BattleEventType.Awakened) ? GameRules.MaxStress : group.Last().StressAfter);
                isShown |= FloatStress(view, group.Sum(change => change.Amount));
            }

            if (isShown) yield return new WaitForSeconds(StressTime);

            foreach (var change in changes)
            {
                var view = ViewOf(change.Unit);
                if (view == null || change.Type == BattleEventType.StressChanged) continue;
                view.SetStress(changes.Last(each => each.Unit == change.Unit).StressAfter);
                yield return PlayResolve(change, view);
            }
        }

        /// <summary>붕괴, 각성, 붕괴가 풀린 것을 보여 준다.</summary>
        private IEnumerator PlayResolve(BattleEvent change, BattleUnitView view)
        {
            switch (change.Type)
            {
                case BattleEventType.Collapsed:
                    messageText.text = GameText.Get("battle.log.collapsed", ("name", change.Unit.Name));
                    view.ShowCollapsed();
                    yield return WorldTween.Shake(view.transform, CriticalShake, HitTime);
                    break;
                case BattleEventType.Awakened:
                    messageText.text = GameText.Get("battle.log.awakened", ("name", change.Unit.Name));
                    view.ShowAwakened();
                    yield return new WaitForSeconds(HitTime);
                    break;
                case BattleEventType.Calmed:
                    messageText.text = GameText.Get("battle.log.calmed", ("name", change.Unit.Name));
                    view.ClearStatus();
                    yield return new WaitForSeconds(HitTime);
                    break;
            }

            yield return new WaitForSeconds(ResolveTime - HitTime);
        }

        /// <summary>스트레스가 바뀐 양을 떠오르는 글자로 보여 준다. 바뀌지 않았으면 false.</summary>
        private static bool FloatStress(BattleUnitView view, int amount)
        {
            if (amount == 0) return false;
            view.ShowFloat(GameText.Get("battle.float.stress", ("amount", amount.ToString("+0;-0"))), amount > 0 ? StressText : HealText, 32f, FloatTime);
            return true;
        }

        /// <summary>스킬이 대상 한 명에게 일으킨 일인지.</summary>
        private static bool IsSkillResult(BattleEventType type)
        {
            switch (type)
            {
                case BattleEventType.Missed:
                case BattleEventType.Damaged:
                case BattleEventType.Healed:
                case BattleEventType.StatusApplied:
                case BattleEventType.StunResisted:
                case BattleEventType.Immune:
                case BattleEventType.Cured:
                    return true;
                default:
                    return false;
            }
        }

        private IEnumerator PlayInOrder(IEnumerable<BattleEvent> events)
        {
            foreach (var battleEvent in events) yield return Play(battleEvent);
        }

        /// <summary>연출을 동시에 시작하고 모두 끝날 때까지 기다린다.</summary>
        private IEnumerator PlayTogether(IEnumerable<IEnumerator> routines)
        {
            var running = routines.Select(StartCoroutine).ToList();
            foreach (var routine in running) yield return routine;
        }

        /// <summary>함께 죽은 인원을 한꺼번에 지운다.</summary>
        private IEnumerator PlayDeaths(List<BattleEvent> deaths)
        {
            messageText.text = string.Join(" ", deaths.Select(death => GameText.Get("battle.log.died", ("name", death.Unit.Name))));
            yield return Leave(deaths.Select(death => ViewOf(death.Unit)).ToList(), DeathTime);
        }

        private IEnumerator Play(BattleEvent battleEvent)
        {
            var view = battleEvent.Unit != null ? ViewOf(battleEvent.Unit) : null;
            if (view != null) view.SetStatuses(battleEvent.StatusesAfter);
            switch (battleEvent.Type)
            {
                case BattleEventType.SkillUsed:
                    messageText.text = GameText.Get("battle.log.skill", ("name", battleEvent.Unit.Name), ("skill", battleEvent.Skill.Info.Name));
                    var controlled = _battle.IsAlly(battleEvent.Unit) && !battleEvent.Unit.IsRevealed;
                    if (!controlled && battleEvent.Skill.TargetsEnemies) MarkAttacked();
                    yield return new WaitForSeconds(controlled ? SkillNameTime : EnemySkillNameTime);
                    _attack = battleEvent.Skill.TargetsEnemies ? battleEvent : null;
                    break;

                case BattleEventType.Missed:
                    view.ShowFloat(GameText.Get("battle.float.miss"), LightText, 34f, FloatTime);
                    yield return new WaitForSeconds(HitTime);
                    break;

                case BattleEventType.Damaged:
                    view.SetHealth(battleEvent.HealthAfter);
                    if (battleEvent.IsCritical)
                        view.ShowFloat(GameText.Get("battle.float.critical", ("amount", battleEvent.Amount)), CriticalText, 44f, FloatTime);
                    else
                        view.ShowFloat(battleEvent.Amount.ToString(), DamageText, 40f, FloatTime);
                    yield return WorldTween.Shake(view.transform, battleEvent.IsCritical ? CriticalShake : HitShake, HitTime);
                    break;

                case BattleEventType.Healed:
                    view.SetHealth(battleEvent.HealthAfter);
                    view.ShowHealed();
                    view.ShowFloat($"+{battleEvent.Amount}", HealText, 40f, FloatTime);
                    yield return new WaitForSeconds(HealTime);
                    break;

                case BattleEventType.Died:
                    yield return PlayDeaths(new List<BattleEvent> { battleEvent });
                    break;

                case BattleEventType.Vanished:
                    messageText.text = GameText.Get("battle.log.vanished", ("name", battleEvent.Unit.Name));
                    yield return new WaitForSeconds(VanishTime);
                    yield return Leave(new List<BattleUnitView> { view }, DeathTime);
                    break;

                case BattleEventType.Swapped:
                    var side = SideOf(view);
                    var other = ViewOf(battleEvent.Other);
                    var from = side.IndexOf(view);
                    var to = side.IndexOf(other);
                    side[to] = view;
                    side[from] = other;
                    yield return SlideUnits();
                    break;

                case BattleEventType.StatusApplied:
                    view.ShowFloat(BattleUnitView.NameOf(battleEvent.Status), BattleUnitView.ColorOf(battleEvent.Status), 32f, FloatTime);
                    yield return new WaitForSeconds(StatusTime);
                    break;

                case BattleEventType.StunResisted:
                    view.ShowFloat(GameText.Get("battle.float.resisted"), LightText, 32f, FloatTime);
                    yield return new WaitForSeconds(StatusTime);
                    break;

                case BattleEventType.Immune:
                    view.ShowFloat(GameText.Get("battle.float.immune"), LightText, 32f, FloatTime);
                    yield return new WaitForSeconds(StatusTime);
                    break;

                case BattleEventType.StatusDamaged:
                    view.SetHealth(battleEvent.HealthAfter);
                    messageText.text = GameText.Get("battle.log.status_damage", ("name", battleEvent.Unit.Name), ("effect", BattleUnitView.NameOf(battleEvent.Status)));
                    view.ShowFloat(battleEvent.Amount.ToString(), BattleUnitView.ColorOf(battleEvent.Status), 40f, FloatTime);
                    yield return WorldTween.Shake(view.transform, HitShake, HitTime);
                    yield return new WaitForSeconds(StatusTime);
                    break;

                case BattleEventType.Cured:
                    view.ShowHealed();
                    view.ShowFloat(GameText.Get("battle.float.cured"), HealText, 32f, FloatTime);
                    yield return new WaitForSeconds(StatusTime);
                    break;

                case BattleEventType.Covered:
                    var guardian = ViewOf(battleEvent.Other);
                    messageText.text = GameText.Get("battle.log.covered", ("name", battleEvent.Other.Name), ("ally", battleEvent.Unit.Name));
                    guardian.ShowFloat(GameText.Get("battle.float.covers"), LightText, 32f, FloatTime);
                    yield return new WaitForSeconds(CoverTime);
                    break;

                case BattleEventType.TurnSkipped:
                    messageText.text = GameText.Get("battle.log.stunned", ("name", battleEvent.Unit.Name));
                    yield return new WaitForSeconds(SkipTime);
                    break;

                case BattleEventType.Refused:
                    messageText.text = GameText.Get("battle.log.refuses", ("name", battleEvent.Unit.Name));
                    yield return new WaitForSeconds(SkipTime);
                    break;

                case BattleEventType.Wandered:
                    messageText.text = GameText.Get("battle.log.wanders", ("name", battleEvent.Unit.Name));
                    yield return new WaitForSeconds(SkipTime);
                    break;

                case BattleEventType.Accused:
                    messageText.text = GameText.Get("battle.log.accuses", ("name", battleEvent.Unit.Name), ("ally", battleEvent.Other.Name));
                    yield return new WaitForSeconds(ResolveTime);
                    break;

                case BattleEventType.Hungered:
                    messageText.text = GameText.Get("battle.log.hungry", ("name", battleEvent.Unit.Name));
                    view.ShowHungry();
                    yield return new WaitForSeconds(HungerTime);
                    break;

                case BattleEventType.Revealed:
                    messageText.text = GameText.Get("battle.log.revealed", ("name", battleEvent.Unit.Name));
                    view.ShowRevealed();
                    yield return WorldTween.Shake(view.transform, CriticalShake, HitTime);
                    yield return new WaitForSeconds(RevealTime - HitTime);
                    break;

                case BattleEventType.PhaseChanged:
                    messageText.text = GameText.Get("battle.log.phase_changed", ("name", battleEvent.Unit.Name));
                    view.ShowPhaseTwo();
                    yield return WorldTween.Shake(view.transform, CriticalShake, HitTime);
                    yield return new WaitForSeconds(PhaseTime - HitTime);
                    break;

                case BattleEventType.Buried:
                    messageText.text = GameText.Get("battle.log.buried", ("name", battleEvent.Unit.Name));
                    view.ShowAttacked();
                    view.SetStress(battleEvent.StressAfter);
                    FloatStress(view, battleEvent.Amount);
                    yield return new WaitForSeconds(BurialTime);
                    yield return Leave(new List<BattleUnitView> { view }, DeathTime);
                    var grave = CreateView(battleEvent.Other, false);
                    grave.ShowBuried(battleEvent.HealthAfter);
                    yield return Enter(grave, 0);
                    break;

                case BattleEventType.BurialDamaged:
                    var tomb = ViewOf(battleEvent.Other);
                    messageText.text = GameText.Get("battle.log.burial_damage", ("name", battleEvent.Unit.Name));
                    tomb.ShowBuried(battleEvent.HealthAfter);
                    tomb.ShowFloat(battleEvent.Amount.ToString(), DamageText, 40f, FloatTime);
                    yield return WorldTween.Shake(tomb.transform, HitShake, HitTime);
                    yield return new WaitForSeconds(StatusTime);
                    break;

                case BattleEventType.Risen:
                    messageText.text = GameText.Get("battle.log.risen", ("name", battleEvent.Unit.Buried.Name));
                    yield return new WaitForSeconds(BurialTime);
                    var rank = _enemies.IndexOf(view);
                    yield return view.FadeOut(DeathTime);
                    _enemies.Remove(view);
                    Destroy(view.gameObject);
                    yield return Enter(CreateView(battleEvent.Other, false), rank);
                    break;

                case BattleEventType.Unburied:
                    messageText.text = GameText.Get("battle.log.unburied", ("name", battleEvent.Unit.Name));
                    var freed = CreateView(battleEvent.Unit, true);
                    freed.SetHealth(battleEvent.HealthAfter);
                    freed.SetStress(battleEvent.StressAfter);
                    freed.SetStatuses(battleEvent.StatusesAfter);
                    if (battleEvent.Unit.IsHungry) freed.ShowHungry();
                    yield return Enter(freed, 0);
                    yield return new WaitForSeconds(StatusTime);
                    break;

                case BattleEventType.Summoned:
                    messageText.text = GameText.Get("battle.log.summoned", ("name", battleEvent.Unit.Name));
                    yield return WorldTween.Shake(view.transform, HitShake, HitTime);
                    yield return new WaitForSeconds(BurialTime - HitTime);
                    break;

                case BattleEventType.Joined:
                    messageText.text = GameText.Get("battle.log.joined", ("name", battleEvent.Unit.Name));
                    var newcomer = CreateView(battleEvent.Unit, false);
                    var entering = StartCoroutine(Enter(newcomer, _enemies.Count)); // 치트로 고르는 표시를 정한 뒤에 나타나야 표시가 지워지지 않는다.
                    StartCoroutine(newcomer.FadeIn(DeathTime));
                    yield return entering;
                    yield return new WaitForSeconds(StatusTime);
                    break;

                case BattleEventType.LeftBehind:
                    messageText.text = GameText.Get("battle.log.left_behind", ("name", battleEvent.Unit.Name));
                    yield return new WaitForSeconds(BurialTime);
                    break;

                case BattleEventType.Passed:
                    messageText.text = GameText.Get("battle.log.waits", ("name", battleEvent.Unit.Name));
                    yield return new WaitForSeconds(0.5f);
                    break;

                case BattleEventType.FleeFailed:
                    messageText.text = GameText.Get("battle.log.flee_failed");
                    yield return new WaitForSeconds(0.9f);
                    break;

                case BattleEventType.Fled:
                    messageText.text = GameText.Get("battle.log.fled");
                    yield return new WaitForSeconds(0.9f);
                    break;

                case BattleEventType.RoundStarted:
                    ShowRound(_battle.Round);
                    break;

                case BattleEventType.Ended:
                    yield return new WaitForSeconds(0.6f);
                    break;
            }
        }

        /// <summary>죽거나 떠난 유닛을 서서히 지우고 뒤의 인원을 당긴다.</summary>
        private IEnumerator Leave(List<BattleUnitView> views, float duration)
        {
            yield return PlayTogether(views.Select(view => view.FadeOut(duration)));
            foreach (var view in views)
            {
                SideOf(view).Remove(view);
                Destroy(view.gameObject);
            }

            yield return SlideUnits();
        }

        /// <summary>새 유닛을 그 자리에 세우고 뒤의 인원을 민다.</summary>
        private IEnumerator Enter(BattleUnitView view, int index)
        {
            SideOf(view).Insert(index, view);
            view.transform.localPosition = HomeOf(view);
            RedrawPicks();
            yield return SlideUnits();
        }

        /// <summary>적과 정체를 드러낸 도플갱어를 한꺼번에 사라지게 한다.</summary>
        private IEnumerator RemoveEnemies()
        {
            var removed = new List<BattleUnitView>(_enemies);
            removed.AddRange(_allies.FindAll(view => view.Unit.IsRevealed));
            yield return Leave(removed, EnemyRemoveTime);
        }

        /// <summary>이번 행동에서 공격받는 용병을 표시한다. 빗나가는 공격도 노린 대상을 보여 준다.</summary>
        private void MarkAttacked()
        {
            foreach (var battleEvent in _pending)
            {
                if (IsAttackResult(battleEvent.Type)) ViewOf(battleEvent.Unit).ShowAttacked();
            }
        }

        /// <summary>공격이 맞거나 빗나간 것인지. 누구를 노렸는지 알 수 있다.</summary>
        private static bool IsAttackResult(BattleEventType type)
            => type == BattleEventType.Damaged || type == BattleEventType.Missed;

        private IEnumerator SlideUnits()
        {
            KeepEnemy();
            foreach (var view in AllViews())
            {
                var home = HomeOf(view);
                var distance = home.x - view.transform.localPosition.x;
                if (Mathf.Abs(distance) > 0.01f) view.Walk(distance > 0f);
                StartCoroutine(WorldTween.Move(view.transform, home, SlideTime));
            }

            // 이동이 모두 끝나기 전에 다음 연출이 위치를 바꾸지 않도록 조금 더 기다린다.
            yield return new WaitForSeconds(SlideTime + 0.1f);
            PlaceUnits();
        }

        private void PlaceUnits()
        {
            foreach (var view in AllViews())
            {
                view.transform.localPosition = HomeOf(view);
                view.Stand();
            }
        }

        private Vector3 HomeOf(BattleUnitView view)
        {
            // 여러 열을 차지하면 그 열들의 가운데에 선다.
            var x = FirstRankX + BattleUnitView.RankSpacing(view.IsAlly) * (FirstRankOf(view) - 1 + (view.Unit.Size - 1) * 0.5f);
            return new Vector3(view.IsAlly ? -x : x, BattleStage.StandY, 0f);
        }

        /// <summary>화면에서 서 있는 맨 앞 열. 연출 중에는 전투의 열과 다를 수 있다.</summary>
        private int FirstRankOf(BattleUnitView view) => SideOf(view).TakeWhile(each => each != view).Sum(each => each.Unit.Size) + 1;

        private void ShowTurnOrder()
        {
            ClearTurnOrder();
            foreach (var unit in _battle.TurnOrder)
            {
                var chip = new GameObject("Turn_" + unit.Name, typeof(RectTransform)).GetComponent<RectTransform>();
                chip.SetParent(turnOrderArea, false);
                chip.sizeDelta = new Vector2(146f, 44f);
                var image = chip.gameObject.AddComponent<Image>();
                image.sprite = PlaceholderSprites.Rounded;
                image.type = Image.Type.Sliced;
                image.color = _battle.IsAlly(unit) && !unit.IsRevealed ? AllyChipColor : EnemyChipColor;
                image.raycastTarget = false;

                var labelRect = new GameObject("Label", typeof(RectTransform)).GetComponent<RectTransform>();
                labelRect.SetParent(chip, false);
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(8f, 2f);
                labelRect.offsetMax = new Vector2(-8f, -2f);
                var label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
                label.text = unit.Name;
                _turnLabels.Add((unit, label));
                label.enableAutoSizing = true;
                label.fontSizeMin = 14f;
                label.fontSizeMax = 24f;
                label.fontStyle = unit == _battle.Current ? FontStyles.Bold | FontStyles.Underline : FontStyles.Normal;
                label.color = LightText;
                label.alignment = TextAlignmentOptions.Center;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.raycastTarget = false;
            }
        }

        // ------------------------------------------------------------------

        private IEnumerable<BattleUnitView> AllViews()
        {
            foreach (var view in _allies) yield return view;
            foreach (var view in _enemies) yield return view;
        }

        private List<BattleUnitView> SideOf(BattleUnitView view) => view.IsAlly ? _allies : _enemies;

        private BattleUnitView ViewOf(CombatUnit unit)
        {
            foreach (var view in AllViews())
                if (view.Unit == unit) return view;
            return null;
        }

        private void ClearUnits()
        {
            foreach (var view in AllViews()) Destroy(view.gameObject);
            _allies.Clear();
            _enemies.Clear();
        }

        private void ClearTurnOrder()
        {
            _turnLabels.Clear();
            foreach (Transform child in turnOrderArea) Destroy(child.gameObject);
        }
    }
}
