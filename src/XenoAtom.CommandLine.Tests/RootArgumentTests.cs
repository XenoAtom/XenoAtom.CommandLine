namespace XenoAtom.CommandLine.Tests;

/// <summary>A command that has sub-commands, and arguments of its own.</summary>
[TestClass]
public class RootArgumentTests
{
    [TestMethod]
    [DataRow("a.txt", "root a.txt")]
    [DataRow("a.txt b.txt", "root a.txt,b.txt")]
    [DataRow("a.txt run", "root a.txt,run")]
    [DataRow("a.txt run --verbose", "root a.txt,run verbose")]
    [DataRow("--verbose a.txt", "root a.txt verbose")]
    [DataRow("off", "root off")]
    [DataRow("off --verbose", "root off verbose")]
    [DataRow("run", "run ")]
    [DataRow("run a.txt", "run a.txt")]
    [DataRow("--verbose run a.txt", "run a.txt verbose")]
    [DataRow("", "root ")]
    public async Task FirstToken_IsACommandOrAnArgument(string line, string expected)
    {
        var (exitCode, output) = await Run(line);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void CompletionCommands_LeaveTheArguments()
    {
        var files = new List<string>();
        var app = new CommandApp("app")
        {
            new CompletionCommands(),
            { "<files>*", "Files", files, Validate.OneOf("one", "two", "three") },
            (_, _) => ValueTask.FromResult(0)
        };
        Assert.IsFalse(app.Parse(["one", "two"]).HasErrors);
        CollectionAssert.AreEqual(new[] { "one", "two" }, files);
        Assert.AreEqual("two,three", string.Join(",", app.GetCompletions("app one t")));
    }

    [TestMethod]
    [DataRow("app r", "run,red")]
    [DataRow("app red r", "red")]
    public void Completions_OfferCommandsOnlyAsTheFirstToken(string line, string expected)
    {
        var app = new CommandApp("app")
        {
            new Command("run") { (_, _) => ValueTask.FromResult(0) },
            { "<colors>*", "Colors", new List<string>(), Validate.OneOf("red", "blue") },
            (_, _) => ValueTask.FromResult(0)
        };
        Assert.AreEqual(expected, string.Join(",", app.GetCompletions(line)));
    }

    [TestMethod]
    public void WithoutArguments_AnUnknownTokenIsStillAnError()
    {
        var app = new CommandApp("app") { new Command("run") { (_, _) => ValueTask.FromResult(0) }, (_, _) => ValueTask.FromResult(0) };
        StringAssert.StartsWith(app.Parse(["rum"]).Errors[0].Message, "Unknown command or option: rum");
    }

    [TestMethod]
    public async Task MissingCommand_IsSaid()
    {
        var writer = new StringWriter();
        var app = new CommandApp("app") { new Command("run") { (_, _) => ValueTask.FromResult(0) } };
        var exitCode = await app.RunAsync([], new CommandRunConfig { Out = writer, Error = writer });
        Assert.AreEqual(1, exitCode);
        StringAssert.StartsWith(writer.ToString(), "app: Missing command.");
        Assert.AreEqual("Missing command.", app.Parse([]).Errors[0].Message);
    }

    [TestMethod]
    public void WithoutAction_AnUnknownTokenIsStillAnError()
    {
        var app = new CommandApp("app") { new Command("run") { (_, _) => ValueTask.FromResult(0) }, { "<>", "Rest" } };
        StringAssert.StartsWith(app.Parse(["ru"]).Errors[0].Message, "Unknown command or option: ru Did you mean: run");
    }

    [TestMethod]
    [DataRow(false, "Usage: app <command> | <files>*")]
    [DataRow(true, "Usage: app <files>*")]
    public void Usage_ShowsTheArguments(bool hidden, string expected)
    {
        var writer = new StringWriter();
        new CommandApp("app")
        {
            new CommandUsage(),
            new Command("run") { Hidden = hidden },
            { "<files>*", "Files", new List<string>() },
            (_, _) => ValueTask.FromResult(0)
        }.ShowHelp(new CommandRunConfig { Out = writer });
        StringAssert.StartsWith(writer.ToString(), expected + Environment.NewLine);
    }

    private static async Task<(int ExitCode, string Output)> Run(string line)
    {
        var writer = new StringWriter();
        var files = new List<string>();
        var verbose = false;
        ValueTask<int> Write(string name)
        {
            writer.Write($"{name} {string.Join(",", files)}{(verbose ? " verbose" : "")}");
            return ValueTask.FromResult(0);
        }

        var app = new CommandApp("app")
        {
            { "verbose", "Verbose", (bool v) => verbose = v },
            new Command("run") { { "<files>*", "Files", files }, (_, _) => Write("run") },
            new CommandGroup(() => false) { new Command("off") { (_, _) => Write("off") } },
            { "<files>*", "Files", files },
            (_, _) => Write("root")
        };
        var exitCode = await app.RunAsync(line.Split(' ', StringSplitOptions.RemoveEmptyEntries), new CommandRunConfig { Out = writer, Error = writer });
        return (exitCode, writer.ToString());
    }
}
