// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Xml;
using System.Xml.Linq;
using AwesomeAssertions;
using MudBlazor.Docs.Models;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Documentation;

/// <summary>
/// Tests for <see cref="XmlDocReader"/>, which replaced <c>XElement.Parse</c> so the docs no longer download System.Xml.
/// </summary>
/// <remarks>
/// Each test reads the same text with both readers and expects the nodes the API pages act on to match.
/// </remarks>
[TestFixture]
public sealed class XmlDocReaderTests
{
    /// <summary>
    /// Reads edge cases of well-formed and malformed XML the same way System.Xml does.
    /// </summary>
    [TestCase("Plain text.")]
    [TestCase("<c>A</c> <c>B</c>")]
    [TestCase("  Starts and ends with spaces.  ")]
    [TestCase("Line one\r\nline two\rline three\nline four")]
    [TestCase("&lt;MudButton&gt; &amp; &quot;x&quot; &apos;y&apos; &#65;&#x42;&#x1F600;")]
    [TestCase("<see href=\"https://example.com/?a=1&amp;b=2\">example</see> after")]
    [TestCase("<see cref='T:MudBlazor.MudButton' />")]
    [TestCase("<see langword=\"null\"/> or <see />")]
    [TestCase("<para>One</para><para/>")]
    [TestCase("a<!-- note -->b<![CDATA[c]]>d")]
    [TestCase("<see\tcref=\"T:A\"\r\n/>")]
    [TestCase("<see href=\"a\tb\nc\r\nd\" />")]
    [TestCase("<c  >x</c >")]
    [TestCase("<list type=\"bullet\"><item><description>x</description></item></list>")]
    [TestCase("Sorry guys, I was drunk when I <see cref wrote these docs, </burp>")]
    [TestCase("a & b")]
    [TestCase("<c>x")]
    [TestCase("x</c>")]
    [TestCase("<c>x</para>")]
    [TestCase("<c a='1' a='2'/>")]
    [TestCase("&nbsp;")]
    [TestCase("<see cref=\"a\"href=\"b\"/>")]
    [TestCase("<see cref=b/>")]
    [TestCase("<!-- open")]
    public void XmlDocReader_MatchesSystemXml(string text)
    {
        ReadWithXmlDocReader(text).Should().Equal(ReadWithSystemXml(text));
    }

    /// <summary>
    /// Reads every summary, remark, and return description in the API docs the same way System.Xml does.
    /// </summary>
    [Test]
    public void XmlDocReader_MatchesSystemXml_ForAllApiDocumentation()
    {
        var texts = new HashSet<string>();
        void Add(string text)
        {
            if (!string.IsNullOrWhiteSpace(text))
            {
                texts.Add(text);
            }
        }

        // Reading each type's members builds only that type, unlike ApiDocumentation.Properties, which would disturb ApiDocumentationTests.
        foreach (var type in ApiDocumentation.Types.Values)
        {
            Add(type.Summary);
            Add(type.Remarks);
            Add(type.Summary + " " + type.Remarks);
            IEnumerable<DocumentedMember> members = [.. type.Properties.Values, .. type.Methods.Values, .. type.Fields.Values, .. type.Events.Values];
            foreach (var member in members)
            {
                Add(member.Summary);
                Add(member.Remarks);
                Add(member.Summary + " " + member.Remarks);
                if (member is DocumentedMethod method)
                {
                    Add(method.Returns);
                    Add(member.Summary + " " + member.Remarks + "  Returns: " + method.Returns);
                    foreach (var parameter in method.Parameters)
                    {
                        Add(parameter.Summary);
                    }
                }
            }
        }

        texts.Count.Should().BeGreaterThan(1000, "the API docs should have been read");
        var mismatches = texts.Where(text => !ReadWithXmlDocReader(text).SequenceEqual(ReadWithSystemXml(text))).Take(5).ToList();
        mismatches.Should().BeEmpty();
    }

    /// <summary>
    /// Lists the nodes that <see cref="XmlDocReader"/> reads, or <c>error</c> when it rejects the text.
    /// </summary>
    private static List<string> ReadWithXmlDocReader(string text)
    {
        XmlDocReader reader;
        try
        {
            reader = new XmlDocReader(text);
        }
        catch (FormatException)
        {
            return ["error"];
        }

        var nodes = new List<string>();
        while (reader.Read())
        {
            switch (reader.NodeType)
            {
                case XmlDocNodeType.Element:
                    var empty = reader.IsEmptyElement;
                    var name = reader.Name;
                    var attribute = reader.MoveToFirstAttribute() ? $"{reader.Name}={reader.Value}" : "";
                    nodes.Add($"<{name} {attribute} empty={empty}>");
                    break;
                case XmlDocNodeType.EndElement:
                    nodes.Add($"</{reader.Name}>");
                    break;
                case XmlDocNodeType.Text:
                    nodes.Add("text:" + reader.Value);
                    break;
            }
        }

        return nodes;
    }

    /// <summary>
    /// Lists the nodes that the replaced <c>XElement.Parse</c> code read, without its wrapping element, or <c>error</c> when it rejects the text.
    /// </summary>
    private static List<string> ReadWithSystemXml(string text)
    {
        XElement xml;
        try
        {
            xml = XElement.Parse("<xml>" + text + "</xml>");
        }
        catch (XmlException)
        {
            return ["error"];
        }

        var nodes = new List<string>();
        using var reader = xml.CreateReader();
        while (reader.Read())
        {
            switch (reader.NodeType)
            {
                case XmlNodeType.Element when reader.Depth > 0:
                    var empty = reader.IsEmptyElement;
                    var name = reader.Name;
                    var attribute = reader.MoveToFirstAttribute() ? $"{reader.Name}={reader.Value}" : "";
                    nodes.Add($"<{name} {attribute} empty={empty}>");
                    break;
                case XmlNodeType.EndElement when reader.Depth > 0:
                    nodes.Add($"</{reader.Name}>");
                    break;
                case XmlNodeType.Text:
                    nodes.Add("text:" + reader.Value);
                    break;
            }
        }

        return nodes;
    }
}
