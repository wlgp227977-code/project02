using System;

namespace NotMyCompanion.Data
{
    /// <summary>이름·직업·소속·출신지로 이루어진 신원 정보.</summary>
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

        public IdentityInfo Clone()
        {
            return new IdentityInfo(name, job, affiliation, origin);
        }

        public static string Label(DocumentField field)
        {
            switch (field)
            {
                case DocumentField.Name: return "Name";
                case DocumentField.Job: return "Job";
                case DocumentField.Affiliation: return "Company";
                case DocumentField.Origin: return "Origin";
                default: throw new ArgumentOutOfRangeException(nameof(field), field, null);
            }
        }
    }
}
