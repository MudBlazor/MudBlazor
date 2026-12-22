# AGENTS.md - AI Coding Agent Guide for MudBlazor

## Change Type Matrix

| Change type | Common locations | Verification | Notes |
| --- | --- | --- | --- |
| Component C#/Razor behavior | `src/MudBlazor`, `src/MudBlazor.UnitTests*` | Filtered `dotnet test` on `MudBlazor.UnitTests.csproj` | Use `-p:SkipBunCompile=true` unless assets are affected. |
| Component public API | Component, tests, docs | Unit tests plus relevant docs validation | XML docs and `[Category(...)]` are required. |
| Docs page/example | `src/MudBlazor.Docs*` | Relevant docs build or generated docs tests | Do not edit generated docs tests. |
| TS/style/assets | `TScripts`, styles, `wwwroot`, asset inputs | Normal scoped build | Do not use `-p:SkipBunCompile=true`. |
| Analyzer/code fix | `src/MudBlazor.Analyzers*` | Filtered analyzer tests | Keep diagnostics, fixes, and tests aligned. |
| Metadata/prose only | Root markdown, `.github` text | No `dotnet` verification | Do not run build/test/format for prose-only changes. |

## Scope and Workflow

### Keep changes focused
- Target specific projects only. Solution-wide commands are too slow unless explicitly requested.
- Keep diffs small and focused. Avoid repo-wide rewrites unless explicitly asked.
- Prefer targeted, non-breaking changes unless the task explicitly requires broader or breaking work.
- If broader follow-up improvements are identified, suggest them for a separate PR instead of expanding the current diff.
- Do not add new heavy dependencies or packages without approval.
- Do not make speculative large changes when the intent is unclear. Ask a clarifying question or propose a short plan instead.

### Default working rules
- Follow `src/.editorconfig`.
- Treat warnings as errors. Do not ignore analyzer warnings.
- Do not make `dotnet clean` part of the normal local loop. Use it only when incremental build state is clearly stale or corrupted.
- Incremental builds can miss a missing `using` directive that CI's clean build rejects with `CS0246`. When a change references a type from a namespace not already imported in that file, verify the namespace (many types such as `FormFieldChangedEventArgs` live in `MudBlazor.Utilities`, not `MudBlazor`) before finishing.
- Pass MSBuild properties as `-p:Name=value`, not `/p:Name=value`. Git Bash rewrites `/p:` arguments into paths.
- Prefer a single scoped `dotnet build` or `dotnet test` command as the first verification step. Split build and test only when you will reuse the build outputs for multiple test runs.
- Do not build `src/MudBlazor/MudBlazor.csproj` immediately before testing `src/MudBlazor.UnitTests/MudBlazor.UnitTests.csproj`; the test project already builds `MudBlazor`, `MudBlazor.UnitTests.Shared`, and `MudBlazor.UnitTests.Viewer`.

## Before Editing

- Search for existing patterns before adding helpers, abstractions, or new APIs.

## Repository Layout

- `src/` contains the product code and nearly all project work. Expect the main library, docs app, tests, analyzers, benchmarks, and related support projects to live here.
- `src/MudBlazor/` is the core component library. Most component, utility, styling, `TScripts`, and `wwwroot` changes land here.
- `src/MudBlazor.UnitTests*` contains test projects and test support code. Look here for component tests, shared test infrastructure, viewer-only helpers, and docs-related tests.
- `src/MudBlazor.Docs*` contains the documentation site, examples, and docs build support. Update docs here when component behavior or public API changes.
- `src/MudBlazor.Analyzers*` contains analyzer, code-fix, and analyzer-test projects.
- Repo-wide build configuration is centered in `src/`, especially `src/Directory.Build.*` and `src/.editorconfig`.
- Tooling and automation live primarily in `tools/`, `.config/`, and `.github/`.
- Treat `bin/`, `obj/`, `TestResults/`, generated files, and similar outputs as build artifacts unless the task explicitly targets them.

## Environment Requirements

- `global.json` pins the .NET SDK feature band; use an SDK from that band to restore, build, and test this repository. If commands fail with SDK resolution errors, compare `dotnet --version` against `global.json`.
- The library targets `net8.0`, `net9.0`, `net10.0`, and `net11.0`.

## Scoped Commands and Verification

### Project targets
- Components: `src/MudBlazor/MudBlazor.csproj` and `src/MudBlazor.UnitTests/MudBlazor.UnitTests.csproj`
- Docs: `src/MudBlazor.Docs.Compiler/MudBlazor.Docs.Compiler.csproj`, `src/MudBlazor.Docs/MudBlazor.Docs.csproj`, `src/MudBlazor.Docs.Server/MudBlazor.Docs.Server.csproj`, and `src/MudBlazor.Docs.WasmHost/MudBlazor.Docs.WasmHost.csproj`
- Docs tests: `src/MudBlazor.UnitTests.Docs/MudBlazor.UnitTests.Docs.csproj`
- Analyzers and code fixes: `src/MudBlazor.Analyzers/MudBlazor.Analyzers.csproj`, `src/MudBlazor.Analyzers.CodeFixes/MudBlazor.Analyzers.CodeFixes.csproj`, and `src/MudBlazor.UnitTests.Analyzers/MudBlazor.UnitTests.Analyzers.csproj`

