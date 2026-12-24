using System.Runtime.InteropServices;
using OpenIGI.Core.Graphics;

namespace OpenIGI.Tools.ResExtract;

/// <summary>Optional local Intel ISPC Texture Compressor. Only used during an explicit pack build.</summary>
internal sealed class IspcEncoder : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    private readonly struct Surface(nint pixels, int width, int height)
    {
        public readonly nint Pixels = pixels;
        public readonly int Width = width;
        public readonly int Height = height;
        public readonly int Stride = width * 4;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void Profile([Out] int[] settings);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void EncodeBc1(in Surface source, [Out] byte[] destination);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void EncodeBc7(in Surface source, [Out] byte[] destination, [In] int[] settings);

    private readonly nint _library;
    private readonly Profile _profile;
    private readonly EncodeBc1 _bc1;
    private readonly EncodeBc7 _bc7;

    internal IspcEncoder(string path)
    {
        _library = NativeLibrary.Load(Path.GetFullPath(path));
        try
        {
            _profile = Load<Profile>("GetProfile_alpha_basic");
            _bc1 = Load<EncodeBc1>("CompressBlocksBC1");
            _bc7 = Load<EncodeBc7>("CompressBlocksBC7");
        }
        catch
        {
            NativeLibrary.Free(_library);
            throw;
        }
    }

    private T Load<T>(string name) where T : Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(_library, name));

    internal byte[] Encode(ReadOnlySpan<Bgra32> pixels, int width, int height, BlockFormat format)
    {
        // ISPC consumes whole 4x4 blocks of RGBA. Replicate edge pixels at the tail of each chain.
        int w = (width + 3) & ~3;
        int h = (height + 3) & ~3;
        byte[] rgba = new byte[checked(w * h * 4)];
        for (int y = 0; y < h; y++)
        {
            int row = Math.Min(y, height - 1) * width;
            for (int x = 0; x < w; x++)
            {
                var p = pixels[row + Math.Min(x, width - 1)];
                int at = ((y * w) + x) * 4;
                rgba[at] = p.R;
                rgba[at + 1] = p.G;
                rgba[at + 2] = p.B;
                rgba[at + 3] = p.A;
            }
        }

        byte[] result = new byte[BlockCompression.LevelBytes(format, width, height)];
        var pin = GCHandle.Alloc(rgba, GCHandleType.Pinned);
        try
        {
            Surface source = new(pin.AddrOfPinnedObject(), w, h);
            if (format == BlockFormat.Bc1)
            {
                _bc1(source, result);
            }
            else if (format == BlockFormat.Bc7)
            {
                // bc7_enc_settings occupies 64 bytes in the Intel C ABI. The profile owns its layout.
                int[] settings = new int[16];
                _profile(settings);
                _bc7(source, result, settings);
            }
            else
            {
                throw new ArgumentOutOfRangeException(nameof(format));
            }
        }
        finally
        {
            pin.Free();
        }

        return result;
    }

    public void Dispose() => NativeLibrary.Free(_library);
}
