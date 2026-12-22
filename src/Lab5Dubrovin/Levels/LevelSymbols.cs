namespace Lab5Dubrovin.Levels;

/// <summary>
/// Символы, из которых состоит матрица уровня.
/// </summary>
public static class LevelSymbols
{
    public const char Empty = '.';
    public const char Wall = '#';
    public const char Player = '@';
    public const char Box = '$';

    public static bool IsValid(char symbol) =>
        symbol is Empty or Wall or Player or Box;
}
