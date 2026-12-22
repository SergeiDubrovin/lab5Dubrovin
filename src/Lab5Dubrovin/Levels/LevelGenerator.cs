using System.Text;

namespace Lab5Dubrovin.Levels;

/// <summary>
/// Создаёт уровни, хранит их в каталоге levels и изменяет отдельные клетки.
/// </summary>
public sealed class LevelGenerator
{
    private const int MinimumDimension = 2;

    private static readonly UTF8Encoding Utf8WithoutBom =
        new(encoderShouldEmitUTF8Identifier: false);

    private static readonly HashSet<string> ReservedWindowsNames =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

    public LevelGenerator(string? baseDirectory = null)
    {
        var rootDirectory = baseDirectory ?? Environment.CurrentDirectory;
        LevelsDirectory = Path.Combine(rootDirectory, "levels");
    }

    /// <summary>
    /// Каталог, в котором хранятся txt-файлы уровней.
    /// </summary>
    public string LevelsDirectory { get; }

    public IReadOnlyList<string> GetLevelNames()
    {
        if (!Directory.Exists(LevelsDirectory))
        {
            return Array.Empty<string>();
        }

        return Directory
            .EnumerateFiles(LevelsDirectory, "*", SearchOption.TopDirectoryOnly)
            .Where(path => string.Equals(
                Path.GetExtension(path),
                ".txt",
                StringComparison.OrdinalIgnoreCase))
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => !string.IsNullOrEmpty(name))
            .Select(name => name!)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>
    /// Создаёт пустой уровень с одним игроком и возвращает путь к его txt-файлу.
    /// </summary>
    public string CreateLevel(string name, int height, int width)
    {
        ValidateName(name);
        ValidateDimensions(height, width);

        var path = GetLevelPath(name);
        if (File.Exists(path) || Directory.Exists(path))
        {
            throw new LevelAlreadyExistsException($"Уровень «{name}» уже существует.");
        }

        Directory.CreateDirectory(LevelsDirectory);
        var rows = GeneratePlayerOnlyLayout(height, width);

        try
        {
            using var stream = new FileStream(
                path,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None);
            using var writer = new StreamWriter(stream, Utf8WithoutBom);
            foreach (var row in rows)
            {
                writer.WriteLine(row);
            }
        }
        catch (IOException ex) when (File.Exists(path) || Directory.Exists(path))
        {
            throw new LevelAlreadyExistsException($"Уровень «{name}» уже существует.", ex);
        }

        return path;
    }

    public string[] LoadLevel(string name)
    {
        ValidateName(name);
        var path = GetLevelPath(name);
        if (!File.Exists(path))
        {
            throw new LevelNotFoundException($"Уровень «{name}» не найден.");
        }

        var rows = File.ReadAllLines(path, Encoding.UTF8);
        ValidateLevelMatrix(rows, name);
        return rows;
    }

    public void DeleteLevel(string name)
    {
        ValidateName(name);
        var path = GetLevelPath(name);
        if (!File.Exists(path))
        {
            throw new LevelNotFoundException($"Уровень «{name}» не найден.");
        }

        File.Delete(path);
    }

    /// <summary>
    /// Меняет клетку уровня. Координаты x и y начинаются с единицы.
    /// </summary>
    public void SetCell(string name, int x, int y, char symbol)
    {
        var rows = LoadLevel(name);
        var width = rows[0].Length;
        var height = rows.Length;

        if (x < 1 || x > width || y < 1 || y > height)
        {
            throw new LevelValidationException(
                $"Координаты ({x}; {y}) находятся за пределами поля {width}×{height}.");
        }

        if (!LevelSymbols.IsValid(symbol))
        {
            throw new LevelValidationException(
                $"Недопустимый символ «{symbol}». Используйте #, @, $ или .");
        }

        var row = rows[y - 1].ToCharArray();
        row[x - 1] = symbol;
        rows[y - 1] = new string(row);

        if (!ContainsPlayer(rows))
        {
            throw new LevelValidationException(
                "После изменения в уровне должен остаться игрок.");
        }

        File.WriteAllLines(GetLevelPath(name), rows, Utf8WithoutBom);
    }

    /// <summary>
    /// Создаёт полностью пустое поле и ставит игрока в левый верхний угол.
    /// Ящики и стены автоматически не генерируются — их добавляет пользователь.
    /// </summary>
    private static string[] GeneratePlayerOnlyLayout(int height, int width)
    {
        var cells = CreateEmptyGrid(height, width);
        cells[0][0] = LevelSymbols.Player;
        return ToRows(cells);
    }

    private static char[][] CreateEmptyGrid(int height, int width)
    {
        var cells = new char[height][];
        for (var y = 0; y < height; y++)
        {
            cells[y] = new char[width];
            Array.Fill(cells[y], LevelSymbols.Empty);
        }

        return cells;
    }

    private static string[] ToRows(char[][] cells) =>
        cells.Select(row => new string(row)).ToArray();

    private static bool ContainsPlayer(IEnumerable<string> rows) =>
        string.Concat(rows).Contains(LevelSymbols.Player);

    private static void ValidateDimensions(int height, int width)
    {
        if (height < MinimumDimension || width < MinimumDimension)
        {
            throw new LevelValidationException(
                $"Высота и ширина поля должны быть целыми числами не меньше {MinimumDimension}.");
        }
    }

    private static void ValidateLevelMatrix(string[] rows, string name)
    {
        if (rows.Length < MinimumDimension)
        {
            throw new LevelValidationException(
                $"Файл уровня «{name}» должен содержать не меньше {MinimumDimension} строк.");
        }

        var width = rows[0].Length;
        if (width < MinimumDimension)
        {
            throw new LevelValidationException(
                $"Строка уровня «{name}» должна содержать не меньше {MinimumDimension} клеток.");
        }

        for (var y = 0; y < rows.Length; y++)
        {
            if (rows[y].Length != width)
            {
                throw new LevelValidationException(
                    $"Уровень «{name}» не является прямоугольной матрицей: строка {y + 1} имеет другую ширину.");
            }

            foreach (var symbol in rows[y])
            {
                if (!LevelSymbols.IsValid(symbol))
                {
                    throw new LevelValidationException(
                        $"Уровень «{name}» содержит недопустимый символ «{symbol}».");
                }
            }
        }

        if (!ContainsPlayer(rows))
        {
            throw new LevelValidationException(
                $"В уровне «{name}» должен быть игрок.");
        }
    }

    private static void ValidateName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)
            || name != name.Trim()
            || name is "." or ".."
            || name.Contains('/')
            || name.Contains('\\')
            || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || ReservedWindowsNames.Contains(name.Split('.')[0]))
        {
            throw new LevelValidationException(
                "Название уровня должно быть непустым допустимым именем файла без расширения.");
        }
    }

    private string GetLevelPath(string name) =>
        Path.Combine(LevelsDirectory, name + ".txt");
}
