namespace WikiDesk.Core.I18n;

public static class Translations
{
    public static IReadOnlyDictionary<string, string> GetDictionary(AppLanguage language) => language switch
    {
        AppLanguage.ZhCn => ZhCn,
        AppLanguage.Ja => Ja,
        _ => En
    };

    public static readonly IReadOnlyDictionary<string, string> En = new Dictionary<string, string>
    {
        ["App_Title"] = "WikiDesk — Native MediaWiki Editor",
        ["Untitled"] = "Untitled.wiki",
        ["Ready"] = "Ready",

        // Menus - File
        ["Menu_File"] = "_File",
        ["Menu_New"] = "New Article",
        ["Menu_Open"] = "Open File...",
        ["Menu_OpenFolder"] = "Open Workspace Folder...",
        ["Menu_Save"] = "Save",
        ["Menu_SaveAs"] = "Save As...",
        ["Menu_ImportConvert"] = "Import / Convert (DOCX, Markdown, HTML, CSV)...",
        ["Menu_ExportHtml"] = "Export Rendered HTML...",
        ["Menu_CloseTab"] = "Close Tab",
        ["Menu_Exit"] = "Exit",

        // Menus - Edit
        ["Menu_Edit"] = "_Edit",
        ["Menu_Undo"] = "Undo",
        ["Menu_Redo"] = "Redo",
        ["Menu_Cut"] = "Cut",
        ["Menu_Copy"] = "Copy",
        ["Menu_Paste"] = "Paste Plain Text",
        ["Menu_SmartPaste"] = "Smart Paste as Wikitext (Excel / HTML / Rich Text)",
        ["Menu_FindReplace"] = "Find & Replace...",
        ["Menu_SelectAll"] = "Select All",

        // Menus - Insert
        ["Menu_Insert"] = "_Insert",
        ["Menu_Heading2"] = "Section Heading (== H2 ==)",
        ["Menu_Heading3"] = "Sub-heading (=== H3 ===)",
        ["Menu_Heading4"] = "Level 4 Heading (==== H4 ====)",
        ["Menu_Bold"] = "Bold ('''...''')",
        ["Menu_Italic"] = "Italic (''...'')",
        ["Menu_Underline"] = "Underline (<u>...</u>)",
        ["Menu_Strike"] = "Strikethrough (<s>...</s>)",
        ["Menu_Code"] = "Code Block (<syntaxhighlight>)",
        ["Menu_Nowiki"] = "Ignore Wiki Formatting (<nowiki>)",
        ["Menu_InternalLink"] = "Internal Wiki Link ([[Page|Label]])",
        ["Menu_ExternalLink"] = "External URL ([https://... Label])",
        ["Menu_ImageFile"] = "Image / File ([[File:Example.png|thumb|Caption]])",
        ["Menu_Reference"] = "Footnote Citation (<ref>...</ref>)",
        ["Menu_ReferencesList"] = "References Section (== References == + <references />)",
        ["Menu_BulletList"] = "Bulleted List (*)",
        ["Menu_NumberList"] = "Numbered List (#)",
        ["Menu_Category"] = "Category ([[Category:...]])",
        ["Menu_Redirect"] = "Redirect (#REDIRECT [[...]])",
        ["Menu_Comment"] = "Hidden Comment (<!-- ... -->)",
        ["Menu_VisualTable"] = "Visual Wikitable Builder / Editor...",
        ["Menu_TemplateHelper"] = "Template & Infobox Editor...",
        ["Menu_PageTemplates"] = "Inspect / Extract Page Templates...",

        // Menus - MediaWiki API
        ["Menu_Wiki"] = "Media_Wiki",
        ["Menu_WikiManager"] = "Wiki Connections, Pull & Publish...",
        ["Menu_WikiPull"] = "Pull Page from MediaWiki...",
        ["Menu_WikiPush"] = "Publish Current Tab to MediaWiki...",
        ["Menu_WikiServerPreview"] = "Use Connected Server API Preview (action=parse)",

        // Menus - View & Language & Help
        ["Menu_View"] = "_View",
        ["Menu_ViewSplit"] = "Split Editor + Live Preview",
        ["Menu_ViewEditorOnly"] = "Editor Only",
        ["Menu_ViewPreviewOnly"] = "Live Preview Only",
        ["Menu_ToggleSidebar"] = "Toggle Left Sidebar",
        ["Menu_WordWrap"] = "Word Wrap",
        ["Menu_SyncScroll"] = "Synchronized Scrolling",
        ["Menu_DarkTheme"] = "Dark Theme",
        ["Menu_ZoomIn"] = "Increase Editor Font Size",
        ["Menu_ZoomOut"] = "Decrease Editor Font Size",
        ["Menu_ZoomReset"] = "Reset Editor Font Size",
        ["Menu_Language"] = "_Language",
        ["Lang_En"] = "English (en)",
        ["Lang_ZhCn"] = "简体中文 (zh-CN)",
        ["Lang_Ja"] = "日本語 (jp)",
        ["Menu_Help"] = "_Help",
        ["Menu_LoadSample"] = "Open Sample Wikitext Guide",
        ["Menu_Shortcuts"] = "Keyboard Shortcuts",
        ["Menu_About"] = "About WikiDesk",

        // Toolbar Labels & Tooltips
        ["Tb_New"] = "New",
        ["Tb_Open"] = "Open",
        ["Tb_Save"] = "Save",
        ["Tb_Bold"] = "B",
        ["Tb_Italic"] = "I",
        ["Tb_Strike"] = "S",
        ["Tb_Code"] = "Code",
        ["Tb_Nowiki"] = "Nowiki",
        ["Tb_H2"] = "H2",
        ["Tb_H3"] = "H3",
        ["Tb_WikiLink"] = "[[Link]]",
        ["Tb_ExtLink"] = "[URL]",
        ["Tb_File"] = "File",
        ["Tb_Ref"] = "<ref>",
        ["Tb_Table"] = "Table Editor",
        ["Tb_SmartPaste"] = "Smart Paste",
        ["Tb_Template"] = "{{Template}}",
        ["Tb_PageTemplates"] = "Page Templates",
        ["Tb_Import"] = "Import",
        ["Tb_WikiSync"] = "Wiki Sync",
        ["Tb_Split"] = "Split",
        ["Tb_Theme"] = "Theme",

        ["Tip_New"] = "Create new Wikitext tab (Ctrl+N)",
        ["Tip_Open"] = "Open local .wiki / .mediawiki / .txt file (Ctrl+O)",
        ["Tip_Save"] = "Save local file (Ctrl+S)",
        ["Tip_Bold"] = "Bold '''text''' (Ctrl+B)",
        ["Tip_Italic"] = "Italic ''text'' (Ctrl+I)",
        ["Tip_Table"] = "Create a new wikitable or visually edit the table under the cursor (Ctrl+T)",
        ["Tip_SmartPaste"] = "Convert copied Excel cells, HTML tables, or rich text into MediaWiki markup (Ctrl+Shift+V)",
        ["Tip_Template"] = "Insert or edit {{Template}} / Infobox parameters at cursor (Ctrl+J)",
        ["Tip_PageTemplates"] = "Read all templates used in the active page or any remote MediaWiki page, inspect parameters/source, or save to Snippets (Ctrl+Shift+T)",
        ["Tip_Import"] = "Import Word (.docx), Markdown (.md), HTML, or CSV into Wikitext",
        ["Tip_WikiSync"] = "Connect to MediaWiki API: login, search, pull pages, or publish edits (Ctrl+M)",

        // Sidebar
        ["Side_Explorer"] = "Files",
        ["Side_Outline"] = "Outline",
        ["Side_Templates"] = "Templates",
        ["Side_Snippets"] = "Snippets",
        ["Side_EditTemplate"] = "Edit Call",
        ["Side_InspectTemplates"] = "Inspector...",
        ["Side_OpenFolderBtn"] = "Open Folder",
        ["Side_RefreshBtn"] = "Refresh",
        ["Side_FilterPlaceholder"] = "Filter files...",
        ["Side_NoFolder"] = "Open a local folder to browse .wiki, .mediawiki, .txt, and .md files.",
        ["Side_NoHeadings"] = "No == Section Headings == in the active article yet.",
        ["Side_InsertSnippet"] = "Insert Selected",
        ["Side_NewSnippet"] = "Add Custom",
        ["Side_DeleteSnippet"] = "Delete",
        ["Side_SnippetTitlePrompt"] = "Snippet Name:",

        // Find & Replace Bar
        ["Find_Label"] = "Find:",
        ["Replace_Label"] = "Replace:",
        ["Find_Next"] = "Next",
        ["Find_Prev"] = "Prev",
        ["Find_Replace"] = "Replace",
        ["Find_ReplaceAll"] = "Replace All",
        ["Find_Regex"] = "Regex",
        ["Find_MatchCase"] = "Case",
        ["Find_MatchesCount"] = "{0} match(es)",
        ["Find_NoMatches"] = "No matches",
        ["Find_ReplacedCount"] = "Replaced {0} occurrence(s).",

        // Panes & Status Bar
        ["Pane_Wikitext"] = "WIKITEXT SOURCE",
        ["Pane_Preview"] = "LIVE MEDIAWIKI PREVIEW",
        ["Preview_LocalMode"] = "Local Instant Renderer",
        ["Preview_ServerMode"] = "Server API (action=parse)",
        ["Preview_Refresh"] = "Refresh",
        ["Status_LnCol"] = "Ln {0}, Col {1}",
        ["Status_Stats"] = "{0} chars · {1} words · {2} lines",
        ["Status_Offline"] = "Local Mode (No Wiki Connected)",
        ["Status_ConnectedTo"] = "Wiki: {0}",
        ["Status_Saved"] = "Saved: {0}",
        ["Status_ExportedHtml"] = "Exported HTML: {0}",
        ["Status_SmartPasted"] = "Converted clipboard content to MediaWiki syntax.",

        // Visual Table Editor
        ["Table_Title"] = "Visual MediaWiki Table Editor",
        ["Table_DetectedExisting"] = "Editing existing wikitable under cursor (changes will replace it in-place).",
        ["Table_CreatingNew"] = "Building a new wikitable (will be inserted at cursor).",
        ["Table_Caption"] = "Caption:",
        ["Table_HeaderRow"] = "First row as header (!)",
        ["Table_Sortable"] = "Sortable (wikitable sortable)",
        ["Table_Collapsible"] = "Collapsible (mw-collapsible)",
        ["Table_Collapsed"] = "Initially collapsed",
        ["Table_AddRow"] = "+ Row",
        ["Table_InsertRowAbove"] = "+ Row Above",
        ["Table_DeleteRow"] = "− Row",
        ["Table_MoveRowUp"] = "↑ Row",
        ["Table_MoveRowDown"] = "↓ Row",
        ["Table_AddCol"] = "+ Column",
        ["Table_InsertColLeft"] = "+ Col Left",
        ["Table_DeleteCol"] = "− Column",
        ["Table_ColAlign"] = "Column Align:",
        ["Table_AlignAuto"] = "Default",
        ["Table_AlignLeft"] = "Left",
        ["Table_AlignCenter"] = "Center",
        ["Table_AlignRight"] = "Right",
        ["Table_PasteClipboard"] = "Paste Excel / CSV / HTML Table",
        ["Table_PreviewWikitext"] = "Generated MediaWiki Markup:",
        ["Table_Apply"] = "Insert / Update Table",
        ["Table_Cancel"] = "Cancel",

        // Template & Infobox Helper
        ["Tpl_Title"] = "Template & Infobox Parameter Editor",
        ["Tpl_Preset"] = "Preset:",
        ["Tpl_Name"] = "Template Name:",
        ["Tpl_BlockFormat"] = "Multi-line Infobox formatting",
        ["Tpl_AlignEquals"] = "Align '=' signs neatly",
        ["Tpl_ParamName"] = "Parameter",
        ["Tpl_ParamValue"] = "Value",
        ["Tpl_ParamHint"] = "Notes",
        ["Tpl_AddParam"] = "+ Add Parameter",
        ["Tpl_RemoveParam"] = "− Remove Selected",
        ["Tpl_SaveAsSnippet"] = "Save to Snippets",
        ["Tpl_Preview"] = "Generated Template Wikitext:",
        ["Tpl_Insert"] = "Insert / Update Template",
        ["Tpl_Cancel"] = "Cancel",

        // Import & Convert Dialog
        ["Imp_Title"] = "Import & Convert Document to MediaWiki",
        ["Imp_SourceFormat"] = "Source Format:",
        ["Imp_FormatAuto"] = "Auto-detect",
        ["Imp_FormatDocx"] = "Word Document (.docx)",
        ["Imp_FormatMarkdown"] = "Markdown (.md)",
        ["Imp_FormatHtml"] = "HTML / Rich Clipboard (.html)",
        ["Imp_FormatCsvTsv"] = "CSV / Excel TSV Table (.csv / .tsv)",
        ["Imp_BrowseFile"] = "Browse File...",
        ["Imp_PasteClipboard"] = "Load from Clipboard",
        ["Imp_ConvertBtn"] = "Convert Now",
        ["Imp_SourceHeader"] = "Source Content / File Summary",
        ["Imp_ResultHeader"] = "Converted MediaWiki Wikitext",
        ["Imp_OpenNewTab"] = "Open as New Tab",
        ["Imp_InsertCursor"] = "Insert into Active Tab",
        ["Imp_Close"] = "Close",

        // MediaWiki Sync Dialog
        ["Wiki_Title"] = "MediaWiki API Connection, Pull & Publish",
        ["Wiki_Profiles"] = "Saved Wiki Profiles:",
        ["Wiki_NewProfile"] = "New",
        ["Wiki_SaveProfile"] = "Save Profile",
        ["Wiki_DeleteProfile"] = "Delete",
        ["Wiki_ProfileName"] = "Profile Name:",
        ["Wiki_SiteOrApiUrl"] = "Wiki URL / api.php:",
        ["Wiki_UrlHint"] = "Paste your wiki base URL (e.g. https://en.wikipedia.org) or full api.php endpoint.",
        ["Wiki_Username"] = "Username:",
        ["Wiki_Password"] = "BotPassword / Password:",
        ["Wiki_BotPasswordHint"] = "Tip: Create a BotPassword at Special:BotPasswords on your MediaWiki site (stored locally with Windows DPAPI encryption).",
        ["Wiki_TestLogin"] = "Test Connection & Login",
        ["Wiki_TabPull"] = "Search & Pull Remote Page",
        ["Wiki_TabPush"] = "Publish Active Tab to Wiki",
        ["Wiki_SearchPlaceholder"] = "Search article titles...",
        ["Wiki_SearchBtn"] = "Search",
        ["Wiki_PageTitle"] = "Target Page Title:",
        ["Wiki_PullOpenTab"] = "Fetch Page into Editor",
        ["Wiki_EditSummary"] = "Edit Summary:",
        ["Wiki_MinorEdit"] = "Mark as minor edit",
        ["Wiki_BotEdit"] = "Mark as bot edit",
        ["Wiki_PushPublish"] = "Publish to MediaWiki",
        ["Wiki_StatusIdle"] = "Configure a MediaWiki site and click Test Connection.",
        ["Wiki_LoginSuccess"] = "Authenticated to '{0}' ({1}) as {2}.",
        ["Wiki_SiteOkAnon"] = "Connected to '{0}' ({1}) in read-only / anonymous mode.",
        ["Wiki_PullSuccess"] = "Fetched '{0}' (Revision {1}, {2} chars).",
        ["Wiki_PushSuccess"] = "Published '{0}' successfully! New revision ID: {1}.",

        // Dialogs & Prompts
        ["Pt_Title"] = "Page Templates Extractor & Inspector",
        ["Pt_TabLocal"] = "Active Editor Tab",
        ["Pt_TabRemote"] = "Remote MediaWiki Page (API)",
        ["Pt_LocalSummary"] = "Found {0} template call(s) across {1} unique template(s) in the active tab.",
        ["Pt_UniqueHeader"] = "Unique Templates on Page",
        ["Pt_OccurrencesHeader"] = "All {{Template}} Invocations",
        ["Pt_DetailHeader"] = "Selected Template Call / Schema & Source",
        ["Pt_JumpEditor"] = "Jump in Editor",
        ["Pt_OpenInHelper"] = "Open in Template Editor",
        ["Pt_SaveToSnippets"] = "Save to Snippets",
        ["Pt_SaveAllSnippets"] = "Save All Unique to Snippets",
        ["Pt_CopyList"] = "Copy Template List",
        ["Pt_WikiProfile"] = "Wiki Site:",
        ["Pt_RemotePage"] = "Page Title:",
        ["Pt_ReadRemoteBtn"] = "Read Page Templates",
        ["Pt_RemoteTranscluded"] = "API Transcluded Templates (prop=templates)",
        ["Pt_RemoteDirectCalls"] = "Direct Wikitext {{...}} Calls",
        ["Pt_FetchSchemaBtn"] = "Inspect Template Source & Params",
        ["Pt_OpenTemplateSourceTab"] = "Open Template:... Source in New Tab",
        ["Pt_RemoteStatusIdle"] = "Select a MediaWiki profile, enter a page title, and click Read Page Templates.",
        ["Pt_RemoteResultStatus"] = "Page '{0}': {1} transcluded template(s) via API, {2} direct wikitext call(s).",
        ["Pt_SchemaLoadedStatus"] = "Loaded '{0}' ({1} parameter(s) discovered).",
        ["Pt_SavedSnippetsMsg"] = "Saved {0} template(s) to Snippets.",

        ["Dlg_ConfirmUnsavedTitle"] = "Unsaved Changes",
        ["Dlg_ConfirmUnsaved"] = "Save changes to '{0}' before closing?",
        ["Dlg_AboutTitle"] = "About WikiDesk",
        ["Dlg_AboutBody"] = "WikiDesk v1.1.0 — Native Windows MediaWiki Editor\n\n• Split Wikitext syntax editor + live Vector preview\n• Visual Wikitable builder & Smart Paste from Excel/HTML/Word\n• Page Templates Extractor & Inspector (local wikitext + remote API prop=templates & TemplateData)\n• Native DOCX, Markdown, HTML & CSV converters (no LibreOffice needed)\n• Built-in MediaWiki Action API client (DPAPI-secured BotPassword login, pull, server preview & publish)\n• Full trilingual UI: English, 简体中文, 日本語",
        ["Dlg_ShortcutsTitle"] = "Keyboard Shortcuts",
        ["Dlg_ShortcutsBody"] = "Ctrl+N : New Tab\nCtrl+O : Open File\nCtrl+S : Save File\nCtrl+Shift+S : Save As\nCtrl+W : Close Tab\nCtrl+F / Ctrl+H : Find & Replace\nCtrl+B : Bold ('''...''')\nCtrl+I : Italic (''...'')\nCtrl+K : Internal Wiki Link ([[...]])\nCtrl+Shift+V : Smart Paste (Excel / HTML / Rich Text -> Wikitext)\nCtrl+T : Visual Wikitable Editor\nCtrl+J : Template & Infobox Helper\nCtrl+Shift+T : Inspect / Extract Page Templates\nCtrl+M : MediaWiki API Sync (Pull / Publish)",

        ["Welcome_SampleWikitext"] = """
{{Infobox software
| name               = WikiDesk
| developer          = Local Desktop Suite
| operating_system   = Windows Native (.NET WPF)
| programming_lang   = C# / AvalonEdit / WebView2
| license            = MIT
}}

'''WikiDesk''' is a lightweight, Windows-native editor for [[MediaWiki]] articles—designed so you never have to set up heavy office suites or external scripts just to write clean wikitext, build tables, or publish pages.<ref>Supports local `.wiki` files as well as direct MediaWiki `api.php` synchronization.</ref>

== Key Capabilities ==
* '''Live Split Preview''': Instant offline MediaWiki rendering with Vector styling, or optional server-side `action=parse` preview.
* '''Visual Table Editor (`Ctrl+T`)''': Click anywhere inside the table below and press '''Table Editor''' on the toolbar to edit rows, columns, headers, and sorting visually!
* '''Smart Paste (`Ctrl+Shift+V`) & Import''': Paste cells straight from Excel/HTML or import `.docx`, `.md`, and `.html` files.
* '''Multilingual UI''': Switch seamlessly between ''English'', ''简体中文'', and ''日本語'' from the '''Language''' menu or status bar.

== Feature Comparison ==
{| class="wikitable sortable"
|+ Desktop MediaWiki Authoring Workflow
! Feature !! Raw Notepad !! Office + Plugins !! WikiDesk Native
|-
| Startup Speed || Instant || Heavy || Instant
|-
| Visual `wikitable` Editing || Manual pipes ||Fragile export || Built-in Grid (`Ctrl+T`)
|-
| `.docx` / Markdown / Excel Import || None || Partial || Native One-Click
|-
| Direct `api.php` Pull & Publish || None || Requires scripts || Built-in (`Ctrl+M`)
|}

== Code & Markup Example ==
<syntaxhighlight lang="mediawiki">
=== Sub-section ===
Use [[Internal Links|custom labels]], '''bold''', ''italics'', and {{Templates|param=value}}.
</syntaxhighlight>

== References ==
<references />

[[Category:MediaWiki Editors]]
[[Category:Windows Native Software]]
"""
    };