### Choose the smallest valid verification loop
- For repository metadata or prose-only changes outside the build inputs, such as `README.md`, `CHANGELOG.md`, or `.github/` text-only edits: do not run `dotnet`.
- For component `.cs` or `.razor` changes with behavior coverage: use the default local loop below, a single filtered `dotnet test` against `src/MudBlazor.UnitTests/MudBlazor.UnitTests.csproj` with `-p:SkipBunCompile=true`.
- For component `.cs` or `.razor` changes that only need compile validation: build one framework with `dotnet build src/MudBlazor/MudBlazor.csproj -f net11.0 -p:SkipBunCompile=true`. The library multi-targets net8.0/net9.0/net10.0/net11.0; `-f` compiles just one for a faster check, and PR CI compiles all of them.
- For `TScripts` or `Styles`: run a normal scoped project build.
- For docs changes: build the relevant docs project. Avoid docs host run loops during agent verification.
- To check whether current `dev` already contains a fix, use https://dev.mudblazor.com, which is continuously deployed from `dev`, before building anything locally. mudblazor.com tracks the latest release. Both serve crawler-prerendered pages to `HeadlessChrome` user agents, so set a desktop user agent when driving them from a headless browser.
- For docs example or API-page changes that need parity with CI, run `dotnet test --project src/MudBlazor.UnitTests.Docs/MudBlazor.UnitTests.Docs.csproj -p:GenerateDocsTests=true`.
- For analyzer or code-fix changes: run a single filtered `dotnet test --project ... -- --filter ...` against `src/MudBlazor.UnitTests.Analyzers/MudBlazor.UnitTests.Analyzers.csproj`.

### Restore
Do not run restore automatically at the start of every session. Reuse existing assets in the working tree.

Run restore only when restore inputs changed (`*.csproj`, `src/Directory.Build.*`, or NuGet configuration files), when the target project's `obj/project.assets.json` is missing, or when a `--no-restore` build or test fails because restore data is stale. Restore only the project graph you are about to validate, for example `dotnet restore src/MudBlazor.UnitTests/MudBlazor.UnitTests.csproj`.

If `.config/dotnet-tools.json` changes, run `dotnet tool restore --tool-manifest .config/dotnet-tools.json`.

If `src/package.json`, `src/bun.lock`, `src/.oxlintrc.json`, `src/Directory.Build.props`, any `tsconfig.json`, `src/MudBlazor/bunfig.toml`, `src/MudBlazor/test-setup.ts`, or a project's build script (`build.mjs` or `build.mts`) changes, run a normal scoped build without `SkipBunCompile` for the affected project so the frontend asset pipeline runs.

### Default local loop for C# or Razor component changes

- For a single validation pass, prefer one filtered `dotnet test` command. This builds the component library plus the relevant test graph and runs the selected tests in one invocation.
- Use `-p:SkipBunCompile=true` in this loop because it targets C#, Razor, and test validation that does not depend on regenerated frontend assets.
- This repository uses Microsoft.Testing.Platform via `global.json`, so pass runner-specific options after `--` and use `--hangdump`/`--hangdump-timeout`; the test app rejects VSTest `--blame-hang` flags as unknown options.
- "Zero tests ran" means the filter or a runner flag was wrong; treat it as a failed run, not a passing one.
- Do not pipe `dotnet` output through filters such as `tail`; that masks the exit code. Read the log for `Build succeeded`, `error CS`, or the test summary instead.
- On Windows, leftover `MudBlazor.UnitTests.exe` test hosts lock output assemblies and fail the build with `MSB3027`. Before rebuilding, stop only this checkout's hosts by running this PowerShell from the repository root: `Get-Process MudBlazor.UnitTests -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$PWD\src\*" } | Stop-Process -Force`. Killing by name alone ends test runs in other worktrees; the `src\` segment keeps a main checkout from matching worktrees nested inside it.

```bash
dotnet test --project src/MudBlazor.UnitTests/MudBlazor.UnitTests.csproj --no-restore -p:SkipBunCompile=true -- --filter "FullyQualifiedName~MenuTests" --output Normal --no-ansi --hangdump --hangdump-timeout 30s
```

- If you expect to run multiple filtered test commands against the same edits, build once and then reuse the outputs with `--no-build`:

```bash
dotnet build src/MudBlazor.UnitTests/MudBlazor.UnitTests.csproj --no-restore -p:SkipBunCompile=true --nologo
dotnet test --project src/MudBlazor.UnitTests/MudBlazor.UnitTests.csproj --no-build --no-restore -- --filter "FullyQualifiedName~MenuTests" --output Normal --no-ansi --hangdump --hangdump-timeout 30s
dotnet test --project src/MudBlazor.UnitTests/MudBlazor.UnitTests.csproj --no-build --no-restore -- --filter "FullyQualifiedName~PopoverTests" --output Normal --no-ansi --hangdump --hangdump-timeout 30s
```

