namespace SnakeEvolution.Models;

public enum ModifierType { SpeedUp, SlowDown, Ghost, Shield, Growth, Shrink, Magnet }

public sealed record Modifier(Position Position, ModifierType Type)
{
    public string Label => Type switch
    {
        ModifierType.SpeedUp => "Ускорение",
        ModifierType.SlowDown => "Замедление",
        ModifierType.Ghost => "Призрак",
        ModifierType.Shield => "Щит",
        ModifierType.Growth => "Рост",
        ModifierType.Shrink => "Укорочение",
        ModifierType.Magnet => "Магнит",
        _ => "Модификатор"
    };

    public bool IsPositive => Type is ModifierType.SlowDown or ModifierType.Shield or ModifierType.Shrink or ModifierType.Ghost or ModifierType.Magnet;

    public string Description => Type switch
    {
        ModifierType.SpeedUp => "НЕГАТИВНЫЙ · Ускорение: скорость змеи повышается на 45% на 45 ходов.",
        ModifierType.SlowDown => "ПОЛЕЗНЫЙ · Замедление: скорость змеи снижается на 30% на 45 ходов.",
        ModifierType.Ghost => "ПОЛЕЗНЫЙ · Призрак: можно проходить сквозь препятствия и собственное тело 45 ходов. Границы поля остаются опасными.",
        ModifierType.Shield => "ПОЛЕЗНЫЙ · Щит: один раз спасает от столкновения. После срабатывания нужно повернуть.",
        ModifierType.Growth => "НЕГАТИВНЫЙ · Рост: змея сразу становится длиннее на 4 сегмента.",
        ModifierType.Shrink => "ПОЛЕЗНЫЙ · Укорочение: змея становится короче на 3 сегмента.",
        ModifierType.Magnet => "ПОЛЕЗНЫЙ · Магнит: даёт дополнительное очко, когда еда находится рядом, 45 ходов.",
        _ => "Модификатор"
    };
}
