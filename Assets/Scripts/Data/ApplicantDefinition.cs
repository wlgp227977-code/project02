using System;

namespace NotMyCompanion.Data
{
    /// <summary>신분증이나 명부에 기록된 신원과 생김새.</summary>
    [Serializable]
    public class RecordEntry
    {
        public IdentityInfo identity = new IdentityInfo();
        public AppearanceInfo appearance = new AppearanceInfo();
    }

    /// <summary>
    /// 지원자 한 명의 데이터. 실제 정보(Actual), 플레이어가 보는 정보(생김새·제출 서류),
    /// 대조 기준 자료(신분증·명부)를 분리해서 가진다.
    /// </summary>
    [Serializable]
    public class ApplicantDefinition
    {
        public string id;

        // --- 실제 정보 (Actual Data): UI에 직접 노출하지 않는다 ---
        public TrueIdentity trueIdentity;
        public IdentityInfo actualIdentity = new IdentityInfo();

        // --- 플레이어가 조사로 확인하는 정보 ---
        /// <summary>지원자 본인을 살펴서 보이는 생김새.</summary>
        public AppearanceInfo visibleAppearance = new AppearanceInfo();

        /// <summary>지원자가 제출한 서류에 적힌 신원 (Submitted Data).</summary>
        public IdentityInfo submittedDocuments = new IdentityInfo();

        /// <summary>지원자가 내민 신분증.</summary>
        public RecordEntry idCard = new RecordEntry();

        /// <summary>용병단 명부에서 제출 이름으로 찾은 기록. 없으면 hasRosterRecord=false.</summary>
        public bool hasRosterRecord = true;
        public RecordEntry rosterRecord = new RecordEntry();
    }
}