### Bun
- Frontend asset builds use the local `bundotnet.cli` tool from `.config/dotnet-tools.json`, not a separately installed global Bun. If Bun-related commands fail after tool or config changes, re-run the tool restore.
- `-p:SkipBunCompile=true` skips the Bun-driven frontend asset compilation that normally runs during build. Use it for C#, Razor, test, and documentation changes that do not depend on regenerated frontend assets.
- Do not use it when changes touch `TScripts`, styles, CSS, SCSS, asset-pipeline inputs such as `src/package.json` or `src/bun.lock`, or when verification depends on rebuilt JavaScript, CSS, or other static assets. When unsure, run the normal scoped build without it.
- The Viewer and both docs hosts serve the gitignored `MudBlazor.min.js` and `MudBlazor.min.css`, which only a build without `SkipBunCompile` produces. `dotnet clean` deletes them, and `-f` with a framework other than `PrimaryTargetFramework` (currently `net11.0`) skips the asset build. A page that logs "MudBlazor's JavaScript was not found" or `'mudPopover' was undefined` is missing them.

### Formatting
Once, at the very end of the task, run CI's format check without `--verify-no-changes` so it fixes the files. Run it from the repository root and pass the changed files under `src/`:

```bash
dotnet format src --no-restore --include src/MudBlazor/Components/List/MudListItem.razor.cs src/MudBlazor.UnitTests/Components/ListTests.cs
```

It covers whitespace, charset, `using` order, and IDE style rules, so `dotnet format whitespace` alone is not enough. It loads the whole solution, which takes a minute or two, so do not run it during the normal edit-build-test loop. If it reports projects without restore assets, run `dotnet restore src/MudBlazor.slnx` first.

New `.cs` files must be UTF-8 with a BOM (`charset = utf-8-bom` in `src/.editorconfig`) and LF line endings. Most agent file-writing tools create files without a BOM, which fails CI with `error CHARSET`; the format pass adds it.

If `src/.editorconfig` changed, format the whole tree with `dotnet format src --no-restore`.

## Component Authoring Rules

### Parameters and state
- Component parameters must be auto-properties only. Do not put logic in getters or setters.
- Do not overwrite component parameters directly. Read the backing `ParameterState<T>` through `.Value` and update it with `SetValueAsync`.
- Do not set other component parameters via `@ref` (`BL0005`). Use declarative binding instead.
- Use `ParameterState<T>` for parameter updates and change handlers.
- Parameters managed through the parameter-state framework should be annotated with `[Parameter, ParameterState]`.
- `SetValueAsync` stores the value in the `ParameterState` and invokes the `*Changed` callback. It does not write the `[Parameter]` property, run the change handler, or render. After calling it from a `[JSInvokable]` method, call `StateHasChanged`. From a timer or service event, run both on the dispatcher: `await InvokeAsync(async () => { await _state.SetValueAsync(value); StateHasChanged(); })`.
- A collection mutated in place and passed back as the same instance looks unchanged to `ParameterState`, so the change handler doesn't run. Pass a new instance.
- In new code, give a `CascadingValue` whose value never changes, such as `Value="this"`, `IsFixed="true"`. Descendants that read a fixed cascade don't re-render with the parent, so re-render them from a change handler when parameters they display change, as `MudChipSet.RenderChips` and `MudList.Update` do.

### Rendering and events
- A handler bound in a component's markup re-renders that component after it runs. Wrap handlers that only forward an event or rarely change state in `this.AsNonRenderingEventHandler(...)` (`EventUtil`), and render explicitly when they do change state.
- A child re-renders whenever its parent does if any parameter has a type Blazor doesn't treat as immutable, such as a collection, tuple, delegate, `RenderFragment`, or any class, even when the same instance is passed again. Prefer strings, primitives, and enums for parameters that change rarely.
- Use `default` for an absent `EventCallback`, not `EventCallback.Empty`. `Empty` holds a no-op delegate, so Blazor still attaches a DOM listener, and on Blazor Server every such event costs a round trip.
- Generate fallback element IDs lazily (`_id ??= Identifier.Create(...)`) rather than in field initializers when the ID is only used conditionally or can be overridden via `UserAttributes`.

