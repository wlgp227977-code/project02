using System;
using System.Collections;
using System.Collections.Generic;
using NotMyCompanion.Core;
using NotMyCompanion.Dungeon;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 전투와 방 화면에서 UI 뒤에 놓이는 월드: 배경, 바닥, 그 위에 서는 유닛.
    /// 카메라가 비추는 범위를 캔버스에 맞추므로 월드의 1 단위는 언제나 캔버스의 100이고, 화면 가운데가 원점이다.
    /// 그래서 화면 비율이 달라져도 월드의 유닛과 UI가 어긋나지 않는다.
    /// </summary>
    public class BattleStage : MonoBehaviour
    {
        /// <summary>월드 1 단위에 해당하는 캔버스의 길이.</summary>
        public const float PixelsPerUnit = 100f;

        /// <summary>방이 화면을 지나 왼쪽으로 흐르는 길이. 나가는 문은 다 흐른 뒤에 화면에 선다.</summary>
        public const float ScrollLength = 12f;

        /// <summary>다 흐른 뒤 화면에서 나가는 문의 가로 위치.</summary>
        public const float DoorX = 6f;

        private const float EntranceX = -9.6f;
        private const float GroundTop = 0.2f; // 바닥 끝의 높이. 유닛의 발이 바닥 위에 오게 한다.
        private const int RoomOrder = -98;
        private const int CurioOrder = -80;
        private const int TrapOrder = -90;
        private const int BackdropOrder = -100;

        internal const float CurioX = 0.6f; // 파티가 물건 앞에 멈췄을 때 화면에서 물건이 놓인 가로 위치. 1열의 조금 앞이다.
        /// <summary>유닛이 서는 높이 (Units 기준). 벽에 붙지 않고, 벽과 아래쪽 조작판 사이 바닥의 가운데를 밟게 한다.</summary>
        public const float StandY = -0.8f;

        private const float CurioY = StandY - 0.35f; // 물건의 밑면. 유닛의 발(StandY - 0.2)과 거의 같은 높이라 같은 바닥에 놓여 보인다.
        private const float AltarScale = 0.8f; // 가장 큰 여신상도 화면 위쪽을 넘지 않게 줄인다.
        private const float AltarGlowSize = 4.8f;
        private const float TrapY = StandY + 0.5f; // 함정 그림의 기준점. 몸통은 이보다 0.8쯤 아래라, 유닛의 발(StandY - 0.2)이 함정 위를 밟는다.
        private const float FadeDelay = 0.5f;
        private const float FadeTime = 0.9f;

        private const int BlurOrder = 250; // 모든 유닛과 말풍선보다 앞. 확대한 유닛(AttackCloseup, ResolveCloseup)만 이보다 앞에 선다.
        private static readonly Color BlurTint = new Color(0.72f, 0.68f, 0.72f); // 확대한 유닛이 돋보이게 어둡게 한다.

        [SerializeField] private Camera view;
        [SerializeField] private RectTransform canvas;
        [SerializeField] private SpriteRenderer backdrop;
        [SerializeField] private SpriteRenderer ground;
        [Tooltip("유닛이 서는 곳")]
        [SerializeField] private Transform units;

        private Vector2 _fittedSize;
        private SceneryRoom _room;
        private SceneryArtSet.Entry _art; // 그림이 준비되지 않았으면 null
        private Scenery _scenery;
        private GameObject _curio;
        private GameObject _trap;
        private SpriteRenderer _blur; // 흐린 배경. 가리지 않을 때는 null
        private bool _hasPicture; // 흐린 그림을 찍었는지. 찍지 못했으면 단색이다.

        /// <summary>화면 가운데에서 좌우 끝까지의 거리 (월드 단위).</summary>
        public float HalfWidth => _fittedSize.x * 0.5f / PixelsPerUnit;

        public Transform Units => units;

        /// <summary>횃불과 어둠. 스테이지가 한 번 켜진 뒤에 쓸 수 있다.</summary>
        public StageLight Light { get; private set; }

        private void Awake()
        {
            // 임시 도형은 씬에 저장되지 않아 실행할 때 넣는다.
            backdrop.sprite = PlaceholderSprites.Square;
            ground.sprite = PlaceholderSprites.Square;
            backdrop.sortingOrder = BackdropOrder;
            ground.sortingOrder = BackdropOrder + 1;
            BuildRoom();
            Light = StageLight.Create(transform);
        }

        /// <summary>방의 배경을 바꾼다. 놓여 있던 물건과 함정은 함께 지워지므로, 방을 보여 주기 전에 부른다.</summary>
        public void SetScenery(Scenery scenery)
        {
            if (_scenery == scenery) return;
            _scenery = scenery;
            if (_room == null) return; // 아직 켜진 적이 없으면 켜질 때 만든다.
            Destroy(_room.gameObject);
            BuildRoom();
        }

        private void BuildRoom()
        {
            _art = SceneryArtSet.Find(_scenery);
            backdrop.color = Color.black;
            ground.color = _art == null ? Color.black : _art.floorColor;
            _room = SceneryRoom.Create(transform, _art, EntranceX, ScrollLength + DoorX, GroundTop, RoomOrder);
        }

        /// <summary>나가는 문을 열거나 닫는다.</summary>
        public void SetExitOpen(bool isOpen) => _room.SetExitOpen(isOpen);

        /// <summary>방을 distance만큼 왼쪽으로 흘려, 파티가 그만큼 오른쪽으로 걸어온 것처럼 보이게 한다. 유닛은 움직이지 않는다.</summary>
        public void ScrollTo(float distance) => _room.transform.localPosition = new Vector3(-distance, 0f, 0f);

        /// <summary>방에 놓인 물건을 다시 그린다. null이면 치운다. 물건은 방과 함께 흐른다.</summary>
        /// <param name="position">파티가 물건 앞에 멈추는 곳. 방의 왼쪽 끝에서 걸은 거리다.</param>
        public void ShowCurio(Curio curio, float position)
        {
            if (_curio != null) Destroy(_curio);
            _curio = null;
            if (curio == null) return;
            var x = position + CurioX;
            switch (curio.Kind)
            {
                case CurioKind.Chest:
                    _curio = _room.Place("Chest", curio.IsUsed ? _art?.openChest : _art?.closedChest, x, CurioY, CurioOrder);
                    break;
                case CurioKind.Altar:
                    _curio = _room.Place("Altar", _art?.altar, x, CurioY, CurioOrder);
                    _curio.transform.localScale = new Vector3(AltarScale, AltarScale, 1f);
                    if (_art == null || curio.IsUsed) break; // 조사하면 빛이 꺼진다.
                    WorldSprite.Create("Glow", _curio.transform, PlaceholderSprites.Glow, new Vector2(0f, _art.altarGlowHeight) * PixelsPerUnit,
                        Vector2.one * (AltarGlowSize * PixelsPerUnit), _art.altarGlow, CurioOrder + 1);
                    break;
                default:
                    _curio = CurioArt.Create(_room.transform, curio, x, CurioY, CurioOrder);
                    break;
            }
        }

        /// <summary>물건을 잠시 보여 준 뒤 서서히 지운다.</summary>
        public void FadeCurio() => StartCoroutine(FadeOut(_curio));

        /// <summary>방에 놓인 함정을 다시 그린다. null이면 치운다. 함정은 방과 함께 흐른다. 끝난 함정은 잠시 보여 준 뒤 서서히 지운다.</summary>
        /// <param name="onPress">작동하는 함정을 누르면 부른다.</param>
        public void ShowTrap(Trap trap, Action onPress)
        {
            if (_trap != null) Destroy(_trap);
            _trap = null;
            if (trap == null) return;
            // 해제한 함정은 작동하지 않은 모습 그대로 사라진다.
            _trap = _room.Place("Trap", trap.State == TrapState.Sprung ? _art?.sprungTrap : _art?.trap, trap.Position, TrapY, TrapOrder);
            if (trap.State != TrapState.Armed)
            {
                StartCoroutine(FadeOut(_trap));
                return;
            }

            // 1열의 누르는 범위와 겹쳐도 함정이 먼저 눌리도록 카메라 쪽으로 당긴다. 그리는 순서는 sortingOrder로 정해져 바뀌지 않는다.
            _trap.transform.localPosition += Vector3.back;
            _trap.AddComponent<TrapView>().Listen(_trap.GetComponent<SpriteRenderer>().localBounds, onPress); // 그림 둘레의 빈 곳까지 눌린다.
        }

        /// <summary>지금 화면을 흐린 그림으로 찍어 덮는다. SetBlur로 서서히 나타나게 한다.</summary>
        /// <param name="except">흐린 그림에 찍히지 않을 유닛. 그 앞에 따로 보인다.</param>
        public void ShowBlur(IReadOnlyList<BattleUnitView> except)
        {
            HideBlur();
            // 끄면 떠오르는 글자의 연출이 끊기므로, 찍는 동안만 화면 밖으로 옮긴다.
            var away = Vector3.right * 1000f;
            foreach (var unit in except) unit.transform.localPosition += away;
            var size = _fittedSize / PixelsPerUnit;
            var picture = BackdropBlur.Capture(view, size.x / size.y);
            foreach (var unit in except) unit.transform.localPosition -= away;

            var go = new GameObject("Blur");
            go.transform.SetParent(transform, false);
            _blur = go.AddComponent<SpriteRenderer>();
            // 찍지 못했으면 어두운 색으로만 덮는다.
            _blur.sprite = picture == null ? PlaceholderSprites.Square
                : Sprite.Create(picture, new Rect(0f, 0f, picture.width, picture.height), Vector2.one * 0.5f, picture.height / size.y, 0, SpriteMeshType.FullRect);
            if (picture == null) go.transform.localScale = new Vector3(size.x, size.y, 1f);
            _blur.sortingOrder = BlurOrder;
            _hasPicture = picture != null;
            SetBlur(0f);
        }

        /// <param name="amount">0이면 보이지 않고, 1이면 배경을 다 덮는다.</param>
        public void SetBlur(float amount)
        {
            var tint = _hasPicture ? BlurTint : Color.black;
            _blur.color = new Color(tint.r, tint.g, tint.b, _hasPicture ? amount : amount * 0.7f);
        }

        public void HideBlur()
        {
            if (_blur == null) return;
            if (_hasPicture)
            {
                Destroy(_blur.sprite.texture);
                Destroy(_blur.sprite);
            }

            Destroy(_blur.gameObject);
            _blur = null;
        }

        private void OnDestroy() => HideBlur();

        private static IEnumerator FadeOut(GameObject target)
        {
            yield return new WaitForSeconds(FadeDelay);
            if (target == null) yield break; // 그사이 다른 방으로 옮겼다.

            var parts = target.GetComponentsInChildren<SpriteRenderer>();
            var colors = Array.ConvertAll(parts, part => part.color);
            for (var t = 0f; t < FadeTime && target != null; t += Time.deltaTime)
            {
                for (var i = 0; i < parts.Length; i++)
                    parts[i].color = new Color(colors[i].r, colors[i].g, colors[i].b, colors[i].a * (1f - t / FadeTime));
                yield return null;
            }

            if (target != null) Destroy(target);
        }

        private void OnEnable() => Fit();

        private void LateUpdate()
        {
            if (canvas.rect.size != _fittedSize) Fit(); // 창 크기가 바뀌었다.
        }

        /// <summary>카메라와 배경을 캔버스 크기에 맞춘다.</summary>
        private void Fit()
        {
            _fittedSize = canvas.rect.size;
            var size = _fittedSize / PixelsPerUnit;
            if (size.y <= 0f) return;

            view.orthographicSize = size.y * 0.5f;
            Cover(backdrop.transform, size.x, -size.y * 0.5f, size.y * 0.5f);
            Cover(ground.transform, size.x, -size.y * 0.5f, GroundTop);
            Light.Fit(size);
        }

        /// <summary>화면 폭 전체와, bottom에서 top까지의 높이를 덮는다.</summary>
        private static void Cover(Transform target, float width, float bottom, float top)
        {
            target.localPosition = new Vector3(0f, (bottom + top) * 0.5f, 0f);
            target.localScale = new Vector3(width, top - bottom, 1f);
        }
    }
}
