// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Globalization;
using System.Text;

namespace MudBlazor.Docs.Models;

#nullable enable

/// <summary>
/// The kind of node an <see cref="XmlDocReader"/> is positioned on.
/// </summary>
internal enum XmlDocNodeType
{
    None,
    Element,
    EndElement,
    Text,
}

/// <summary>
/// Reads the XML of a documentation comment into the nodes that <c>XElement.Parse</c> and <c>CreateReader</c> produced.
/// </summary>
/// <remarks>
/// System.Xml is about 170 KB of the WebAssembly download, and documentation comments only need elements, the first attribute, text, and entities.
/// Like <c>XElement.Parse</c>, it skips whitespace-only text, comments, and CDATA, and it throws on malformed XML.
/// </remarks>
internal sealed class XmlDocReader
{
    private readonly List<Node> _nodes;
    private int _index = -1;
    private bool _onAttribute;

    /// <summary>
    /// Parses documentation XML, such as a summary or remarks.
    /// </summary>
    /// <param name="text">The XML documentation to parse.</param>
    /// <exception cref="FormatException">The text is not well-formed XML.</exception>
    public XmlDocReader(string text)
    {
        _nodes = Parse(text);
    }

    /// <summary>
    /// The kind of the current node.
    /// </summary>
    public XmlDocNodeType NodeType => Current.Type;

    /// <summary>
    /// The element name, or the attribute name after <see cref="MoveToFirstAttribute"/>.
    /// </summary>
    public string Name => (_onAttribute ? Current.AttributeName : Current.Name) ?? "";

    /// <summary>
    /// The text, or the attribute value after <see cref="MoveToFirstAttribute"/>.
    /// </summary>
    public string Value => (_onAttribute ? Current.AttributeValue : Current.Value) ?? "";

    /// <summary>
    /// Whether the current element is self-closing, such as <c>&lt;see cref="..." /&gt;</c>.
    /// </summary>
    public bool IsEmptyElement => Current.IsEmpty;

    private Node Current => _index >= 0 && _index < _nodes.Count ? _nodes[_index] : default;

    /// <summary>
    /// Moves to the next node.
    /// </summary>
    /// <returns><c>true</c> when there was another node.</returns>
    public bool Read()
    {
        _onAttribute = false;
        if (_index < _nodes.Count)
        {
            _index++;
        }

        return _index < _nodes.Count;
    }

    /// <summary>
    /// Moves to the first attribute of the current element.
    /// </summary>
    /// <returns><c>true</c> when the element has an attribute.</returns>
    public bool MoveToFirstAttribute()
    {
        if (Current.Type != XmlDocNodeType.Element || Current.AttributeName is null)
        {
            return false;
        }

        _onAttribute = true;
        return true;
    }

    private static List<Node> Parse(string text)
    {
        var nodes = new List<Node>();
        var openElements = new Stack<string>();
        var pendingText = new StringBuilder();
        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (c == '<')
            {
                AddText(nodes, pendingText);
                if (text.AsSpan(i).StartsWith("<!--"))
                {
                    i = SkipPast(text, i + 4, "-->");
                }
                else if (text.AsSpan(i).StartsWith("<![CDATA["))
                {
                    i = SkipPast(text, i + 9, "]]>");
                }
                else if (text.AsSpan(i).StartsWith("</"))
                {
                    i = ReadEndTag(text, i + 2, nodes, openElements);
                }
                else
                {
                    i = ReadStartTag(text, i + 1, nodes, openElements);
                }
            }
            else if (c == '&')
            {
                i = ReadEntity(text, i, pendingText);
            }
            else if (c == '\r')
            {
                // XML reads a line break of \r\n or \r as \n.
                pendingText.Append('\n');
                i += i + 1 < text.Length && text[i + 1] == '\n' ? 2 : 1;
            }
            else
            {
                pendingText.Append(c);
                i++;
            }
        }

        if (openElements.Count > 0)
        {
            throw Malformed($"<{openElements.Peek()}> is not closed");
        }

