using System;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Core;

namespace NotMyCompanion.Dungeon
{
    /// <summary>탐험 한 번의 인벤토리: 가져간 보급품과 얻은 골드. 저장하지 않으며, 남은 보급품은 탐험이 끝나면 사라진다.</summary>
    public sealed class SupplyBag
    {
        private readonly int[] _counts;

        /// <summary>
        /// 탐험하면서 줍거나 적을 쓰러뜨려 얻은 골드. 전투를 치르고 살아 돌아와야 캠프로 가져간다.
        /// 그러지 않으면 들어갔다 나오기만 되풀이해 골드를 모을 수 있다.
        /// </summary>
        public int Gold { get; private set; }

        /// <summary>개수나 골드가 바뀌었다.</summary>
        public event Action Changed;

        /// <summary>빈 가방.</summary>
        public SupplyBag() : this(new int[SupplyCatalog.All.Count])
        {
        }

        /// <param name="counts">종류마다 담을 개수. SupplyKind의 번호 순서다.</param>
        public SupplyBag(IReadOnlyList<int> counts) => _counts = counts.ToArray();

        public int Count(SupplyKind kind) => _counts[(int)kind];

        public void AddGold(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (amount == 0) return;
            Gold += amount;
            Changed?.Invoke();
        }

        /// <summary>하나를 쓴다. 남은 것이 없으면 false.</summary>
        public bool Spend(SupplyKind kind)
        {
            if (Count(kind) <= 0) return false;
            _counts[(int)kind]--;
            Changed?.Invoke();
            return true;
        }
    }
}
