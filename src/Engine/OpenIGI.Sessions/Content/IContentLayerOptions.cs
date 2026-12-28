namespace OpenIGI.Host.Content;

/// <summary>Content options understood by both the client and the dedicated server.</summary>
public interface IContentLayerOptions
{
    /// <summary>Gets the profile that selects enabled layers.</summary>
    string? ContentProfilePath { get; }

    /// <summary>Gets development overrides in command-line priority order.</summary>
    IReadOnlyList<string> ContentDirectories { get; }
}
