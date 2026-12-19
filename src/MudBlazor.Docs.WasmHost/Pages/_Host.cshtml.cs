using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;

namespace MudBlazor.Docs.WasmHost.Pages;

[OutputCache(PolicyName = "Docs")]
public class HostModel : PageModel
{
    public void OnGet()
    {
    }
}
