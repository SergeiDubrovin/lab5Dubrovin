using System.Text;
using Lab5Dubrovin.Levels;

namespace Lab5Dubrovin.Tests;

public sealed class LevelGeneratorTests
{
    private static string[] BaselineLevel() =>
    [
        "######",
        "#@$$.#",
        "#....#",
        "######"
    ];

    private static void AssertEmptyLevelWithOnlyPlayer(string[] rows, int height, int width)
    {
        LevelAssertions.MatchesSpecification(rows, height, width);

        var cells = string.Concat(rows);
        Assert.Equal(1, cells.Count(symbol => symbol == LevelAssertions.Player));
        Assert.Equal(height * width - 1, cells.Count(symbol => symbol == LevelAssertions.Empty));
        Assert.DoesNotContain(LevelAssertions.Box, cells);
        Assert.DoesNotContain(LevelAssertions.Wall, cells);
    }

    [Fact]
    public void CreateLevel_WithValidArguments_CreatesTxtMatrixWithOnlyPlayer()
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);

        var returnedPath = generator.CreateLevel("Лес", height: 5, width: 7);

        var expectedPath = Path.GetFullPath(workspace.LevelPath("Лес"));
        Assert.Equal(expectedPath, Path.GetFullPath(returnedPath));
        Assert.True(File.Exists(expectedPath));
        Assert.Equal(workspace.LevelsDirectory, Path.GetDirectoryName(expectedPath));

        var rows = File.ReadAllLines(expectedPath, Encoding.UTF8);
        AssertEmptyLevelWithOnlyPlayer(rows, height: 5, width: 7);
    }

    [Theory]
    [InlineData(2, 2)]
    [InlineData(3, 4)]
    [InlineData(8, 3)]
    public void CreateLevel_WithVariousValidDimensions_CreatesEmptyMatrixWithOnlyPlayer(int height, int width)
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);

        var path = generator.CreateLevel("Поле", height, width);

        var rows = File.ReadAllLines(path, Encoding.UTF8);
        AssertEmptyLevelWithOnlyPlayer(rows, height, width);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("..")]
    [InlineData("../escape")]
    [InlineData("folder/level")]
    [InlineData(@"folder\level")]
    public void CreateLevel_WithInvalidName_ThrowsAndDoesNotCreateFiles(string invalidName)
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);

        Assert.Throws<LevelValidationException>(() => generator.CreateLevel(invalidName, 4, 4));

        Assert.Empty(Directory.GetFiles(workspace.RootPath, "*", SearchOption.AllDirectories));
    }

    [Theory]
    [InlineData(0, 4)]
    [InlineData(4, 0)]
    [InlineData(-2, 4)]
    [InlineData(4, -2)]
    [InlineData(1, 4)]
    [InlineData(4, 1)]
    public void CreateLevel_WithDimensionsBelowMinimum_ThrowsAndDoesNotCreateFiles(int height, int width)
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);

        Assert.Throws<LevelValidationException>(() => generator.CreateLevel("Поле", height, width));

        Assert.Empty(Directory.GetFiles(workspace.RootPath, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public void CreateLevel_WhenLevelAlreadyExists_ThrowsAndPreservesOriginalFile()
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);
        var path = generator.CreateLevel("Зал", 4, 4);
        var originalBytes = File.ReadAllBytes(path);

        Assert.Throws<LevelAlreadyExistsException>(() => generator.CreateLevel("Зал", 6, 6));

        Assert.Equal(originalBytes, File.ReadAllBytes(path));
    }

    [Fact]
    public void GetLevelNames_ReturnsOnlyTxtFilesInStorage()
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);
        generator.CreateLevel("Зима", 4, 4);
        generator.CreateLevel("Весна", 4, 4);
        File.WriteAllText(Path.Combine(workspace.LevelsDirectory, "notes.md"), "не уровень");
        Directory.CreateDirectory(Path.Combine(workspace.LevelsDirectory, "archive.txt"));

        var names = generator.GetLevelNames();

        Assert.Equal(2, names.Count);
        Assert.Contains("Зима", names);
        Assert.Contains("Весна", names);
    }

    [Fact]
    public void GetLevelNames_WhenStorageDoesNotExist_ReturnsEmptyList()
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);

        Assert.Empty(generator.GetLevelNames());
    }

    [Fact]
    public void DeleteLevel_RemovesOnlySelectedLevel()
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);
        generator.CreateLevel("Первый", 4, 4);
        generator.CreateLevel("Второй", 4, 4);
        var secondBytes = File.ReadAllBytes(workspace.LevelPath("Второй"));

        generator.DeleteLevel("Первый");

        Assert.False(File.Exists(workspace.LevelPath("Первый")));
        Assert.Equal(secondBytes, File.ReadAllBytes(workspace.LevelPath("Второй")));
        Assert.Equal(["Второй"], generator.GetLevelNames());
    }

    [Fact]
    public void DeleteLevel_WhenLevelDoesNotExist_ThrowsLevelNotFoundException()
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);

        Assert.Throws<LevelNotFoundException>(() => generator.DeleteLevel("Отсутствующий"));
    }

    [Fact]
    public void DeleteLevel_WithPathTraversalInName_ThrowsAndKeepsOutsideFile()
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);
        var outsidePath = Path.Combine(workspace.RootPath, "outside.txt");
        File.WriteAllText(outsidePath, "не удалять");

        Assert.Throws<LevelValidationException>(() => generator.DeleteLevel("../outside"));

        Assert.Equal("не удалять", File.ReadAllText(outsidePath));
    }

    [Fact]
    public void LoadLevel_ReturnsMatrixEqualToTxtFile()
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);
        var path = generator.CreateLevel("Пещера", 5, 6);
        var expected = File.ReadAllLines(path, Encoding.UTF8);

        var actual = generator.LoadLevel("Пещера");

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void LoadLevel_WhenLevelDoesNotExist_ThrowsLevelNotFoundException()
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);

        Assert.Throws<LevelNotFoundException>(() => generator.LoadLevel("Отсутствующий"));
    }

    [Theory]
    [InlineData(5, 2, '#', "#@$$##")]
    [InlineData(5, 3, '$', "#...$#")]
    [InlineData(3, 2, '.', "#@.$.#")]
    [InlineData(3, 2, '#', "#@#$.#")]
    [InlineData(4, 1, '.', "###.##")]
    public void SetCell_UpdatesCoordinatesUsingOneBasedXAndYAndSavesFile(
        int x,
        int y,
        char symbol,
        string expectedRow)
    {
        using var workspace = new TempWorkspace();
        var original = BaselineLevel();
        workspace.WriteLevel("Комната", original);
        var generator = new LevelGenerator(workspace.RootPath);

        generator.SetCell("Комната", x, y, symbol);

        var actual = File.ReadAllLines(workspace.LevelPath("Комната"), Encoding.UTF8);
        Assert.Equal(original.Length, actual.Length);
        for (var row = 0; row < original.Length; row++)
        {
            Assert.Equal(row == y - 1 ? expectedRow : original[row], actual[row]);
        }

        LevelAssertions.MatchesSpecification(actual, expectedHeight: 4, expectedWidth: 6);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(7, 1)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    [InlineData(1, 5)]
    public void SetCell_WithOutOfBoundsCoordinates_ThrowsAndDoesNotModifyFile(int x, int y)
    {
        using var workspace = new TempWorkspace();
        var original = BaselineLevel();
        workspace.WriteLevel("Комната", original);
        var generator = new LevelGenerator(workspace.RootPath);

        Assert.Throws<LevelValidationException>(() => generator.SetCell("Комната", x, y, '#'));

        Assert.Equal(original, File.ReadAllLines(workspace.LevelPath("Комната")));
    }

    [Theory]
    [InlineData(' ')]
    [InlineData('X')]
    [InlineData('0')]
    [InlineData('\t')]
    public void SetCell_WithUnknownSymbol_ThrowsAndDoesNotModifyFile(char invalidSymbol)
    {
        using var workspace = new TempWorkspace();
        var original = BaselineLevel();
        workspace.WriteLevel("Комната", original);
        var generator = new LevelGenerator(workspace.RootPath);

        Assert.Throws<LevelValidationException>(
            () => generator.SetCell("Комната", 5, 2, invalidSymbol));

        Assert.Equal(original, File.ReadAllLines(workspace.LevelPath("Комната")));
    }

    [Theory]
    [InlineData('.')]
    [InlineData('$')]
    public void SetCell_WhenEditWouldRemoveLastPlayer_ThrowsAndPreservesFile(char replacement)
    {
        using var workspace = new TempWorkspace();
        var original = new[] { "#####", "#@$.#", "#####" };
        workspace.WriteLevel("Комната", original);
        var generator = new LevelGenerator(workspace.RootPath);

        Assert.Throws<LevelValidationException>(
            () => generator.SetCell("Комната", x: 2, y: 2, replacement));

        Assert.Equal(original, File.ReadAllLines(workspace.LevelPath("Комната")));
    }

    [Theory]
    [InlineData('.', "#@..#")]
    [InlineData('#', "#@#.#")]
    public void SetCell_WhenEditLeavesNoBoxes_AllowsLevelWithoutBoxes(
        char replacement,
        string expectedRow)
    {
        using var workspace = new TempWorkspace();
        var original = new[] { "#####", "#@$.#", "#####" };
        workspace.WriteLevel("Комната", original);
        var generator = new LevelGenerator(workspace.RootPath);

        generator.SetCell("Комната", x: 3, y: 2, replacement);

        var actual = File.ReadAllLines(workspace.LevelPath("Комната"));
        Assert.Equal(new[] { "#####", expectedRow, "#####" }, actual);
        LevelAssertions.MatchesSpecification(actual, expectedHeight: 3, expectedWidth: 5);
        Assert.DoesNotContain(LevelAssertions.Box, string.Concat(actual));
    }

    [Theory]
    [InlineData('.', "@$...")]
    [InlineData('$', "@$$..")]
    public void SetCell_WhenEditLeavesNoWalls_AllowsLevelWithoutWalls(
        char replacement,
        string expectedFirstRow)
    {
        using var workspace = new TempWorkspace();
        var original = new[] { "@$#..", ".....", "....." };
        workspace.WriteLevel("Комната", original);
        var generator = new LevelGenerator(workspace.RootPath);

        generator.SetCell("Комната", x: 3, y: 1, replacement);

        var actual = File.ReadAllLines(workspace.LevelPath("Комната"));
        Assert.Equal(new[] { expectedFirstRow, ".....", "....." }, actual);
        LevelAssertions.MatchesSpecification(actual, expectedHeight: 3, expectedWidth: 5);
        Assert.DoesNotContain(LevelAssertions.Wall, string.Concat(actual));
    }

    [Fact]
    public void SetCell_WhenLevelDoesNotExist_ThrowsLevelNotFoundException()
    {
        using var workspace = new TempWorkspace();
        var generator = new LevelGenerator(workspace.RootPath);

        Assert.Throws<LevelNotFoundException>(
            () => generator.SetCell("Отсутствующий", x: 1, y: 1, symbol: '#'));
    }
}
