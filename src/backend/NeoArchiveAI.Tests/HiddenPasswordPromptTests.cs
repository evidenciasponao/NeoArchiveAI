using NeoArchiveAI.AdminCli;

namespace NeoArchiveAI.Tests;

public sealed class HiddenPasswordPromptTests
{
    [Fact]
    public void Reads_password_without_writing_typed_characters()
    {
        var output = new StringWriter();
        var keys = new Queue<ConsoleKeyInfo>([
            Key('S'), Key('t'), Key('r'), Key('o'), Key('n'), Key('g'),
            Key('P'), Key('a'), Key('s'), Key('s'), Key('w'), Key('o'),
            Key('r'), Key('d'), Key('1'), Enter()]);

        var password = HiddenPasswordPrompt.Read("Password: ", output, keys.Dequeue);

        Assert.Equal("StrongPassword1", password);
        Assert.Equal("Password: " + Environment.NewLine, output.ToString());
    }

    [Fact]
    public void Supports_backspace_without_echoing_secret_characters()
    {
        var output = new StringWriter();
        var keys = new Queue<ConsoleKeyInfo>([
            Key('W'), Key('r'), Key('o'), Key('n'), Key('g'),
            new ConsoleKeyInfo('\b', ConsoleKey.Backspace, false, false, false),
            Key('g'), Key('1'), Enter()]);

        var password = HiddenPasswordPrompt.Read("Password: ", output, keys.Dequeue);

        Assert.Equal("Wrong1", password);
        Assert.DoesNotContain("Wrong1", output.ToString());
    }

    private static ConsoleKeyInfo Key(char value) =>
        new(value, (ConsoleKey)char.ToUpperInvariant(value), false, false, false);

    private static ConsoleKeyInfo Enter() =>
        new('\r', ConsoleKey.Enter, false, false, false);
}
