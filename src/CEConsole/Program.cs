using System.Text;
using CEConsole;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;

using var session = new AppContextInitializer();
try
{
    new Menu(session.Repository).Run();
}
catch (EndOfStreamException)
{
    Console.WriteLine();
    ViewUtils.PrintMessage("Поток ввода завершён.");
}
