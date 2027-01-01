using System.Globalization;

namespace XenoAtom.CommandLine.Tests;

[TestClass]
public class ValidationTests
{
    [TestMethod]
    public async Task OptionValidation_Range_ReturnsError()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        var writer = new StringWriter();
        var app = new CommandApp("app");
        app.Add("p|port=", "Server {PORT}", (int _) => { }, validate: Validate.Range(1, 65535));
        app.Add((ctx, _) => ValueTask.FromResult(0));

        var result = await app.RunAsync(["--port", "70000"], new CommandRunConfig { Out = writer, Error = writer });

        Assert.AreEqual(1, result);
        var output = writer.ToString();
        Assert.IsTrue(output.Contains("Invalid value for option `--port`", StringComparison.Ordinal));
        Assert.IsTrue(output.Contains("between 1 and 65535", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task OptionValidation_Chain_UsesFirstFailure()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        var writer = new StringWriter();
        var app = new CommandApp("app");
        app.Add(
            "c|count=",
            "Iteration {COUNT}",
            (int _) => { },
            validate: Validate.Chain(
                Validate.Positive<int>(),
                Validate.Range(1, 1000)));
        app.Add((ctx, _) => ValueTask.FromResult(0));

        var result = await app.RunAsync(["--count", "-5"], new CommandRunConfig { Out = writer, Error = writer });

        Assert.AreEqual(1, result);
        Assert.IsTrue(writer.ToString().Contains("The value must be positive.", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ArgumentValidation_FileExists_ReturnsError()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        var writer = new StringWriter();
        var app = new CommandApp("app");
        app.Add("<input>", "Input {FILE}", (Action<string?>)(_ => { }), validate: Validate.FileExists(), hidden: false);
        app.Add((ctx, _) => ValueTask.FromResult(0));

        var result = await app.RunAsync(["missing-file-that-does-not-exist.txt"], new CommandRunConfig { Out = writer, Error = writer });

        Assert.AreEqual(1, result);
        var output = writer.ToString();
        Assert.IsTrue(output.Contains("Invalid value for argument `<input>`", StringComparison.Ordinal));
        Assert.IsTrue(output.Contains("does not exist", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task OptionalValueValidation_IsSkipped_WhenValueIsMissing()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        var observed = new List<string>();
        var app = new CommandApp("app");
        app.Add("n|name:", "Optional {NAME}", (Action<string?>)(v => observed.Add(v ?? string.Empty)), validate: Validate.NonEmpty(), hidden: false);
        app.Add((ctx, _) => ValueTask.FromResult(0));

        var result = await app.RunAsync(["--name"], new CommandRunConfig { Out = TextWriter.Null, Error = TextWriter.Null });

        Assert.AreEqual(0, result);
        Assert.HasCount(1, observed);
        Assert.AreEqual(string.Empty, observed[0]);
    }

    [TestMethod]
    public async Task ValidationError_FromEnvironmentFallback_IncludesEnvironmentVariableName()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        var writer = new StringWriter();
        var app = new CommandApp(
            "app",
            config: new CommandConfig
            {
                EnvironmentVariableResolver = name => name == "APP_PORT" ? "99999" : null
            });
        app.Add("p|port=", "Server {PORT}", (int _) => { }, validate: Validate.Range(1, 65535), envVar: "APP_PORT");
        app.Add((ctx, _) => ValueTask.FromResult(0));

        var result = await app.RunAsync(Array.Empty<string>(), new CommandRunConfig { Out = writer, Error = writer });

        Assert.AreEqual(1, result);
        var output = writer.ToString();
        Assert.IsTrue(output.Contains("Invalid value for option `--port` (from environment variable `APP_PORT`)", StringComparison.Ordinal));
        Assert.IsTrue(output.Contains("between 1 and 65535", StringComparison.Ordinal));
    }

    [TestMethod]
    public void StringOption_TakesAValidatorAsLastArgument()
    {
        string? name = "unset";
        var app = new CommandApp("app")
        {
            { "n|name=", "Name", v => name = v, Validate.NonEmpty() },
            { "<folder>?", "Folder", _ => { }, Validate.DirectoryExists() },
            (_, _) => ValueTask.FromResult(0)
        };
        Assert.IsFalse(app.Parse(["--name=a"]).HasErrors);
        Assert.AreEqual("a", name);
        Assert.IsTrue(app.Parse(["--name="]).HasErrors);
        Assert.IsTrue(app.Parse(["no such folder"]).HasErrors);
    }

    [TestMethod]
    [DataRow("--port=x", "Invalid value for option `--port`: The input string 'x' was not in a correct format.")]
    [DataRow("--port={x}", "Invalid value for option `--port`: The input string '{x}' was not in a correct format.")]
    [DataRow("{0}", "Invalid value for argument `<count>`: The input string '{0}' was not in a correct format.")]
    public void ValueThatCannotBeParsed_HasTheFormOfEveryInvalidValue(string argument, string expected)
    {
        var app = new CommandApp("app")
        {
            { "p|port=", "Port", (int _) => { } },
            { "<count>", "Count", (int _) => { } },
            (_, _) => ValueTask.FromResult(0)
        };
        Assert.AreEqual(expected, app.Parse([argument]).Errors[0].Message);
    }

    [TestMethod]
    public void ValueThatCannotBeParsed_KeepsTheOptionNameAndMarksTheValue()
    {
        var app = new CommandApp("app")
        {
            { "p|port=", "Port", (int _) => { } },
            { "pair=", "Pair", (string _, int _) => { } },
            (_, _) => ValueTask.FromResult(0)
        };
        Assert.AreEqual("-p", ((CommandOptionException)app.Parse(["-p", "wrong"]).Errors[0]).OptionName);
        Assert.AreEqual(7, app.Parse(["--pair", "a", "invalid"]).Errors[0].Diagnostic!.Value.TokenSpan!.Value.Length);
    }

    [TestMethod]
    public void StringOption_WithVariableAndDelimiter_GetsAnEmptyValue()
    {
        // This form always used the overload for an Action<T>, which never passes null.
        string? value = null;
        var app = new CommandApp("app");
        app.Add("opt:", "Optional", (string v) => value = v, Validate.NonEmpty(), "APP_NAME", ':');
        app.Add((_, _) => ValueTask.FromResult(0));
        Assert.IsFalse(app.Parse(["--opt"]).HasErrors);
        Assert.AreEqual("", value);
    }

    [TestMethod]
    [DataRow("9", "Invalid value for option `--port` (from environment variable `APP_PORT`): The value must be between 1 and 5.")]
    [DataRow("x", "Invalid value for option `--port` (from environment variable `APP_PORT`): The input string 'x' was not in a correct format.")]
    public void InvalidEnvironmentValue_IsNamedOnce(string value, string expected)
    {
        var app = new CommandApp("app", config: new CommandConfig { EnvironmentVariableResolver = _ => value })
        {
            { "p|port=", "Port", (int _) => { }, Validate.Range(1, 5), "APP_PORT" },
            (_, _) => ValueTask.FromResult(0)
        };
        Assert.AreEqual(expected, app.Parse([]).Errors[0].Message);
    }
}
