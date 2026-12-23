// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using MudBlazor.Docs.Services;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Services;

[TestFixture]
public class MenuServiceTests
{
    [Test]
    [Repeat(10)]
    public void Api_ConcurrentFirstReadsReturnEveryComponentInMenuOrder()
    {
        var menu = new MenuService();
        var expected = menu.Components.SelectMany(item => item.GroupComponents ?? [item])
            .Select(item => item.Type).ToArray();

        var results = new Type[8][];
        Parallel.For(0, results.Length, i => results[i] = menu.Api.Select(item => item.Type).ToArray());

        foreach (var result in results)
        {
            result.Should().Equal(expected);
        }
    }
}
