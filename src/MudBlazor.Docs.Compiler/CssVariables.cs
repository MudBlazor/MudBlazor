using System.Text.RegularExpressions;

namespace MudBlazor.Docs.Compiler;

/// <summary>
/// A custom property declared in a stylesheet partial, with its default value.
/// </summary>
/// <param name="Name">The property name, such as <c>--mud-palette-primary</c>.</param>
/// <param name="Value">The declared value.</param>
/// <param name="Note">The source comment that explains the property, if any.</param>
public sealed record ParsedCssVariable(string Name, string Value, string? Note);

/// <summary>
/// A run of custom properties that the docs list under one heading.
/// </summary>
/// <param name="Name">The heading, taken from a source comment or from the file name.</param>
/// <param name="Source">The partial's path relative to the styles directory.</param>
/// <param name="Variables">The properties in source order.</param>
public sealed record ParsedCssVariableGroup(string Name, string Source, List<ParsedCssVariable> Variables);

/// <summary>
/// Generates the list of CSS variables the docs show, from the <c>:where(:root)</c> blocks in MudBlazor's SCSS partials.
/// </summary>
/// <remarks>
/// The partials are parsed instead of the compiled stylesheet, because that file only exists after the asset build, and minifying it drops the comments the groups come from.
/// </remarks>
public partial class CssVariables
{
    private const string EntryStylesheet = "MudBlazor.scss";

    public bool Execute()
    {
        try
        {
            var code = Generate(ParseDirectory(Paths.StylesDirPath));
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
        catch (Exception e)
        {
            Console.WriteLine(@$"Error generating {Paths.CssVariablesFilePath} : {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// Parses every partial under the styles directory, in the order the entry stylesheet loads them.
    /// </summary>
    public static List<ParsedCssVariableGroup> ParseDirectory(string stylesDirPath)
    {
        var entryPath = Path.Join(stylesDirPath, EntryStylesheet);
        var entry = File.Exists(entryPath) ? File.ReadAllText(entryPath) : string.Empty;

        return Directory.EnumerateFiles(stylesDirPath, "*.scss", SearchOption.AllDirectories)
            .Select(path => (Path: path, Source: Path.GetRelativePath(stylesDirPath, path).Replace('\\', '/')))
            .OrderBy(file => LoadOrder(entry, file.Source))
            .ThenBy(file => file.Source, StringComparer.Ordinal)
            .SelectMany(file => Parse(File.ReadAllText(file.Path), file.Source))
            .ToList();
    }

    /// <summary>
    /// Returns the custom properties declared in the top-level <c>:where(:root)</c> blocks of a partial.
    /// </summary>
    /// <remarks>
    /// A comment line that follows a blank line or the block's opening and doesn't end with a period starts a group with that name.
    /// Any other comment directly above a declaration, or after it on the same line, becomes that property's note.
    /// Declarations before the first heading form a group named after the file.
    /// </remarks>
    /// <exception cref="InvalidDataException">A block holds something other than literal single-line declarations and comments.</exception>
    public static List<ParsedCssVariableGroup> Parse(string scss, string source)
    {
        var groups = new List<ParsedCssVariableGroup>();
        ParsedCssVariableGroup? group = null;
        var comments = new List<string>();
        var inBlock = false;
        var commentsFollowBreak = false;
        var afterBreak = false;
        var lineNumber = 0;

        foreach (var rawLine in scss.Split('\n'))
        {
            lineNumber++;
            var line = rawLine.Trim();

            if (!inBlock)
            {
                if (BlockStartRegularExpression().IsMatch(rawLine.TrimEnd()))
                {
                    inBlock = true;
                    group = null;
                    comments.Clear();
                    afterBreak = true;
                }

                continue;
            }

            if (line == "}")
            {
                inBlock = false;
            }
            else if (line.Length == 0)
            {
                comments.Clear();
                afterBreak = true;
            }
            else if (line.StartsWith("//", StringComparison.Ordinal))
            {
                if (comments.Count == 0)
                {
                    commentsFollowBreak = afterBreak;
                }

                comments.Add(line.TrimStart('/').Trim());
                afterBreak = false;
            }
            else if (DeclarationRegularExpression().Match(line) is { Success: true } match
                     && !match.Groups["value"].Value.Contains('$')
                     && !match.Groups["value"].Value.Contains("#{", StringComparison.Ordinal))
            {
                var notes = new List<string>();
                if (comments.Count > 0 && commentsFollowBreak && !comments[0].EndsWith('.'))
                {
                    group = new ParsedCssVariableGroup(comments[0], source, []);
                    groups.Add(group);
                    comments.RemoveAt(0);
                }

                notes.AddRange(comments);

                if (match.Groups["note"].Success)
                {
                    notes.Add(match.Groups["note"].Value);
                }

                if (group is null)
                {
                    group = new ParsedCssVariableGroup(NameFromFile(source), source, []);
                    groups.Add(group);
                }

                group.Variables.Add(new ParsedCssVariable(match.Groups["name"].Value, match.Groups["value"].Value, notes.Count > 0 ? string.Join(' ', notes) : null));
                comments.Clear();
                afterBreak = false;
            }
            else
            {
                throw new InvalidDataException($"{source}({lineNumber}): a :where(:root) block may only hold // comments and single-line custom property declarations with literal values, so the docs can list them. Found: {line}");
            }
        }

        return groups;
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
            cb.AddLine($"new({Literal(group.Name)}, {Literal(group.Source)},");
            cb.AddLine("[");
            cb.IndentLevel++;
            foreach (var variable in group.Variables)
            {
                cb.AddLine($"new({Literal(variable.Name)}, {Literal(variable.Value)}, {Literal(variable.Note)}),");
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

    [GeneratedRegex(@"^:where\(\s*:root\b[^{]*\)\s*\{$")]
    private static partial Regex BlockStartRegularExpression();

    [GeneratedRegex(@"^(?<name>--[A-Za-z0-9_-]+)\s*:\s*(?<value>[^;]+?)\s*;(?:\s*//\s*(?<note>.*))?$")]
    private static partial Regex DeclarationRegularExpression();
}
