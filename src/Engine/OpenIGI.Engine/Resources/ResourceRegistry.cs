using System.Diagnostics.CodeAnalysis;
using OpenIGI.Core;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Resources;
using OpenIGI.Engine.Vfs;
using OpenIGI.Formats.Ilff;
using OpenIGI.Formats.Legacy;

namespace OpenIGI.Engine.Resources;

/// <summary>
/// The central resource lookup: an in-memory registry of named resources, backed by the virtual file
/// system for anything not yet loaded.
/// </summary>
/// <remarks>
/// <para>
/// This models <c>Res_Load</c> (<c>0x4B5F00</c>) and <c>Res_Register</c> (<c>0x4B5F80</c>). Every load
/// checks the in-memory registry first and only then goes to disk, which is what makes mounting an
/// archive change the meaning of every name inside it — the mechanism the whole mission load sequence
/// is built on, and the seam mod overrides hook into.
/// </para>
/// <para>
/// Registering a buffer inspects it: an <c>ILFF</c>+<c>IRES</c> archive and a <c>"RESOURCE"</c> flat
/// archive are exploded into their named entries, and anything else is kept as one opaque blob. Entries
/// are slices of the archive buffer, so exploding costs no extra memory.
/// </para>
/// </remarks>
public sealed class ResourceRegistry
{
    private const string LogCategory = "Resources";

    private readonly Dictionary<string, ResourceEntry> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ReadOnlyMemory<byte>> _shipped = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _overridden = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _layerFiles = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _stamps = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _lastReapplied = [];
    private readonly VirtualFileSystem _fileSystem;
    private readonly IOpenIgiLogger _logger;
    private ResourceOverrides? _overrides;

    /// <summary>Initializes a new instance of the <see cref="ResourceRegistry"/> class.</summary>
    /// <param name="fileSystem">The virtual file system used when a name is not registered.</param>
    /// <param name="logger">The logger for load diagnostics; defaults to a sink that discards them.</param>
    /// <exception cref="ArgumentNullException"><paramref name="fileSystem"/> is <see langword="null"/>.</exception>
    public ResourceRegistry(VirtualFileSystem fileSystem, IOpenIgiLogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        _fileSystem = fileSystem;
        _logger = logger ?? NullLogger.Instance;
    }

    /// <summary>Gets or sets the loose files that stand in for the game's own assets.</summary>
    /// <remarks>
    /// The seam this type's remarks describe. Consulted as each archive entry is registered and as each
    /// loose file is opened, so an override replaces an asset wherever that asset came from; and
    /// re-appliable by <see cref="ReapplyOverrides"/> so one dropped in mid-session takes effect without
    /// a restart.
    /// </remarks>
    public ResourceOverrides? Overrides
    {
        get => _overrides;
        set
        {
            _overrides = value;

            // The file system reads its loose files through the same layers, so a stand-in reaches the readers that never
            // come through the registry too.
            _fileSystem.Overlay = value;
        }
    }

    /// <summary>Gets the file system resources are read through.</summary>
    public VirtualFileSystem FileSystem => _fileSystem;

    /// <summary>Gets how many registered resources are currently standing in for a shipped asset.</summary>
    /// <remarks>
    /// The number that answers "is my overrides folder doing anything". A folder can be present, spelled
    /// correctly and full of files and still replace nothing, because a path that matches no asset is
    /// indistinguishable from one that matches — until this is zero.
    /// </remarks>
    /// <remarks>
    /// Counted by NAME rather than by substitution. The same name is registered more than once whenever
    /// two archives carry it -- the registry keeps the first and warns -- and counting each attempt made
    /// the total exceed the number of files in the folder, which is the kind of diagnostic that sends
    /// somebody looking for a bug that is not there.
    /// </remarks>
    public int OverriddenCount => _overridden.Count;

    /// <summary>Changes on every override refresh, even if only external material maps changed.</summary>
    public int OverrideGeneration { get; private set; }

    /// <summary>Gets the names the last <see cref="ReapplyOverrides"/> swapped or dropped.</summary>
    /// <remarks>
    /// For whoever keeps something derived from these bytes under the same name -- a cached detail map is
    /// the case that needs it -- and has to forget exactly those when a layer is switched.
    /// </remarks>
    public IReadOnlyList<string> LastReapplied => _lastReapplied;

