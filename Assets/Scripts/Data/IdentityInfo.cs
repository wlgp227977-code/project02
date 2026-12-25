using System;
using NotMyCompanion.Core;

namespace NotMyCompanion.Data
{
    /// <summary>이름·직업·소속·출신지로 이루어진 신원 정보. 모두 ID이고, 화면에는 GetText의 글자를 보여 준다.</summary>
    [Serializable]
    public class IdentityInfo
    {
        public string name;
        public string job;
        public string affiliation;
        public string origin;

        public IdentityInfo()
        {
        }

        public IdentityInfo(string name, string job, string affiliation, string origin)
        {
            this.name = name;
            this.job = job;
            this.affiliation = affiliation;
            this.origin = origin;
        }

        public string NameText => IdentityCatalog.PersonName(name);
        public string JobText => IdentityCatalog.JobName(job);
        public string AffiliationText => IdentityCatalog.AffiliationName(affiliation);
        public string OriginText => IdentityCatalog.OriginName(origin);

        /// <summary>화면에 보여 줄 글자.</summary>
        public string GetText(DocumentField field) => ValueText(field, Get(field));

        /// <summary>항목 값(ID)을 화면에 보여 줄 글자로 바꾼다.</summary>
        public static string ValueText(DocumentField field, string value)
        {
            switch (field)
            {
                case DocumentField.Name: return IdentityCatalog.PersonName(value);
                case DocumentField.Job: return IdentityCatalog.JobName(value);
                case DocumentField.Affiliation: return IdentityCatalog.AffiliationName(value);
                case DocumentField.Origin: return IdentityCatalog.OriginName(value);
                default: throw new ArgumentOutOfRangeException(nameof(field), field, null);
            }
        }

        /// <summary>대조용 값(ID).</summary>
        public string Get(DocumentField field)
        {
            switch (field)
            {
                case DocumentField.Name: return name;
                case DocumentField.Job: return job;
                case DocumentField.Affiliation: return affiliation;
                case DocumentField.Origin: return origin;
                default: throw new ArgumentOutOfRangeException(nameof(field), field, null);
            }
        }

        /// <summary>항목 값(ID)을 바꾼다.</summary>
        public void Set(DocumentField field, string value)
        {
            switch (field)
            {
                case DocumentField.Name: name = value; break;
                case DocumentField.Job: job = value; break;
                case DocumentField.Affiliation: affiliation = value; break;
                case DocumentField.Origin: origin = value; break;
                default: throw new ArgumentOutOfRangeException(nameof(field), field, null);
            }
        }

        public IdentityInfo Clone()
        {
            return new IdentityInfo(name, job, affiliation, origin);
        }

        public static string Label(DocumentField field)
        {
            switch (field)
            {
                case DocumentField.Name: return GameText.Get("identity.name");
                case DocumentField.Job: return GameText.Get("identity.job");
                case DocumentField.Affiliation: return GameText.Get("identity.affiliation");
                case DocumentField.Origin: return GameText.Get("identity.origin");
                default: throw new ArgumentOutOfRangeException(nameof(field), field, null);
            }
        }
    }
}
