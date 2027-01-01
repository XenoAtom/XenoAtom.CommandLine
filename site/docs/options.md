---
title: "Options"
---

# Options

Options are the core building block of any command-line interface. XenoAtom.CommandLine provides a rich option syntax inherited from Mono.Options with significant extensions.

## Declaring Options

Options are added to a `CommandApp` or `Command` using collection initializers or the `Add` method:

<!-- snippet: site_docs_options_md_001 -->
```cs
var app = new CommandApp("myexe")
{
    { "o|output=", "The target output {FILE}", v => target = v },
};

// Equivalent:
app.Add("o|output=", "The target output {FILE}", v => target = v);
```
<!-- endSnippet -->

## Option Prototype Syntax

The prototype string defines the option's names and value behavior. Each `|`-delimited segment is an alias:

```
prototype = alias ( '|' alias )*
alias     = name [ '=' | ':' ] [ separator ]
```

- **`=`** — the option **requires** a value (e.g. `"n|name="`)
- **`:`** — the option has an **optional** value (e.g. `"o:"`)
- No suffix — the option is a **flag/boolean** (e.g. `"v|verbose"`)

The suffix only needs to appear on one alias, but if it appears on multiple aliases it must be consistent.

### Quick Reference

{.table}
| Prototype | Type | Command-line examples | Notes |
|---|---|---|---|
| `"v\|verbose"` | Flag | `-v`, `--verbose`, `/v` | `+`/`-` suffix or `=true`/`=false` to explicitly enable/disable |
| `"n\|name="` | Required value | `--name John`, `--name=John`, `-nJohn` | Next token consumed as value |
| `"o:"` | Optional value | `-o`, `-oVALUE`, `-o:VALUE` | Must be inline; `-o VALUE` does **not** attach `VALUE` |
| `"D:"` (2 values) | Key/value pair | `-DKEY`, `-DKEY=VALUE` | Second value optional with `:` |
| `"I\|macro="` (2 values) | Key/value pair | `-IKEY=VALUE`, `--macro X=Y` | Second value required with `=` |
| `"P={->}"` (2 values) | Custom separator | `-PKEY->VALUE` | Separator declared between `{...}` |

### Option Prefixes

All options can be invoked with any of the three prefixes:

{.table}
| Prefix | Example |
|---|---|
| `-` (POSIX short) | `-v`, `-n John` |
| `--` (GNU long) | `--verbose`, `--name=John` |
| `/` (Windows) | `/v`, `/name:John` |

> **Note:** `/`-prefixed tokens that look like absolute paths (e.g. `/mnt/home`) are treated as positional arguments, not options.

## Flag (Boolean) Options

A flag option has no `=` or `:` in its prototype. Declare its callback with a `bool`:

<!-- snippet: site_docs_options_md_002 -->
```cs
bool verbose = false;
var app = new CommandApp("myexe")
{
    { "v|verbose", "Enable verbose output", (bool v) => verbose = v },
};
```
<!-- endSnippet -->

It can be turned on or off explicitly, for example to overrule what a script passes:

<!-- snippet: site_docs_options_md_003 -->
```cs
await app.RunAsync(["-v"]);               // verbose == true
await app.RunAsync(["--verbose+"]);       // verbose == true
await app.RunAsync(["--verbose=true"]);   // verbose == true
await app.RunAsync(["--verbose-"]);       // verbose == false
await app.RunAsync(["--verbose=false"]);  // verbose == false
```
<!-- endSnippet -->

The accepted values are `true`/`false`, `1`/`0` and `yes`/`no` (case-insensitive). Any other value is an error.

A callback without a type gets a string, which is `null` when the flag is turned off. Test it, as in `v => verbose = v is not null`: a callback such as `_ => verbose = true` turns the flag on even for `--verbose=false`.

## Required Value Options

Append `=` to the prototype to require a value:

