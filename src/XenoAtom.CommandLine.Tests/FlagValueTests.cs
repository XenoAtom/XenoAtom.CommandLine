namespace XenoAtom.CommandLine.Tests;

[TestClass]
public class FlagValueTests
{
    [TestMethod]
    [DataRow("--verbose=false")]
    [DataRow("--verbose=true")]
    [DataRow("-v=false")]
    [DataRow("/verbose:false")]
    public async Task FlagWithValue_IsAnError(string argument)
    {
        var (exitCode, verbose, _, output) = await Run(argument);
        Assert.AreEqual(1, exitCode);
        Assert.IsNull(verbose);
        StringAssert.Contains(output, "does not take a value");
    }

    [TestMethod]
    [DataRow("--verbose", true)]
    [DataRow("--verbose+", true)]
    [DataRow("--verbose-", false)]
    public async Task Flag_IsEnabledOrDisabled(string argument, bool expected)
    {
        var (exitCode, verbose, _, _) = await Run(argument);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, verbose);
    }

    [TestMethod]
    [DataRow("--name-")]
    [DataRow("--name+")]
    public async Task OptionWithRequiredValue_CannotBeDisabled(string argument)
    {
        var (exitCode, _, name, output) = await Run(argument);
        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("unset", name);
        StringAssert.Contains(output, "Unknown option");
    }

    [TestMethod]
    public async Task ShortOption_TakesADashAsItsValue()
    {
        var (exitCode, _, name, _) = await Run("-n-");
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("-", name);
    }

    private static async Task<(int ExitCode, bool? Verbose, string? Name, string Output)> Run(string argument)
    {
        bool? verbose = null;
        string? name = "unset";
        var writer = new StringWriter();
        var app = new CommandApp("test")
        {
            { "v|verbose", "Verbose", v => verbose = v is not null },
            { "n|name=", "Name", v => name = v },
            (_, _) => ValueTask.FromResult(0)
        };
        var exitCode = await app.RunAsync([argument], new CommandRunConfig { Out = writer, Error = writer });
        return (exitCode, verbose, name, writer.ToString());
    }
}
