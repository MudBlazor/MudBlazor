using Microsoft.AspNetCore.Components;
using MudBlazor.Docs.Services;

namespace MudBlazor.Docs.Shared
{
    public partial class MainLayout : LayoutComponentBase, IDisposable
    {
        private static readonly MudTheme _defaultTheme = new();
        private MudThemeProvider _mudThemeProvider;
        private bool _preferencesApplied;
        private MudTheme _darkPaletteSource;
        private MudTheme _darkPaletteTheme;

        [Inject]
        private LayoutService LayoutService { get; set; }

        protected override void OnInitialized()
        {
            LayoutService.MajorUpdateOccurred += OnMajorUpdateOccured;
            base.OnInitialized();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                var dark = await _mudThemeProvider.GetSystemDarkModeAsync();

                LayoutService.UpdateDarkModeState(dark);

                await LayoutService.ApplyUserPreferencesAsync();

                await _mudThemeProvider.WatchSystemDarkModeAsync(LayoutService.OnSystemModeChangedAsync);

                _preferencesApplied = true;
                StateHasChanged();
            }

            await base.OnAfterRenderAsync(firstRender);
        }

        public void Dispose()
        {
            LayoutService.MajorUpdateOccurred -= OnMajorUpdateOccured;
        }

        private void OnMajorUpdateOccured(object sender, EventArgs e) => StateHasChanged();

        private MudTheme GetDarkPaletteTheme()
        {
            var source = LayoutService.CurrentTheme ?? _defaultTheme;
            if (!ReferenceEquals(source, _darkPaletteSource))
            {
                _darkPaletteSource = source;
                _darkPaletteTheme = new MudTheme
                {
                    PaletteLight = source.PaletteLight,
                    PaletteDark = source.PaletteDark,
                    Shadows = source.Shadows,
                    Typography = source.Typography,
                    LayoutProperties = source.LayoutProperties,
                    ZIndex = source.ZIndex,
                    PseudoCss = new PseudoCss { Scope = ":root[data-docs-theme=dark]" },
                };
            }

            return _darkPaletteTheme;
        }
    }
}
