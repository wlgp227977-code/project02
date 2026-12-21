using System;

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

        /// <summary>대조용 문구. 판별 규칙과 서류 표시에 함께 쓴다.</summary>
        public string Get(AppearanceField field)
        {
            switch (field)
            {
                case AppearanceField.Hair: return HairText(hairStyle, hairColor);
                case AppearanceField.Eyes: return Text(eyeColor);
                case AppearanceField.Build: return Text(build);
                case AppearanceField.Mark: return Text(mark);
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
            return new AppearanceInfo(hairStyle, hairColor, eyeColor, build, mark);
        }

        public static string Label(AppearanceField field)
        {
            switch (field)
            {
                case AppearanceField.Hair: return "Hair";
                case AppearanceField.Eyes: return "Eyes";
                case AppearanceField.Build: return "Build";
                case AppearanceField.Mark: return "Mark";
                default: throw new ArgumentOutOfRangeException(nameof(field), field, null);
            }
        }

        private static string HairText(HairStyle style, HairColor color)
        {
            var c = Text(color);
            switch (style)
            {
                case HairStyle.Short: return $"short {c} hair";
                case HairStyle.Long: return $"long {c} hair";
                case HairStyle.Shaved: return "shaved head";
                case HairStyle.Bob: return $"{c} bob";
                case HairStyle.Tied: return $"tied {c} hair";
                case HairStyle.Braided: return $"braided {c} hair";
                case HairStyle.Bearded: return $"{c} hair and beard";
                default: throw new ArgumentOutOfRangeException(nameof(style), style, null);
            }
        }

        private static string Text(HairColor color)
        {
            switch (color)
            {
                case HairColor.Brown: return "brown";
                case HairColor.Blonde: return "blonde";
                case HairColor.Black: return "black";
                case HairColor.Red: return "red";
                case HairColor.Silver: return "silver";
                default: throw new ArgumentOutOfRangeException(nameof(color), color, null);
            }
        }

        private static string Text(EyeColor color)
        {
            switch (color)
            {
                case EyeColor.Gray: return "gray";
                case EyeColor.Green: return "green";
                case EyeColor.Brown: return "brown";
                case EyeColor.Blue: return "blue";
                case EyeColor.Red: return "red";
                default: throw new ArgumentOutOfRangeException(nameof(color), color, null);
            }
        }

        private static string Text(BodyBuild build)
        {
            switch (build)
            {
                case BodyBuild.Slim: return "slim";
                case BodyBuild.Average: return "average";
                case BodyBuild.Sturdy: return "sturdy";
                case BodyBuild.Large: return "huge";
                default: throw new ArgumentOutOfRangeException(nameof(build), build, null);
            }
        }

        private static string Text(DistinctMark mark)
        {
            switch (mark)
            {
                case DistinctMark.None: return "none";
                case DistinctMark.LeftCheekScar: return "scar on the left cheek";
                case DistinctMark.FaceTattoo: return "tattoo under the right eye";
                case DistinctMark.CrookedNose: return "crooked nose";
                case DistinctMark.Freckles: return "freckles";
                case DistinctMark.Earring: return "earring in the left ear";
                case DistinctMark.NeckScar: return "scar on the neck";
                case DistinctMark.EyePatch: return "patch over the right eye";
                default: throw new ArgumentOutOfRangeException(nameof(mark), mark, null);
            }
        }
    }
}