    public static readonly IReadOnlyDictionary<string, string> ZhCn = new Dictionary<string, string>
    {
        ["App_Title"] = "WikiDesk — 原生 MediaWiki 桌面编辑器",
        ["Untitled"] = "未命名条目.wiki",
        ["Ready"] = "就绪",

        // Menus - File
        ["Menu_File"] = "文件(_F)",
        ["Menu_New"] = "新建条目",
        ["Menu_Open"] = "打开文件...",
        ["Menu_OpenFolder"] = "打开工作区文件夹...",
        ["Menu_Save"] = "保存",
        ["Menu_SaveAs"] = "另存为...",
        ["Menu_ImportConvert"] = "导入与格式转换 (DOCX / Markdown / HTML / CSV)...",
        ["Menu_ExportHtml"] = "导出渲染后的 HTML...",
        ["Menu_CloseTab"] = "关闭标签页",
        ["Menu_Exit"] = "退出",

        // Menus - Edit
        ["Menu_Edit"] = "编辑(_E)",
        ["Menu_Undo"] = "撤销",
        ["Menu_Redo"] = "重做",
        ["Menu_Cut"] = "剪切",
        ["Menu_Copy"] = "复制",
        ["Menu_Paste"] = "粘贴纯文本",
        ["Menu_SmartPaste"] = "智能粘贴为维基文本 (Excel 表格 / HTML / 富文本)",
        ["Menu_FindReplace"] = "查找与替换...",
        ["Menu_SelectAll"] = "全选",

        // Menus - Insert
        ["Menu_Insert"] = "插入(_I)",
        ["Menu_Heading2"] = "二级标题 (== H2 ==)",
        ["Menu_Heading3"] = "三级标题 (=== H3 ===)",
        ["Menu_Heading4"] = "四级标题 (==== H4 ====)",
        ["Menu_Bold"] = "粗体 ('''...''')",
        ["Menu_Italic"] = "斜体 (''...'')",
        ["Menu_Underline"] = "下划线 (<u>...</u>)",
        ["Menu_Strike"] = "删除线 (<s>...</s>)",
        ["Menu_Code"] = "代码高亮块 (<syntaxhighlight>)",
        ["Menu_Nowiki"] = "忽略维基语法 (<nowiki>)",
        ["Menu_InternalLink"] = "内部链接 ([[页面|显示文字]])",
        ["Menu_ExternalLink"] = "外部链接 ([https://... 标题])",
        ["Menu_ImageFile"] = "图片 / 文件 ([[File:Example.png|thumb|说明]])",
        ["Menu_Reference"] = "脚注引用 (<ref>...</ref>)",
        ["Menu_ReferencesList"] = "参考文献章节 (== 参考文献 == + <references />)",
        ["Menu_BulletList"] = "无序列表 (*)",
        ["Menu_NumberList"] = "有序列表 (#)",
        ["Menu_Category"] = "页面分类 ([[Category:...]])",
        ["Menu_Redirect"] = "重定向 (#REDIRECT [[...]])",
        ["Menu_Comment"] = "隐藏注释 (<!-- ... -->)",
        ["Menu_VisualTable"] = "可视化维基表格编辑器...",
        ["Menu_TemplateHelper"] = "模板与信息框 (Infobox) 助手...",
        ["Menu_PageTemplates"] = "解析与提取页面模板...",

        // Menus - MediaWiki API
        ["Menu_Wiki"] = "Media_Wiki 同步",
        ["Menu_WikiManager"] = "站点连接、拉取与发布...",
        ["Menu_WikiPull"] = "从 MediaWiki 拉取页面...",
        ["Menu_WikiPush"] = "发布当前标签页至 MediaWiki...",
        ["Menu_WikiServerPreview"] = "使用已连接站点的服务端预览 (action=parse)",

        // Menus - View & Language & Help
        ["Menu_View"] = "视图(_V)",
        ["Menu_ViewSplit"] = "分栏视图 (源码 + 实时预览)",
        ["Menu_ViewEditorOnly"] = "仅显示编辑器",
        ["Menu_ViewPreviewOnly"] = "仅显示实时预览",
        ["Menu_ToggleSidebar"] = "显示/隐藏左侧边栏",
        ["Menu_WordWrap"] = "自动换行",
        ["Menu_SyncScroll"] = "同步滚动",
        ["Menu_DarkTheme"] = "深色主题",
        ["Menu_ZoomIn"] = "放大编辑器字号",
        ["Menu_ZoomOut"] = "缩小编辑器字号",
        ["Menu_ZoomReset"] = "重置编辑器字号",
        ["Menu_Language"] = "语言(_L)",
        ["Lang_En"] = "English (en)",
        ["Lang_ZhCn"] = "简体中文 (zh-CN)",
        ["Lang_Ja"] = "日本語 (jp)",
        ["Menu_Help"] = "帮助(_H)",
        ["Menu_LoadSample"] = "打开示例维基文本指南",
        ["Menu_Shortcuts"] = "键盘快捷键",
        ["Menu_About"] = "关于 WikiDesk",

        // Toolbar Labels & Tooltips
        ["Tb_New"] = "新建",
        ["Tb_Open"] = "打开",
        ["Tb_Save"] = "保存",
        ["Tb_Bold"] = "粗体",
        ["Tb_Italic"] = "斜体",
        ["Tb_Strike"] = "删除线",
        ["Tb_Code"] = "代码",
        ["Tb_Nowiki"] = "纯文本",
        ["Tb_H2"] = "H2",
        ["Tb_H3"] = "H3",
        ["Tb_WikiLink"] = "[[内链]]",
        ["Tb_ExtLink"] = "[外链]",
        ["Tb_File"] = "图片",
        ["Tb_Ref"] = "<ref>",
        ["Tb_Table"] = "可视化表格",
        ["Tb_SmartPaste"] = "智能粘贴",
        ["Tb_Template"] = "{{模板}}",
        ["Tb_PageTemplates"] = "提取模板",
        ["Tb_Import"] = "导入转换",
        ["Tb_WikiSync"] = "Wiki 同步",
        ["Tb_Split"] = "分栏",
        ["Tb_Theme"] = "主题",

        ["Tip_New"] = "新建维基文本标签页 (Ctrl+N)",
        ["Tip_Open"] = "打开本地 .wiki / .mediawiki / .txt 文件 (Ctrl+O)",
        ["Tip_Save"] = "保存到本地文件 (Ctrl+S)",
        ["Tip_Bold"] = "粗体 '''文字''' (Ctrl+B)",
        ["Tip_Italic"] = "斜体 ''文字'' (Ctrl+I)",
        ["Tip_Table"] = "新建维基表格，或可视化编辑光标所在的现有表格 (Ctrl+T)",
        ["Tip_SmartPaste"] = "将剪贴板中的 Excel 表格、HTML 或富文本自动转换为 MediaWiki 语法 (Ctrl+Shift+V)",
        ["Tip_Template"] = "在光标处插入或可视化编辑 {{模板}} / Infobox 参数 (Ctrl+J)",
        ["Tip_PageTemplates"] = "读取当前条目或远程 MediaWiki 页面所使用的全部模板、参数定义及源码 (Ctrl+Shift+T)",
        ["Tip_Import"] = "将 Word (.docx)、Markdown (.md)、HTML 或 CSV 导入转换为维基文本",
        ["Tip_WikiSync"] = "连接 MediaWiki API：登录、搜索、拉取远程条目或直接发布修改 (Ctrl+M)",

        // Sidebar
        ["Side_Explorer"] = "文件",
        ["Side_Outline"] = "大纲",
        ["Side_Templates"] = "模板",
        ["Side_Snippets"] = "片段库",
        ["Side_EditTemplate"] = "编辑调用",
        ["Side_InspectTemplates"] = "模板提取器...",
        ["Side_OpenFolderBtn"] = "打开目录",
        ["Side_RefreshBtn"] = "刷新",
        ["Side_FilterPlaceholder"] = "筛选文件名...",
        ["Side_NoFolder"] = "打开本地文件夹以浏览 .wiki、.mediawiki、.txt 和 .md 文档。",
        ["Side_NoHeadings"] = "当前条目中暂无 == 章节标题 ==。",
        ["Side_InsertSnippet"] = "插入所选",
        ["Side_NewSnippet"] = "新增片段",
        ["Side_DeleteSnippet"] = "删除",
        ["Side_SnippetTitlePrompt"] = "片段名称：",

        // Find & Replace Bar
        ["Find_Label"] = "查找：",
        ["Replace_Label"] = "替换：",
        ["Find_Next"] = "下一个",
        ["Find_Prev"] = "上一个",
        ["Find_Replace"] = "替换",
        ["Find_ReplaceAll"] = "全部替换",
        ["Find_Regex"] = "正则",
        ["Find_MatchCase"] = "区分大小写",
        ["Find_MatchesCount"] = "共 {0} 处匹配",
        ["Find_NoMatches"] = "无匹配项",
        ["Find_ReplacedCount"] = "已替换 {0} 处匹配内容。",

        // Panes & Status Bar
        ["Pane_Wikitext"] = "WIKITEXT 维基源码",
        ["Pane_Preview"] = "MEDIAWIKI 实时渲染预览",
        ["Preview_LocalMode"] = "本地即时渲染引擎",
        ["Preview_ServerMode"] = "远程站点 API (action=parse)",
        ["Preview_Refresh"] = "刷新",
        ["Status_LnCol"] = "行 {0}, 列 {1}",
        ["Status_Stats"] = "{0} 字符 · {1} 词 · {2} 行",
        ["Status_Offline"] = "本地离线模式 (未连接站点)",
        ["Status_ConnectedTo"] = "已连接站点：{0}",
        ["Status_Saved"] = "已保存：{0}",
        ["Status_ExportedHtml"] = "已导出 HTML：{0}",
        ["Status_SmartPasted"] = "已将剪贴板内容智能转换为 MediaWiki 语法。",

        // Visual Table Editor
        ["Table_Title"] = "MediaWiki 可视化表格编辑器",
        ["Table_DetectedExisting"] = "已识别光标所在的现有维基表格（应用后将原地更新该表格）。",
        ["Table_CreatingNew"] = "正在创建新的维基表格（应用后将插入至光标位置）。",
        ["Table_Caption"] = "表格标题：",
        ["Table_HeaderRow"] = "首行作为表头 (!)",
        ["Table_Sortable"] = "允许列排序 (sortable)",
        ["Table_Collapsible"] = "允许折叠 (mw-collapsible)",
        ["Table_Collapsed"] = "默认折叠状态",
        ["Table_AddRow"] = "+ 添加行",
        ["Table_InsertRowAbove"] = "+ 上方插行",
        ["Table_DeleteRow"] = "− 删除行",
        ["Table_MoveRowUp"] = "↑ 上移行",
        ["Table_MoveRowDown"] = "↓ 下移行",
        ["Table_AddCol"] = "+ 添加列",
        ["Table_InsertColLeft"] = "+ 左侧插列",
        ["Table_DeleteCol"] = "− 删除列",
        ["Table_ColAlign"] = "列对齐：",
        ["Table_AlignAuto"] = "默认",
        ["Table_AlignLeft"] = "左对齐",
        ["Table_AlignCenter"] = "居中",
        ["Table_AlignRight"] = "右对齐",
        ["Table_PasteClipboard"] = "从剪贴板粘贴 Excel / CSV / HTML 表格",
        ["Table_PreviewWikitext"] = "生成的 MediaWiki 表格语法预览：",
        ["Table_Apply"] = "插入 / 更新表格",
        ["Table_Cancel"] = "取消",

        // Template & Infobox Helper
        ["Tpl_Title"] = "模板与信息框 (Infobox) 参数编辑器",
        ["Tpl_Preset"] = "常用预设：",
        ["Tpl_Name"] = "模板名称：",
        ["Tpl_BlockFormat"] = "多行信息框排版",
        ["Tpl_AlignEquals"] = "自动对齐等号 '='",
        ["Tpl_ParamName"] = "参数名",
        ["Tpl_ParamValue"] = "参数值",
        ["Tpl_ParamHint"] = "说明",
        ["Tpl_AddParam"] = "+ 添加参数",
        ["Tpl_RemoveParam"] = "− 删除所选",
        ["Tpl_SaveAsSnippet"] = "保存至片段库",
        ["Tpl_Preview"] = "生成的模板源码预览：",
        ["Tpl_Insert"] = "插入 / 更新模板",
        ["Tpl_Cancel"] = "取消",

        // Import & Convert Dialog
        ["Imp_Title"] = "导入文档并转换为 MediaWiki 语法",
        ["Imp_SourceFormat"] = "源文档格式：",
        ["Imp_FormatAuto"] = "自动识别",
        ["Imp_FormatDocx"] = "Word 文档 (.docx)",
        ["Imp_FormatMarkdown"] = "Markdown 文档 (.md)",
        ["Imp_FormatHtml"] = "HTML 网页 / 富文本 (.html)",
        ["Imp_FormatCsvTsv"] = "CSV / Excel 制表符表格 (.csv / .tsv)",
        ["Imp_BrowseFile"] = "浏览本地文件...",
        ["Imp_PasteClipboard"] = "读取系统剪贴板",
        ["Imp_ConvertBtn"] = "立即转换",
        ["Imp_SourceHeader"] = "源文件内容 / 摘要",
        ["Imp_ResultHeader"] = "转换后的 MediaWiki 维基文本",
        ["Imp_OpenNewTab"] = "在新标签页中打开",
        ["Imp_InsertCursor"] = "插入到当前光标处",
        ["Imp_Close"] = "关闭",

        // MediaWiki Sync Dialog
        ["Wiki_Title"] = "MediaWiki API 站点连接、拉取与发布",
        ["Wiki_Profiles"] = "已保存站点配置：",
        ["Wiki_NewProfile"] = "新建",
        ["Wiki_SaveProfile"] = "保存配置",
        ["Wiki_DeleteProfile"] = "删除",
        ["Wiki_ProfileName"] = "站点名称：",
        ["Wiki_SiteOrApiUrl"] = "站点地址 / api.php：",
        ["Wiki_UrlHint"] = "可直接填写维基主页地址（如 https://zh.wikipedia.org）或完整的 api.php 路径。",
        ["Wiki_Username"] = "用户名：",
        ["Wiki_Password"] = "机器人密码 / 密码：",
        ["Wiki_BotPasswordHint"] = "提示：推荐在站点的 Special:BotPasswords 创建专用机器人密码（本地使用 Windows DPAPI 加密存储）。",
        ["Wiki_TestLogin"] = "测试连接并登录",
        ["Wiki_TabPull"] = "搜索并拉取远程页面",
        ["Wiki_TabPush"] = "将当前标签页发布至站点",
        ["Wiki_SearchPlaceholder"] = "输入关键词搜索条目标题...",
        ["Wiki_SearchBtn"] = "搜索",
        ["Wiki_PageTitle"] = "目标页面标题：",
        ["Wiki_PullOpenTab"] = "拉取页面到编辑器",
        ["Wiki_EditSummary"] = "编辑摘要：",
        ["Wiki_MinorEdit"] = "标记为小修改 (minor)",
        ["Wiki_BotEdit"] = "标记为机器人编辑 (bot)",
        ["Wiki_PushPublish"] = "发布更改到 MediaWiki",
        ["Wiki_StatusIdle"] = "请填写 MediaWiki 站点信息并点击“测试连接并登录”。",
        ["Wiki_LoginSuccess"] = "已成功登录至“{0}”({1})，当前账号：{2}。",
        ["Wiki_SiteOkAnon"] = "已连接至“{0}”({1})（未登录 / 只读匿名模式）。",
        ["Wiki_PullSuccess"] = "已拉取页面《{0}》(修订版本 {1}，共 {2} 字符)。",
        ["Wiki_PushSuccess"] = "已成功发布《{0}》！最新修订版本 ID：{1}。",

        // Dialogs & Prompts
        ["Pt_Title"] = "页面模板读取与解析器",
        ["Pt_TabLocal"] = "当前编辑器标签页",
        ["Pt_TabRemote"] = "远程 MediaWiki 页面 (API)",
        ["Pt_LocalSummary"] = "在当前标签页中共识别到 {0} 处模板调用（共 {1} 个独立模板）。",
        ["Pt_UniqueHeader"] = "页面包含的独立模板",
        ["Pt_OccurrencesHeader"] = "全部 {{模板}} 调用明细",
        ["Pt_DetailHeader"] = "所选模板调用 / 参数结构与源码",
        ["Pt_JumpEditor"] = "定位到编辑器",
        ["Pt_OpenInHelper"] = "在模板助手中打开",
        ["Pt_SaveToSnippets"] = "存入片段库",
        ["Pt_SaveAllSnippets"] = "全部独立模板存入片段库",
        ["Pt_CopyList"] = "复制模板清单",
        ["Pt_WikiProfile"] = "目标站点：",
        ["Pt_RemotePage"] = "页面标题：",
        ["Pt_ReadRemoteBtn"] = "读取页面模板",
        ["Pt_RemoteTranscluded"] = "API 嵌入模板列表 (prop=templates)",
        ["Pt_RemoteDirectCalls"] = "页面源码直接调用的 {{...}}",
        ["Pt_FetchSchemaBtn"] = "读取该模板源码与参数定义",
        ["Pt_OpenTemplateSourceTab"] = "在新标签页打开 Template:... 源码",
        ["Pt_RemoteStatusIdle"] = "请选择 MediaWiki 站点并输入条目标题，点击“读取页面模板”。",
        ["Pt_RemoteResultStatus"] = "页面《{0}》：API 返回 {1} 个嵌入模板，源码包含 {2} 处直接调用。",
        ["Pt_SchemaLoadedStatus"] = "已读取《{0}》（识别出 {1} 个模板参数）。",
        ["Pt_SavedSnippetsMsg"] = "已将 {0} 个模板保存至片段库。",

        ["Dlg_ConfirmUnsavedTitle"] = "未保存的更改",
        ["Dlg_ConfirmUnsaved"] = "关闭前是否保存对“{0}”的更改？",
        ["Dlg_AboutTitle"] = "关于 WikiDesk",
        ["Dlg_AboutBody"] = "WikiDesk v1.1.0 — Windows 原生 MediaWiki 编辑器\n\n• 维基语法高亮源码 + Vector 风格实时渲染双栏视图\n• 可视化 wikitable 表格编辑器，支持 Excel / HTML / Word 智能粘贴\n• 页面模板读取与解析器（支持本地维基源码解析 + 远程 API prop=templates 与 TemplateData 参数提取）\n• 原生内置 DOCX、Markdown、HTML 与 CSV 转换器（无需配置 LibreOffice）\n• 内置 MediaWiki Action API 客户端（Windows DPAPI 加密凭据、拉取、服务端预览与一键发布）\n• 完整中 / 英 / 日三语界面实时切换",
        ["Dlg_ShortcutsTitle"] = "键盘快捷键",
        ["Dlg_ShortcutsBody"] = "Ctrl+N : 新建标签页\nCtrl+O : 打开本地文件\nCtrl+S : 保存文件\nCtrl+Shift+S : 另存为\nCtrl+W : 关闭当前标签页\nCtrl+F / Ctrl+H : 查找与替换\nCtrl+B : 粗体 ('''...''')\nCtrl+I : 斜体 (''...'')\nCtrl+K : 插入内部链接 ([[...]])\nCtrl+Shift+V : 智能粘贴 (Excel / HTML / 富文本 -> 维基语法)\nCtrl+T : 可视化维基表格编辑器\nCtrl+J : 模板与 Infobox 参数助手\nCtrl+Shift+T : 读取与解析页面模板\nCtrl+M : MediaWiki API 同步与发布",

        ["Welcome_SampleWikitext"] = """
{{Infobox software
| name               = WikiDesk
| developer          = 原生桌面工具套件
| operating_system   = Windows 原生 (.NET WPF)
| programming_lang   = C# / AvalonEdit / WebView2
| license            = MIT
}}

'''WikiDesk''' 是一款轻量级、Windows 原生的 [[MediaWiki]] 本地编辑器——无需配置繁琐的 LibreOffice + WikiTools 插件，即可高效编写维基文本、可视化编辑表格、导入文档并直接同步到 MediaWiki 站点。<ref>同时支持本地 `.wiki` 文件管理与远程 MediaWiki `api.php` 接口同步。</ref>

== 核心功能亮点 ==
* '''双栏实时预览'''：内置零延迟离线 Vector 风格渲染引擎，也可切换为站点服务端 `action=parse` 精确预览。
* '''可视化表格编辑器 (`Ctrl+T`)'''：将光标放到下方表格内任意位置，点击工具栏的'''可视化表格'''即可像电子表格一样增删行列、调整对齐！
* '''智能粘贴 (`Ctrl+Shift+V`) 与文档导入'''：直接从 Excel 或网页复制表格粘贴为 `wikitable`，或一键导入 `.docx`、`.md`、`.html` 文件。
* '''多语言实时切换'''：随时在菜单栏或底部状态栏切换 ''简体中文''、''English'' 与 ''日本語''。

== 工作流对比 ==
{| class="wikitable sortable"
|+ MediaWiki 本地编写方案对比
! 功能特性 !! 普通记事本 !! LibreOffice + 插件 !! WikiDesk 原生版
|-
| 启动与响应速度 || 极快 || 笨重缓慢 || 极快
|-
| `wikitable` 表格编辑 || 手写竖线易出错 || 导出格式繁琐 || 内置可视化网格 (`Ctrl+T`)
|-
| Word / Markdown / Excel 转换 || 不支持 || 需额外扩展 || 原生内置一键转换
|-
| `api.php` 拉取与发布 || 不支持 || 需配置脚本 || 内置客户端 (`Ctrl+M`)
|}

== 语法高亮示例 ==
<syntaxhighlight lang="mediawiki">
=== 三级标题 ===
支持 [[内部链接|自定义显示文字]]、'''粗体'''、''斜体'' 以及 {{模板调用|参数=值}}。
</syntaxhighlight>

== 参考文献 ==
<references />

[[Category:MediaWiki编辑器]]
[[Category:Windows原生软件]]
"""
    };

