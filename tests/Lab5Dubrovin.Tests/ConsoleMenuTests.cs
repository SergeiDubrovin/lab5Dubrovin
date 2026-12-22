using System.Globalization;
using System.Text.RegularExpressions;
using Lab5Dubrovin.ConsoleUi;
using Lab5Dubrovin.Levels;

namespace Lab5Dubrovin.Tests;

public sealed class ConsoleMenuTests
{
    private static readonly string[] ExpectedMenuItems =
    [
        "1. Добавить уровень",
        "2. Удалить уровень",
        "3. Изменить уровень",
        "4. Выйти из игры"
    ];

    private static string RunMenu(LevelGenerator generator, params string[] inputLines)
    {
        using var input = new StringReader(
            string.Join(Environment.NewLine, inputLines) + Environment.NewLine);
        using var output = new StringWriter();
        var menu = new ConsoleMenu(generator, input, output);

        menu.Run();

        return output.ToString();
    }

    private static int CountMainMenu(string output) =>
        Regex.Matches(output, Regex.Escape(ExpectedMenuItems[0])).Count;

    [Fact]
    public void Run_WhenExitSelected_ShowsExactlyFourRequiredItemsAndTerminates()
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);

        var output = RunMenu(generator, "4");

        var numberedLines = output
            .Split(["\r\n", "\r", "\n"], StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim())
            .Where(line => Regex.IsMatch(line, @"^\d+\.\s+"))
            .ToArray();
        Assert.Equal(ExpectedMenuItems, numberedLines);
        Assert.Equal(1, CountMainMenu(output));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("5")]
    [InlineData("abc")]
    public void Run_WhenMenuChoiceIsInvalid_ShowsErrorAndReturnsToMenu(string invalidChoice)
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);

        var output = RunMenu(generator, invalidChoice, "4");

        Assert.Equal(2, CountMainMenu(output));
        Assert.Contains("ошибк", output.ToLowerInvariant());
    }

    [Fact]
    public void Run_AddCommand_CreatesLevelFromEnteredNameHeightAndWidth()
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);

        var output = RunMenu(generator, "1", "Лес", "5", "6", "4");

        var path = workspace.LevelPath("Лес");
        Assert.True(File.Exists(path));
        var rows = File.ReadAllLines(path);
        LevelAssertions.MatchesSpecification(rows, expectedHeight: 5, expectedWidth: 6);
        var cells = string.Concat(rows);
        Assert.Equal(1, cells.Count(symbol => symbol == LevelAssertions.Player));
        Assert.DoesNotContain(LevelAssertions.Box, cells);
        Assert.DoesNotContain(LevelAssertions.Wall, cells);
        Assert.True(CountMainMenu(output) >= 2);
        Assert.Contains("Лес", output);
    }

    [Fact]
    public void Run_AddAndEditCommands_AllowUserToPlaceWallsAndBoxesOnGeneratedEmptyMap()
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);

        RunMenu(
            generator,
            "1", "Поляна", "4", "5",
            "3", "Поляна", "3", "2", "#",
            "3", "Поляна", "2", "2", "$",
            "4");

        var actual = File.ReadAllLines(workspace.LevelPath("Поляна"));
        Assert.Equal(
            new[]
            {
                "@....",
                ".$#..",
                ".....",
                "....."
            },
            actual);
        LevelAssertions.MatchesSpecification(actual, expectedHeight: 4, expectedWidth: 5);
    }

    [Fact]
    public void Run_AddCommand_WhenGeneratorRejectsDimensions_ShowsErrorAndReturnsToMenu()
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);

        var output = RunMenu(generator, "1", "Маленький", "1", "1", "4");

        Assert.False(File.Exists(workspace.LevelPath("Маленький")));
        Assert.True(CountMainMenu(output) >= 2);
        Assert.Contains("ошибк", output.ToLowerInvariant());
    }

    [Fact]
    public void Run_DeleteCommand_RemovesSelectedLevelAndKeepsOtherLevels()
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);
        generator.CreateLevel("Первый", 4, 4);
        generator.CreateLevel("Второй", 4, 4);
        var secondBytes = File.ReadAllBytes(workspace.LevelPath("Второй"));

        var output = RunMenu(generator, "2", "Первый", "4");

        Assert.False(File.Exists(workspace.LevelPath("Первый")));
        Assert.Equal(secondBytes, File.ReadAllBytes(workspace.LevelPath("Второй")));
        Assert.Contains("Второй", output);
        Assert.True(CountMainMenu(output) >= 2);
    }

    [Theory]
    [InlineData("2")]
    [InlineData("3")]
    public void Run_DeleteOrEditWithoutLevels_ShowsMessageAndReturnsToMenu(string command)
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);

        var output = RunMenu(generator, command, "4");

        Assert.True(CountMainMenu(output) >= 2);
        Assert.Matches(@"(?i)нет.*уровн", output);
    }

    [Theory]
    [InlineData(5, 2, '#', "#@$$##")]
    [InlineData(3, 2, '.', "#@.$.#")]
    [InlineData(3, 2, '#', "#@#$.#")]
    public void Run_EditCommand_ChangesSelectedCellForAddDeleteOrReplace(
        int x,
        int y,
        char symbol,
        string expectedRow)
    {
        using var workspace = new TempWorkspace();
        var original = new[]
        {
            "######",
            "#@$$.#",
            "#....#",
            "######"
        };
        workspace.WriteLevel("Комната", original);
        var generator = new LevelGenerator(workspace.RootPath);

        var output = RunMenu(
            generator,
            "3",
            "Комната",
            x.ToString(CultureInfo.InvariantCulture),
            y.ToString(CultureInfo.InvariantCulture),
            symbol.ToString(),
            "4");

        var actual = File.ReadAllLines(workspace.LevelPath("Комната"));
        Assert.Equal(original.Length, actual.Length);
        for (var row = 0; row < original.Length; row++)
        {
            Assert.Equal(row == y - 1 ? expectedRow : original[row], actual[row]);
        }

        LevelAssertions.MatchesSpecification(actual, expectedHeight: 4, expectedWidth: 6);
        Assert.Contains(original[1], output);
        Assert.True(CountMainMenu(output) >= 2);
    }

    [Fact]
    public void Run_EditCommand_WhenEditIsInvalid_ShowsErrorPreservesLevelAndReturnsToMenu()
    {
        using var workspace = new TempWorkspace();
        var original = new[]
        {
            "######",
            "#@$$.#",
            "#....#",
            "######"
        };
        workspace.WriteLevel("Комната", original);
        var generator = new LevelGenerator(workspace.RootPath);

        var output = RunMenu(generator, "3", "Комната", "99", "2", "#", "4");

        Assert.Equal(original, File.ReadAllLines(workspace.LevelPath("Комната")));
        Assert.Contains("ошибк", output.ToLowerInvariant());
        Assert.True(CountMainMenu(output) >= 2);
    }
}
