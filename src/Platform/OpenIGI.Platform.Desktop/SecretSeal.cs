using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace OpenIGI.Platform.Desktop;

/// <summary>
/// Seals a secret (an access key) so only this user on this machine can open it: on Windows, the system's data protection
/// for the current user (<c>CryptProtectData</c>). Elsewhere there is no such store, and the bytes pass through unchanged; the
/// caller keeps the file readable by its owner alone.
/// </summary>
public static partial class SecretSeal
{
    /// <summary>Gets whether sealing protects anything here.</summary>
    public static bool Protects => OperatingSystem.IsWindows();

    /// <summary>Seals bytes.</summary>
    /// <param name="plain">The secret.</param>
    /// <returns>The sealed bytes.</returns>
    public static byte[] Seal(byte[] plain)
    {
        ArgumentNullException.ThrowIfNull(plain);
        return OperatingSystem.IsWindows() ? Transform(plain, protect: true) : [.. plain];
    }

    /// <summary>Opens sealed bytes.</summary>
    /// <param name="sealedBytes">What <see cref="Seal"/> made.</param>
    /// <returns>The secret, or <see langword="null"/> when they cannot be opened (another user's, another machine's, damaged).</returns>
    public static byte[]? Open(byte[] sealedBytes)
    {
        ArgumentNullException.ThrowIfNull(sealedBytes);
        if (!OperatingSystem.IsWindows())
        {
            return [.. sealedBytes];
        }

        try
        {
            return Transform(sealedBytes, protect: false);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    [SupportedOSPlatform("windows")]
    private static byte[] Transform(byte[] input, bool protect)
    {
        GCHandle pin = GCHandle.Alloc(input, GCHandleType.Pinned);
        try
        {
            Blob inBlob = new() { Size = input.Length, Data = pin.AddrOfPinnedObject() };
            Blob outBlob = default;
            bool ok = protect
                ? CryptProtectData(ref inBlob, null, 0, 0, 0, UiForbidden, ref outBlob)
                : CryptUnprotectData(ref inBlob, 0, 0, 0, 0, UiForbidden, ref outBlob);
            if (!ok)
            {
                throw new InvalidOperationException($"The system could not {(protect ? "seal" : "open")} the secret (error {Marshal.GetLastPInvokeError()}).");
            }

            try
            {
                byte[] output = new byte[outBlob.Size];
                Marshal.Copy(outBlob.Data, output, 0, outBlob.Size);
                return output;
            }
            finally
            {
                LocalFree(outBlob.Data);
            }
        }
        finally
        {
            pin.Free();
        }
    }

    private const int UiForbidden = 0x1;

    [StructLayout(LayoutKind.Sequential)]
    private struct Blob
    {
        public int Size;
        public nint Data;
    }

    [LibraryImport("crypt32.dll", EntryPoint = "CryptProtectData", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CryptProtectData(ref Blob dataIn, string? description, nint entropy, nint reserved, nint prompt, int flags, ref Blob dataOut);

    [LibraryImport("crypt32.dll", EntryPoint = "CryptUnprotectData", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CryptUnprotectData(ref Blob dataIn, nint description, nint entropy, nint reserved, nint prompt, int flags, ref Blob dataOut);

    [LibraryImport("kernel32.dll")]
    private static partial nint LocalFree(nint memory);
}