    public static readonly IReadOnlyDictionary<string, string> Ja = new Dictionary<string, string>
    {
        ["App_Title"] = "WikiDesk — ネイティブ MediaWiki エディター",
        ["Untitled"] = "無題の記事.wiki",
        ["Ready"] = "準備完了",

        // Menus - File
        ["Menu_File"] = "ファイル(_F)",
        ["Menu_New"] = "新規記事",
        ["Menu_Open"] = "ファイルを開く...",
        ["Menu_OpenFolder"] = "ワークスペースフォルダーを開く...",
        ["Menu_Save"] = "保存",
        ["Menu_SaveAs"] = "名前を付けて保存...",
        ["Menu_ImportConvert"] = "インポート・変換 (DOCX / Markdown / HTML / CSV)...",
        ["Menu_ExportHtml"] = "レンダリング済み HTML をエクスポート...",
        ["Menu_CloseTab"] = "タブを閉じる",
        ["Menu_Exit"] = "終了",

        // Menus - Edit
        ["Menu_Edit"] = "編集(_E)",
        ["Menu_Undo"] = "元に戻す",
        ["Menu_Redo"] = "やり直し",
        ["Menu_Cut"] = "切り取り",
        ["Menu_Copy"] = "コピー",
        ["Menu_Paste"] = "プレーンテキストとして貼り付け",
        ["Menu_SmartPaste"] = "ウィキテキストとしてスマート貼り付け (Excel / HTML / リッチテキスト)",
        ["Menu_FindReplace"] = "検索と置換...",
        ["Menu_SelectAll"] = "すべて選択",

        // Menus - Insert
        ["Menu_Insert"] = "挿入(_I)",
        ["Menu_Heading2"] = "見出し 2 (== H2 ==)",
        ["Menu_Heading3"] = "見出し 3 (=== H3 ===)",
        ["Menu_Heading4"] = "見出し 4 (==== H4 ====)",
        ["Menu_Bold"] = "太字 ('''...''')",
        ["Menu_Italic"] = "斜体 (''...'')",
        ["Menu_Underline"] = "下線 (<u>...</u>)",
        ["Menu_Strike"] = "取り消し線 (<s>...</s>)",
        ["Menu_Code"] = "コードブロック (<syntaxhighlight>)",
        ["Menu_Nowiki"] = "ウィキ構文を無効化 (<nowiki>)",
        ["Menu_InternalLink"] = "内部リンク ([[ページ名|表示名]])",
        ["Menu_ExternalLink"] = "外部リンク ([https://... 表示名])",
        ["Menu_ImageFile"] = "画像・ファイル ([[File:Example.png|thumb|キャプション]])",
        ["Menu_Reference"] = "脚注 (<ref>...</ref>)",
        ["Menu_ReferencesList"] = "脚注一覧セクション (== 脚注 == + <references />)",
        ["Menu_BulletList"] = "箇条書き (*)",
        ["Menu_NumberList"] = "番号付き箇条書き (#)",
        ["Menu_Category"] = "カテゴリ ([[Category:...]])",
        ["Menu_Redirect"] = "リダイレクト (#REDIRECT [[...]])",
        ["Menu_Comment"] = "コメントアウト (<!-- ... -->)",
        ["Menu_VisualTable"] = "ビジュアル wikitable エディター...",
        ["Menu_TemplateHelper"] = "テンプレート・基礎情報 (Infobox) エディター...",
        ["Menu_PageTemplates"] = "ページのテンプレート解析・取得...",

        // Menus - MediaWiki API
        ["Menu_Wiki"] = "Media_Wiki 連携",
        ["Menu_WikiManager"] = "Wiki 接続・取得・公開...",
        ["Menu_WikiPull"] = "MediaWiki からページを取得...",
        ["Menu_WikiPush"] = "現在のタブを MediaWiki に公開...",
        ["Menu_WikiServerPreview"] = "接続先サーバー API でプレビュー (action=parse)",

        // Menus - View & Language & Help
        ["Menu_View"] = "表示(_V)",
        ["Menu_ViewSplit"] = "分割表示 (ソース + ライブプレビュー)",
        ["Menu_ViewEditorOnly"] = "エディターのみ",
        ["Menu_ViewPreviewOnly"] = "ライブプレビューのみ",
        ["Menu_ToggleSidebar"] = "左サイドバーの表示切替",
        ["Menu_WordWrap"] = "右端で折り返す",
        ["Menu_SyncScroll"] = "スクロール同期",
        ["Menu_DarkTheme"] = "ダークテーマ",
        ["Menu_ZoomIn"] = "フォントサイズを拡大",
        ["Menu_ZoomOut"] = "フォントサイズを縮小",
        ["Menu_ZoomReset"] = "フォントサイズをリセット",
        ["Menu_Language"] = "言語(_L)",
        ["Lang_En"] = "English (en)",
        ["Lang_ZhCn"] = "简体中文 (zh-CN)",
        ["Lang_Ja"] = "日本語 (jp)",
        ["Menu_Help"] = "ヘルプ(_H)",
        ["Menu_LoadSample"] = "サンプル記事ガイドを開く",
        ["Menu_Shortcuts"] = "キーボードショートカット",
        ["Menu_About"] = "WikiDesk について",

        // Toolbar Labels & Tooltips
        ["Tb_New"] = "新規",
        ["Tb_Open"] = "開く",
        ["Tb_Save"] = "保存",
        ["Tb_Bold"] = "太字",
        ["Tb_Italic"] = "斜体",
        ["Tb_Strike"] = "打消",
        ["Tb_Code"] = "コード",
        ["Tb_Nowiki"] = "Nowiki",
        ["Tb_H2"] = "H2",
        ["Tb_H3"] = "H3",
        ["Tb_WikiLink"] = "[[リンク]]",
        ["Tb_ExtLink"] = "[外部URL]",
        ["Tb_File"] = "画像",
        ["Tb_Ref"] = "<ref>",
        ["Tb_Table"] = "表エディター",
        ["Tb_SmartPaste"] = "スマート貼付",
        ["Tb_Template"] = "{{テンプレート}}",
        ["Tb_PageTemplates"] = "テンプレート解析",
        ["Tb_Import"] = "変換取込",
        ["Tb_WikiSync"] = "Wiki 同期",
        ["Tb_Split"] = "分割",
        ["Tb_Theme"] = "テーマ",

        ["Tip_New"] = "新しいウィキテキストタブを作成 (Ctrl+N)",
        ["Tip_Open"] = "ローカルの .wiki / .mediawiki / .txt ファイルを開く (Ctrl+O)",
        ["Tip_Save"] = "ローカルファイルに保存 (Ctrl+S)",
        ["Tip_Bold"] = "太字 '''テキスト''' (Ctrl+B)",
        ["Tip_Italic"] = "斜体 ''テキスト'' (Ctrl+I)",
        ["Tip_Table"] = "新しい wikitable を作成、またはカーソル位置の表を視覚的に編集 (Ctrl+T)",
        ["Tip_SmartPaste"] = "コピーした Excel セル・HTML 表・リッチテキストを MediaWiki 記法に変換して貼り付け (Ctrl+Shift+V)",
        ["Tip_Template"] = "カーソル位置の {{テンプレート}} / Infobox 引数を挿入・編集 (Ctrl+J)",
        ["Tip_PageTemplates"] = "現在の記事またはリモート MediaWiki ページで使用されている全テンプレート・引数定義・ソースを取得 (Ctrl+Shift+T)",
        ["Tip_Import"] = "Word (.docx)、Markdown (.md)、HTML、CSV をウィキテキストに変換",
        ["Tip_WikiSync"] = "MediaWiki API に接続：ログイン、検索、記事の取得、編集の公開 (Ctrl+M)",

        // Sidebar
        ["Side_Explorer"] = "ファイル",
        ["Side_Outline"] = "見出し",
        ["Side_Templates"] = "テンプレート",
        ["Side_Snippets"] = "スニペット",
        ["Side_EditTemplate"] = "呼び出し編集",
        ["Side_InspectTemplates"] = "解析ウィンドウ...",
        ["Side_OpenFolderBtn"] = "フォルダーを開く",
        ["Side_RefreshBtn"] = "更新",
        ["Side_FilterPlaceholder"] = "ファイルを絞り込み...",
        ["Side_NoFolder"] = "ローカルフォルダーを開くと .wiki / .mediawiki / .txt / .md ファイルを一覧表示します。",
        ["Side_NoHeadings"] = "現在の記事には == 見出し == がまだありません。",
        ["Side_InsertSnippet"] = "選択項目を挿入",
        ["Side_NewSnippet"] = "新規登録",
        ["Side_DeleteSnippet"] = "削除",
        ["Side_SnippetTitlePrompt"] = "スニペット名：",

        // Find & Replace Bar
        ["Find_Label"] = "検索：",
        ["Replace_Label"] = "置換：",
        ["Find_Next"] = "次へ",
        ["Find_Prev"] = "前へ",
        ["Find_Replace"] = "置換",
        ["Find_ReplaceAll"] = "すべて置換",
        ["Find_Regex"] = "正規表現",
        ["Find_MatchCase"] = "大小区別",
        ["Find_MatchesCount"] = "{0} 件一致",
        ["Find_NoMatches"] = "一致なし",
        ["Find_ReplacedCount"] = "{0} 件を置換しました。",

        // Panes & Status Bar
        ["Pane_Wikitext"] = "WIKITEXT ソース",
        ["Pane_Preview"] = "MEDIAWIKI ライブプレビュー",
        ["Preview_LocalMode"] = "ローカル即時レンダラー",
        ["Preview_ServerMode"] = "サーバー API (action=parse)",
        ["Preview_Refresh"] = "再読込",
        ["Status_LnCol"] = "{0} 行, {1} 列",
        ["Status_Stats"] = "{0} 文字 · {1} 語 · {2} 行",
        ["Status_Offline"] = "ローカルモード (Wiki 未接続)",
        ["Status_ConnectedTo"] = "接続先: {0}",
        ["Status_Saved"] = "保存完了: {0}",
        ["Status_ExportedHtml"] = "HTML 出力完了: {0}",
        ["Status_SmartPasted"] = "クリップボードの内容を MediaWiki 記法に変換しました。",

        // Visual Table Editor
        ["Table_Title"] = "MediaWiki ビジュアル表エディター",
        ["Table_DetectedExisting"] = "カーソル位置の既存 wikitable を編集中です（適用すると元の表を置き換えます）。",
        ["Table_CreatingNew"] = "新規 wikitable を作成中です（カーソル位置に挿入されます）。",
        ["Table_Caption"] = "キャプション：",
        ["Table_HeaderRow"] = "先頭行を見出しにする (!)",
        ["Table_Sortable"] = "ソート可能 (sortable)",
        ["Table_Collapsible"] = "折りたたみ可能 (mw-collapsible)",
        ["Table_Collapsed"] = "初期状態で折りたたむ",
        ["Table_AddRow"] = "+ 行追加",
        ["Table_InsertRowAbove"] = "+ 上に行挿入",
        ["Table_DeleteRow"] = "− 行削除",
        ["Table_MoveRowUp"] = "↑ 行を上へ",
        ["Table_MoveRowDown"] = "↓ 行を下へ",
        ["Table_AddCol"] = "+ 列追加",
        ["Table_InsertColLeft"] = "+ 左に列挿入",
        ["Table_DeleteCol"] = "− 列削除",
        ["Table_ColAlign"] = "列の配置：",
        ["Table_AlignAuto"] = "標準",
        ["Table_AlignLeft"] = "左揃え",
        ["Table_AlignCenter"] = "中央揃え",
        ["Table_AlignRight"] = "右揃え",
        ["Table_PasteClipboard"] = "Excel / CSV / HTML の表を貼り付け",
        ["Table_PreviewWikitext"] = "生成される MediaWiki 表記法：",
        ["Table_Apply"] = "表を挿入・更新",
        ["Table_Cancel"] = "キャンセル",

        // Template & Infobox Helper
        ["Tpl_Title"] = "テンプレート・基礎情報 (Infobox) 引数エディター",
        ["Tpl_Preset"] = "プリセット：",
        ["Tpl_Name"] = "テンプレート名：",
        ["Tpl_BlockFormat"] = "複数行フォーマット (Infobox 向け)",
        ["Tpl_AlignEquals"] = "'=' の位置を揃える",
        ["Tpl_ParamName"] = "引数名",
        ["Tpl_ParamValue"] = "値",
        ["Tpl_ParamHint"] = "備考",
        ["Tpl_AddParam"] = "+ 引数を追加",
        ["Tpl_RemoveParam"] = "− 選択行を削除",
        ["Tpl_SaveAsSnippet"] = "スニペットに保存",
        ["Tpl_Preview"] = "生成されるテンプレート構文：",
        ["Tpl_Insert"] = "挿入・更新",
        ["Tpl_Cancel"] = "キャンセル",

        // Import & Convert Dialog
        ["Imp_Title"] = "ドキュメントのインポート・MediaWiki 変換",
        ["Imp_SourceFormat"] = "変換元の形式：",
        ["Imp_FormatAuto"] = "自動判定",
        ["Imp_FormatDocx"] = "Word 文書 (.docx)",
        ["Imp_FormatMarkdown"] = "Markdown (.md)",
        ["Imp_FormatHtml"] = "HTML / リッチテキスト (.html)",
        ["Imp_FormatCsvTsv"] = "CSV / Excel タブ区切り表 (.csv / .tsv)",
        ["Imp_BrowseFile"] = "ファイルを参照...",
        ["Imp_PasteClipboard"] = "クリップボードから読込",
        ["Imp_ConvertBtn"] = "変換を実行",
        ["Imp_SourceHeader"] = "変換元の内容・ファイル概要",
        ["Imp_ResultHeader"] = "変換された MediaWiki ウィキテキスト",
        ["Imp_OpenNewTab"] = "新しいタブで開く",
        ["Imp_InsertCursor"] = "現在のカーソル位置に挿入",
        ["Imp_Close"] = "閉じる",

        // MediaWiki Sync Dialog
        ["Wiki_Title"] = "MediaWiki API 接続・記事の取得と公開",
        ["Wiki_Profiles"] = "保存済みプロファイル：",
        ["Wiki_NewProfile"] = "新規",
        ["Wiki_SaveProfile"] = "プロファイル保存",
        ["Wiki_DeleteProfile"] = "削除",
        ["Wiki_ProfileName"] = "表示名：",
        ["Wiki_SiteOrApiUrl"] = "Wiki URL / api.php：",
        ["Wiki_UrlHint"] = "Wiki のベース URL（例: https://ja.wikipedia.org）または api.php の URL を入力してください。",
        ["Wiki_Username"] = "ユーザー名：",
        ["Wiki_Password"] = "ボットパスワード / パスワード：",
        ["Wiki_BotPasswordHint"] = "ヒント: MediaWiki の Special:BotPasswords で発行したボットパスワードを推奨します（Windows DPAPI で暗号化保存）。",
        ["Wiki_TestLogin"] = "接続テスト＆ログイン",
        ["Wiki_TabPull"] = "リモート記事の検索・取得",
        ["Wiki_TabPush"] = "現在のタブを Wiki に公開",
        ["Wiki_SearchPlaceholder"] = "記事タイトルを検索...",
        ["Wiki_SearchBtn"] = "検索",
        ["Wiki_PageTitle"] = "対象ページ名：",
        ["Wiki_PullOpenTab"] = "記事をエディターに読み込む",
        ["Wiki_EditSummary"] = "編集内容の要約：",
        ["Wiki_MinorEdit"] = "細部の編集としてマーク (minor)",
        ["Wiki_BotEdit"] = "ボット編集としてマーク (bot)",
        ["Wiki_PushPublish"] = "MediaWiki に公開する",
        ["Wiki_StatusIdle"] = "接続先 MediaWiki の情報を入力し、「接続テスト＆ログイン」をクリックしてください。",
        ["Wiki_LoginSuccess"] = "「{0}」({1}) に {2} としてログインしました。",
        ["Wiki_SiteOkAnon"] = "「{0}」({1}) に接続しました（未ログイン・閲覧モード）。",
        ["Wiki_PullSuccess"] = "「{0}」を取得しました（版 ID: {1}、{2} 文字）。",
        ["Wiki_PushSuccess"] = "「{0}」を公開しました！新しい版 ID: {1}",

        // Dialogs & Prompts
        ["Pt_Title"] = "ページテンプレート抽出・インスペクター",
        ["Pt_TabLocal"] = "現在のエディタータブ",
        ["Pt_TabRemote"] = "リモート MediaWiki ページ (API)",
        ["Pt_LocalSummary"] = "現在のタブから {0} 箇所のテンプレート呼び出し（{1} 種類のテンプレート）を検出しました。",
        ["Pt_UniqueHeader"] = "ページ内のユニークテンプレート",
        ["Pt_OccurrencesHeader"] = "すべての {{テンプレート}} 呼び出し",
        ["Pt_DetailHeader"] = "選択中のテンプレート構文・引数スキーマ・ソース",
        ["Pt_JumpEditor"] = "エディターへ移動",
        ["Pt_OpenInHelper"] = "テンプレートエディターで開く",
        ["Pt_SaveToSnippets"] = "スニペットに保存",
        ["Pt_SaveAllSnippets"] = "全種類をスニペットに一括保存",
        ["Pt_CopyList"] = "一覧をコピー",
        ["Pt_WikiProfile"] = "接続先 Wiki:",
        ["Pt_RemotePage"] = "ページ名:",
        ["Pt_ReadRemoteBtn"] = "ページのテンプレートを取得",
        ["Pt_RemoteTranscluded"] = "API 参照テンプレート一覧 (prop=templates)",
        ["Pt_RemoteDirectCalls"] = "ページ本文の直接 {{...}} 呼び出し",
        ["Pt_FetchSchemaBtn"] = "テンプレートのソースと引数定義を取得",
        ["Pt_OpenTemplateSourceTab"] = "Template:... のソースを新規タブで開く",
        ["Pt_RemoteStatusIdle"] = "MediaWiki プロファイルを選択してページ名を入力し、「ページのテンプレートを取得」をクリックしてください。",
        ["Pt_RemoteResultStatus"] = "ページ「{0}」: API 経由で {1} 個の参照テンプレート、本文から {2} 箇所の直接呼び出しを取得しました。",
        ["Pt_SchemaLoadedStatus"] = "「{0}」を読み込みました（引数 {1} 個を検出）。",
        ["Pt_SavedSnippetsMsg"] = "{0} 個のテンプレートをスニペットに保存しました。",

        ["Dlg_ConfirmUnsavedTitle"] = "未保存の変更",
        ["Dlg_ConfirmUnsaved"] = "閉じる前に「{0}」への変更を保存しますか？",
        ["Dlg_AboutTitle"] = "WikiDesk について",
        ["Dlg_AboutBody"] = "WikiDesk v1.1.0 — Windows ネイティブ MediaWiki エディター\n\n• ウィキテキスト構文ハイライト＋Vector スタイルのライブプレビュー分割表示\n• ビジュアル wikitable 表エディター＆Excel / HTML / Word からのスマート貼り付け\n• ページテンプレート抽出・インスペクター（ローカル解析＋リモート API prop=templates・TemplateData 対応）\n• ネイティブ DOCX・Markdown・HTML・CSV 変換機能（LibreOffice 不要）\n• MediaWiki Action API クライアント内蔵（Windows DPAPI 暗号化認証、取得、サーバープレビュー、公開）\n• 日本語・简体中文・English のリアルタイム 3 言語切替対応",
        ["Dlg_ShortcutsTitle"] = "キーボードショートカット",
        ["Dlg_ShortcutsBody"] = "Ctrl+N : 新規タブ\nCtrl+O : ファイルを開く\nCtrl+S : 保存\nCtrl+Shift+S : 名前を付けて保存\nCtrl+W : タブを閉じる\nCtrl+F / Ctrl+H : 検索と置換\nCtrl+B : 太字 ('''...''')\nCtrl+I : 斜体 (''...'')\nCtrl+K : 内部リンク挿入 ([[...]])\nCtrl+Shift+V : スマート貼り付け (Excel / HTML / リッチテキスト -> ウィキ記法)\nCtrl+T : ビジュアル wikitable エディター\nCtrl+J : テンプレート・Infobox エディター\nCtrl+Shift+T : ページのテンプレート解析・取得\nCtrl+M : MediaWiki API 同期・公開",

        ["Welcome_SampleWikitext"] = """
{{Infobox software
| name               = WikiDesk
| developer          = ローカルデスクトップスイート
| operating_system   = Windows ネイティブ (.NET WPF)
| programming_lang   = C# / AvalonEdit / WebView2
| license            = MIT
}}

'''WikiDesk''' は、[[MediaWiki]] 記事作成のための軽量な Windows ネイティブエディターです。LibreOffice や外部スクリプトの複雑なセットアップなしで、ウィキテキストの執筆、表の視覚的な編集、既存文書の変換、MediaWiki サイトへの直接公開を行えます。<ref>ローカルの `.wiki` ファイル編集と、MediaWiki `api.php` 経由の同期の両方に対応しています。</ref>

== 主な機能 ==
* '''リアルタイム分割プレビュー'''：高速なオフライン Vector スタイル描画に加え、接続先サーバーの `action=parse` プレビューにも対応。
* '''ビジュアル表エディター (`Ctrl+T`)'''：下の表の中にカーソルを置いてツールバーの'''表エディター'''を押すと、スプレッドシート感覚で行・列を編集できます！
* '''スマート貼り付け (`Ctrl+Shift+V`) ＆文書インポート'''：Excel や Web の表をそのまま貼り付けて `wikitable` に変換したり、`.docx`・`.md`・`.html` を一括変換できます。
* '''3言語インターフェース'''：メニューまたはステータスバーから ''日本語''・''简体中文''・''English'' を即座に切り替え可能。

== 執筆環境の比較 ==
{| class="wikitable sortable"
|+ MediaWiki ローカル執筆ツールの比較
! 機能 !! メモ帳 !! LibreOffice + 拡張 !! WikiDesk ネイティブ
|-
| 起動と動作速度 || 高速 || 重い || 高速
|-
| `wikitable` の編集 || パイプ記号を手入力 || 出力崩れが多い || 内蔵グリッド編集 (`Ctrl+T`)
|-
| Word / Markdown / Excel 変換 || 非対応 || 追加設定が必要 || ネイティブ一発変換
|-
| `api.php` 取得・公開 || 非対応 || スクリプトが必要 || 内蔵クライアント (`Ctrl+M`)
|}

== 構文ハイライト例 ==
<syntaxhighlight lang="mediawiki">
=== サブセクション ===
[[内部リンク|表示テキスト]]、'''太字'''、''斜体''、{{テンプレート|引数=値}} を分かりやすく色分けします。
</syntaxhighlight>

== 脚注 ==
<references />

[[Category:MediaWikiエディタ]]
[[Category:Windows向けソフトウェア]]
"""
    };
}
