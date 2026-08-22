namespace Forge.Net.Templates.Tasks;

using Forge.Net.Core.Tasks;

public static class TaskTemplateHelpers
{
    public static string Pluralize(string name)
    {
        if (name.EndsWith('y') && name.Length > 1 && !IsVowel(name[^2]))
            return name[..^1] + "ies";
        if (name.EndsWith('s') || name.EndsWith('x') || name.EndsWith('z') ||
            name.EndsWith("ch", StringComparison.Ordinal) || name.EndsWith("sh", StringComparison.Ordinal))
            return name + "es";
        return name + "s";
    }

    public static string ToCamelCase(string name) =>
        char.ToLowerInvariant(name[0]) + name[1..];

    public static string RenderProperties(IReadOnlyList<PropertyDefinition> properties, string indent = "    ")
    {
        var lines = properties.Select(p =>
        {
            var nullable = p.IsRequired || IsValueType(p.Type) ? "" : "?";
            var defaultInit = p.Type.Equals("string", StringComparison.OrdinalIgnoreCase) && !p.IsRequired
                ? " = string.Empty;"
                : ";";
            return $"{indent}public {p.Type}{nullable} {p.Name} {{ get; set; }}{defaultInit}";
        });
        return string.Join(Environment.NewLine, lines);
    }

    public static string RenderValidationRules(IReadOnlyList<PropertyDefinition> properties, string indent = "        ")
    {
        var lines = new List<string>();
        foreach (var p in properties.Where(x => x.Name != "Id"))
        {
            if (p.IsRequired && p.Type.Equals("string", StringComparison.OrdinalIgnoreCase))
                lines.Add($"{indent}RuleFor(x => x.{p.Name}).NotEmpty().MaximumLength(200);");
            else if (p.IsRequired)
                lines.Add($"{indent}RuleFor(x => x.{p.Name}).NotNull();");
        }

        if (lines.Count == 0)
            lines.Add($"{indent}RuleFor(x => x).NotNull();");

        return string.Join(Environment.NewLine, lines);
    }

    public static string GetCsharpTypeDefault(string type) => type switch
    {
        "string" => "string.Empty",
        "int" => "0",
        "long" => "0L",
        "decimal" => "0m",
        "double" => "0d",
        "float" => "0f",
        "bool" => "false",
        "Guid" => "Guid.Empty",
        _ => "default!"
    };

    private static bool IsValueType(string type) =>
        type is "int" or "long" or "decimal" or "double" or "float" or "bool" or "DateTime"
            or "DateOnly" or "TimeOnly" or "Guid" or "byte" or "short";

    private static bool IsVowel(char c) => "aeiou".Contains(char.ToLowerInvariant(c));
}
