---
title: "Validation & Constraints"
---

# Validation & Constraints

XenoAtom.CommandLine provides built-in support for validating option and argument values at parse time, as well as declaring relationships between options.

## Value Validation

Add a `validate` parameter when declaring an option or argument to validate parsed values immediately:

<!-- snippet: site_docs_validation_md_001 -->
```cs
int port = 0;
string? email = null;
string? input = null;

var app = new CommandApp("myexe")
{
    { "p|port=", "Server {PORT}", (int v) => port = v, Validate.Range(1, 65535) },
    { "e|email=", "Contact {EMAIL}", v => email = v,
        Validate.That<string>(v => v.Contains('@'), "The value must be a valid email address.") },
    { "<input>", "Input {FILE}", v => input = v, Validate.FileExists() },
    (ctx, _) => ValueTask.FromResult(0)
};
```
<!-- endSnippet -->

If validation fails, a clear error message is shown:

```
myexe: Invalid value for option `--port`: The value must be between 1 and 65535.
Use `myexe --help` for usage.
```

## Built-in Validators

XenoAtom.CommandLine includes a comprehensive set of validators in the `Validate` class:

### Numeric Validators

{.table}
| Validator | Description |
|---|---|
| `Validate.Range<T>(min, max)` | Value must be within the inclusive range `[min, max]` |
| `Validate.Positive<T>()` | Value must be greater than zero |
| `Validate.NonNegative<T>()` | Value must be greater than or equal to zero |

<!-- snippet: site_docs_validation_md_002 -->
```cs
{ "p|port=", "Port", (int v) => port = v, Validate.Range(1, 65535) }
{ "t|threads=", "Threads", (int v) => threads = v, Validate.Positive<int>() }
{ "r|retries=", "Retries", (int v) => retries = v, Validate.NonNegative<int>() }
```
<!-- endSnippet -->

### String Validators

{.table}
| Validator | Description |
|---|---|
| `Validate.NonEmpty()` | Value must not be null or empty |
| `Validate.Matches(pattern)` | Value must match a regex pattern |
| `Validate.Matches(regex)` | Value must match a compiled `Regex` |
| `Validate.OneOf<T>(params T[])` | Value must be one of the specified values |

<!-- snippet: site_docs_validation_md_003 -->
```cs
{ "n|name=", "Name", v => name = v, Validate.NonEmpty() }
{ "e|email=", "Email", v => email = v, Validate.Matches(@"^[^@]+@[^@]+$", "Must be a valid email.") }
{ "l|level=", "Level", v => level = v, Validate.OneOf("debug", "info", "warn", "error") }
```
<!-- endSnippet -->

### A Fixed List of Values