        AddText(nodes, pendingText);
        return nodes;
    }

    private static void AddText(List<Node> nodes, StringBuilder pendingText)
    {
        if (pendingText.Length == 0)
        {
            return;
        }

        var text = pendingText.ToString();
        pendingText.Clear();
        foreach (var c in text)
        {
            if (!IsWhitespace(c))
            {
                nodes.Add(new Node(XmlDocNodeType.Text, "", text, false, null, ""));
                return;
            }
        }
    }

    private static int ReadStartTag(string text, int i, List<Node> nodes, Stack<string> openElements)
    {
        var name = ReadName(text, ref i);
        string? attributeName = null;
        var attributeValue = "";
        var attributeNames = new List<string>();
        while (true)
        {
            var separated = SkipWhitespace(text, ref i);
            if (i >= text.Length)
            {
                throw Malformed($"<{name}> is not closed");
            }

            if (text[i] == '>')
            {
                nodes.Add(new Node(XmlDocNodeType.Element, name, "", false, attributeName, attributeValue));
                openElements.Push(name);
                return i + 1;
            }

            if (text[i] == '/')
            {
                if (i + 1 >= text.Length || text[i + 1] != '>')
                {
                    throw Malformed($"<{name}> has a stray '/'");
                }

                nodes.Add(new Node(XmlDocNodeType.Element, name, "", true, attributeName, attributeValue));
                return i + 2;
            }

            if (!separated)
            {
                throw Malformed($"<{name}> needs whitespace before each attribute");
            }

            var attribute = ReadName(text, ref i);
            SkipWhitespace(text, ref i);
            if (i >= text.Length || text[i] != '=')
            {
                throw Malformed($"attribute {attribute} has no value");
            }

            i++;
            SkipWhitespace(text, ref i);
            var value = ReadAttributeValue(text, ref i);
            if (attributeNames.Contains(attribute))
            {
                throw Malformed($"<{name}> repeats attribute {attribute}");
            }

            attributeNames.Add(attribute);
            if (attributeName is null)
            {
                attributeName = attribute;
                attributeValue = value;
            }
        }
    }

    private static int ReadEndTag(string text, int i, List<Node> nodes, Stack<string> openElements)
    {
        var name = ReadName(text, ref i);
        SkipWhitespace(text, ref i);
        if (i >= text.Length || text[i] != '>')
        {
            throw Malformed($"</{name}> is not closed");
        }

        if (openElements.Count == 0 || openElements.Pop() != name)
        {
            throw Malformed($"</{name}> does not match an open element");
        }

        nodes.Add(new Node(XmlDocNodeType.EndElement, name, "", false, null, ""));
        return i + 1;
    }

    private static string ReadAttributeValue(string text, ref int i)
    {
        if (i >= text.Length || (text[i] != '"' && text[i] != '\''))
        {
            throw Malformed("attribute value is not quoted");
        }

        var quote = text[i++];
        var value = new StringBuilder();
        while (true)
        {
            if (i >= text.Length)
            {
                throw Malformed("attribute value is not closed");
            }

            var c = text[i];
            if (c == quote)
            {
                i++;
                return value.ToString();
            }

            if (c == '<')
            {
                throw Malformed("attribute value contains '<'");
            }

            if (c == '&')
            {
                i = ReadEntity(text, i, value);
            }
            else if (c == '\r')
            {
                // XML reads \r\n as \n, and then reads each line break or tab in an attribute as a space.
                value.Append(' ');
                i += i + 1 < text.Length && text[i + 1] == '\n' ? 2 : 1;
            }
            else
            {
                value.Append(c is '\n' or '\t' ? ' ' : c);
                i++;
            }
        }
    }

    private static int ReadEntity(string text, int i, StringBuilder output)
    {
        var end = text.IndexOf(';', i + 1);
        if (end < 0)
        {
            throw Malformed("'&' does not start an entity");
        }

        var entity = text.Substring(i + 1, end - i - 1);
        switch (entity)
        {
            case "lt":
                output.Append('<');
                break;
            case "gt":
                output.Append('>');
                break;
            case "amp":
                output.Append('&');
                break;
            case "quot":
                output.Append('"');
                break;
            case "apos":
                output.Append('\'');
                break;
            default:
                var isHex = entity.StartsWith("#x", StringComparison.Ordinal);
                var digits = isHex ? entity.Substring(2) : entity.StartsWith('#') ? entity.Substring(1) : null;
                if (digits is null || digits.Length == 0 || !int.TryParse(digits, isHex ? NumberStyles.AllowHexSpecifier : NumberStyles.None, CultureInfo.InvariantCulture, out var code))
                {
                    throw Malformed($"&{entity}; is not an XML entity");
                }

                try
                {
                    output.Append(char.ConvertFromUtf32(code));
                }
                catch (ArgumentOutOfRangeException)
                {
                    throw Malformed($"&{entity}; is not a valid character");
                }

                break;
        }

        return end + 1;
    }

    private static string ReadName(string text, ref int i)
    {
        var start = i;
        while (i < text.Length && !IsWhitespace(text[i]) && text[i] is not ('/' or '>' or '=' or '<' or '"' or '\'' or '&'))
        {
            i++;
        }

        if (i == start)
        {
            throw Malformed("a tag or attribute has no name");
        }

        return text.Substring(start, i - start);
    }

    private static bool SkipWhitespace(string text, ref int i)
    {
        var start = i;
        while (i < text.Length && IsWhitespace(text[i]))
        {
            i++;
        }

        return i > start;
    }

    private static int SkipPast(string text, int i, string terminator)
    {
        var end = text.IndexOf(terminator, i, StringComparison.Ordinal);
        if (end < 0)
        {
            throw Malformed($"'{terminator}' is missing");
        }

        return end + terminator.Length;
    }

    private static bool IsWhitespace(char c) => c is ' ' or '\t' or '\n' or '\r';

    private static FormatException Malformed(string reason) => new($"The XML documentation is malformed: {reason}.");

    private readonly record struct Node(XmlDocNodeType Type, string Name, string Value, bool IsEmpty, string? AttributeName, string AttributeValue);
}
