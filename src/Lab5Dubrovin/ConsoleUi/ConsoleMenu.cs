using System.Globalization;
using Lab5Dubrovin.Levels;

namespace Lab5Dubrovin.ConsoleUi;

/// <summary>
/// Консольное меню управления хранилищем уровней.
/// </summary>
public sealed class ConsoleMenu
{
    private const string NoLevelsMessage = "Нет доступных уровней.";

    private static readonly string[] MainMenuItems =
    [
        "Добавить уровень",
        "Удалить уровень",
        "Изменить уровень",
        "Просмотреть уровень",
        "Выйти из игры"
    ];

    private static readonly string[] CellLegend =
    [
        $"{LevelSymbols.Player} — игрок",
        $"{LevelSymbols.Box} — ящик",
        $"{LevelSymbols.Wall} — стена",
        $"{LevelSymbols.Empty} — пустая клетка"
    ];

    private readonly LevelGenerator _generator;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public ConsoleMenu(LevelGenerator generator, TextReader input, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(generator);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);

        _generator = generator;
        _input = input;
        _output = output;
    }

    public void Run()
    {
        while (true)
        {
            ShowMainMenu();
            var input = _input.ReadLine();
            if (input is null)
            {
                return;
            }

            try
            {
                switch (input.Trim())
                {
                    case "1":
                        AddLevel();
                        break;
                    case "2":
                        DeleteLevel();
                        break;
                    case "3":
                        EditLevel();
                        break;
                    case "4":
                        ViewLevel();
                        break;
                    case "5":
                        _output.WriteLine("Выход из игры.");
                        return;
                    default:
                        WriteError("выберите пункт меню от 1 до 5.");
                        break;
                }
            }
            catch (LevelException ex)
            {
                WriteError(ex.Message);
            }
        }
    }

    private void ShowMainMenu()
    {
        _output.WriteLine("=== Генератор уровней ===");
        for (var index = 0; index < MainMenuItems.Length; index++)
        {
            _output.WriteLine($"{index + 1}. {MainMenuItems[index]}");
        }
    }

    private void AddLevel()
    {
        var name = ReadTrimmedLine("Введите название уровня: ");
        var height = ReadInt("Введите высоту игрового поля: ");
        var width = ReadInt("Введите ширину игрового поля: ");

        var path = _generator.CreateLevel(name, height, width);
        _output.WriteLine($"Уровень «{name}» создан: {path}");
    }

    private void DeleteLevel()
    {
        if (!ShowLevels())
        {
            return;
        }

        var name = ReadTrimmedLine("Введите название уровня для удаления: ");
        _generator.DeleteLevel(name);
        _output.WriteLine($"Уровень «{name}» удалён.");
    }

    private void EditLevel()
    {
        if (!ShowLevels())
        {
            return;
        }

        var name = ReadTrimmedLine("Введите название уровня для изменения: ");
        var rows = _generator.LoadLevel(name);

        _output.WriteLine("Текущий уровень:");
        foreach (var row in rows)
        {
            _output.WriteLine(row);
        }

        ShowCellLegend();

        var x = ReadInt("Введите координату X (столбец, начиная с 1): ");
        var y = ReadInt("Введите координату Y (строка, начиная с 1): ");

        var width = rows[0].Length;
        var height = rows.Length;
        if (x < 1 || x > width || y < 1 || y > height)
        {
            throw new LevelValidationException(
                $"Координаты ({x}; {y}) находятся за пределами поля {width}×{height}.");
        }

        var currentSymbol = rows[y - 1][x - 1];
        _output.WriteLine(
            $"В клетке ({x}; {y}): {currentSymbol} — {DescribeCell(currentSymbol)}.");

        var symbolText = ReadTrimmedLine("Введите новый объект (#, @, $ или .): ");
        if (symbolText.Length != 1)
        {
            throw new LevelValidationException(
                "Введите ровно один символ объекта: #, @, $ или .");
        }

        _generator.SetCell(name, x, y, symbolText[0]);
        _output.WriteLine("Клетка изменена.");
    }

    private void ShowCellLegend()
    {
        _output.WriteLine();
        _output.WriteLine("Обозначения клеток:");
        foreach (var line in CellLegend)
        {
            _output.WriteLine("  " + line);
        }

        _output.WriteLine();
    }

    private void ViewLevel()
    {
        if (!ShowLevels())
        {
            return;
        }

        var name = ReadTrimmedLine("Введите название уровня для просмотра: ");
        var rows = _generator.LoadLevel(name);

        _output.WriteLine($"Уровень «{name}»:");
        foreach (var row in rows)
        {
            _output.WriteLine(row);
        }
    }

    private static string DescribeCell(char symbol) => symbol switch
    {
        LevelSymbols.Empty => "пустая клетка",
        LevelSymbols.Wall => "стена",
        LevelSymbols.Player => "игрок",
        LevelSymbols.Box => "ящик",
        _ => "неизвестный объект"
    };

    private bool ShowLevels()
    {
        var names = _generator.GetLevelNames();
        if (names.Count == 0)
        {
            _output.WriteLine(NoLevelsMessage);
            return false;
        }

        _output.WriteLine("Доступные уровни: " + string.Join(", ", names));
        return true;
    }

    private string ReadTrimmedLine(string prompt)
    {
        _output.Write(prompt);
        return (_input.ReadLine() ?? string.Empty).Trim();
    }

    private int ReadInt(string prompt)
    {
        var value = ReadTrimmedLine(prompt);
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
        {
            throw new LevelValidationException("Ожидается целое число.");
        }

        return result;
    }

    private void WriteError(string message) =>
        _output.WriteLine("Ошибка: " + message);
}
