namespace NotMyCompanion.Data
{
    /// <summary>지원자·용병의 실제 정체. 플레이어에게 직접 공개하지 않는다.</summary>
    public enum TrueIdentity
    {
        Human,
        Doppelganger,
    }

    /// <summary>보유 용병의 현재 소속. M1에서는 항상 Camp.</summary>
    public enum AdventurerLocation
    {
        Camp,
        Party,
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