With `Validate.OneOf` as the validator of an option or argument, the error of a wrong value lists the possible values, and [shell completions](advanced.md#shell-completions) offer them. Strings are compared exactly.

For an enum, [`EnumWrapper<T>`](options.md#enum-options) already does both for all its names. Add `Validate.OneOf` only to allow fewer of them:

<!-- snippet: site_docs_validation_md_013 -->
```cs
var log = LogFormat.Text;
var app = new CommandApp("myexe")
{
    { "log=", "The {FORMAT} of the log (Text, Json)", (EnumWrapper<LogFormat> v) => log = v,
        Validate.OneOf<EnumWrapper<LogFormat>>(LogFormat.Text, LogFormat.Json) },
};

enum LogFormat { None, Text, Json }
```
<!-- endSnippet -->

### File System Validators

{.table}
| Validator | Description |
|---|---|
| `Validate.FileExists()` | Path must refer to an existing file |
| `Validate.DirectoryExists()` | Path must refer to an existing directory |
| `Validate.PathExists()` | Path must refer to an existing file or directory |

<!-- snippet: site_docs_validation_md_004 -->
```cs
{ "<input>", "Input file", v => input = v, Validate.FileExists() }
{ "o|output-dir=", "Output dir", v => dir = v, Validate.DirectoryExists() }
```
<!-- endSnippet -->

### Custom Validators

{.table}
| Validator | Description |
|---|---|
| `Validate.That<T>(predicate, errorMessage)` | Custom predicate with error message |
| `Validate.Custom<T>(validator)` | Pass-through for an `OptionValidator<T>` delegate |

<!-- snippet: site_docs_validation_md_005 -->
```cs
{ "p|port=", "Port", (int v) => port = v,
    Validate.That<int>(v => v % 2 == 0, "Port must be an even number.") }
```
<!-- endSnippet -->

### Composing Validators

Use `Validate.Chain(...)` to combine multiple validators. The first failure wins:

<!-- snippet: site_docs_validation_md_006 -->
```cs
{ "p|port=", "Port", (int v) => port = v,
    Validate.Chain(
        Validate.Range(1, 65535),
        Validate.That<int>(v => v != 80, "Port 80 is reserved.")
    )
}
```
<!-- endSnippet -->

## Errors of Your Own

Throw a `CommandOptionException` or a `CommandException` to report an error like the built-in ones: the message and the `--help` hint are written to the error output, and the exit code is `1`.

When a value must be looked up, do it once, in the callback, instead of a validator that searches it first:

<!-- snippet: site_docs_validation_md_014 -->
```cs
var pages = new Dictionary<string, Uri> { ["home"] = new("https://example.com/") };
Uri? page = null;

var app = new CommandApp("myexe")
{
    { "page=", "The {PAGE} to open", v => page = pages.GetValueOrDefault(v!)
        ?? throw new CommandOptionException($"There is no page `{v}`.", "page") },
};
```
<!-- endSnippet -->

Check required options, and rules that involve arguments, at the start of the action:

<!-- snippet: site_docs_validation_md_015 -->
```cs
string? output = null;
bool dryRun = false;
var files = new List<string>();

var app = new CommandApp("myexe")
{
    { "o|output=", "The output {FOLDER}", v => output = v },
    { "dry-run", "Only show what would be done", (bool v) => dryRun = v },
    { "<files>*", "Input files", files },
    (ctx, _) =>
    {
        if (output is null && !dryRun) throw new CommandOptionException("The option `--output` is required.", "output");
        if (dryRun && files.Count == 0) throw new CommandException("`--dry-run` needs at least one file.");

        return ValueTask.FromResult(0);
    }
};
```
<!-- endSnippet -->

> **Note:** `CommandApp.Parse(...)` does not run the action, so it does not report these last errors.

## Option Constraints

Constraints let you declare relationships between options. In collection initializer style, add constraint nodes directly in the command declaration. They are checked **after** all options are parsed (including environment variable fallbacks) and **before** the command action runs.

A flag that is turned off, on the command line (`--json=false`) or by an environment variable, does not count as used.

### Mutually Exclusive Options

Prevent two or more options from being used together:

<!-- snippet: site_docs_validation_md_007 -->
```cs
var app = new CommandApp("myexe")
{
    { "j|json", "Output JSON", _ => {} },
    { "x|xml", "Output XML", _ => {} },
    { "c|csv", "Output CSV", _ => {} },
    new MutuallyExclusiveConstraint("json", "xml", "csv"),
    (ctx, _) => ValueTask.FromResult(0)
};
```
<!-- endSnippet -->

If you are not using collection initializers, the fluent alternative is:

<!-- snippet: site_docs_validation_md_008 -->
```cs
app.AddMutuallyExclusive("json", "xml", "csv");
```
<!-- endSnippet -->

If the user passes `--json --xml`, the error is:

```
myexe: Options `--json` and `--xml` cannot be used together.
Use `myexe --help` for usage.
```

### Requires Constraint

Declare that when one option is present, another must also be specified:

<!-- snippet: site_docs_validation_md_009 -->
```cs
var app = new CommandApp("myexe")
{
    { "u|user=", "User", _ => {} },
    { "p|password=", "Password", _ => {} },
    new RequiresConstraint("password", "user"),
    (ctx, _) => ValueTask.FromResult(0)
};
```
<!-- endSnippet -->

If you are not using collection initializers, the fluent alternative is:

<!-- snippet: site_docs_validation_md_010 -->
```cs
app.AddRequires("password", "user");
```
<!-- endSnippet -->

If the user passes `--password secret` without `--user`, the error is:

```
myexe: Option `--password` requires `--user` to also be specified.
Use `myexe --help` for usage.
```

### Combining Constraints

You can add multiple constraints to the same command:

<!-- snippet: site_docs_validation_md_011 -->
```cs
var app = new CommandApp("myexe")
{
    { "j|json", "Output JSON", _ => {} },
    { "x|xml", "Output XML", _ => {} },
    { "v|verbose", "Verbose output", _ => {} },
    { "q|quiet", "Quiet output", _ => {} },
    { "u|user=", "User", _ => {} },
    { "p|password=", "Password", _ => {} },
    { "tls-cert=", "TLS cert path", _ => {} },
    { "tls-key=", "TLS key path", _ => {} },

    new MutuallyExclusiveConstraint("json", "xml"),
    new MutuallyExclusiveConstraint("verbose", "quiet"),
    new RequiresConstraint("password", "user"),
    new RequiresConstraint("tls-cert", "tls-key"),

    (ctx, _) => ValueTask.FromResult(0)
};
```
<!-- endSnippet -->

Equivalent fluent setup:

<!-- snippet: site_docs_validation_md_012 -->
```cs
app.AddMutuallyExclusive("json", "xml");
app.AddMutuallyExclusive("verbose", "quiet");
app.AddRequires("password", "user");
app.AddRequires("tls-cert", "tls-key");
```
<!-- endSnippet -->

### Constraint Timing

Constraints are checked in this order:

1. Command-line options are parsed.
2. Environment variable fallbacks are applied for options not set on the command line.
3. Constraint checks run (mutually exclusive, requires).
4. The command action is invoked.

This means environment variable fallbacks **do** trigger constraint checks. For example, if `--json` is set via an environment variable and `--xml` is passed on the command line, the mutually exclusive constraint still fires.

## Next Steps

- [Options](options.md) — full option reference
- [Arguments](arguments.md) — positional arguments
- [Help & Output](help-output.md) — customize help rendering
- [Advanced Topics](advanced.md) — parse API, completions, and configuration

