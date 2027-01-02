using System;
using System.Collections.Concurrent;
using System.Reflection;

namespace MudBlazor.Docs.Models
{
    // this is needed for the copy-to-clipboard feature
    public static partial class Snippets
    {
        private static readonly ConcurrentDictionary<string, string> CodeByName = new(StringComparer.Ordinal);

        public static string GetCode(string component)
        {
            if (string.IsNullOrEmpty(component))
            {
                return null;
            }

            return CodeByName.GetOrAdd(component, static name =>
            {
                var field = typeof(Snippets).GetField(name, BindingFlags.Public | BindingFlags.Static);
                return field?.FieldType == typeof(string) ? (string)field.GetValue(null) : null;
            });
        }
    }
}
