using System.Diagnostics;

namespace MudBlazor.Docs.Compiler;

public class Program
{
    public static int Main(string[] args)
    {
        var stopWatch = Stopwatch.StartNew();
        // Optional arg 0: path to MudBlazor's reference assembly (stable unless the public API changes).
        var referenceAssemblyPath = args.Length > 0 ? args[0] : null;
        var tasks = new[]
        {
            Task.Run(() => new CodeSnippets().Execute()),
            Task.Run(() => new ApiDocumentationBuilder { ReferenceAssemblyPath = referenceAssemblyPath }.Execute()),
            Task.Run(() => new ExamplesMarkup().Execute()),
            Task.Run(() => new DefaultThemeCss().Execute())
        };
        var results = Task.WhenAll(tasks).GetAwaiter().GetResult();
        var success = results.All(static result => result);

        Console.WriteLine(@$"Docs.Compiler completed in {stopWatch.ElapsedMilliseconds} milliseconds.");
        return success ? 0 : 1;
    }
}
