using System.Text.RegularExpressions;

namespace MudBlazor.Docs.Compiler;

/// <summary>
/// A custom property declared in a stylesheet partial, with its default value.
/// </summary>
/// <param name="Name">The property name, such as <c>--mud-palette-primary</c>.</param>
/// <param name="Value">The declared value.</param>
/// <param name="Note">The source comment that explains the property, if any.</param>
/// <param name="Source">The partial that declares the property, relative to the styles directory.</param>
public sealed record ParsedCssVariable(string Name, string Value, string? Note, string Source);

/// <summary>
/// The custom properties that the docs list under one heading.
/// </summary>
/// <param name="Name">The heading, taken from a source comment or from the file name.</param>
/// <param name="Variables">The properties in source order.</param>
public sealed record ParsedCssVariableGroup(string Name, List<ParsedCssVariable> Variables);

/// <summary>
/// Generates the list of CSS variables the docs show, from the <c>:where(:root)</c> blocks in MudBlazor's SCSS partials.
/// </summary>
/// <remarks>
/// The partials are parsed instead of the compiled stylesheet, because that file only exists after the asset build, and minifying it drops the comments the groups come from.
/// </remarks>
public partial class CssVariables
{
    private const string EntryStylesheet = "MudBlazor.scss";
    private const string BlockMarker = ":where(:root";

