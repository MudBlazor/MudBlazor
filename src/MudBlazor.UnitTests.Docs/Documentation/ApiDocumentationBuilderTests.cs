// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AwesomeAssertions;
using AwesomeAssertions.Execution;
using MudBlazor.Docs.Compiler;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Documentation;

/// <summary>
/// Tests for which members <see cref="ApiDocumentationBuilder"/> puts on the API pages.
/// </summary>
[TestFixture]
public sealed class ApiDocumentationBuilderTests
{
    /// <summary>
    /// Documents protected members but not private protected ones, which code outside MudBlazor can't use.
    /// </summary>
    [Test]
    public void AddMembersToDocument_SkipsPrivateProtectedMembers()
    {
        var builder = new ApiDocumentationBuilder();
        var type = typeof(MembersByAccess);
        var documentedType = new DocumentedType { Key = type.FullName, Name = type.Name, Type = type };

        builder.AddPropertiesToDocument(type, documentedType);
        builder.AddFieldsToDocument(type, documentedType);
        builder.AddEventsToDocument(type, documentedType);
        builder.AddMethodsToDocument(type, documentedType);

        using var scope = new AssertionScope();
        documentedType.Properties.Values.Select(property => property.Name).Should().Equal("ProtectedProperty");
        documentedType.Fields.Values.Select(field => field.Name).Should().Equal("ProtectedField");
        documentedType.Events.Values.Select(eventItem => eventItem.Name).Should().Equal("ProtectedEvent");
        documentedType.Methods.Values.Select(method => method.Name).Should().Equal("ProtectedMethod");
    }

    /// <summary>
    /// Documents protected internal members as protected, because subclasses outside MudBlazor can use and override them.
    /// </summary>
    [Test]
    public void AddMembersToDocument_DocumentsProtectedInternalMembersAsProtected()
    {
        var builder = new ApiDocumentationBuilder();
        var type = typeof(ProtectedInternalMembers);
        var documentedType = new DocumentedType { Key = type.FullName, Name = type.Name, Type = type };

        builder.AddPropertiesToDocument(type, documentedType);
        builder.AddFieldsToDocument(type, documentedType);
        builder.AddEventsToDocument(type, documentedType);
        builder.AddMethodsToDocument(type, documentedType);

        using var scope = new AssertionScope();
        ShouldDocumentOnlyProtected(documentedType.Properties.Values, "ProtectedInternalProperty");
        ShouldDocumentOnlyProtected(documentedType.Fields.Values, "ProtectedInternalField");
        ShouldDocumentOnlyProtected(documentedType.Events.Values, "ProtectedInternalEvent");
        ShouldDocumentOnlyProtected(documentedType.Methods.Values, "ProtectedInternalMethod");
    }

    /// <summary>
    /// Asserts that <paramref name="members"/> holds only the member named <paramref name="name"/>, marked as protected.
    /// </summary>
    private static void ShouldDocumentOnlyProtected(IEnumerable<DocumentedMember> members, string name)
    {
        members.Select(member => member.Name).Should().Equal(name);
        members.Should().OnlyContain(member => member.IsProtected);
    }

    private abstract class MembersByAccess
    {
        protected int ProtectedField = 1;

        private protected int PrivateProtectedField = 1;

        protected int ProtectedProperty { get; set; }

        private protected int PrivateProtectedProperty { get; set; }

        protected event Action ProtectedEvent { add { } remove { } }

        private protected event Action PrivateProtectedEvent { add { } remove { } }

        protected void ProtectedMethod() { }

        private protected void PrivateProtectedMethod() { }
    }

    private abstract class ProtectedInternalMembers
    {
        protected internal int ProtectedInternalField = 1;

        protected internal int ProtectedInternalProperty { get; set; }

        protected internal event Action ProtectedInternalEvent { add { } remove { } }

        protected internal void ProtectedInternalMethod() { }
    }
}
