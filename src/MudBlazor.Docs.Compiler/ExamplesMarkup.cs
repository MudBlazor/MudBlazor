using System.Collections.Concurrent;
using System.Text;
using System.Text.RegularExpressions;
using ColorCode;

namespace MudBlazor.Docs.Compiler
{
    public partial class ExamplesMarkup
    {
        public bool Execute()
        {
            var newFiles = new ConcurrentBag<string>();
            var success = true;
            var noOfFilesUpdated = 0;
            var noOfFilesCreated = 0;

            try
            {
                var lastCheckedTime = new DateTime();
                if (File.Exists(Paths.NewFilesToBuildPath))
                {
                    var lastNewFilesToBuild = new FileInfo(Paths.NewFilesToBuildPath);
                    lastCheckedTime = lastNewFilesToBuild.LastWriteTime;
                }

                var directoryInfo = new DirectoryInfo(Paths.DocsDirPath);
                var exampleFiles = directoryInfo.GetFiles("*.razor", SearchOption.AllDirectories)
                    .Where(entry => !entry.Name.EndsWith("Code.razor") && entry.Name.Contains(Paths.ExampleDiscriminator))
                    .ToList();

                Parallel.ForEach(
                    exampleFiles,
                    () => new HtmlClassFormatter(),
                    (entry, _, formatter) =>
                    {
                        var markupPath = entry.FullName.Replace("Examples", "Code").Replace(".razor", "Code.html");
                        if (entry.LastWriteTime < lastCheckedTime && File.Exists(markupPath))
                        {
                            return formatter;
                        }

                        var markupDir = Path.GetDirectoryName(markupPath) ?? string.Empty;
                        if (!Directory.Exists(markupDir))
                        {
                            Directory.CreateDirectory(markupDir);
                        }

                        var src = StripComponentSource(entry.FullName);
                        var blocks = src.Split("@code");
                        var blocks0 = DocsFrameEndTagRegularExpression().Replace(blocks[0], string.Empty)
                            .Replace("@", "PlaceholdeR")
                            .Trim();

                        // Note: the @ creates problems and thus we replace it with an unlikely placeholder and in the markup replace back.
                        var html = formatter.GetHtmlString(blocks0, Languages.Html).Replace("PlaceholdeR", "@");
                        html = AttributePostprocessing(html).Replace("@", "<span class=\"atSign\">&#64;</span>");

                        var currentCode = string.Empty;
                        if (File.Exists(markupPath))
                        {
                            currentCode = File.ReadAllText(markupPath);
                        }

                        var cb = new CodeBuilder();
                        // cb.AddLine("@* Auto-generated markup. Any changes will be overwritten *@");
                        // cb.AddLine("@namespace MudBlazor.Docs.Examples.Markup");
                        cb.AddLine("<div class=\"mud-codeblock\">");
                        cb.AddLine(html.ToLfLineEndings());
                        if (blocks.Length == 2)
                        {
                            cb.AddLine(
                                formatter.GetHtmlString("@code" + blocks[1], Languages.CSharp)
                                    .Replace("@", "<span class=\"atSign\">&#64;</span>")
                                    .ToLfLineEndings());
                        }

                        cb.AddLine("</div>");

                        var generatedCode = cb.ToString();
                        if (currentCode != generatedCode)
                        {
                            File.WriteAllText(markupPath, generatedCode);
                            if (currentCode == string.Empty)
                            {
                                newFiles.Add(markupPath);
                                Interlocked.Increment(ref noOfFilesCreated);
                            }
                            else
                            {
                                Interlocked.Increment(ref noOfFilesUpdated);
                            }
                        }

                        return formatter;
                    },
                    _ => { });

                var newFilesContent = new StringBuilder();
                foreach (var file in newFiles.OrderBy(static f => f, StringComparer.Ordinal))
                {
                    newFilesContent.AppendLine(file);
                }

                File.WriteAllText(Paths.NewFilesToBuildPath, newFilesContent.ToString());
            }
            catch (Exception e)
            {
                Console.WriteLine(@$"Error generating examples markup : {e.Message}");
                success = false;
            }

            Console.WriteLine(@$"Docs.Compiler markup: updated {noOfFilesUpdated} files, generated {noOfFilesCreated} new files");
            return success;
        }

        private static string StripComponentSource(string path)
        {
            var source = File.ReadAllText(path, Encoding.UTF8);
            source = NamespaceLayoutOrPageRegularExpression().Replace(source, string.Empty);
            return source.Trim();
        }

        public static string AttributePostprocessing(string html)
        {
            return HtmlAttributeValueSpanRegularExpression().Replace(html, match =>
            {
                var value = match.Groups["value"].Value;
                return
                    $@"<span class=""quot"">&quot;</span>{AttributeValuePostprocessing(value)}<span class=""quot"">&quot;</span>";
            });
        }

        private static string AttributeValuePostprocessing(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return value;
            if (value is "true" or "false")
                return $"<span class=\"keyword\">{value}</span>";
            if (AlphanumericDotAlphanumericRegularExpression().IsMatch(value))
            {
                var tokens = value.Split('.');
                return $"<span class=\"enum\">{tokens[0]}</span><span class=\"enumValue\">.{tokens[1]}</span>";
            }

            if (AlphanumericRegularExpression().IsMatch(value))
            {
                return $"<span class=\"sharpVariable\">{value}</span>";
            }

            return $"<span class=\"htmlAttributeValue\">{value}</span>";
        }

        [GeneratedRegex(@"</?DocsFrame>")]
        private static partial Regex DocsFrameEndTagRegularExpression();

        [GeneratedRegex("@(namespace|layout|page) .+?\n")]
        private static partial Regex NamespaceLayoutOrPageRegularExpression();

        [GeneratedRegex(@"<span class=""htmlAttributeValue"">&quot;(?'value'.*?)&quot;</span>")]
        private static partial Regex HtmlAttributeValueSpanRegularExpression();

        [GeneratedRegex("^[A-Z][A-Za-z0-9]+[.][A-Za-z][A-Za-z0-9]+$")]
        private static partial Regex AlphanumericDotAlphanumericRegularExpression();

        [GeneratedRegex("^@[A-Za-z0-9]+$")]
        private static partial Regex AlphanumericRegularExpression();
    }
}
