using System;
using NotMyCompanion.Combat;
using NotMyCompanion.Core;
using NotMyCompanion.Dungeon;
using TMPro;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 방 위쪽 가운데에 걸린 횃불과 그 불빛. 남은 밝기를 양옆의 막대로 보여 주고, 어두워질수록 방을 검게 덮는다.
    /// 횃불을 누르면 하나를 더 붙이도록 알린다. 그림이 생기기 전까지는 도형으로 그린다. 수치는 월드가 아니라 UI와 같은 단위다 (WorldSprite).
    /// </summary>
    public class StageLight : MonoBehaviour
    {
        // 방(-98)과 물건, 함정보다 앞이고 유닛보다 뒤. 어두우면 함정과 물건을 알아보기 어렵다.
        private const int ShadeOrder = -50;
        private const int GloomOrder = 150; // 모든 유닛보다 앞, 말풍선보다 뒤
        private const int TorchOrder = 160;

        private const float MaxShade = 0.85f;
        private const float MaxGloom = 0.6f;

        private const float GaugeStart = 50f;
        private const float GaugeLength = 400f;
        private const float GaugeY = -28f;
        private const float GaugeThickness = 6f;
        private const int GaugeTicks = 4;
        private const float FlameBottom = -52f;

        private const float MinFlameScale = 0.35f;
        private const float FlickerSpeed = 7f;
        private const float FlickerSize = 0.12f;

        private static readonly Rect PressArea = new Rect(-0.5f, -1f, 1f, 1f);

        private static readonly Color WoodColor = new Color(0.36f, 0.22f, 0.13f);
        private static readonly Color MetalColor = new Color(0.40f, 0.36f, 0.34f);
        private static readonly Color OuterFlameColor = new Color(0.96f, 0.42f, 0.12f);
        private static readonly Color InnerFlameColor = new Color(1f, 0.84f, 0.42f);
        private static readonly Color GlowColor = new Color(1f, 0.52f, 0.18f, 0.55f);
        private static readonly Color GaugeColor = new Color(0.93f, 0.45f, 0.14f);
        private static readonly Color EmptyGaugeColor = new Color(0.16f, 0.12f, 0.12f);
        private static readonly Color TextColor = new Color(0.95f, 0.91f, 0.83f);

        private static readonly Color DarknessColor = new Color(0.93f, 0.45f, 0.38f);

        private SpriteRenderer _shade;
        private SpriteRenderer _gloom;
        private Transform _torch;
        private Transform _flame;
        private SpriteRenderer _glow;
        private Transform[] _gauges;
        private TMP_Text _status;
        private TMP_Text _darkness; // 어두울 때의 효과

        private TorchLight _light;
        private SupplyBag _supplies;
        private Action _onUse;
        private (int light, int count) _shown;

        public static StageLight Create(Transform parent)
        {
            var root = new GameObject("Light");
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<StageLight>();
            view.Build();
            return view;
        }

        private void Build()
        {
            _shade = WorldSprite.Create("Shade", transform, PlaceholderSprites.Square, Vector2.zero, Vector2.one, Color.clear, ShadeOrder);
            _gloom = WorldSprite.Create("Gloom", transform, PlaceholderSprites.Vignette, Vector2.zero, Vector2.one, Color.clear, GloomOrder);

            _torch = new GameObject("Torch").transform;
            _torch.SetParent(transform, false);
            _torch.gameObject.AddComponent<StageButton>().Listen(PressArea, () => _onUse?.Invoke());

            _gauges = new[] { Gauge(-1f), Gauge(1f) };
            _glow = Shape("Glow", _torch, PlaceholderSprites.Glow, 0f, -34f, 170f, 170f, GlowColor, 0);
            Shape("Handle", _torch, PlaceholderSprites.Square, 0f, -76f, 13f, 40f, WoodColor, 4);
            Shape("Bowl", _torch, PlaceholderSprites.Square, 0f, -56f, 36f, 10f, MetalColor, 5);

            _flame = new GameObject("Flame").transform;
            _flame.SetParent(_torch, false);
            _flame.localPosition = new Vector3(0f, FlameBottom / BattleStage.PixelsPerUnit, 0f);
            Shape("Outer", _flame, PlaceholderSprites.Circle, 0f, 21f, 30f, 46f, OuterFlameColor, 6);
            Shape("Inner", _flame, PlaceholderSprites.Circle, 0f, 14f, 17f, 28f, InnerFlameColor, 7);

            _status = WorldText.Create("Status", _torch, new Vector2(265f, -64f), new Vector2(380f, 40f), 26f, TextColor, TorchOrder + 8);
            _darkness = WorldText.Create("Darkness", _torch, new Vector2(335f, -92f), new Vector2(520f, 26f), 20f, DarknessColor, TorchOrder + 8);
        }

        /// <summary>횃불에서 한쪽으로 뻗는 막대를 만들고 채운 부분을 돌려준다.</summary>
        /// <param name="side">왼쪽이면 -1, 오른쪽이면 1.</param>
        private Transform Gauge(float side)
        {
            Shape("GaugeBack", _torch, PlaceholderSprites.Square, side * (GaugeStart + GaugeLength * 0.5f), GaugeY, GaugeLength, GaugeThickness, EmptyGaugeColor, 1);
            var fill = Shape("GaugeFill", _torch, PlaceholderSprites.Square, 0f, GaugeY, GaugeLength, GaugeThickness, GaugeColor, 2).transform;
            for (var i = 1; i <= GaugeTicks; i++)
                Shape("Tick", _torch, PlaceholderSprites.Square, side * (GaugeStart + GaugeLength * i / GaugeTicks), GaugeY, 4f, 16f, MetalColor, 3);
            return fill;
        }

        private static SpriteRenderer Shape(string name, Transform parent, Sprite sprite, float x, float y, float width, float height, Color color, int order)
            => WorldSprite.Create(name, parent, sprite, new Vector2(x, y), new Vector2(width, height), color, TorchOrder + order);

        private void OnEnable()
        {
            GameSettings.LanguageChanged += ForgetText;
            ForgetText();
        }

        private void OnDisable() => GameSettings.LanguageChanged -= ForgetText;

        private void ForgetText() => _shown = (-1, -1);

        /// <summary>화면 크기에 맞춰 횃불을 위쪽 끝에 걸고 어둠으로 화면을 덮는다.</summary>
        /// <param name="size">화면의 크기 (월드 단위).</param>
        public void Fit(Vector2 size)
        {
            _torch.localPosition = new Vector3(0f, size.y * 0.5f, 0f);
            foreach (var cover in new[] { _shade, _gloom })
            {
                var original = cover.sprite.bounds.size;
                cover.transform.localScale = new Vector3(size.x / original.x, size.y / original.y, 1f);
            }
        }

        /// <param name="onUse">횃불을 누르면 부른다. 쓸 수 있는지는 받는 쪽에서 본다.</param>
        public void Show(TorchLight light, SupplyBag supplies, Action onUse)
        {
            _light = light;
            _supplies = supplies;
            _onUse = onUse;
        }

        private void Update()
        {
            if (_light == null) return;
            var ratio = _light.Ratio;
            _shade.color = new Color(0f, 0f, 0f, MaxShade * (1f - ratio));
            _gloom.color = new Color(0f, 0f, 0f, MaxGloom * (1f - ratio));

            for (var i = 0; i < _gauges.Length; i++)
            {
                var side = i == 0 ? -1f : 1f;
                var length = GaugeLength * ratio;
                _gauges[i].localPosition = new Vector3(side * (GaugeStart + length * 0.5f), GaugeY, 0f) / BattleStage.PixelsPerUnit;
                _gauges[i].localScale = new Vector3(length, GaugeThickness, BattleStage.PixelsPerUnit) / BattleStage.PixelsPerUnit;
            }

            var flicker = 1f + (Mathf.PerlinNoise1D(Time.time * FlickerSpeed) - 0.5f) * 2f * FlickerSize;
            _flame.gameObject.SetActive(ratio > 0f);
            _flame.localScale = Vector3.one * (Mathf.Lerp(MinFlameScale, 1f, ratio) * flicker);
            _glow.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, GlowColor.a * ratio * flicker);

            var now = (light: Mathf.CeilToInt(_light.Level), count: _supplies.Count(SupplyKind.Torch));
            if (now == _shown) return;
            _shown = now;
            _status.text = GameText.Get("torch.status", ("light", now.light), ("count", now.count));
            _darkness.text = _light.IsDark
                ? GameText.Get("torch.darkness", ("damage", CombatRules.DarkEnemyDamageBonus), ("accuracy", CombatRules.DarkAccuracyPenalty)) : "";
        }
    }
}
