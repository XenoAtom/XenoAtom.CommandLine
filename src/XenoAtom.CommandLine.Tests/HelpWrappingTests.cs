namespace XenoAtom.CommandLine.Tests;

[TestClass]
public class HelpWrappingTests
{
    [TestMethod]
    // Words that end beyond the column of 51 characters
    [DataRow("Opens the page of the app now, like practice.backup or other.", "Opens the page of the app now, like|practice.backup or other.")]
    [DataRow("Opens the page of the app now, now with --dry-run-all set.", "Opens the page of the app now, now with|--dry-run-all set.")]
    [DataRow("Opens the page of the app now, now from /etc/hosts/all file.", "Opens the page of the app now, now from|/etc/hosts/all file.")]
    // A word that fits exactly, with and without a full stop, and what follows it
    [DataRow("Opens the page of the app now, as with practice.now. Next.", "Opens the page of the app now, as with|practice.now. Next.")]
    [DataRow("Opens the page of the app now, as with practice.no. Next.", "Opens the page of the app now, as with practice.no.|Next.")]
    public void Name_IsNotSplit(string description, string expected)
        => Assert.AreEqual(expected, GetHelp(description, new CommandRunConfig()));

    [TestMethod]
    [DataRow("See https://example.com/a/very/long/path/that/is/wider/than/the/column.html here.",
        "See https://example.com/a/very/long/path/that/is/|wider/than/the/column.html here.")]
    [DataRow("See aaaaaaaaaabbbbbbbbbbccccccccccddddddddddeeeeeeeeeeffffffffff.",
        "See|aaaaaaaaaabbbbbbbbbbccccccccccddddddddddeeeeeeee-|eeffffffffff.")]
    public void WordWiderThanTheColumn_IsSplit(string description, string expected)
        => Assert.AreEqual(expected, GetHelp(description, new CommandRunConfig()));

    [TestMethod]
    [DataRow("Uses --dry-run of app.settings in /etc/app now.", "Uses --dry-run of|app.settings in|/etc/app now.")]
    [DataRow("Reads practice.settings.backup.json too.", "Reads practice.|settings.backup.|json too.")]
    // As wide as the column of the following lines
    [DataRow("Reads the abcdefgh.ijklmno file.", "Reads the|abcdefgh.ijklmno|file.")]
    public void NarrowConsole(string description, string expected)
        => Assert.AreEqual(expected, GetHelp(description, new CommandRunConfig(Width: 38, OptionWidth: 20)));

    // The lines of the description of an option, without the other columns.
    private static string GetHelp(string description, CommandRunConfig config)
    {
        var writer = new StringWriter();
        new CommandApp("app") { { "x", description, _ => { } } }.ShowHelp(config with { Out = writer });
        var lines = writer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Skip(1).ToArray();
        return string.Join("|", lines.Select((line, i) =>
        {
            Assert.IsLessThanOrEqualTo(config.Width, line.Length, line);
            return line[(config.OptionWidth + (i == 0 ? 0 : 2))..];
        }));
    }
}
