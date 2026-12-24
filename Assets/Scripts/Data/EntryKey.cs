using System;

namespace NotMyCompanion.Data
{
    /// <summary>서류에서 짚을 수 있는 항목 하나. 신원 항목이거나 생김새 항목이다.</summary>
    public readonly struct EntryKey : IEquatable<EntryKey>
    {
        private readonly DocumentField _document;
        private readonly AppearanceField _appearance;

        public bool IsAppearance { get; }

        public EntryKey(DocumentField field)
        {
            IsAppearance = false;
            _document = field;
            _appearance = default;
        }

        public EntryKey(AppearanceField field)
        {
            IsAppearance = true;
            _document = default;
            _appearance = field;
        }

        public DocumentField Document => IsAppearance ? throw new InvalidOperationException("생김새 항목입니다.") : _document;
        public AppearanceField Appearance => IsAppearance ? _appearance : throw new InvalidOperationException("신원 항목입니다.");

        /// <summary>서류 글의 링크 ID. 신원과 생김새 항목의 이름은 서로 겹치지 않는다.</summary>
        public string Id => IsAppearance ? _appearance.ToString() : _document.ToString();

        public string Label => IsAppearance ? AppearanceInfo.Label(_appearance) : IdentityInfo.Label(_document);

        public static bool TryParse(string id, out EntryKey key)
        {
            if (Enum.TryParse<DocumentField>(id, out var document))
            {
                key = new EntryKey(document);
                return true;
            }

            var found = Enum.TryParse<AppearanceField>(id, out var appearance);
            key = found ? new EntryKey(appearance) : default;
            return found;
        }

        public bool Equals(EntryKey other)
            => IsAppearance == other.IsAppearance && _document == other._document && _appearance == other._appearance;

        public override bool Equals(object obj) => obj is EntryKey other && Equals(other);

        public override int GetHashCode() => Id.GetHashCode();
    }
}
