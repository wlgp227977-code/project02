using System;
using System.Collections.Generic;
using NotMyCompanion.Data;
using UnityEngine;

namespace NotMyCompanion.Adventurers
{
    /// <summary>보유 용병 목록을 관리한다.</summary>
    public class AdventurerManager : MonoBehaviour
    {
        private readonly List<AdventurerData> _adventurers = new List<AdventurerData>();

        public IReadOnlyList<AdventurerData> Adventurers => _adventurers;

        public event Action Changed;

        public void Add(AdventurerData adventurer)
        {
            if (adventurer == null) throw new ArgumentNullException(nameof(adventurer));
            _adventurers.Add(adventurer);
            Changed?.Invoke();
        }

        public void ReplaceAll(IEnumerable<AdventurerData> adventurers)
        {
            _adventurers.Clear();
            if (adventurers != null)
                _adventurers.AddRange(adventurers);
            Changed?.Invoke();
        }
    }
}
