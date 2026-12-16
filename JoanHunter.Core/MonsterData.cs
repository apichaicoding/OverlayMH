
namespace JoanHunter.Core
{
    public sealed record MonsterData(
        string MonsterName,
        float CurrentHp,
        float MaxHp
    )
    {
        public double HpPercentage =>
            MaxHp > 0
                ? (double)CurrentHp / MaxHp * 100.0
                : 0;
    }
}