    public bool Execute()
    {
        try
        {
            var code = Generate(ParseDirectory(Paths.StylesDirPath, Console.WriteLine));
            var currentCode = File.Exists(Paths.CssVariablesFilePath) ? File.ReadAllText(Paths.CssVariablesFilePath) : string.Empty;
            if (currentCode != code)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Paths.CssVariablesFilePath)!);
                File.WriteAllText(Paths.CssVariablesFilePath, code);
                Console.WriteLine("CssVariables: Updated CssVariables.generated.cs");
            }
            else
            {
                Console.WriteLine("CssVariables: CssVariables.generated.cs content unchanged.");
            }

            return true;
        }
        catch (InvalidDataException e)
        {
            // Already in MSBuild's canonical form, so the build reports the file and line.
            Console.WriteLine(e.Message);
            return false;
        }
        catch (Exception e)
        {
            Console.WriteLine(@$"Error generating {Paths.CssVariablesFilePath} : {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// Parses every partial under the styles directory, in the order the entry stylesheet loads them.
    /// </summary>
    /// <remarks>
    /// Groups with the same name in different partials become one group.
    /// A property declared more than once keeps its first place and takes the last value, as the cascade does.
    /// </remarks>
    /// <param name="stylesDirPath">The directory that holds the entry stylesheet.</param>
    /// <param name="warn">Receives warnings in MSBuild's canonical form.</param>
    public static List<ParsedCssVariableGroup> ParseDirectory(string stylesDirPath, Action<string>? warn = null)
    {
        var entryPath = Path.Join(stylesDirPath, EntryStylesheet);
        var entry = File.Exists(entryPath) ? File.ReadAllText(entryPath) : string.Empty;
        var groups = new GroupList();

        var files = Directory.EnumerateFiles(stylesDirPath, "*.scss", SearchOption.AllDirectories)
            .Select(path => (Path: path, Source: Path.GetRelativePath(stylesDirPath, path).Replace('\\', '/')))
            .OrderBy(file => LoadOrder(entry, file.Source))
            .ThenBy(file => file.Source, StringComparer.Ordinal);
        foreach (var file in files)
        {
            Parse(groups, File.ReadAllText(file.Path), file.Source, file.Path, warn);
        }

        return groups.Groups;
    }

    /// <summary>
    /// Returns the custom properties declared in the top-level <c>:where(:root)</c> and <c>:where(:root, :host)</c> blocks of a partial.
    /// </summary>
    /// <remarks>
    /// A comment line that follows a blank line or the block's opening and doesn't end with a period starts a group with that name, and may be followed by one blank line.
    /// Any other comment directly above a declaration, or after it on the same line, becomes that property's note.
    /// Declarations before the first heading of a block form a group named after the file.
    /// Declarations inside a Sass directive such as <c>@each</c>, or with interpolation, have no single value to show, so they are skipped with one warning per file.
    /// </remarks>
    /// <param name="scss">The partial's text.</param>
    /// <param name="source">The partial's path relative to the styles directory.</param>
    /// <param name="path">The path to report in warnings and errors, or <c>null</c> to report <paramref name="source"/>.</param>
    /// <param name="warn">Receives warnings in MSBuild's canonical form.</param>
    /// <exception cref="InvalidDataException">A block has a shape or a line the generator can't read. The message is in MSBuild's canonical error form.</exception>
    public static List<ParsedCssVariableGroup> Parse(string scss, string source, string? path = null, Action<string>? warn = null)
    {
        var groups = new GroupList();
        Parse(groups, scss, source, path, warn);
        return groups.Groups;
    }

    private static void Parse(GroupList groups, string scss, string source, string? path, Action<string>? warn)
    {
        path ??= source;
        string? group = null;
        string? heading = null;
        var blankLinesAfterHeading = 0;
        var comments = new List<string>();
        var afterBreak = false;
        // 0 outside a block, 1 directly inside it, more inside a Sass directive.
        var depth = 0;
        var skipped = 0;
        var firstSkippedLine = 0;
        var lineNumber = 0;

        foreach (var rawLine in scss.Split('\n'))
        {
            lineNumber++;
            var line = rawLine.Trim();
            var isComment = line.StartsWith("//", StringComparison.Ordinal);

            if (!isComment && line.Contains(BlockMarker, StringComparison.Ordinal))
            {
                if (depth != 0 || !BlockStartRegularExpression().IsMatch(rawLine.TrimEnd()))
                {
                    throw Error(path, lineNumber, $"a block of CSS variable defaults must open with an unindented \":where(:root) {{\" or \":where(:root, :host) {{\" line of its own, so the docs can list it. Found: {line}");
                }

                depth = 1;
                group = null;
                heading = null;
                comments.Clear();
                afterBreak = true;
                continue;
            }

            if (depth == 0)
            {
                continue;
            }

            if (depth > 1)
            {
                // Inside a Sass directive only the braces matter.
                if (line.StartsWith("--", StringComparison.Ordinal))
                {
                    Skip();
                }

                if (!isComment)
                {
                    depth += (line.EndsWith('{') ? 1 : 0) - (line.StartsWith('}') ? 1 : 0);
                }
            }
            else if (line == "}")
            {
                depth = 0;
            }
            else if (line.Length == 0)
            {
                comments.Clear();
                if (heading is not null && ++blankLinesAfterHeading > 1)
                {
                    heading = null;
                }

                afterBreak = true;
            }
            else if (isComment)
            {
                var comment = line.TrimStart('/').Trim();
                if (afterBreak && heading is null && !comment.EndsWith('.'))
                {
                    heading = comment;
                    blankLinesAfterHeading = 0;
                }
                else
                {
                    comments.Add(comment);
                }

                afterBreak = false;
            }
            else if (line.StartsWith('@'))
            {
                // A directive can emit declarations, but not ones with a single value to list.
                comments.Clear();
                if (line.EndsWith('{'))
                {
                    depth++;
                }
                else
                {
                    Skip();
                }
            }
            else if (line.StartsWith("--", StringComparison.Ordinal) && line.Contains("#{", StringComparison.Ordinal))
            {
                Skip();
                comments.Clear();
            }
            else if (DeclarationRegularExpression().Match(line) is { Success: true } match)
            {
                if (heading is not null)
                {
                    group = heading;
                    heading = null;
                }

                if (match.Groups["note"].Success)
                {
                    comments.Add(match.Groups["note"].Value);
                }

                group ??= NameFromFile(source);
                groups.Add(group, new ParsedCssVariable(match.Groups["name"].Value, match.Groups["value"].Value, comments.Count > 0 ? string.Join(' ', comments) : null, source));
                comments.Clear();
                afterBreak = false;
            }
            else
            {
                throw Error(path, lineNumber, $"a :where(:root) block may only hold // comments, Sass directives and single-line custom property declarations, so the docs can list them. Found: {line}");
            }
        }

        if (skipped > 0)
        {
            warn?.Invoke($"{path}({firstSkippedLine}): warning MUDDOCS001: {skipped} line(s) in a Sass directive or with interpolation declare CSS variables that the docs' CSS variables page does not list.");
        }

        void Skip()
        {
            if (skipped++ == 0)
            {
                firstSkippedLine = lineNumber;
            }
        }
    }

    /// <summary>
    /// Writes the groups as the generated half of the docs' <c>CssVariables</c> class.
    /// </summary>
    public static string Generate(IEnumerable<ParsedCssVariableGroup> groups)
    {
        var cb = new CodeBuilder();
        cb.AddHeader();
        cb.AddLine("using System.Collections.Generic;");
        cb.AddLine();
        cb.AddLine("namespace MudBlazor.Docs.Models");
        cb.AddLine("{");
        cb.IndentLevel++;
        cb.AddLine("[System.CodeDom.Compiler.GeneratedCodeAttribute(\"MudBlazor.Docs.Compiler\", \"0.0.0.0\")]");
        cb.AddLine("public static partial class CssVariables");
        cb.AddLine("{");
        cb.IndentLevel++;
        cb.AddLine("public static IReadOnlyList<CssVariableGroup> Groups { get; } =");
        cb.AddLine("[");
        cb.IndentLevel++;
        foreach (var group in groups)
        {
            cb.AddLine($"new({Literal(group.Name)},");
            cb.AddLine("[");
            cb.IndentLevel++;
            foreach (var variable in group.Variables)
            {
                cb.AddLine($"new({Literal(variable.Name)}, {Literal(variable.Value)}, {Literal(variable.Note)}, {Literal(variable.Source)}),");
            }

            cb.IndentLevel--;
            cb.AddLine("]),");
        }

        cb.IndentLevel--;
        cb.AddLine("];");
        cb.IndentLevel--;
        cb.AddLine("}");
        cb.IndentLevel--;
        cb.AddLine("}");
        return cb.ToString();
    }

    private static InvalidDataException Error(string path, int lineNumber, string message)
    {
        return new InvalidDataException($"{path}({lineNumber}): error MUDDOCS002: {message}");
    }

    // Partials the entry stylesheet doesn't name directly sort last.
    private static int LoadOrder(string entry, string source)
    {
        var withoutExtension = source[..^".scss".Length];
        var directory = withoutExtension[..(withoutExtension.LastIndexOf('/') + 1)];
        var fileName = withoutExtension[directory.Length..];
        foreach (var name in new[] { fileName, fileName.TrimStart('_') })
        {
            var index = entry.IndexOf($"'{directory}{name}'", StringComparison.Ordinal);
            if (index >= 0)
            {
                return index;
            }
        }

        return int.MaxValue;
    }

    private static string NameFromFile(string source)
    {
        var name = Path.GetFileNameWithoutExtension(source).TrimStart('_').Replace('-', ' ');
        return name.Length == 0 ? source : char.ToUpperInvariant(name[0]) + name[1..];
    }

    private static string Literal(string? value)
    {
        return value is null ? "null" : $"\"{value.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"";
    }

    [GeneratedRegex(@"^:where\(:root(,\s*:host)?\)\s*\{$")]
    private static partial Regex BlockStartRegularExpression();

    [GeneratedRegex(@"^(?<name>--[A-Za-z0-9_-]+)\s*:\s*(?<value>[^;]+?)\s*;(?:\s*//\s*(?<note>.*))?$")]
    private static partial Regex DeclarationRegularExpression();

    /// <summary>
    /// Keeps group names and property names unique while groups are collected.
    /// </summary>
    private sealed class GroupList
    {
        private readonly Dictionary<string, ParsedCssVariableGroup> _groupsByName = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, ParsedCssVariableGroup> _groupsByVariable = new(StringComparer.Ordinal);

        public List<ParsedCssVariableGroup> Groups { get; } = [];

        public void Add(string groupName, ParsedCssVariable variable)
        {
            if (_groupsByVariable.TryGetValue(variable.Name, out var declaredIn))
            {
                declaredIn.Variables[declaredIn.Variables.FindIndex(existing => existing.Name == variable.Name)] = variable;
                return;
            }

            if (!_groupsByName.TryGetValue(groupName, out var group))
            {
                group = new ParsedCssVariableGroup(groupName, []);
                _groupsByName.Add(groupName, group);
                Groups.Add(group);
            }

            group.Variables.Add(variable);
            _groupsByVariable.Add(variable.Name, group);
        }
    }
}
