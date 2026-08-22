namespace Forge.Net.Core.Tasks;

public sealed record RepetitiveTaskDescriptor(
    string Id,
    string Name,
    string Description,
    string Category,
    IReadOnlyList<string> RequiredFeatures);

public sealed record TaskAvailability(
    RepetitiveTaskDescriptor Descriptor,
    bool IsAvailable,
    string? UnavailableReason);
