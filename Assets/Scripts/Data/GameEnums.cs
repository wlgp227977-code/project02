namespace NotMyCompanion.Data
{
    /// <summary>지원자·용병의 실제 정체. 플레이어에게 직접 공개하지 않는다.</summary>
    public enum TrueIdentity
    {
        Human,
        Doppelganger,
    }

    /// <summary>보유 용병의 현재 소속. 파티에 편성되면 Party, 아니면 Camp.</summary>
    public enum AdventurerLocation
    {
        Camp,
        Party,
    }

    /// <summary>용병의 몸 상태. 사망한 용병은 보유 목록에서 빠진다 (기획서 4.3).</summary>
    public enum AdventurerCondition
    {
        Healthy,
        Injured,
        Dead,
    }

    /// <summary>직업에 따른 용병 분류 (기획서 2.3).</summary>
    public enum MercenaryRole
    {
        /// <summary>직업 목록에 없는 직업.</summary>
        Unknown,
        Tank,
        MeleeDealer,
        SubDealer,
        Healer,
    }

    /// <summary>도플갱어의 잠입 상태.</summary>
    public enum InfiltrationState
    {
        None,
        Infiltrating,
    }

    /// <summary>서류에서 대조하는 신원 항목.</summary>
    public enum DocumentField
    {
        Name,
        Job,
        Affiliation,
        Origin,
    }

    /// <summary>생김새에서 대조하는 신체 특징 항목.</summary>
    public enum AppearanceField
    {
        Hair,
        Eyes,
        Build,
        Mark,
    }

    /// <summary>플레이어가 조사할 수 있는 자료.</summary>
    public enum InspectionTarget
    {
        Appearance,
        IdCard,
        Documents,
        Roster,
    }

    /// <summary>고용·거절 결정의 결과.</summary>
    public enum RecruitmentOutcome
    {
        Hired,
        RejectedLeft,
        DoppelgangerExecuted,
    }
}
