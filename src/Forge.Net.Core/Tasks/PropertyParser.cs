namespace Forge.Net.Core.Tasks;

public static class PropertyParser
{
    public static IReadOnlyList<PropertyDefinition> Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return PropertyDefinition.DefaultEntityProperties;

        var props = new List<PropertyDefinition>();
        foreach (var part in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var pieces = part.Split(':', StringSplitOptions.TrimEntries);
            if (pieces.Length != 2)
                continue;

            props.Add(new PropertyDefinition
            {
                Name = pieces[0],
                Type = pieces[1],
                IsRequired = !pieces[0].Equals("Id", StringComparison.OrdinalIgnoreCase)
            });
        }

        return props.Count > 0 ? props : PropertyDefinition.DefaultEntityProperties;
    }
}
