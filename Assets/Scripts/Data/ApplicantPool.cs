using System.Collections.Generic;
using UnityEngine;

namespace NotMyCompanion.Data
{
    /// <summary>
    /// M1용 고정 지원자 세트. 지원자는 목록 순서대로 등장한다.
    /// (랜덤 생성 방식은 기획 미정)
    /// </summary>
    [CreateAssetMenu(fileName = "ApplicantPool", menuName = "Not my Companion/Applicant Pool")]
    public class ApplicantPool : ScriptableObject
    {
        public List<ApplicantDefinition> applicants = new List<ApplicantDefinition>();
    }
}
