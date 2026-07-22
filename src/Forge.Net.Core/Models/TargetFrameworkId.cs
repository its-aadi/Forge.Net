namespace Forge.Net.Core.Models;

public enum TargetFrameworkId
{
    NetCore31,
    Net5,
    Net6,
    Net7,
    Net8,
    Net9,
    Net10
}

public sealed record TargetFrameworkInfo(
    TargetFrameworkId Id,
    string DisplayName,
    string Moniker,
    bool IsLegacyHost);

public static class TargetFrameworks
{
    public static IReadOnlyList<TargetFrameworkInfo> All { get; } =
    [
        new(TargetFrameworkId.NetCore31, ".NET Core 3.1", "netcoreapp3.1", true),
        new(TargetFrameworkId.Net5, ".NET 5", "net5.0", true),
        new(TargetFrameworkId.Net6, ".NET 6", "net6.0", false),
        new(TargetFrameworkId.Net7, ".NET 7", "net7.0", false),
        new(TargetFrameworkId.Net8, ".NET 8 (LTS)", "net8.0", false),
        new(TargetFrameworkId.Net9, ".NET 9", "net9.0", false),
        new(TargetFrameworkId.Net10, ".NET 10", "net10.0", false)
    ];

    public static TargetFrameworkInfo Get(TargetFrameworkId id) =>
        All.First(x => x.Id == id);

    public static TargetFrameworkInfo GetByMoniker(string moniker) =>
        All.First(x => x.Moniker.Equals(moniker, StringComparison.OrdinalIgnoreCase));
}
