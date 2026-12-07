namespace CEConsole;

internal static class ConsoleInput
{
    public static string? ReadString(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine()?.Trim();
    }

    public static int ReadInt(string prompt)
    {
        while (true)
        {
            if (int.TryParse(ReadRequiredLine(prompt), out var value))
            {
                return value;
            }

            ViewUtils.PrintError("Требуется целое число. Повторите ввод.");
        }
    }

    public static string ReadName(string prompt)
    {
        while (true)
        {
            var value = ReadRequiredLine(prompt);
            if (value.Length != 0)
            {
                return value;
            }

            ViewUtils.PrintError("Поле обязательно. Введите значение.");
        }
    }

    public static bool Confirm(string prompt = "Подтвердить действие?")
    {
        while (true)
        {
            var answer = ReadRequiredLine(prompt + " [да/нет] ").ToLowerInvariant();
            if (answer is "да" or "д" or "yes" or "y")
            {
                return true;
            }

            if (answer is "нет" or "н" or "no" or "n")
            {
                return false;
            }

            ViewUtils.PrintError("Ответьте «да» или «нет».");
        }
    }

    public static void Continue()
    {
        if (!Console.IsInputRedirected)
        {
            Console.WriteLine();
            ReadRequiredLine("Enter — вернуться к меню.");
        }
    }

    private static string ReadRequiredLine(string prompt) =>
        ReadString(prompt) ?? throw new EndOfStreamException();
}