<!-- snippet: site_docs_options_md_004 -->
```cs
string? name = null;
var app = new CommandApp("myexe")
{
    { "n|name=", "Your {NAME}", v => name = v },
};
```
<!-- endSnippet -->

The value can be provided in several ways:
- `--name John` (next argument)
- `--name=John` (inline with `=`)
- `-nJohn` (inline with short option)
- `-n:John` (inline with `:`)
- `/name:John` (Windows style)

## Optional Value Options

Append `:` to the prototype for an optional value:

<!-- snippet: site_docs_options_md_005 -->
```cs
string? output = null;
var app = new CommandApp("myexe")
{
    { "o:", "Output file (optional)", v => output = v },
};
```
<!-- endSnippet -->

When the value is optional, it **must** be provided inline. `-o VALUE` does **not** attach `VALUE` to `-o` — instead, `VALUE` becomes a positional argument and `output` is set to `null` (or empty string).

Valid: `-ofile.txt`, `-o:file.txt`, `-o=file.txt`

## Key/Value Pair Options

When an option callback has two parameters, values are automatically split into a key and a value:

<!-- snippet: site_docs_options_md_006 -->
```cs
var app = new CommandApp("myexe")
{
    { "D:", "Define {0:NAME} and optional {1:VALUE}", (key, value) =>
    {
        if (key is null) throw new CommandOptionException("Missing macro name", "D");
        Console.WriteLine($"Macro: {key} = {value}");
    }},
    { "I|macro=", "Define {0:NAME} and required {1:VALUE}", (key, value) =>
    {
        Console.WriteLine($"Macro: {key} = {value}");
    }},
};
```
<!-- endSnippet -->

```sh
myexe -DA=B -DHello -IG=F --macro X=Y
```

Output:

```
Macro: A = B
Macro: Hello =
Macro: G = F
Macro: X = Y
```

The default key/value separators are `=` and `:`. You can use a custom separator:

<!-- snippet: site_docs_options_md_007 -->
```cs
{ "P={->}", "Define {0:NAME} and {1:VALUE}", (k, v) => Console.WriteLine($"{k} -> {v}") },
```
<!-- endSnippet -->

Now `-PKey->Value` splits into `Key` and `Value`.

> **Note:** Key/value overloads intentionally do not support `envVar` fallback or `validate` delegates. If you need those behaviors, use a single-value option and parse the pair in your callback.

## Typed Options

Any type that implements `ISpanParsable<TSelf>` can be used directly:

<!-- snippet: site_docs_options_md_008 -->
```cs
int port = 0;
var app = new CommandApp("myexe")
{
    { "p|port=", "Server {PORT}", (int v) => port = v },
};
```
<!-- endSnippet -->

This works with all built-in numeric types, `DateTime`, `DateTimeOffset`, `Guid`, `TimeSpan`, `IPAddress`, and any custom type implementing `ISpanParsable<T>`.

## Collecting Multiple Values

Instead of a callback, you can bind an option directly to a collection:

<!-- snippet: site_docs_options_md_009 -->
```cs
var names = new List<string>();
var ports = new List<int>();

var app = new CommandApp("myexe")
{
    { "n|name=", "A {NAME}", names },
    { "p|port=", "A {PORT}", ports },
};
```
<!-- endSnippet -->

Each time the option appears on the command line, the value is added to the list:

```sh
myexe --name Alice --name Bob --port 8080 --port 9090
```

## Enum Options

Use `EnumWrapper<T>` for AOT-friendly enum parsing:

<!-- snippet: site_docs_options_md_010 -->
```cs
var colors = new List<Color>();

var app = new CommandApp("myexe")
{
    { "c|color=", "The {COLOR} (" + EnumWrapper<Color>.Names + ")", (EnumWrapper<Color> v) => colors.Add(v) },
};

enum Color { Red, Green, Blue }
```
<!-- endSnippet -->

`EnumWrapper<T>` implements `ISpanParsable<T>` and provides case-insensitive parsing. The `.Names` property returns a comma-separated list of valid values for use in descriptions.

