using System.Text;
using Lab5Dubrovin.ConsoleUi;
using Lab5Dubrovin.Levels;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;

var generator = new LevelGenerator();
var menu = new ConsoleMenu(generator, Console.In, Console.Out);
menu.Run();
