# WikiDesk — Native Windows MediaWiki Editor

**WikiDesk** is a fast, native Windows desktop application (`.NET 10 WPF` + `AvalonEdit` + `WebView2`) for authoring, converting, previewing, inspecting templates, and publishing **MediaWiki** articles locally — without needing LibreOffice + WikiPublisher or external Python `wikitools` scripts.

<p>
  <img alt="platform" src="https://img.shields.io/badge/platform-Windows%20x64-0078D4">
  <img alt=".NET" src="https://img.shields.io/badge/.NET-10.0-512BD4">
  <img alt="UI" src="https://img.shields.io/badge/UI-WPF%20%2B%20WebView2-5C2D91">
  <img alt="license" src="https://img.shields.io/badge/license-MIT-green">
  <img alt="tests" src="https://img.shields.io/badge/tests-19%20passing-brightgreen">
</p>

## Download

Grab a build from the [**Releases**](../../releases) page:

| Edition | File | Notes |
| --- | --- | --- |
| Standalone (recommended) | `WikiDesk-v1.1.0-win-x64-with-runtime.zip` | Bundles the .NET 10 runtime (~70 MB). Just unzip and run `WikiDesk.exe`. |
| Lightweight | `WikiDesk-v1.1.0-win-x64-no-runtime.zip` | ~0.9 MB, requires the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0). Includes `Run-WikiDesk.cmd` for machines with a user-local SDK in `%USERPROFILE%\.dotnet`. |

Requires Windows 10/11 x64 and the [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) (preinstalled on modern Windows).

## Highlights

- **Page Templates Extractor & Inspector (`Ctrl+Shift+T`)**
  - **Local Page Analysis**: Live **Templates** sidebar tab + multi-pane inspector that reads all `{{Template}}` invocations (including nested calls), groups unique templates, lists parameters, jumps to lines, opens calls in the visual parameter editor, or saves them to your Snippets library.
  - **Remote MediaWiki API Inspection**: Reads any remote MediaWiki page's transcluded templates (`action=query&prop=templates` with continuation) plus direct wikitext calls, and inspects any `Template:...` page via `action=templatedata` + fallback `{{{param|default}}}` source parsing so you can open its parameter schema or `Template:...` source code directly in the editor.
- **Split Wikitext Editor + Live Vector Preview**
  - Custom MediaWiki syntax highlighting (headings, templates, tables, links, `<ref>`, `<syntaxhighlight>`, `<nowiki>`, magic words).
  - Instant offline Vector-style HTML5 preview (including Infoboxes, sortable `wikitable`s, auto-TOC, footnotes, and categories) plus optional connected server `action=parse` preview.
  - Synchronized scrolling, collapsible left sidebar (**Workspace Files**, **Live Section Outline**, **Snippets**), multi-tab editing, Light & Dark themes, and regex **Find & Replace** (`Ctrl+F` / `Ctrl+H`).
- **Visual `wikitable` Builder & Editor (`Ctrl+T`)**
  - Place the cursor inside any `{| ... |}` table in your document and press `Ctrl+T` to edit rows, columns, headers, alignment, captions, `sortable`, and `mw-collapsible` visually — or paste cells straight from Excel/CSV/HTML.
- **Smart Paste (`Ctrl+Shift+V`) & Document Import (`.docx`, `.md`, `.html`, `.csv`)**
  - Native OpenXML `.docx`, Markdown (with GFM tables), HTML/CF_HTML clipboard, and CSV/TSV converters built in with zero Office dependencies.
- **Direct MediaWiki Action API Sync (`Ctrl+M`)**
  - Connect to any MediaWiki site (paste a base URL like `https://en.wikipedia.org` or a full `api.php` URL).
  - Authenticate with **MediaWiki BotPasswords** (`Special:BotPasswords`), stored locally using **Windows DPAPI (`ProtectedData`)** encryption.
  - Search remote titles, pull pages into tabs, preview via `action=parse`, and publish edits with edit summary, `minor`/`bot` flags, and `basetimestamp` edit-conflict protection.
- **Full Trilingual UI (`en` / `zh-CN` / `ja`)**
  - Instant runtime switching between **English**, **简体中文**, and **日本語** from the `Language` menu or the bottom status bar.

## Project Layout

```
WikiDesk.slnx                      # Solution (src + tests folders)
build-releases.ps1                 # Publishes both editions and zips them into dist/
src/WikiDesk.Core/                 # Platform-agnostic engine, no WPF dependency
  Config/         AppSettings, DpapiHelper (bot-password encryption)
  Converters/     Docx / Markdown / HTML / CF_HTML / CSV → wikitext
  I18n/           en · zh-CN · ja translation tables
  MediaWikiApi/   MediaWikiClient (login, search, fetch, parse, edit, templates)
  Wiki/           WikitextRenderer, TemplateParser, PageTemplateExtractor,
                  WikiTableModel, OutlineExtractor
src/WikiDesk.App/                  # WPF shell (AvalonEdit editor + WebView2 preview)
  MainWindow.xaml(.cs)            # Editor, preview, tabs, sidebar, shortcuts
  Views/                          # Table editor, template helper, sync, import, page templates
  Themes/ThemeManager.cs          # Light / dark themes
  Highlighting/                   # AvalonEdit MediaWiki syntax definition
tests/WikiDesk.Tests/              # xUnit tests for the Core engine (19 tests)
```

## Build, Test & Run

```bash
# Clone
git clone https://github.com/umeabc/WikiDesk.git
cd WikiDesk
```

```powershell
# Run automated unit tests
dotnet test WikiDesk.slnx

# Launch from source
dotnet run --project src\WikiDesk.App\WikiDesk.App.csproj

# Build both release editions (writes win-x64-no-runtime / win-x64-with-runtime + .zip into dist\)
powershell -ExecutionPolicy Bypass -File .\build-releases.ps1

# Or publish individually:
# 1) Lightweight (framework-dependent, no bundled .NET runtime)
dotnet publish src\WikiDesk.App\WikiDesk.App.csproj -c Release -r win-x64 `
  --self-contained false -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o dist\win-x64-no-runtime

# 2) Standalone (includes full .NET 10 WPF runtime)
dotnet publish src\WikiDesk.App\WikiDesk.App.csproj -c Release -r win-x64 `
  --self-contained true -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
  -p:DebugType=none -o dist\win-x64-with-runtime
```

`build-releases.ps1` accepts `-DotnetPath` if your SDK lives somewhere unusual (for example `%USERPROFILE%\.dotnet\dotnet.exe`); it falls back to `dotnet` on `PATH`.

## Notes

- Settings live in `%LOCALAPPDATA%\WikiDesk\settings.json`; wiki credentials are DPAPI-encrypted per Windows user account and are never written in plaintext.
- The `dist/` folder is build output and is not tracked in git — releases are attached to GitHub Releases instead.
- Deep-template wikitext support (parser functions, `<ref>` name reuse) is intentionally pragmatic, not a full MediaWiki parser implementation.

## License

[MIT](LICENSE)
