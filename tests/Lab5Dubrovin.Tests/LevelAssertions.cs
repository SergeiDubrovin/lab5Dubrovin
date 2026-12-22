using Xunit;

namespace Lab5Dubrovin.Tests;

/// <summary>
/// Базовые проверки матрицы уровня: размеры, допустимые символы и наличие игрока.
/// Ящики и стены необязательны — их размещает пользователь.
/// </summary>
internal static class LevelAssertions
{
    public const char Empty = '.';
    public const char Wall = '#';
    public const char Player = '@';
    public const char Box = '$';

    private static readonly char[] AllowedSymbols = [Empty, Wall, Player, Box];

    public static void MatchesSpecification(string[] rows, int expectedHeight, int expectedWidth)
    {
        Assert.Equal(expectedHeight, rows.Length);
        Assert.All(rows, row => Assert.Equal(expectedWidth, row.Length));

        var cells = string.Concat(rows);

        Assert.All(cells, symbol => Assert.Contains(symbol, AllowedSymbols));
        Assert.Contains(Player, cells);
    }
}