    /// <summary>Determines whether a registered resource is currently standing in for a shipped asset.</summary>
    /// <param name="name">The resource name.</param>
    /// <returns><see langword="true"/> when an override supplied its bytes.</returns>
    public bool IsOverridden(string name) => _overridden.Contains(ResourcePath.Normalize(name));

    /// <summary>Gets the stamp of the override standing in for a resource, if one is.</summary>
    /// <param name="name">The resource name.</param>
    /// <returns>
    /// Sixteen hex digits naming the file that supplied the bytes, or <see langword="null"/> when the
    /// resource is the game's own (or not registered).
    /// </returns>
    /// <remarks>
    /// For anything that caches what it derived from a resource under that resource's name: the name alone
    /// is the same for the shipped picture and for every pack's replacement of it, and a cache keyed by the
    /// name hands one of them the other's result.
    /// </remarks>
    public string? OverrideStamp(string name) =>
        _stamps.TryGetValue(ResourcePath.Normalize(name), out string? stamp) ? stamp : null;

    /// <summary>Gets the number of registered resources, exploded archive entries included.</summary>
    public int Count => _entries.Count;

    /// <summary>Gets every registered resource.</summary>
    public IReadOnlyCollection<ResourceEntry> Entries => _entries.Values;

    /// <summary>Registers a buffer under a name, exploding it when it is an archive.</summary>
    /// <param name="name">The resource name; backslashes are normalized.</param>
    /// <param name="data">The buffer, which the registry keeps a reference to rather than copying.</param>
    /// <param name="replaceExisting">Whether duplicate names from this registration replace existing entries.</param>
    /// <returns>The entry created for <paramref name="name"/> itself.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    /// <exception cref="EngineFatalException">The buffer looks like an archive but does not parse.</exception>
    public ResourceEntry Register(string name, ReadOnlyMemory<byte> data, bool replaceExisting = false) =>
        Register(name, data, replaceExisting, out _);

    private ResourceEntry Register(string name, ReadOnlyMemory<byte> data, bool replaceExisting, out IresArchive? archive)
    {
        ArgumentNullException.ThrowIfNull(name);
        archive = null;
        string key = ResourcePath.Normalize(name);

        if (IlffContainer.IsIlff(data.Span))
        {
            IlffContainer container = ReadContainer(key, data);
            if (container.FormType == IlffTags.Ires)
            {
                return RegisterArchive(key, data, container, replaceExisting, out archive);
            }

            // A model or a font is a container too, but it is a single resource: nothing inside it is
            // separately addressable by name.
            return Add(key, ResourceKind.RawFile, data, parent: null, replaceExisting);
        }

        if (FlatResourceArchive.IsFlatArchive(data.Span))
        {
            return RegisterFlatArchive(key, data, replaceExisting);
        }

        return Add(key, ResourceKind.RawFile, data, parent: null, replaceExisting);
    }

