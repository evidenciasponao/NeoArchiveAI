Console.Write("Enter password to hash: ");
var password = ReadPassword();

if (string.IsNullOrEmpty(password))
{
    Console.Error.WriteLine("A non-empty password is required.");
    return 1;
}

var hash = BCrypt.Net.BCrypt.HashPassword(password);
Console.WriteLine(hash);
return 0;

static string? ReadPassword()
{
    if (Console.IsInputRedirected)
    {
        return Console.ReadLine();
    }

    var characters = new List<char>();
    while (true)
    {
        var key = Console.ReadKey(intercept: true);
        if (key.Key == ConsoleKey.Enter)
        {
            Console.WriteLine();
            return new string(characters.ToArray());
        }

        if (key.Key == ConsoleKey.Backspace)
        {
            if (characters.Count > 0)
            {
                characters.RemoveAt(characters.Count - 1);
            }

            continue;
        }

        if (!char.IsControl(key.KeyChar))
        {
            characters.Add(key.KeyChar);
        }
    }
}
