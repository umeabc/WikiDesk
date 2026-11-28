using System.IO;
using System.Xml;
using ICSharpCode.AvalonEdit.Highlighting;
using ICSharpCode.AvalonEdit.Highlighting.Xshd;

namespace WikiDesk.App.Highlighting;

public static class MediaWikiHighlighting
{
    public static IHighlightingDefinition Create(bool darkTheme)
    {
        var heading = darkTheme ? "#61AFEF" : "#0550AE";
        var template = darkTheme ? "#C678DD" : "#8250DF";
        var link = darkTheme ? "#56B6C2" : "#0969DA";
        var table = darkTheme ? "#E5C07B" : "#9A6700";
        var tag = darkTheme ? "#E06C75" : "#CF222E";
        var comment = darkTheme ? "#5C6370" : "#6E7781";
        var code = darkTheme ? "#98C379" : "#116329";
        var boldItalic = darkTheme ? "#D19A66" : "#953800";

        var xshd = $$"""
<?xml version="1.0" encoding="utf-8"?>
<SyntaxDefinition name="MediaWiki" xmlns="http://icsharpcode.net/sharpdevelop/syntaxdefinition/2008">
  <Color name="Heading" foreground="{{heading}}" fontWeight="bold" />
  <Color name="Template" foreground="{{template}}" />
  <Color name="Link" foreground="{{link}}" />
  <Color name="Table" foreground="{{table}}" fontWeight="bold" />
  <Color name="Tag" foreground="{{tag}}" />
  <Color name="Comment" foreground="{{comment}}" fontStyle="italic" />
  <Color name="Code" foreground="{{code}}" />
  <Color name="Formatting" foreground="{{boldItalic}}" fontWeight="bold" />

  <RuleSet>
    <Span color="Comment" multiline="true">
      <Begin>&lt;!--</Begin>
      <End>--&gt;</End>
    </Span>

    <Span color="Code" multiline="true">
      <Begin>&lt;syntaxhighlight</Begin>
      <End>&lt;/syntaxhighlight&gt;</End>
    </Span>

    <Span color="Code" multiline="true">
      <Begin>&lt;nowiki&gt;</Begin>
      <End>&lt;/nowiki&gt;</End>
    </Span>

    <Span color="Code" multiline="true">
      <Begin>&lt;pre&gt;</Begin>
      <End>&lt;/pre&gt;</End>
    </Span>

    <Span color="Template" multiline="true">
      <Begin>\{\{</Begin>
      <End>\}\}</End>
    </Span>

    <Span color="Link" multiline="false">
      <Begin>\[\[</Begin>
      <End>\]\]</End>
    </Span>

    <Span color="Link" multiline="false">
      <Begin>\[https?://</Begin>
      <End>\]</End>
    </Span>

    <Rule color="Heading">^={1,6}[^=\r\n]+={1,6}\s*$</Rule>
    <Rule color="Table">^(\{\||\|\}|\|-|\|\+|!|\|)</Rule>
    <Rule color="Table">(\|\||!!)</Rule>
    <Rule color="Formatting">('{2,5})</Rule>
    <Rule color="Tag">&lt;/?(ref|references|code|gallery|blockquote|u|s|sub|sup|br)(\s[^&gt;]*)?/?&gt;</Rule>
    <Rule color="Tag">__(NOTOC|TOC|FORCETOC|NOEDITSECTION)__</Rule>
  </RuleSet>
</SyntaxDefinition>
""";

        using var stringReader = new StringReader(xshd);
        using var xmlReader = XmlReader.Create(stringReader);
        return HighlightingLoader.Load(xmlReader, HighlightingManager.Instance);
    }
}
