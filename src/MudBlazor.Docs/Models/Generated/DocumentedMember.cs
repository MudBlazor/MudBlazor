// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics;

namespace MudBlazor.Docs.Models;

#nullable enable

/// <summary>
/// Represents a documented member of a type.
/// </summary>
[DebuggerDisplay("({DeclaringType.NameFriendly}) {Name}: {Summary}")]
public abstract class DocumentedMember
{
    /// <summary>
    /// The category of the member.
    /// </summary>
    /// <remarks>
    /// This value comes from the <see cref="CategoryAttribute"/> applied to the member.
    /// </remarks>
    public string Category { get; init; } = "General";

    /// <summary>
    /// The type which defines this member.
    /// </summary>
    public DocumentedType? DeclaringType { get; set; }

    /// <summary>
    /// The name of the type which defines this member.
    /// </summary>
    /// <remarks>
    /// When <see cref="DeclaringType"/> is not set, the name of the declaring type.  This should only be set for 
    /// external types such as <see cref="Microsoft.AspNetCore.Components.ComponentBase"/>.
    /// </remarks>
    public string? DeclaringTypeName { get; set; }

    /// <summary>
    /// Whether this member is only visible to inheritors.
    /// </summary>
    public bool IsProtected { get; init; }

    /// <summary>
    /// The name of this member.
    /// </summary>
    public string Name { get; init; } = "";

    /// <summary>
    /// The order of this member relative to other members.
    /// </summary>
    public int Order { get; init; } = int.MaxValue;

    /// <summary>
    /// The detailed description for this member, and any related information.
    /// </summary>
    public string? Remarks { get; init; }

    /// <summary>
    /// The brief summary of this member.
    /// </summary>
    public string? Summary { get; init; }

    /// <summary>
    /// The brief summary of this member as plain text.
    /// </summary>
    public string? SummaryPlain => Summary == null ? null : GetPlaintext(Summary);

    /// <summary>
    /// The name of the type of this member.
    /// </summary>
    public string TypeName { get; init; } = "";

    /// <summary>
    /// The type of this member.
    /// </summary>
    public DocumentedType Type => ApiDocumentation.GetType(TypeName);

    /// <summary>
    /// The user-facing name of this member's type.
    /// </summary>
    public string? TypeFriendlyName { get; init; }

    /// <summary>
    /// Extracts a plaintext version of XML documentation text.
    /// </summary>
    /// <param name="text">The XML documentation to parse.</param>
    /// <returns>The plaintext version of the specified XML documentation.</returns>
    public static string GetPlaintext(string text)
    {
        var plaintext = "";
        // Convert XML documentation text, links, and HTML to MudBlazor equivalents
        try
        {
            var reader = new XmlDocReader(text);
            while (reader.Read())
            {
                switch (reader.NodeType)
                {
                    case XmlDocNodeType.Element:

                        #region See Cref/Href Element

                        var isEmptyElement = reader.IsEmptyElement;
                        switch (reader.Name)
                        {
                            case "see":
                                if (!reader.MoveToFirstAttribute())
                                {
                                    break;
                                }

                                var link = reader.Value;
                                switch (reader.Name)
                                {
                                    case "cref":
                                        if (link.Length > 2 && link[1] == ':')
                                        {
                                            // Get the link type
                                            var linkType = link.Substring(0, 1);
                                            var linkRef = link.Substring(2);
                                            if (linkType == "T") // Type
                                            {
                                                // Add a link to the type
                                                var type = ApiDocumentation.GetType(linkRef);
                                                if (type != null)
                                                {
                                                    plaintext += type.NameFriendly;
                                                }
                                                else
                                                {
                                                    plaintext += linkRef;
                                                }
                                            }
                                            else // Property, Method, Field, or Event
                                            {
                                                var member = ApiDocumentation.GetMember(linkRef);
                                                if (member != null)
                                                {
                                                    plaintext += member.Name;
                                                }
                                                else
                                                {
                                                    plaintext += linkRef;
                                                }
                                            }
                                        }
                                        else
                                        {
                                            plaintext += link;
                                        }
                                        break;
                                    case "href":
                                        if (isEmptyElement)
                                        {
                                            plaintext += link;
                                        }
                                        break;
                                    case "langword":
                                        plaintext += link;
                                        break;
                                }
                                break;
                            case "paramref":
                            case "typeparamref":
                                if (reader.MoveToFirstAttribute())
                                {
                                    plaintext += reader.Value;
                                }
                                break;
                        }

                        #endregion

                        break;
                    case XmlDocNodeType.Text:
                        plaintext += reader.Value;
                        break;
                }
            }
        }
        catch (FormatException)
        {
            return text;
        }

        return plaintext;
    }
}
