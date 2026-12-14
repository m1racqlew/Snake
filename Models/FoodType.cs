namespace SnakeEvolution.Models;

public enum FoodType { Apple, Banana, Grapes, Poison }

public sealed record Food(Position Position, FoodType Type)
{
    public int Points => Type switch
    {
        FoodType.Apple => 10,
        FoodType.Banana => 25,
        FoodType.Grapes => 20,
        FoodType.Poison => 5,
        _ => 10
    };

    public string Label => Type switch
    {
        FoodType.Apple => "Яблоко",
        FoodType.Banana => "Банан",
        FoodType.Grapes => "Виноград",
        FoodType.Poison => "Ядовитая ягода",
        _ => "Еда"
    };
}
