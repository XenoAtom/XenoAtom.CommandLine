namespace XenoAtom.CommandLine.Tests;

[TestClass]
public class ValueChoiceTests
{
    private enum Theme { System, Light, Dark }

    [Flags]
    private enum Parts { None = 0, Head = 1, Body = 2, Tail = 4, Sides = Head | Tail }

    [Flags]
    private enum SignedParts : sbyte { Low = 1, High = sbyte.MinValue }

    [TestMethod]
    [DataRow("dark", Theme.Dark)]
    [DataRow("2", Theme.Dark)]
    public void Enum_TakesADeclaredValue(string text, object expected)
    {
        Assert.IsTrue(EnumWrapper<Theme>.TryParse(text, null, out var value));
        Assert.AreEqual(expected, value.Value);
        Assert.AreEqual(expected, EnumWrapper<Theme>.Parse(text, null).Value);
    }

    [TestMethod]
    [DataRow("7")]
    [DataRow("-1")]
    [DataRow("Light,Dark")]
    [DataRow("System,Light")]
    [DataRow("Blue")]
    [DataRow("")]
    public void Enum_RefusesAnotherValue(string text)
    {
        Assert.IsFalse(EnumWrapper<Theme>.TryParse(text, null, out var value));
        Assert.AreEqual(default, value);
        var e = Assert.ThrowsExactly<ArgumentException>(() => EnumWrapper<Theme>.Parse(text, null));
        Assert.AreEqual("The value must be one of: System, Light, Dark.", e.Message);
    }

    [TestMethod]
    [DataRow("Head", Parts.Head)]
    [DataRow("head, Body", Parts.Head | Parts.Body)]
    [DataRow("7", Parts.Head | Parts.Body | Parts.Tail)]
    [DataRow("0", Parts.None)]
    public void FlagsEnum_TakesAList(string text, object expected)
        => Assert.AreEqual(expected, EnumWrapper<Parts>.Parse(text, null).Value);

    [TestMethod]
    public void FlagsEnum_RefusesAnUnknownBit()
    {
        Assert.IsFalse(EnumWrapper<Parts>.TryParse("8", null, out _));
        Assert.IsFalse(EnumWrapper<Parts>.TryParse("Head,Leg", null, out _));
        var e = Assert.ThrowsExactly<ArgumentException>(() => EnumWrapper<Parts>.Parse("9", null));
        StringAssert.StartsWith(e.Message, "The value must be one or more of: None, Head, ");

        Assert.AreEqual(SignedParts.Low | SignedParts.High, EnumWrapper<SignedParts>.Parse("Low,High", null).Value);
        Assert.IsFalse(EnumWrapper<SignedParts>.TryParse("-2", null, out _));
    }

    [Flags]
    private enum Pairs { Pair = 3, Other = 4 }

    [TestMethod]
    [DataRow("3", true)]
    [DataRow("7", true)]
    [DataRow("Pair,Other", true)]
    [DataRow("0", true)] // No item at all
    [DataRow("1", false)]
    [DataRow("5", false)]
    public void FlagsEnum_TakesOnlyWholeItems(string text, bool expected)
        => Assert.AreEqual(expected, EnumWrapper<Pairs>.TryParse(text, null, out _));

    [TestMethod]
    public void Enum_IsWrittenAsItsName() => Assert.AreEqual("Dark", new EnumWrapper<Theme>(Theme.Dark).ToString());

    [TestMethod]
    [DataRow("--theme=7", "Invalid value for option `--theme`: The value must be one of: System, Light, Dark.")]
    [DataRow("--frame=System", "Invalid value for option `--frame`: The value must be one of: Light, Dark.")]
    [DataRow("--frame=blue", "Invalid value for option `--frame`: The value must be one of: Light, Dark.")]
    [DataRow("--level=3", "Invalid value for option `--level`: The value must be one of: 1, 2.5.")]
    [DataRow("--level=x", "Invalid value for option `--level`: The value must be one of: 1, 2.5.")]
    [DataRow("blue", "Invalid value for argument `<themes>*`: The value must be one of: System, Light, Dark.")]
    public void Error_SaysWhichValuesArePossible(string argument, string expected)
    {
        var result = CreateApp().Parse([argument]);
        Assert.HasCount(1, result.Errors);
        Assert.AreEqual(expected, result.Errors[0].Message);
    }

    [TestMethod]
    [DataRow("--theme ", "System,Light,Dark")]
    [DataRow("--theme=l", "--theme=Light")]
    [DataRow("--also ", "System,Light,Dark")]
    [DataRow("--frame ", "Light,Dark")]
    [DataRow("--color ", "red,green")]
    [DataRow("--colors r", "red")]
    [DataRow("--level ", "1,2.5")]
    [DataRow("d", "Dark")]
    public void Completions_OfferTheChoices(string line, string expected)
        => Assert.AreEqual(expected, string.Join(",", CreateApp().GetCompletions(line)));

    [TestMethod]
    public void Completions_OfferTheChoicesOfAStringArgument()
    {
        var names = new List<string>();
        var app = new CommandApp("app") { { "<names>*", "Names", names, Validate.OneOf("one", "two") } };
        Assert.AreEqual("two", string.Join(",", app.GetCompletions("one t")));

        string? name = null;
        app = new CommandApp("app") { { "<name>", "Name", v => name = v, Validate.OneOf("one", "two") } };
        Assert.AreEqual("one", string.Join(",", app.GetCompletions("o")));
    }

    private static CommandApp CreateApp()
    {
        var also = new List<EnumWrapper<Theme>>();
        var colors = new List<string>();
        return new CommandApp("app")
        {
            { "theme=", $"The {{THEME}} ({EnumWrapper<Theme>.Names})", (EnumWrapper<Theme> _) => { } },
            { "also=", "Other {THEMES}", also },
            { "frame=", "The {FRAME}", (EnumWrapper<Theme> _) => { }, Validate.OneOf<EnumWrapper<Theme>>(Theme.Light, Theme.Dark) },
            { "color=", "The {COLOR}", _ => { }, Validate.OneOf("red", "green") },
            { "colors=", "The {COLORS}", colors, Validate.OneOf("red", "green") },
            { "level=", "The {LEVEL}", (double _) => { }, Validate.OneOf(1, 2.5) },
            { "<themes>*", "More themes", (EnumWrapper<Theme> _) => { } },
            (_, _) => ValueTask.FromResult(0)
        };
    }
}