    /// <summary>Looks up a registered resource.</summary>
    /// <param name="name">The resource name.</param>
    /// <param name="entry">Receives the entry when one is registered.</param>
    /// <returns><see langword="true"/> when the name is registered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    public bool TryGetEntry(string name, [NotNullWhen(true)] out ResourceEntry? entry)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _entries.TryGetValue(ResourcePath.Normalize(name), out entry);
    }

    /// <summary>Loads a resource, from the registry when it is present and from disk otherwise.</summary>
    /// <param name="name">The resource name.</param>
    /// <param name="data">Receives the resource bytes.</param>
    /// <returns><see langword="true"/> when the resource was found.</returns>
    /// <remarks>A resource read from disk is registered, so the second load of a name never hits the disk.</remarks>
    public bool TryLoad(string name, out ReadOnlyMemory<byte> data)
    {
        bool found = TryLoadEntry(name, replaceExisting: false, out ResourceEntry? entry, out _);
        data = entry?.Data ?? default;
        return found;
    }

    /// <summary>Reads an archive with replacements resolved against its actual device path, including through aliases.</summary>
    /// <param name="name">The archive's resource name.</param>
    /// <param name="archive">Receives the archive's own entries after applying mounted content.</param>
    /// <param name="replaceExisting">Whether this archive takes ownership of duplicate names.</param>
    /// <returns>Whether the archive exists.</returns>
    public bool TryLoadArchive(string name, [NotNullWhen(true)] out IresArchive? archive, bool replaceExisting = false)
    {
        if (!TryLoadEntry(name, replaceExisting, out ResourceEntry? entry, out archive))
        {
            return false;
        }

        // A fresh mount has already parsed the archive and applied its registration policy. A
        // cached pack may have lost names to another level and can reclaim them on request.
        if (archive is null && replaceExisting)
        {
            Register(entry.Name, entry.Data, replaceExisting: true, out archive);
        }

        if (archive is null)
        {
            // Resolve again for a cached pack. The mounted layer may have changed since registration.
            archive = _fileSystem.DecodeArchive(entry.Name, entry.Data);
        }
        else if (_fileSystem.Overlay is { } overlay)
        {
            archive = archive.WithBodies(body => EffectiveBody(entry.Name, body, overlay));
        }

        return true;
    }

    private ReadOnlyMemory<byte>? EffectiveBody(string parent, IresEntry body, IFileOverlay overlay)
    {
        // The global winner and this archive's own version may be different. Reuse an overridden
        // buffer only for the exact shipped slice it replaced, including duplicate names in a pack.
        if (ReferenceEquals(overlay, Overrides)
            && _entries.TryGetValue(body.Name, out ResourceEntry? owner)
            && string.Equals(parent, owner.Parent, StringComparison.OrdinalIgnoreCase)
            && _shipped.TryGetValue(body.Name, out ReadOnlyMemory<byte> shipped)
            && shipped.Equals(body.Data))
        {
            return owner.Data.Equals(shipped) ? (ReadOnlyMemory<byte>?)null : owner.Data;
        }

        return overlay.TryRead(OverridePath.For(parent, body.Name), out ReadOnlyMemory<byte> replacement)
            ? replacement
            : (ReadOnlyMemory<byte>?)null;
    }

    private bool TryLoadEntry(string name, bool replaceExisting, [NotNullWhen(true)] out ResourceEntry? entry, out IresArchive? archive)
    {
        archive = null;
        // Keep explicit in-memory registrations authoritative. Disk-backed alias loads are registered
        // under their resolved device path below, so rebinding MISSION: cannot return the previous
        // mission's file from this lookup.
        if (TryGetEntry(name, out entry))
        {
            return true;
        }

        foreach (string candidate in _fileSystem.ResolveCandidates(name))
        {
            // An override stands in for a LOOSE file too, and is checked before the file itself rather
            // than after: the terrain atlases, the menu scripts and the language tables never go through
            // an archive, so a replacement for one of those has nothing to shadow and would otherwise
            // never be reached. The candidate path is the device path, which is where the installation
            // keeps the file and therefore where a person puts the replacement.
            if (Overrides is { IsActive: true } loose
                && loose.TryRead(OverridePath.For(candidate), out ReadOnlyMemory<byte> replaced, out string looseStamp))
            {
                entry = Add(candidate, ResourceKind.Body, replaced, parent: null, replaceExisting: true);
                MarkOverridden(ResourcePath.Normalize(candidate), looseStamp);
                return true;
            }

            if (!candidate.Equals(name, StringComparison.OrdinalIgnoreCase)
                && TryGetEntry(candidate, out entry))
            {
                return true;
            }

            if (!_fileSystem.TryOpenRead(candidate, out Stream? stream, out bool fromLayer))
            {
                continue;
            }

            byte[] bytes;
            using (stream)
            {
                bytes = VirtualFileSystem.ReadToEnd(stream);
            }

            _logger.Debug(LogCategory, $"Loaded '{candidate}' from disk ({bytes.Length} bytes).");
            entry = Register(candidate, bytes, replaceExisting, out archive);
            if (fromLayer)
            {
                _layerFiles.Add(entry.Name);
            }

            return true;
        }

        entry = null;
        return false;
    }

    /// <summary>Loads a resource, failing fatally when it does not exist.</summary>
    /// <param name="name">The resource name.</param>
    /// <returns>The resource bytes.</returns>
    /// <exception cref="EngineFatalException">The resource is neither registered nor on disk.</exception>
    /// <remarks>A missing resource is fatal in the original, and staying fatal keeps a bad install loud.</remarks>
    public ReadOnlyMemory<byte> Load(string name)
    {
        if (!TryLoad(name, out ReadOnlyMemory<byte> data))
        {
            throw new EngineFatalException($"Couldn't load resource: {name}");
        }

        return data;
    }

    /// <summary>Removes a resource, along with everything exploded from it.</summary>
    /// <param name="name">The resource name.</param>
    /// <returns><see langword="true"/> when the name was registered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    public bool Free(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        string key = ResourcePath.Normalize(name);

        if (!RemoveEntry(key))
        {
            return false;
        }

        _layerFiles.Remove(key);
        List<string> children = [];
        foreach (ResourceEntry entry in _entries.Values)
        {
            if (key.Equals(entry.Parent, StringComparison.OrdinalIgnoreCase))
            {
                children.Add(entry.Name);
            }
        }

        foreach (string child in children)
        {
            RemoveEntry(child);
        }

        _logger.Debug(LogCategory, $"Freed '{key}' and {children.Count} exploded entries.");
        return true;
    }

    /// <summary>Removes every registered resource.</summary>
    public void Clear()
    {
        _entries.Clear();
        _shipped.Clear();
        _overridden.Clear();
        _layerFiles.Clear();
        _stamps.Clear();
        _lastReapplied.Clear();
    }

    private bool RemoveEntry(string name)
    {
        _shipped.Remove(name);
        MarkShipped(name);
        return _entries.Remove(name);
    }

    private ResourceEntry RegisterArchive(
        string key,
        ReadOnlyMemory<byte> data,
        IlffContainer container,
        bool replaceExisting,
        out IresArchive archive)
    {
        try
        {
            archive = IresArchive.FromContainer(container);
        }
        catch (IlffFormatException error)
        {
            throw new EngineFatalException($"Error in resource file: '{key}'", error);
        }

        ResourceEntry entry = Add(key, ResourceKind.Container, data, parent: null, replaceExisting);
        foreach (IresEntry item in archive.Entries)
        {
            Add(item.Name, ToResourceKind(item.Kind), Substitute(key, item.Name, item.Data, replaceExisting), key, replaceExisting);
        }

        int added = AddOverrideAdditions(key, archive.Entries, replaceExisting);
        _logger.Debug(LogCategory, $"Registered archive '{key}' with {archive.Entries.Count} entries and {added} added by overrides.");
        return entry;
    }

    private ResourceEntry RegisterFlatArchive(string key, ReadOnlyMemory<byte> data, bool replaceExisting)
    {
        FlatResourceArchive archive;
        try
        {
            archive = FlatResourceArchive.Read(data);
        }
        catch (FlatResourceFormatException error)
        {
            throw new EngineFatalException($"Error in resource file: '{key}'", error);
        }

        ResourceEntry entry = Add(key, ResourceKind.Container, data, parent: null, replaceExisting);
        foreach (FlatResourceEntry item in archive.Entries)
        {
            Add(item.Name, ResourceKind.Body, Substitute(key, item.Name, item.Data, replaceExisting), key, replaceExisting);
        }

        _logger.Debug(LogCategory, $"Registered flat archive '{key}' with {archive.Entries.Count} entries.");
        return entry;
    }

    private static IlffContainer ReadContainer(string key, ReadOnlyMemory<byte> data)
    {
        try
        {
            return IlffContainer.Read(data);
        }
        catch (IlffFormatException error)
        {
            throw new EngineFatalException($"Error in resource file: '{key}'", error);
        }
    }

    private static ResourceKind ToResourceKind(IresEntryKind kind) => kind switch
    {
        IresEntryKind.Body => ResourceKind.Body,
        IresEntryKind.Path => ResourceKind.Path,
        _ => ResourceKind.ContextString,
    };

    /// <summary>Replaces an archive entry's bytes with an override's, when one is present.</summary>
    /// <param name="archiveName">The archive being exploded.</param>
    /// <param name="entryName">The entry's resource name.</param>
    /// <param name="shipped">What the archive holds.</param>
    /// <param name="replaceExisting">Whether this archive takes ownership of duplicate names.</param>
    /// <returns>The override's bytes, or the archive's.</returns>
    /// <remarks>
    /// The shipped bytes are remembered either way, so <see cref="ReapplyOverrides"/> can put them back
    /// when an override is deleted mid-session. They cost nothing to keep: an archive entry is a slice
    /// of a buffer the registry is already holding.
    /// </remarks>
    private ReadOnlyMemory<byte> Substitute(string archiveName, string entryName, ReadOnlyMemory<byte> shipped, bool replaceExisting)
    {
        // FIRST wins, exactly as the registry itself does. A name carried by two archives is registered
        // once and keeps the earlier registration, so remembering the later archive's bytes here would
        // have a rescan "restore" a texture to a variant the game never used -- and this game has 79
        // names that two archives disagree about, so that is not a hypothetical.
        string key = ResourcePath.Normalize(entryName);
        if (!replaceExisting && _entries.ContainsKey(key))
        {
            return shipped;
        }

        _shipped[key] = shipped;
        MarkShipped(key);

        if (Overrides is not { IsActive: true } overrides)
        {
            return shipped;
        }

        string candidate = OverridePath.For(archiveName, entryName);

        if (!overrides.TryRead(candidate, out ReadOnlyMemory<byte> replacement, out string stamp))
        {
            return shipped;
        }

        MarkOverridden(key, stamp);
        _logger.Debug(LogCategory, $"'{key}' is overridden by '{candidate}'.");
        return replacement;
    }

    /// <summary>Registers what an override holds beside an archive that the archive itself does not ship.</summary>
    /// <param name="key">The archive's resource name.</param>
    /// <param name="shipped">The archive's own entries.</param>
    /// <param name="replaceExisting">Whether the additions replace entries already registered under their names.</param>
    /// <returns>How many entries were added.</returns>
    /// <remarks>
    /// An override is found by the archive's folder and the entry's file name, so a replacement is only ever asked for by a
    /// name the archive already has. A new model built into a level's pack in the editor's project, or a texture a mod adds
    /// for it, has no such name: it is registered here, named as the archive's own entries are (their shared directory and
    /// its file name), and so is in the level like the shipped ones.
    /// </remarks>
    private int AddOverrideAdditions(string key, IReadOnlyList<IresEntry> shipped, bool replaceExisting)
    {
        if (Overrides is not { IsActive: true } overrides || shipped.FirstOrDefault(static e => e.Kind == IresEntryKind.Body) is not { } sample)
        {
            return 0;
        }

        string normalized = ResourcePath.Normalize(sample.Name);
        string directory = normalized[..(normalized.LastIndexOf(ResourcePath.DirectorySeparator) + 1)];
        HashSet<string> files = new(
            shipped.Select(static e => ResourcePath.Normalize(e.Name)).Select(static n => n[(n.LastIndexOf(ResourcePath.DirectorySeparator) + 1)..]),
            StringComparer.OrdinalIgnoreCase);

        int added = 0;
        foreach (string path in overrides.PathsIn(OverridePath.FolderOf(key)))
        {
            string file = path[(path.LastIndexOf(ResourcePath.DirectorySeparator) + 1)..];
            if (files.Contains(file)
                || path.EndsWith(ResourceOverrides.ArchiveExtension, StringComparison.OrdinalIgnoreCase)
                || !overrides.TryRead(path, out ReadOnlyMemory<byte> bytes, out string stamp))
            {
                continue;
            }

            string name = directory + file;
            if (!replaceExisting && _entries.ContainsKey(name))
            {
                continue;
            }

            _shipped.Remove(name);
            Add(name, ResourceKind.Body, bytes, key, replaceExisting);
            MarkOverridden(name, stamp);
            added++;
        }

        return added;
    }

    /// <summary>Re-applies every override to the resources already registered.</summary>
    /// <returns>How many entries changed.</returns>
    /// <remarks>
    /// <para>
    /// What makes an override folder editable while the game runs. A mission's archives are exploded
    /// once at load, so a file dropped in afterwards would otherwise not be seen until the next launch.
    /// This walks what is registered, asks the override store for each entry again, and swaps the bytes
    /// — in both directions, so DELETING an override restores the asset the game shipped rather than
    /// leaving the replacement in place until a restart.
    /// </para>
    /// <para>
    /// It changes what a later load returns. Anything already decoded from these bytes — an uploaded
    /// texture, a parsed model — holds its own copy and has to be rebuilt separately; that is the
    /// caller's business, because only the caller knows what it has built.
    /// </para>
    /// </remarks>
    public int ReapplyOverrides()
    {
        OverrideGeneration++;
        int changed = 0;
        _lastReapplied.Clear();

        foreach (ResourceEntry entry in _entries.Values.ToList())
        {
            // A whole archive supplied only by a mounted map has no installed version. Its children
            // came from that same layer, so none of their original bytes may outlive that mount.
            if (_layerFiles.Contains(entry.Parent ?? entry.Name))
            {
                RemoveEntry(entry.Name);
                _lastReapplied.Add(entry.Name);
                changed++;
                continue;
            }

            if (entry.Parent is null)
            {
                // A loose file -- a terrain atlas, a sky layer, a menu script. It was never exploded from
                // an archive, so there are no shipped bytes remembered to put back, and the swap cannot
                // be done in place the way an archived entry's is.
                //
                // Forgetting it IS the swap, in both directions. The next load resolves the name from
                // scratch and takes whichever of the two the folder's state now calls for -- exactly the
                // path the first load took -- so one rule covers putting the replacement in and taking
                // it out again, and neither direction needs a second copy of the bytes kept against the
                // day somebody presses the key.
                //
                // Asked of the store rather than of Bypassed: a bypassed store still knows what it holds,
                // which is what makes the "off" direction able to find the entries it has to drop.
                if (_overridden.Contains(entry.Name) || (Overrides is { } store && store.Has(OverridePath.For(entry.Name))))
                {
                    RemoveEntry(entry.Name);
                    _lastReapplied.Add(entry.Name);
                    changed++;
                }

                continue;
            }

            bool hasShipped = _shipped.TryGetValue(entry.Name, out ReadOnlyMemory<byte> shipped);

            string candidate = OverridePath.For(entry.Parent, entry.Name);
            ReadOnlyMemory<byte> wanted = shipped;
            string? stamp = null;

            if (Overrides is { IsActive: true } overrides
                && overrides.TryRead(candidate, out ReadOnlyMemory<byte> replacement, out string replacementStamp))
            {
                wanted = replacement;
                stamp = replacementStamp;
            }
            else if (!hasShipped)
            {
                // This child existed only in a layer. No shipped bytes remain when that layer is removed.
                RemoveEntry(entry.Name);
                _lastReapplied.Add(entry.Name);
                changed++;
                continue;
            }

            if (wanted.Length == entry.Data.Length && wanted.Span.SequenceEqual(entry.Data.Span))
            {
                // Same bytes, but possibly from another layer now: the stamp follows the file.
                if (stamp is not null && _overridden.Contains(entry.Name))
                {
                    _stamps[entry.Name] = stamp;
                }

                continue;
            }

            _entries[entry.Name] = new ResourceEntry(entry.Name, entry.Kind, wanted, entry.Parent);
            _lastReapplied.Add(entry.Name);
            changed++;

            if (stamp is null || (hasShipped && wanted.Span.SequenceEqual(shipped.Span)))
            {
                MarkShipped(entry.Name);
            }
            else
            {
                MarkOverridden(entry.Name, stamp);
            }
        }

        _layerFiles.Clear();
        return changed;
    }

    private void MarkOverridden(string name, string stamp)
    {
        _overridden.Add(name);
        _stamps[name] = stamp;
    }

    private void MarkShipped(string name)
    {
        _overridden.Remove(name);
        _stamps.Remove(name);
    }

    private ResourceEntry Add(
        string name,
        ResourceKind kind,
        ReadOnlyMemory<byte> data,
        string? parent,
        bool replaceExisting = false)
    {
        var entry = new ResourceEntry(name, kind, data, parent);
        if (replaceExisting)
        {
            _entries[name] = entry;
            return entry;
        }

        if (!_entries.TryAdd(name, entry))
        {
            // The original's hash table refuses a duplicate rather than replacing it; a mount that
            // shadows an existing name is worth seeing, but it must not change which bytes win.
            _logger.Warning(LogCategory, $"Resource '{name}' is already registered; keeping the first registration.");
            return _entries[name];
        }

        return entry;
    }
}
