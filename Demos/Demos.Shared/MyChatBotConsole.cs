namespace Demos.Shared;

/// <summary>Tiny console helpers so the demo code itself stays about the AI part.</summary>
public static class MyChatBotConsole
{
    public static void Header(string title, string whatsNew)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        WriteLine(ConsoleColor.Cyan, $"=== {title} ===");
        WriteLine(ConsoleColor.DarkGray, whatsNew);
        WriteLine(ConsoleColor.DarkGray, $"Model: {AiConfig.ChatModel} @ {AiConfig.Endpoint}");
        Console.WriteLine();
    }

    /// <summary>Prompts the user. Returns null on an empty line, "exit" or Ctrl+D, which ends the chat.</summary>
    public static string? Ask(string label = "You")
    {
        Write(ConsoleColor.Green, $"{label}> ");
        var input = Console.ReadLine();
        return string.IsNullOrWhiteSpace(input) || input.Trim().Equals("exit", StringComparison.OrdinalIgnoreCase)
            ? null
            : input;
    }

    public static void User(string text) => WriteLine(ConsoleColor.Green, $"You> {text}");

    public static void Assistant(string text) => WriteLine(ConsoleColor.Yellow, $"AI> {text}");

    public static void AssistantPrefix() => Write(ConsoleColor.Yellow, "AI> ");

    public static void Info(string text) => WriteLine(ConsoleColor.DarkGray, text);

    public static void Section(string text)
    {
        Console.WriteLine();
        WriteLine(ConsoleColor.Magenta, $"--- {text} ---");
    }

    public static void Write(ConsoleColor color, string text)
    {
        var previous = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.Write(text);
        Console.ForegroundColor = previous;
    }

    public static void WriteLine(ConsoleColor color, string text) => Write(color, text + Environment.NewLine);
}
