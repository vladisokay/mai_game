namespace MaiGame
{
    public interface IHealthProvider
    {
        float CurrentHealth { get; }
        float MaxHealth { get; }
        bool IsDead { get; }
    }
}

