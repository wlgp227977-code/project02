using System;
using NotMyCompanion.Core;

namespace NotMyCompanion.Data
{
    public enum HairStyle
    {
        Short,
        Long,
        Shaved,
        Bob,
        Tied,
        Braided,
        Bearded,
    }

    public enum HairColor
    {
        Brown,
        Blonde,
        Black,
        Red,
        Silver,
    }

    public enum EyeColor
    {
        Gray,
        Green,
        Brown,
        Blue,
        Red,
    }

    public enum BodyBuild
    {
        Slim,
        Average,
        Sturdy,
        Large,
    }

    public enum DistinctMark
    {
        None,
        LeftCheekScar,
        FaceTattoo,
        CrookedNose,
        Freckles,
        Earring,
        NeckScar,
        EyePatch,
    }

    /// <summary>
    /// 생김새. 인물 그림(부품 조합)과 신분증·명부의 인상착의 문구가 모두 이 값에서 만들어진다.
    /// </summary>
    [Serializable]
    public class AppearanceInfo
    {
        public HairStyle hairStyle;
        public HairColor hairColor;
        public EyeColor eyeColor;
        public BodyBuild build;
        public DistinctMark mark;

        /// <summary>눈·코·입의 자리가 뒤섞인 모습을 정하는 값. 0이면 정상 얼굴이다. 도플갱어 본인의 얼굴에만 있고 서류에는 없다.</summary>
        public int jumbleSeed;

        public bool HasJumbledFace => jumbleSeed != 0;

        public AppearanceInfo()
        {
        }

        public AppearanceInfo(HairStyle hairStyle, HairColor hairColor, EyeColor eyeColor, BodyBuild build, DistinctMark mark)
        {
            this.hairStyle = hairStyle;
            this.hairColor = hairColor;
            this.eyeColor = eyeColor;
            this.build = build;
            this.mark = mark;
        }

        /// <summary>서류와 화면에 보여 줄 글자. 대조에는 Matches를 쓴다.</summary>
        public string Get(AppearanceField field)
        {
            switch (field)
            {
                case AppearanceField.Hair: return GameText.Get($"appearance.hair_style.{hairStyle}",
                    ("color", GameText.Get($"appearance.hair_color.{hairColor}")));
                case AppearanceField.Eyes: return GameText.Get($"appearance.eye_color.{eyeColor}");
                case AppearanceField.Build: return GameText.Get($"appearance.build.{build}");
                case AppearanceField.Mark: return GameText.Get($"appearance.mark.{mark}");
                default: throw new ArgumentOutOfRangeException(nameof(field), field, null);
            }
        }

        /// <summary>이 항목이 같게 보이는지. 번역에 따라 판별이 달라지지 않도록 글자가 아니라 값을 비교한다. 삭발이면 머리색은 보이지 않는다.</summary>
        public bool Matches(AppearanceInfo other, AppearanceField field)
        {
            switch (field)
            {
                case AppearanceField.Hair:
                    return hairStyle == other.hairStyle && (hairStyle == HairStyle.Shaved || hairColor == other.hairColor);
                case AppearanceField.Eyes: return eyeColor == other.eyeColor;
                case AppearanceField.Build: return build == other.build;
                case AppearanceField.Mark: return mark == other.mark;
                default: throw new ArgumentOutOfRangeException(nameof(field), field, null);
            }
        }

        /// <summary>
        /// 얼굴에서 보이는 생김새(머리 모양·색, 눈, 특징). 이 값이 같으면 같은 사람처럼 보이므로
        /// 보유 용병·대기 지원자 사이에서 겹치지 않게 한다. 체격은 얼굴에서 거의 안 보여 빼고, 삭발이면 머리색도 뺀다.
        /// </summary>
        public string LookKey => $"{hairStyle}/{(hairStyle == HairStyle.Shaved ? "-" : hairColor.ToString())}/{eyeColor}/{mark}";

        public AppearanceInfo Clone()
        {
            return new AppearanceInfo(hairStyle, hairColor, eyeColor, build, mark) { jumbleSeed = jumbleSeed };
        }

        public static string Label(AppearanceField field)
        {
            switch (field)
            {
                case AppearanceField.Hair: return GameText.Get("appearance.hair");
                case AppearanceField.Eyes: return GameText.Get("appearance.eyes");
                case AppearanceField.Build: return GameText.Get("appearance.build");
                case AppearanceField.Mark: return GameText.Get("appearance.mark");
                default: throw new ArgumentOutOfRangeException(nameof(field), field, null);
            }
        }
    }
}
