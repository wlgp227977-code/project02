using System.Collections.Generic;
using NotMyCompanion.Data;
using UnityEngine;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 생김새 데이터를 인물 그림으로 조립한다.
    /// 좌표계: 이 RectTransform의 아래 가운데가 원점, 크기 520x640 기준.
    /// PortraitArtSet에 스프라이트가 있으면 그 부품은 전체 프레임(520x640) 레이어로 그리고,
    /// 없으면 임시 도형으로 그린다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public partial class PortraitView : MonoBehaviour
    {
        public const float Width = 520f;
        public const float Height = 640f;

        [SerializeField] private PortraitArtSet artSet;

        private static readonly Color Skin = new Color(0.87f, 0.72f, 0.58f);
        private static readonly Color SkinShade = new Color(0.76f, 0.6f, 0.47f);
        private static readonly Color Clothes = new Color(0.46f, 0.36f, 0.27f);
        private static readonly Color ClothesTrim = new Color(0.58f, 0.47f, 0.34f);
        private static readonly Color Dark = new Color(0.12f, 0.08f, 0.07f);

        private readonly List<GameObject> _parts = new List<GameObject>();
        private Image _mouth;
        private readonly List<Image> _irises = new List<Image>();
        private readonly List<Image> _sclerae = new List<Image>();

        public void Show(AppearanceInfo appearance)
        {
            Clear();

            var hairColor = HairTint(appearance.hairColor);

            // 뒷머리
            if (!HasArt(appearance.hairStyle))
            {
                if (appearance.hairStyle == HairStyle.Long)
                    Rounded("HairBack", 0, 410, 270, 330, hairColor);
                if (appearance.hairStyle == HairStyle.Braided)
                    Rounded("Braid", 118, 330, 44, 230, hairColor);
                if (appearance.hairStyle == HairStyle.Tied)
                    Circle("Bun", 0, 590, 90, 80, hairColor);
            }

            // 몸
            var bodyArt = artSet != null ? artSet.Body(appearance.build) : null;
            if (bodyArt != null)
            {
                Layer("Body", bodyArt, Color.white);
            }
            else
            {
                var w = BodyWidth(appearance.build);
                Rounded("Body", 0, 150, w, 300, Clothes);
                Rounded("Collar", 0, 285, 150, 40, ClothesTrim);
                Rounded("Neck", 0, 300, 74, 80, SkinShade);
            }

            // 머리(얼굴)
            if (artSet != null && artSet.head != null)
            {
                Layer("Head", artSet.head, Color.white);
            }
            else
            {
                Circle("EarL", -108, 440, 42, 62, Skin);
                Circle("EarR", 108, 440, 42, 62, Skin);
                Circle("Head", 0, 440, 214, 246, Skin);
                Rounded("Nose", 0, 425, 18, 42, SkinShade);
            }

            // 눈 (화면 기준 왼쪽 = 인물의 오른쪽)
            var eyeColor = EyeTint(appearance.eyeColor);
            foreach (var x in new[] { -48f, 48f })
            {
                _sclerae.Add(Circle("Sclera", x, 458, 48, 30, Color.white).GetComponent<Image>());
                var iris = artSet != null && artSet.eye != null
                    ? Sprite("Iris", artSet.eye, x, 458, 26, 26, eyeColor)
                    : Circle("Iris", x, 458, 24, 24, eyeColor);
                _irises.Add(iris.GetComponent<Image>());
            }

            _mouth = Rounded("Mouth", 0, 378, 62, 10, Dark).GetComponent<Image>();

            // 머리카락
            var hairArt = artSet != null ? artSet.Hair(appearance.hairStyle) : null;
            if (hairArt != null)
                Layer("Hair", hairArt, hairColor);
            else
                DrawHairFront(appearance.hairStyle, hairColor);

            // 특징
            var markArt = artSet != null ? artSet.Mark(appearance.mark) : null;
            if (markArt != null)
                Layer("Mark", markArt, Color.white);
            else
                DrawMark(appearance.mark);
        }

        /// <summary>도플갱어가 정체를 드러낸 모습: 눈이 검게 변하고 입이 찢어진다.</summary>
        public void SetRevealed(bool revealed)
        {
            foreach (var s in _sclerae)
                s.color = revealed ? Dark : Color.white;
            foreach (var i in _irises)
                i.color = revealed ? new Color(0.9f, 0.1f, 0.1f) : i.color;
            if (_mouth != null)
            {
                var rt = _mouth.rectTransform;
                rt.sizeDelta = revealed ? new Vector2(170, 110) : new Vector2(62, 10);
                rt.anchoredPosition = revealed ? new Vector2(0, 372) : new Vector2(0, 378);
                _mouth.sprite = revealed ? PlaceholderSprites.Circle : PlaceholderSprites.Rounded;
            }
        }

        private void DrawHairFront(HairStyle style, Color color)
        {
            switch (style)
            {
                case HairStyle.Shaved:
                    Circle("Stubble", 0, 500, 214, 130, new Color(color.r, color.g, color.b, 0.25f));
                    break;
                case HairStyle.Bob:
                    Rounded("HairSideL", -104, 448, 52, 170, color);
                    Rounded("HairSideR", 104, 448, 52, 170, color);
                    Rounded("HairTop", 0, 528, 236, 110, color);
                    break;
                case HairStyle.Bearded:
                    Rounded("HairTop", 0, 530, 230, 100, color);
                    Rounded("Beard", 0, 360, 200, 120, color);
                    _mouth = Rounded("MouthOverBeard", 0, 386, 60, 10, Dark).GetComponent<Image>();
                    break;
                default:
                    Rounded("HairTop", 0, 528, 236, 110, color);
                    break;
            }
        }

        private void DrawMark(DistinctMark mark)
        {
            var scar = new Color(0.55f, 0.22f, 0.2f);
            switch (mark)
            {
                case DistinctMark.LeftCheekScar:
                    Rotated(Rounded("Scar", 66, 408, 9, 64, scar), 22f);
                    break;
                case DistinctMark.FaceTattoo:
                    Rounded("Tattoo", -48, 418, 16, 34, new Color(0.18f, 0.25f, 0.5f));
                    break;
                case DistinctMark.CrookedNose:
                    Rotated(Rounded("NoseCrook", 6, 422, 20, 46, SkinShade * 0.9f), 20f);
                    break;
                case DistinctMark.Freckles:
                    foreach (var p in new[] { new Vector2(-60, 425), new Vector2(-44, 415), new Vector2(-30, 428), new Vector2(30, 428), new Vector2(44, 415), new Vector2(60, 425) })
                        Circle("Freckle", p.x, p.y, 8, 8, new Color(0.62f, 0.38f, 0.25f));
                    break;
                case DistinctMark.Earring:
                    Circle("Earring", 112, 404, 20, 20, new Color(0.95f, 0.78f, 0.25f));
                    break;
                case DistinctMark.NeckScar:
                    Rotated(Rounded("NeckScar", 0, 318, 56, 8, scar), -12f);
                    break;
                case DistinctMark.EyePatch:
                    Rotated(Rounded("PatchStrap", 0, 478, 236, 9, Dark), -14f);
                    Circle("Patch", -48, 458, 60, 52, Dark);
                    break;
            }
        }

        private void Clear()
        {
            foreach (var go in _parts)
            {
                if (go != null)
                    Destroy(go);
            }

            _parts.Clear();
            _irises.Clear();
            _sclerae.Clear();
            _mouth = null;
        }

        private bool HasArt(HairStyle style) => artSet != null && artSet.Hair(style) != null;

        private RectTransform Circle(string name, float x, float y, float w, float h, Color color)
            => Sprite(name, PlaceholderSprites.Circle, x, y, w, h, color);

        private RectTransform Rounded(string name, float x, float y, float w, float h, Color color)
        {
            var rt = Sprite(name, PlaceholderSprites.Rounded, x, y, w, h, color);
            var image = rt.GetComponent<Image>();
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 0.6f;
            return rt;
        }

        private RectTransform Layer(string name, Sprite sprite, Color color)
            => Sprite(name, sprite, 0, Height * 0.5f, Width, Height, color);

        private RectTransform Sprite(string name, Sprite sprite, float x, float y, float w, float h, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            _parts.Add(go);
            return rt;
        }

        private static RectTransform Rotated(RectTransform rt, float degrees)
        {
            rt.localRotation = Quaternion.Euler(0f, 0f, degrees);
            return rt;
        }

        private static float BodyWidth(BodyBuild build)
        {
            switch (build)
            {
                case BodyBuild.Slim: return 270f;
                case BodyBuild.Average: return 330f;
                case BodyBuild.Sturdy: return 400f;
                default: return 470f;
            }
        }

        private static Color HairTint(HairColor color)
        {
            switch (color)
            {
                case HairColor.Brown: return new Color(0.38f, 0.24f, 0.13f);
                case HairColor.Blonde: return new Color(0.88f, 0.74f, 0.4f);
                case HairColor.Black: return new Color(0.1f, 0.09f, 0.09f);
                case HairColor.Red: return new Color(0.68f, 0.22f, 0.1f);
                default: return new Color(0.8f, 0.8f, 0.84f);
            }
        }

        private static Color EyeTint(EyeColor color)
        {
            switch (color)
            {
                case EyeColor.Gray: return new Color(0.5f, 0.52f, 0.55f);
                case EyeColor.Green: return new Color(0.2f, 0.55f, 0.25f);
                case EyeColor.Brown: return new Color(0.4f, 0.24f, 0.12f);
                case EyeColor.Blue: return new Color(0.2f, 0.4f, 0.8f);
                default: return new Color(0.85f, 0.1f, 0.1f);
            }
        }
    }
}
