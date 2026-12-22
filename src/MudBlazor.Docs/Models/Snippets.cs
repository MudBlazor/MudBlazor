using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace MudBlazor.Docs.Models
{
    // this is needed for the copy-to-clipboard feature
    public static partial class Snippets
    {
        private static readonly Lazy<Dictionary<string, string>> CodeByName = new(() =>
            typeof(Snippets)
                .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.GetField)
                .Where(f => f.FieldType == typeof(string))
                .ToDictionary(f => f.Name, f => (string)f.GetValue(null), StringComparer.Ordinal));

        public static string GetCode(string component)
        {
            if (string.IsNullOrEmpty(component))
            {
                return null;
            }

            return CodeByName.Value.GetValueOrDefault(component);
        }

        // used for webapi examples
        public const string Element = @"using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MudBlazor.Examples.Data.Models
{
    public class Element
    {
        public string Group { get; set; }
        public int Position { get; set; }
        public string Name { get; set; }
        public int Number { get; set; }

        [JsonPropertyName(""small"")]
        public string Sign { get; set; }
        public double Molar { get; set; }
        public IList<int> Electrons { get; set; }

        public override string ToString()
        {
            return $""{Sign} - {Name}"";
        }
    }
}";

        public const string Server = @"using System;

namespace MudBlazor.Examples.Data.Models
{
    public class Server
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Location { get; set; }
        public string IpAddress { get; set; }
    }
}";

        public const string Company = @"namespace MudBlazor.Examples.Data.Models
{
    public class Company
    {
        public string Department { get; set; }
        public string Team { get; set; }
        public string Role { get; set; }
        public string Name { get; set; }
        public int Score { get; set; }
    }
}";
    }
}
