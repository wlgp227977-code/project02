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

        public AppearanceInfo Clone()
        {
            return new AppearanceInfo(hairStyle, hairColor, eyeColor, build, mark);
        }

        public static string Label(AppearanceField field)
        {
            switch (field)
            {
                case AppearanceField.Hair: return "머리";
                case AppearanceField.Eyes: return "눈";
                case AppearanceField.Build: return "체격";
                case AppearanceField.Mark: return "특징";
                default: throw new ArgumentOutOfRangeException(nameof(field), field, null);
            }
        }

        private static string HairText(HairStyle style, HairColor color)
        {
            var c = Text(color);
            switch (style)
            {
                case HairStyle.Short: return $"짧은 {c} 머리";
                case HairStyle.Long: return $"긴 {c} 머리";
                case HairStyle.Shaved: return "삭발";
                case HairStyle.Bob: return $"{c} 단발";
                case HairStyle.Tied: return $"묶은 {c} 머리";
                case HairStyle.Braided: return $"땋은 {c} 머리";
                case HairStyle.Bearded: return $"{c} 머리와 수염";
                default: throw new ArgumentOutOfRangeException(nameof(style), style, null);
            }
        }

        private static string Text(HairColor color)
        {
            switch (color)
            {
                case HairColor.Brown: return "갈색";
                case HairColor.Blonde: return "금발";
                case HairColor.Black: return "검은";
                case HairColor.Red: return "붉은";
                case HairColor.Silver: return "은색";
                default: throw new ArgumentOutOfRangeException(nameof(color), color, null);
            }
        }

        private static string Text(EyeColor color)
        {
            switch (color)
            {
                case EyeColor.Gray: return "회색";
                case EyeColor.Green: return "녹색";
                case EyeColor.Brown: return "갈색";
                case EyeColor.Blue: return "청색";
                case EyeColor.Red: return "붉은색";
                default: throw new ArgumentOutOfRangeException(nameof(color), color, null);
            }
        }

        private static string Text(BodyBuild build)
        {
            switch (build)
            {
                case BodyBuild.Slim: return "마름";
                case BodyBuild.Average: return "보통";
                case BodyBuild.Sturdy: return "건장함";
                case BodyBuild.Large: return "거구";
                default: throw new ArgumentOutOfRangeException(nameof(build), build, null);
            }
        }

        private static string Text(DistinctMark mark)
        {
            switch (mark)
            {
                case DistinctMark.None: return "없음";
                case DistinctMark.LeftCheekScar: return "왼뺨의 흉터";
                case DistinctMark.FaceTattoo: return "오른눈 아래 문신";
                case DistinctMark.CrookedNose: return "휘어진 코";
                case DistinctMark.Freckles: return "주근깨";
                case DistinctMark.Earring: return "왼쪽 귀걸이";
                case DistinctMark.NeckScar: return "목의 흉터";
                case DistinctMark.EyePatch: return "오른쪽 눈의 안대";
                default: throw new ArgumentOutOfRangeException(nameof(mark), mark, null);
            }
        }
    }
}
