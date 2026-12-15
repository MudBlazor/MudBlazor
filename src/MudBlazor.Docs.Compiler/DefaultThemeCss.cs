using ColorCode;

namespace MudBlazor.Docs.Compiler;

/// <summary>
/// Generates the highlighted default theme stylesheet shown on the installation page.
/// </summary>
/// <remarks>
/// The CSS comes from the same code <see cref="MudThemeProvider"/> uses at runtime, so the docs snippet cannot drift from the library defaults.
/// </remarks>
public class DefaultThemeCss
{
    public bool Execute()
    {
        try
        {
            var css = MudThemeProvider.BuildStaticStylesheet(new MudTheme());
            var formatter = new HtmlClassFormatter();
            var html = formatter.GetHtmlString(css, Languages.Css);

            var cb = new CodeBuilder();
            cb.AddLine("<div class=\"mud-codeblock\">");
            cb.AddLine(html.ToLfLineEndings());
            cb.AddLine("</div>");
            var content = cb.ToString();

            var currentContent = File.Exists(Paths.DefaultThemeCssFilePath) ? File.ReadAllText(Paths.DefaultThemeCssFilePath) : string.Empty;
            if (currentContent != content)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Paths.DefaultThemeCssFilePath)!);
                File.WriteAllText(Paths.DefaultThemeCssFilePath, content);
                Console.WriteLine("DefaultThemeCss: Updated default theme stylesheet");
            }
            else
            {
                Console.WriteLine("DefaultThemeCss: Default theme stylesheet unchanged.");
            }

            return true;
        }
        catch (Exception e)
        {
            Console.WriteLine(@$"Error generating {Paths.DefaultThemeCssFilePath} : {e.Message}");
            return false;
        }
    }
}
