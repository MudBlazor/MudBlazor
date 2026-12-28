// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace MudBlazor;

/// <summary>
/// Traversals over a backing <see cref="ITreeItemData{T}"/> hierarchy.
/// </summary>
/// <typeparam name="T">The type of value associated with each item.</typeparam>
/// <remarks>
/// Every traversal visits each item instance once, so hierarchies which reference the same instance more than once are safe.
/// </remarks>
internal static class TreeViewHierarchy<T>
{
    /// <summary>
    /// Returns the selectable value of an item, using the text as a fallback for string trees.
    /// </summary>
    public static T? GetItemValue(ITreeItemData<T> item)
    {
        if (typeof(T) == typeof(string) && item.Value is null && item.Text is not null)
        {
            return (T)(object)item.Text;
        }

        return item.Value;
    }

    /// <summary>
    /// Expands every expandable item which has children.
    /// </summary>
    /// <returns>Whether any expansion changed.</returns>
    public static bool ExpandAll(IReadOnlyCollection<ITreeItemData<T>>? items)
    {
        var changed = false;
        Visit(items, item =>
        {
            if (item.Expandable && item.HasChildren && !item.Expanded)
            {
                item.Expanded = true;
                changed = true;
            }
        }, static item => item.Expandable);

        return changed;
    }

    /// <summary>
    /// Collapses every item.
    /// </summary>
    /// <returns>Whether any expansion changed.</returns>
    public static bool CollapseAll(IReadOnlyCollection<ITreeItemData<T>>? items)
    {
        var changed = false;
        Visit(items, item =>
        {
            if (item.Expanded)
            {
                item.Expanded = false;
                changed = true;
            }
        });

        return changed;
    }

    /// <summary>
    /// Makes every item visible without changing expansion.
    /// </summary>
    /// <returns>Whether any visibility changed.</returns>
    public static bool ResetFilter(IReadOnlyCollection<ITreeItemData<T>>? items)
    {
        var changed = false;
        Visit(items, item =>
        {
            if (!item.Visible)
            {
                item.Visible = true;
                changed = true;
            }
        });

        return changed;
    }

    /// <summary>
    /// Filters the hierarchy in post-order (pre-order with includeChildren): an item is visible and expanded when it or any descendant matches.
    /// </summary>
    /// <param name="items">The items to filter.</param>
    /// <param name="filter">Returns <c>true</c> for an item that matches.</param>
    /// <param name="includeChildren">Whether all descendants of a matching item are visible too, without being expanded.</param>
    /// <returns>Whether any visibility or expansion changed.</returns>
    public static async Task<bool> FilterAsync(
        IReadOnlyCollection<ITreeItemData<T>>? items,
        Func<ITreeItemData<T>, Task<bool>> filter,
        bool includeChildren = false)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var changed = false;
        var visited = new HashSet<ITreeItemData<T>>(ReferenceEqualityComparer.Instance);
        foreach (var item in items ?? [])
        {
            var result = await FilterItemAsync(item, filter, includeChildren, false, visited);
            changed = result.Changed || changed;
        }

        return changed;

        static async Task<(bool Visible, bool Expanded, bool Changed)> FilterItemAsync(
            ITreeItemData<T> item,
            Func<ITreeItemData<T>, Task<bool>> filter,
            bool includeChildren,
            bool ancestorMatches,
            HashSet<ITreeItemData<T>> visited)
        {
            if (!visited.Add(item))
            {
                return (item.Visible, item.Expanded, false);
            }

            var matches = includeChildren && await filter(item);
            var childrenIncluded = ancestorMatches || matches;
            var hasVisibleChild = false;
            var hasExpandedChild = false;
            var itemChanged = false;
            if (item.HasChildren)
            {
                foreach (var child in item.Children)
                {
                    var childResult = await FilterItemAsync(child, filter, includeChildren, childrenIncluded, visited);
                    hasVisibleChild = childResult.Visible || hasVisibleChild;
                    hasExpandedChild = childResult.Expanded || hasExpandedChild;
                    itemChanged = childResult.Changed || itemChanged;
                }
            }

            // Without includeChildren the filter runs after the children, so it sees their new visibility
            if (!includeChildren)
            {
                matches = await filter(item);
            }

            // Only the path to a match is expanded.
            // An item shown only because an ancestor matches stays collapsed.
            var expanded = matches || hasExpandedChild;
            var visible = expanded || hasVisibleChild || ancestorMatches;
            itemChanged = item.Visible != visible || item.Expanded != expanded || itemChanged;
            item.Visible = visible;
            item.Expanded = expanded;
            return (visible, expanded, itemChanged);
        }
    }

    private static void Visit(IReadOnlyCollection<ITreeItemData<T>>? items, Action<ITreeItemData<T>> visit, Func<ITreeItemData<T>, bool>? traverseChildren = null)
    {
        var visited = new HashSet<ITreeItemData<T>>(ReferenceEqualityComparer.Instance);
        VisitItems(items ?? [], visit, visited, traverseChildren);

        static void VisitItems(IReadOnlyCollection<ITreeItemData<T>> items, Action<ITreeItemData<T>> visit, HashSet<ITreeItemData<T>> visited, Func<ITreeItemData<T>, bool>? traverseChildren)
        {
            foreach (var item in items)
            {
                if (!visited.Add(item))
                {
                    continue;
                }

                visit(item);
                if (item.HasChildren && (traverseChildren?.Invoke(item) ?? true))
                {
                    VisitItems(item.Children, visit, visited, traverseChildren);
                }
            }
        }
    }
}
