namespace XenoAtom.CommandLine.Tests;

[TestClass]
public class FlagValueTests
{
    [TestMethod]
    [DataRow("--verbose", true)]
    [DataRow("--verbose+", true)]
    [DataRow("--verbose=true", true)]
    [DataRow("--verbose=1", true)]
    [DataRow("--verbose:YES", true)]
    [DataRow("-v=true", true)]
    [DataRow("-xv", true)]
    [DataRow("--verbose-", false)]
    [DataRow("--verbose=false", false)]
    [DataRow("--verbose=0", false)]
    [DataRow("--verbose=No", false)]
    [DataRow("-v=false", false)]
    [DataRow("/verbose:false", false)]
    public async Task Flag_IsOnOrOff(string argument, bool expected)
    {
        var run = await Run(argument);
        Assert.AreEqual(0, run.ExitCode, run.Output);
        Assert.AreEqual(expected, run.Verbose);
        Assert.AreEqual(expected, run.TypedVerbose);
    }

    [TestMethod]
    [DataRow("--verbose=maybe")]
    [DataRow("--verbose=")]
    [DataRow("-v=2")]
    public async Task Flag_WithAnotherValue_IsAnError(string argument)
    {
        var run = await Run(argument);
        Assert.AreEqual(1, run.ExitCode);
        Assert.IsNull(run.Verbose);
        Assert.IsNull(run.TypedVerbose);
        StringAssert.Contains(run.Output, "Invalid value for option `--verbose`: The value must be a boolean");
    }

    [TestMethod]
    [DataRow("--verbose+=false")]
    [DataRow("--verbose-=true")]
    public async Task Flag_WithSuffixAndValue_IsAnError(string argument)
    {
        var run = await Run(argument);
        Assert.AreEqual(1, run.ExitCode);
        Assert.IsNull(run.Verbose);
        Assert.IsNull(run.TypedVerbose);
        StringAssert.Contains(run.Output, "Unknown option");
    }

    [TestMethod]
    [DataRow("true", true)]
    [DataRow("false", false)]
    public void TypedFlag_ReadsTheEnvironment(string value, bool expected)
    {
        bool? color = null;
        var app = new CommandApp("test", config: new CommandConfig { EnvironmentVariableResolver = _ => value })
        {
            { "color", "Color", (bool v) => color = v, "APP_COLOR" },
            (_, _) => ValueTask.FromResult(0)
        };
        Assert.IsFalse(app.Parse([]).HasErrors);
        Assert.AreEqual(expected, color);
    }

    [TestMethod]
    public void FlagTurnedOffByTheEnvironment_IsNotUsed()
    {
        var calls = 0;
        bool? xml = null;
        var app = new CommandApp("test", config: new CommandConfig { EnvironmentVariableResolver = _ => "false" })
        {
            { "json", "Json", _ => { } },
            { "xml", "Xml", (bool v) => xml = v, "APP_XML" },
            { "csv", "Csv", _ => calls++, "APP_CSV" },
            new MutuallyExclusiveConstraint("json", "xml", "csv"),
            (_, _) => ValueTask.FromResult(0)
        };
        var result = app.Parse(["--json"]);
        Assert.IsFalse(result.HasErrors, string.Join(", ", result.Errors));
        Assert.IsFalse(xml!.Value);
        Assert.AreEqual(0, calls);
    }

    [TestMethod]
    [DataRow("--help=false")]
    [DataRow("--version=false")]
    [DataRow("--help-")]
    [DataRow("--version-")]
    public void BuiltInFlag_CanBeOff(string argument)
    {
        var result = new CommandApp("test")
        {
            new HelpOption(),
            new VersionOption(),
            (_, _) => ValueTask.FromResult(0)
        }.Parse([argument]);
        Assert.IsFalse(result.HasErrors);
        Assert.IsFalse(result.HelpRequested);
        Assert.IsFalse(result.VersionRequested);
    }

    [TestMethod]
    public void BuiltInFlag_LastOneWins()
    {
        var app = new CommandApp("test") { new HelpOption(), (_, _) => ValueTask.FromResult(0) };
        Assert.IsFalse(app.Parse(["--help", "--help=false"]).HelpRequested);
        Assert.IsTrue(app.Parse(["--help=false", "--help"]).HelpRequested);
    }

    [TestMethod]
    [DataRow("--sure", false)]
    [DataRow("--sure=false", true)]
    [DataRow("--sure-", true)]
    public void TypedFlag_IsValidatedAlsoWhenOff(string argument, bool hasErrors)
    {
        bool? sure = null;
        var app = new CommandApp("test")
        {
            { "sure", "Sure", (bool v) => sure = v, Validate.That<bool>(v => v, "It must be on.") },
            (_, _) => ValueTask.FromResult(0)
        };
        Assert.AreEqual(hasErrors, app.Parse([argument]).HasErrors);
        Assert.AreEqual(hasErrors ? null : true, sure);
    }

    [TestMethod]
    [DataRow("--name-")]
    [DataRow("--name+")]
    public async Task OptionWithRequiredValue_CannotBeDisabled(string argument)
    {
        var run = await Run(argument);
        Assert.AreEqual(1, run.ExitCode);
        Assert.AreEqual("unset", run.Name);
        StringAssert.Contains(run.Output, "Unknown option");
    }

    [TestMethod]
    public async Task ShortOption_TakesADashAsItsValue()
    {
        var run = await Run("-n-");
        Assert.AreEqual(0, run.ExitCode);
        Assert.AreEqual("-", run.Name);
    }

    // The same flag with an untyped and with a typed callback.
    private static async Task<(int ExitCode, bool? Verbose, bool? TypedVerbose, string? Name, string Output)> Run(string argument)
    {
        bool? verbose = null;
        bool? typedVerbose = null;
        string? name = "unset";
        var writer = new StringWriter();
        var runConfig = new CommandRunConfig { Out = writer, Error = writer };
        var app = new CommandApp("test")
        {
            { "x", "Another flag", _ => { } },
            { "v|verbose", "Verbose", v => verbose = v is not null },
            { "n|name=", "Name", v => name = v },
            (_, _) => ValueTask.FromResult(0)
        };
        var exitCode = await app.RunAsync([argument], runConfig);

        var typedApp = new CommandApp("test")
        {
            { "x", "Another flag", (bool _) => { } },
            { "v|verbose", "Verbose", (bool v) => typedVerbose = v },
            { "n|name=", "Name", _ => { } },
            (_, _) => ValueTask.FromResult(0)
        };
        Assert.AreEqual(exitCode, await typedApp.RunAsync([argument], runConfig), writer.ToString());
        return (exitCode, verbose, typedVerbose, name, writer.ToString());
    }
}