Only the items of the enum are accepted, by name or by number. An enum with `[Flags]` also accepts several names, separated by commas. The error of any other value lists the names:

```
myexe: Invalid value for option `--color`: The value must be one of: Red, Green, Blue.
Use `myexe --help` for usage.
```

[Shell completions](advanced.md#shell-completions) offer the names. To allow only some of them, see [`Validate.OneOf`](validation.md#a-fixed-list-of-values).

## Option Bundling

Single-character options can be bundled with the `-` prefix (POSIX/tar style):

<!-- snippet: site_docs_options_md_011 -->
```cs
bool a = false, b = false, c = false;
var app = new CommandApp("myexe")
{
    { "a", "Flag A", (bool v) => a = v },
    { "b", "Flag B", (bool v) => b = v },
    { "c", "Flag C", (bool v) => c = v },
};

await app.RunAsync(["-abc"]); // a == true, b == true, c == true
```
<!-- endSnippet -->

At most one option in the bundle can accept a value, and its value starts from the next character:

<!-- snippet: site_docs_options_md_012 -->
```cs
string? file = null;
var app = new CommandApp("myexe")
{
    { "x", "Extract", v => {} },
    { "f=", "Input {FILE}", v => file = v },
};

await app.RunAsync(["-xfarchive.tar"]); // file == "archive.tar"
```
<!-- endSnippet -->

## Value Placeholders in Descriptions

Use `{NAME}` in the description to label the value in help output:

<!-- snippet: site_docs_options_md_013 -->
```cs
{ "n|name=", "Your {NAME}", v => name = v }
// Help: -n, --name=NAME            Your NAME
```
<!-- endSnippet -->

For key/value options, use indexed placeholders:

<!-- snippet: site_docs_options_md_014 -->
```cs
{ "D:", "Define {0:KEY} and optional {1:VALUE}", (k, v) => {} }
// Help: -D[=KEY:VALUE]             Define KEY and optional VALUE
```
<!-- endSnippet -->

## Stop Parsing with `--`

The `--` token stops option parsing. Everything after `--` is treated as a positional argument:

```sh
myexe --name John -- --not-an-option -x /mnt/home
```

This is useful for passing values that start with `-` without them being interpreted as options.

## Hidden Options

Options can be hidden from help output:

<!-- snippet: site_docs_options_md_015 -->
```cs
{ "secret=", "Secret option", v => {}, true }
```
<!-- endSnippet -->

Hidden options are still functional — they just don't appear in `--help`.
Set metadata (`hidden`, `envVar`, `envVarDelimiter`) while declaring options; these settings are part of construction-time configuration.

## Environment Variable Fallback

Options can fall back to environment variables when not provided on the command line:

<!-- snippet: site_docs_options_md_016 -->
```cs
int port = 0;
var includes = new List<string>();

var app = new CommandApp("myexe")
{
    { "p|port=", "Server {PORT}", (int v) => port = v, "MY_PORT" },
    { "i|include=", "Include {PATH}", includes, "MY_INCLUDES", Path.PathSeparator },
    (ctx, _) => ValueTask.FromResult(0)
};
```
<!-- endSnippet -->

The environment variable name appears in help output:

```
  -p, --port=PORT            Server PORT [env: MY_PORT]
```

Rules:
- The environment variable is only used when the option is **not** provided on the command line.
- For value options, environment variable values go through the same parse pipeline as command-line values.
- For flag options, accepted values are the same as on the command line. A `false` value calls only a `bool` callback, and the flag does not count as used for [constraints](validation.md#option-constraints).
- The `envVarDelimiter` parameter allows splitting a single environment variable value into multiple values (e.g. `PATH`-style lists).
- Environment variable fallback is skipped when `--help` is requested.

## Next Steps

- [Commands](commands.md) — sub-commands, groups, and actions
- [Arguments](arguments.md) — positional arguments
- [Validation & Constraints](validation.md) — validate values and declare option relationships