### Root element
- A library component renders its own root element. Do not wrap it in `MudElement`; that is a public component for consumers, and inside the library it costs a second component per instance for one tag. See [Avoid thousands of component instances](https://learn.microsoft.com/aspnet/core/blazor/performance/rendering#avoid-thousands-of-component-instances).
- If the tag is fixed, write it as markup.
- If the tag is chosen at runtime, open it from C# with `builder.OpenElement(0, HtmlTag)` and keep the content in a private method that takes `RenderTreeBuilder __builder` and contains markup, so the compiler still assigns sequence numbers. This is how [QuickGrid](https://github.com/dotnet/aspnetcore/blob/4b58ad51259280e1340777513694f122501435ab/src/Components/QuickGrid/Microsoft.AspNetCore.Components.QuickGrid/src/QuickGrid.razor#L41-L110) renders its rows and how [Virtualize](https://github.com/dotnet/aspnetcore/blob/4b58ad51259280e1340777513694f122501435ab/src/Components/Web/src/Virtualization/Virtualize.cs#L554) renders its `SpacerElement`. Reference: `MudBaseButton.OpenRoot` and `MudButton.razor`.
- If the tag is chosen at runtime and the content is only `ChildContent`, the whole element can be built in C#, as `MudText` and `MudStack` do.
- Hardcode sequence numbers in hand-written builder code and keep it to the root element; see [Manually build a render tree](https://learn.microsoft.com/aspnet/core/blazor/advanced-scenarios#manually-build-a-render-tree-rendertreebuilder). The exception is an inner element whose tag is chosen at runtime and whose content is a single value: build it in a `RenderFragment`, which gives it its own sequence numbers, as `MudText.RenderText` does for item text.
- Attribute order decides precedence: a later attribute with the same name wins. When replacing a wrapper, keep the order the component had before, and add tests that pin what a caller's `class` or `style` in `UserAttributes` does and which parameter-derived attributes it cannot override. Pass them with `.Add(p => p.UserAttributes, new Dictionary<string, object> { ... })`, as `BaseButtonTests` does; `AddUnmatched("class", ...)` binds the `Class` parameter instead.
- An attribute written after `@attributes` with a `null` value removes the caller's attribute.
- Adding or removing a wrapper component changes when its content renders relative to sibling components, and an `@if` that switches a wrapper on and off remounts the content. Test such changes by updating parameters after the first render, not only by comparing markup.

### Styling and naming
- Use `CssBuilder` for classes and `StyleBuilder` for inline styles.
- Inside `MudBlazor`, prefer `CssBuilder.AddClass(when, $"...")` over `AddClass($"...", when)` for conditional interpolated classes; the `bool`-first internal overload uses an interpolated string handler that skips formatting and allocation when `when` is `false`.
- Use CSS variables and design tokens. Do not hard-code colors.
- Prefer positive parameter names. Avoid names like `DisableGutters`; prefer `Gutters`.

### Public API documentation
- Add XML `<summary>` documentation for all public properties.
- Prefer concise summaries that describe behavior, not "Gets or sets..." boilerplate.
- Add `<remarks>` for public parameters when useful, including the default value when relevant.
- Add the appropriate `[Category(CategoryTypes....)]` attribute to public component parameters.
- Unless the docs page sets `SubTitle`, a component's class `<summary>` becomes its docs page subtitle and meta description, so write it as one sentence describing the component.

Example:

```csharp
/// <summary>
/// Uses compact vertical padding.
/// </summary>
/// <remarks>
/// Defaults to <c>false</c>.
/// </remarks>
[Parameter]
[Category(CategoryTypes.Radio.Appearance)]
public bool Dense { get; set; }
```

or

```csharp
/// <summary>
/// Prevents interaction with background elements while this list is open.
/// </summary>
/// <remarks>
/// Defaults to <see cref="PopoverOptions.ModalOverlay" />.
/// </remarks>
[Parameter]
[Category(CategoryTypes.FormComponent.ListBehavior)]
public bool? Modal { get; set; }
```

### Parameter registration pattern
- Register parameters in the constructor with `CreateRegisterScope()`.
- Use `.WithParameter(...)`, `.WithEventCallback(...)`, and `.WithChangeHandler(...)` where appropriate.
- Put reaction logic in the change handler, not in the property setter.
- Prefer method-group handlers for shared logic.

Example:

```csharp
private readonly ParameterState<bool> _expandedState;

[Parameter, ParameterState]
public bool Expanded { get; set; }

[Parameter]
public EventCallback<bool> ExpandedChanged { get; set; }

public MudExample()
{
    using var registerScope = CreateRegisterScope();
    _expandedState = registerScope.RegisterParameter<bool>(nameof(Expanded))
        .WithParameter(() => Expanded)
        .WithEventCallback(() => ExpandedChanged)
        .WithChangeHandler(OnExpandedChangedAsync);
}

private Task ToggleAsync()
{
    return _expandedState.SetValueAsync(!_expandedState.Value);
}
```

### Accessibility and behavior
- Add `[CascadingParameter(Name = "RightToLeft")] public bool RightToLeft { get; set; }` when layout depends on direction. In RTL, swap the handling of ArrowLeft and ArrowRight so they follow the mirrored layout.
- Popover content renders under `MudPopoverProvider`, so its cascading values, such as `RightToLeft`, come from where the provider sits, not from the component that owns the popover. Read them inside the popover content, as `MudPickerContent` does.
- Follow best ARIA practices without adding noise.
- Do not bind `aria-*` state attributes to a `bool`. Blazor renders `true` as an empty attribute, which assistive technology reads as the default. Emit `"true"` and `"false"` string literals (e.g. `flag ? "true" : "false"`, not `flag.ToString().ToLowerInvariant()`; `"true"` or `null` for `aria-hidden`), and assert them with `GetAttribute`, not `HasAttribute`.
- When generating HTML or ARIA attributes in component code, prefer fallback values so caller-provided attributes can override them; do not hard-force generated attributes unless the behavior requires it.
- Ensure keyboard navigation works for interactive components.
- Provide accessible names for interactive controls through a label, `aria-label`, or `aria-labelledby`.
- To diagnose or verify screen-reader behavior, follow Diagnosing accessibility issues under Testing Rules; a screen reader is not required.
- Components with logic require bUnit tests and a docs page at `src/MudBlazor.Docs/Pages/Components/<ComponentName>/<ComponentName>Page.razor`.

## Docs Pages and Examples

- Keep docs in sync with component behavior, public APIs, and parameter changes.
- Keep component page content edits separate from shared Docs shell changes (`DocsPage`, `DocsPageHeader`, `SectionHeader`, `SectionContent`, `_docssection.scss`).
- Use `src/MudBlazor.Docs/Pages/Components/Button/ButtonPage.razor` or `src/MudBlazor.Docs/Pages/Components/ButtonGroup/ButtonGroupPage.razor` as references for component docs structure.
- Start with a calm, minimal canonical example (typically 3–5 items with generous whitespace), introduce common variants and options next, group related scenarios with `SectionSubGroups`, and leave stateful or advanced behavior for later sections.
- Avoid overly interactive examples, especially on simple components or near the top of a page, so pages stay responsive while queued sections or WebAssembly content are still loading (#14625). Prefer static markup at the top and place stateful demos (async loading, dismissible notices, live binding) lower down.
- Write each component page as a guided progression rather than a catalog dump. Use sentence case for section headings (avoid `&amp;` so generated anchor IDs stay clean), avoid em dashes, and give every section a concise 1–2 sentence `<Description>` explaining when and why a feature is useful; do not leave empty `<Description></Description>` tags, ad-hoc top-level `Note` blocks, or prose that merely restates parameter names.
- Check existing `#fragment` links across `src/MudBlazor.Docs` before renaming or nesting sections, since `SectionHeader` derives anchor IDs from the parent and section titles.
- Trim repetitive boolean-flag bloat: consolidate minor appearance flags (such as `Dense`, `NoIcon`, `Square`, or `Elevation`) into a single focused example instead of repeating full variant matrices for every flag.
- Keep each component page focused on its own component. Link to related components with `MudLink` instead of embedding another component's example.
- Keep examples in `src/MudBlazor.Docs/Pages/Components/<ComponentName>/Examples/` and name them after the component and scenario, such as `<ComponentName>SimpleExample`, `<ComponentName>DenseExample`, or `<ComponentName>TwoWayBindingExample`.
- Do not leave orphaned example components under `Examples/`. Every example should be referenced by the docs page or removed (check `src/MudBlazor.UnitTests*` before deleting an existing example class).
- Prefer minimal, uncluttered examples that demonstrate one concept at a time. Mix in restrained real-world product scenarios (realistic actions, status messages, cards, or forms) where they clarify usage, and avoid joke copy, `"Item 1"` / `"The quick, brown fox"` placeholders, or garish inline styles.
- Reference example components from pages with `Code="@nameof(...)"` so renames stay compiler-checked.
- Show code for simple, canonical examples by default, and for concise examples where markup, binding, accessibility attributes, or event handling are the behavior being taught. Collapse examples longer than 15 lines (`ShowCode="false"`), collapse secondary visual variations (`Variant`, `Color`, `Size`, `Dense`, `Outlined`, `Square`, `Elevation`, `DropShadow`, `Icons`, etc.), and collapse large interactive demos. Always keep standalone code-only snippets (self-closing `<SectionContent Code="..." />` with no rendered preview) visible.
- Use `CodeInline` for parameter, component, and member names in descriptions. Use `MudLink` for cross-links to related component pages when that helps users continue learning.
- Descriptions and examples must agree with the component's actual defaults and current behavior. Verify ambiguous defaults against the component code or tests before documenting them.
- Include practical guidance near the relevant example for accessibility-sensitive behavior, keyboard interaction, focus management, and other usage constraints. When prose mentions an accessibility requirement, the example should demonstrate it.
- Docs examples are exercised by generated tests, so they must render without exceptions.
- Generated docs tests are emitted as `Generated/*.generated.cs` files and must not be edited by hand.
- `MudBlazor.UnitTests.Docs` does not generate docs tests in the default local build unless `GenerateDocsTests=true`.
- A string literal for a generic `T` parameter needs inner quotes, because Razor reads the attribute as C#: `Value='"Earl Grey"'` or `Value="@("Earl Grey")"`.
- `MudBlazor.Docs` compiles with nullable reference types disabled, so a `?` on a reference type in an example fails with `CS8669`. Add `#nullable enable` to the example's `@code` block.
- `ApiDocumentation.generated.cs` and `Snippets.generated.cs` are gitignored build outputs and can lag the live API locally. Do not hand-edit them; for public API changes, verify no tracked file still references a removed symbol and let CI regenerate them.

## Breaking Changes and Compatibility

- Avoid breaking changes whenever possible.
- Prefer additive APIs, safe defaults, or obsoleting old behavior while keeping the current PR scoped to the requested fix or feature.
- If a breaking change is required, call it out explicitly in the PR description and update docs and tests accordingly. Describe every other change existing users will notice there too, with what they need to do, because release notes are written from PR descriptions.
- For parameter renames or removals, consider `[Obsolete]` with a clear message and migration path.
- When a parameter is removed, including by renaming it, add a MUD0002 migration hint to `src/MudBlazor.Analyzers/Internal/ParameterMigration.cs`, with a case in `MigrationHintCases`, a usage in a `src/MudBlazor.Analyzers.TestComponents/MigrationHintCatalog/Removed*.razor` fixture with its replacement in `Replacements.razor`, and a row on the analyzer docs page. Verify the conversion against the component source, not the migration guide.
- A binary break is still a breaking change even when source-compatible. For example, changing a parameter from `EventCallback` to `EventCallback<T>` keeps existing Razor markup compiling but breaks precompiled consumers until they rebuild. Adding an optional parameter to a public or protected method or constructor does the same, so add an overload instead, as `DialogService()` does. A new member on a public interface needs a default implementation, as `IForm.ValidateAsync` has.
- Razor matches attributes to parameters case-insensitively, so a new parameter named after an HTML attribute captures that attribute from existing markup instead of letting it reach `UserAttributes`. Pick another name, or a type that accepts every value callers already pass.
- When current behavior is wrong compared to common web standards, prefer fixing the default over adding a parameter or `MudGlobal` setting to opt out of the fix. If the corrected default is breaking, hold it for the next major version as a single change.

## Testing Rules

### General testing guidance
- Run the narrowest relevant test filter first.
- Test logic rather than full HTML snapshots.
- bUnit runs no TScripts and applies no CSS. A script fix needs a `*.test.ts` beside the script that fails without the fix (`bun test` runs these during the asset build), and a TypeScript or CSS change needs a check in a real browser.
- Prefer a fail-first workflow: add or update the test to fail for the target behavior before implementing the fix.
- Keep tests isolated so they can run in parallel. The suite runs fixtures in parallel (`[assembly: Parallelizable(ParallelScope.Fixtures)]`) with a fresh fixture instance per test (`InstancePerTestCase`). Do not switch the assembly to `ParallelScope.All`: bUnit's renderer requires the test code and render code to share a thread (memory-coherence locking, see bUnit#124), so parallelizing tests *within* a fixture is unsafe. Get throughput from independent fixtures, not from intra-fixture parallelism.
- Async tests and async helpers must return `Task`, not `async void`.
- Do not add mutable static state in tests or viewer test components.
- If a test modifies shared or static state, restore it in `[TearDown]` and keep `[NonParallelizable]` until the shared-state dependency is removed. Do not move a public static setting to `AsyncLocal` to make tests parallel: a value set at startup does not flow into Blazor Server circuits, which is why #13192 was reverted.
- Use `[NonParallelizable]` only when isolation is not feasible, and document the shared resource it protects. Before removing an existing `[NonParallelizable]`, prove the fixture is parallel-safe by running the suite repeatedly under heavy parallel load — bUnit renderer timing under fake time is a common hidden dependency that only surfaces under concurrency.
- Keep the debounced-input re-render tests and the `DialogTests` fixture `[NonParallelizable]`, and do not try to parallelize them. NUnit runs an `async Task` test by blocking its worker thread (sync-over-async), so under parallel CPU contention their renderer dispatch deadlocks or races past the `WaitForAssertion` window.
- Prefer fixed test data. Use random data only when randomness is the behavior under test or when the random source is seeded per test.
- Prefer passing explicit culture into APIs or components. If a test must mutate culture, restore it and keep the test nonparallel until the mutation is removed.
- Tests must not add fixed sleeps, sync-over-async waits, polling waits, local wall-clock hang guards, or fire-and-forget async behavior. Disallowed patterns include `Task.Delay` as a sleep, `Thread.Sleep`, blocking `Task`/`ValueTask` `.Wait()` or `.Result`, `GetAwaiter().GetResult()`, `WaitAsync(TimeSpan)`, `Task.WhenAny(..., Task.Delay(...))`, and `CatchAndLog` to drive assertions. Domain properties named `Result` are allowed. Use fake time, direct awaits, `TaskCompletionSource` gates, bUnit renderer waits, and framework-level cancellation instead.
- Use `TaskCompletionSource` gates with `TaskCreationOptions.RunContinuationsAsynchronously`. When an awaited gate could hang, use `[CancelAfter]` and await it with `task.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken)`; the qualified name avoids ambiguity with bUnit's obsolete `TestContext`.
- In bUnit component tests, register fake time with `Context.AddFakeTimeProvider()` before rendering. In lower-level unit tests, pass `FakeTimeProvider` directly to the subject under test.
- Do not use `ConfigureAwait(false)` in bUnit component tests. Use it only in non-bUnit helper code when there is a specific context-free requirement.
- In dialog tests, do not call `DialogService.ShowAsync` without rendering `MudDialogProvider` unless no-provider behavior is the subject of the test.

### bUnit rules
- Re-query `FindAll()` after interactions; it returns a snapshot whose elements go stale when the component re-renders.
- Call component instance methods through `InvokeAsync()` so they run on the renderer's dispatcher.
- Prefer async interactions such as `ClickAsync`, `ChangeAsync`, `BlurAsync`, and `InputAsync` over sync methods.
- Register or replace services before rendering the component or provider under test.
- Components that project content through a popover (menu, tooltip, select, autocomplete, pickers) render no popover content without a `MudPopoverProvider` in the test tree. Render the provider and the component as two separate `Context.Render` calls, which share the same popover service, then query the popover content through the provider.
- bUnit no longer exposes a public `SetParametersAndRender`. `MudBlazor.UnitTests` has a replacement, `SetParametersAndRenderAsync`, in `Extensions/IRenderedComponentExtensions.cs`; `MudBlazor.UnitTests.Docs` does not reference it, so re-render the same instance there through a small host component that changes state and calls `StateHasChanged()`.
- For fake-time bUnit flows, dispatch the event, advance the fake time, and use bUnit renderer waits for render observation. While the event's task is still pending, advance through the dispatcher with `await comp.InvokeAsync(() => timeProvider.Advance(...))`, as `MenuTests` does; a direct `Advance` can run before the timer exists, and the timer then never fires.
- `comp.Instance.<Parameter>` keeps the value the parent last passed. Assert component state with `comp.Instance.GetState(x => x.Value)`, a bound variable, or the markup.
- Assert a popover's open state with `.mud-popover-open`; a closed popover's `.mud-popover` element stays in the DOM.
- Use `WaitForAssertion`, `WaitForState`, and `WaitForElement` only to observe renderer updates, not as timers. Custom wait timeouts should be rare and justified by the test scenario.
- Prefer semantic assertions over broad markup assertions. Query specific elements, text, classes, ARIA attributes, or component state instead of asserting that the whole markup is empty or equal.
- For JS interop behavior, prefer bUnit JSInterop or narrow recording fakes. Assert user-visible behavior first; if call counts matter, snapshot calls after initial render and assert only the delta caused by the action.
- Tests run JS interop in Loose mode, so a call nobody set up returns `default`. Set up results that gate behavior with `Context.JSInterop.Setup<T>(...)`. `SetupVoid("id")` matches only calls without arguments; pass a matcher such as `SetupVoid("id", _ => true)` for the rest.

### Test locations and naming
- Test components belong in `src/MudBlazor.UnitTests.Viewer/TestComponents/<ComponentName>/`.
- Viewer components are discovered by location: any component under `TestComponents/` (a `TestComponents.*` namespace) is loaded and addressable at `/viewer/<path>`, where `<path>` is its folder path relative to `TestComponents` plus the type name (e.g. `Menu/MenuTest1`). `Test`-suffixed scenario names are the convention but not required.
- Add `@attribute [ViewerHidden]` to a helper or sub-component (e.g. dialog content shown via the dialog service) to keep it routable but out of the sidebar listing.
- Keep viewer test component file names at 40 characters or fewer. Prefer concise scenario names over long descriptive file names.
- Unit tests belong in `src/MudBlazor.UnitTests/Components/<ComponentName>Tests.cs`.
- Commit a viewer test component only when the scenario is too cumbersome to express directly in bUnit C# syntax. In those cases, add the viewer component first, then the unit test. The viewer component lives in a different project from the test, so check that `git status` shows both; a missing one builds locally and fails CI with `CS0246`.
- Viewer test components should expose explicit parameters, callbacks, or `TaskCompletionSource` gates for pending, loading, cancellation, or ordering flows instead of simulating latency with sleeps.
- Give each test method a brief one-sentence XML `<summary>` describing the behavior under test.
- Helper methods in test classes should include XML documentation when they are non-trivial or reused.
- When adding a test for a known issue, reference the issue number in the summary or test name for traceability.
- Test names must not use `Test` or `Async` suffixes, must not contain `Test_` in the middle, and must not end with trailing underscores.

### Reproducing visual issues with the Viewer

Use `src/MudBlazor.UnitTests.Viewer` to reproduce and verify visual, layout, focus, overlay, popover, drag/drop, responsive, RTL, dark-mode, or browser-interaction behavior that bUnit alone cannot confidently verify. Prefer a focused viewer component over the docs app unless the issue depends on docs-only composition.

Reproduction loop:
1. Add a focused component under `TestComponents/<Component>/`, or under `TestComponents/Scratch/` for a throwaway repro (that folder is gitignored, so scratch components are never committed).
2. Build the viewer with `dotnet build src/MudBlazor.UnitTests.Viewer/MudBlazor.UnitTests.Viewer.csproj`, without `SkipBunCompile` (see Bun). Components are discovered by reflection at startup, so a newly added file is not visible until the app is rebuilt and reloaded; `dotnet watch` does not reliably pick up added files or routes.
3. Run it with `dotnet run --project src/MudBlazor.UnitTests.Viewer/MudBlazor.UnitTests.Viewer.csproj` and open the component's `/viewer/<path>` route described under Test locations and naming. A `MudBlazor.UnitTests` build also builds the Viewer, so stop a running Viewer before building or testing and restart it afterwards. A second server started on a port that is already taken exits while the first keeps serving the old build, so a new component reads as `not-found`.
4. Set visual state through the query string: `theme=light|dark`, `dir=ltr|rtl`, `chrome=full|none`. `chrome=none` hides the viewer UI (drawer and header) while keeping theme, RTL, and the popover/dialog/snackbar providers intact, which is useful for clean screenshots.
5. Wait for an element with `data-viewer-state="ready"` inside `.test-viewer-surface` before reading it (`error`/`not-found` mean the component threw or the route was unmatched; the landing page has no marker). On first load the WASM runtime boots for a few seconds before any state appears, so poll with a timeout. The surface itself carries `data-viewer-theme`/`-dir`/`-chrome` reflecting the query state.
6. Before trusting a scripted check, prove the page is interactive by changing something and reading the change. Send the events components listen to: MudSelect opens on `mousedown`, so `element.click()` does nothing, and a field without `Immediate` commits its value on `change`, which fires on blur.
7. Capture the route, query parameters, viewport, and steps as before/after evidence.
8. Delete repro components that no unit test renders (and rebuild) when done; a scratch component is removed with a single file delete.

### Diagnosing accessibility issues

Screen readers render the browser's accessibility tree, so diagnose and verify against the tree. A screen reader is not required. The spec to verify against is the matching W3C ARIA Authoring Practices Guide pattern (https://www.w3.org/WAI/ARIA/apg/patterns/) — its role, name, state, and keyboard-interaction tables are the acceptance checklist.

Diagnosis loop:
1. Host the component in the Viewer using the reproduction loop above (`chrome=none`).
2. Snapshot the accessibility tree (browser tooling accessibility snapshot, or CDP `Accessibility.getFullAXTree`) and check static structure: roles, accessible names, and `aria-*` states present.
3. Interact as a keyboard user would (open the popup, arrow through options, select, close) and re-snapshot after each step. Dynamic states are where most bugs live: `aria-expanded` must flip, `aria-activedescendant` must track the visual highlight, `aria-selected` must follow selection. A highlight implemented only as a CSS class is invisible to assistive tech.
4. Optionally inject axe-core into the Viewer page for a WCAG rule scan (missing names, role conflicts, contrast). It supplements but does not replace the APG checklist.
5. Diff the snapshots against the APG pattern; each mismatch is a concrete defect.

Verify with bUnit assertions on roles and `aria-*` attributes before and after interaction (reference: `SelectTests.cs`), then re-snapshot the accessibility tree in the Viewer to confirm the pattern checklist passes.

## Code Style and Analyzer Rules

- Fix new warnings instead of suppressing them.
- Comments should explain why a decision exists, not restate what the code already shows or describe straightforward mechanics.
- Break comment lines at sentence boundaries, one sentence per line, instead of wrapping at a column width.
- Do not use `#region`.
- Keep `src/MudBlazor/TScripts/entrypoint.ts` in sync with files in `src/MudBlazor/TScripts/`, except `entrypoint.ts` itself and `*.test.ts` files.
- Test files are run by `bun test` and must never be imported by `entrypoint.ts`, which would pull the test runner into the shipped bundle.
- `TScripts/apiSurface.test.ts` snapshots every function reachable from `window`, so the asset build fails when a new one appears. Keep internal helpers as module-level functions, and update the snapshot only when the interop surface is meant to change.

## When Verification Fails

- If `--no-restore` fails because assets are missing or stale, run the scoped restore for the project being verified.
- If a filtered test fails, inspect the failure and rerun the narrowest relevant filter after changes; do not broaden to solution-wide commands or `dotnet clean`.
- If verification cannot be completed, report the exact command, failure reason, and next recommended step.

## Finishing a Task

A task is finished when:
- Formatting was run for relevant changed files.
- The relevant target project builds cleanly with no new warnings when code, docs app, analyzer, or asset inputs changed.
- Tests were updated and run when behavior changed.
- Docs were updated when component behavior or public API changed.
- No new dependencies were added without approval.

In the final response, report what changed, the exact verification commands run, whether formatting was run, any skipped verification and the reason, and follow-up work intentionally left out of scope.

When drafting a PR, follow `.github/PULL_REQUEST_TEMPLATE.MD` for the title and description. It asks how AI was used and accepts only before/after media that a person recorded by hand, so leave the recording to the contributor; your own browser captures are verification evidence, not PR media.

## Maintaining This File

When review feedback identifies a repeated agent mistake, update this file, preferring to correct, narrow, or delete an existing rule over adding a new rule or exception.

State each rule once, in the section where it applies; do not restate it elsewhere. Prefer concise, enforceable guidance over broad advice. If a rule becomes stable and frequently violated, consider promoting it to an analyzer, script, or CI check.
