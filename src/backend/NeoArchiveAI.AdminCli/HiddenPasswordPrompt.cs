using System.Text;

namespace NeoArchiveAI.AdminCli;

public static class HiddenPasswordPrompt
{
    public static string Read(string prompt) =>
        Read(prompt, Console.Out, () => Console.ReadKey(intercept: true));

    public static string Read(
        string prompt,
        TextWriter output,
        Func<ConsoleKeyInfo> readKey)
    {
        var password = new StringBuilder();
        output.Write(prompt);

        try
        {
            while (true)
            {
                var key = readKey();
                if (key.Key == ConsoleKey.Enter)
                {
                    output.WriteLine();
                    return password.ToString();
                }

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (password.Length > 0)
                    {
                        password.Length--;
                    }

                    continue;
                }

                if (!char.IsControl(key.KeyChar))
                {
                    password.Append(key.KeyChar);
                }
            }
        }
        finally
        {
            password.Clear();
        }
    }
}
