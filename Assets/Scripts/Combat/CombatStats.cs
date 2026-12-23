namespace NotMyCompanion.Combat
{
    /// <summary>체력을 뺀 전투 능력치. 회피·치명타·방어율의 단위는 %다.</summary>
    public sealed class CombatStats
    {
        public readonly int Speed;
        public readonly int MinAttack;
        public readonly int MaxAttack;
        public readonly int Dodge;
        public readonly int Critical;
        public readonly int Protection;

        public CombatStats(int speed, int minAttack, int maxAttack, int dodge, int critical, int protection)
        {
            Speed = speed;
            MinAttack = minAttack;
            MaxAttack = maxAttack;
            Dodge = dodge;
            Critical = critical;
            Protection = protection;
        }
    }
}
