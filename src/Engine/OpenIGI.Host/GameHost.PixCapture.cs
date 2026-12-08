using System.Runtime.InteropServices;
using OpenIGI.Core.Configuration;

namespace OpenIGI.Host;

public sealed partial class GameHost
{
    private const string PixCapturerVariable = "OPENIGI_PIX_CAPTURER";

    /// <summary>Registers <c>r_pix_capture</c>: a PIX GPU capture of the next frame, taken from inside the game.</summary>
    /// <param name="console">The console to register with.</param>
    /// <remarks>
    /// A development hook. It works only when <c>OPENIGI_PIX_CAPTURER</c> named PIX's WinPixGpuCapturer.dll, which the
    /// Direct3D 12 backend then loads before its first call. PIX cannot attach to a game it did not launch, and the
    /// game it launches is captured from the menu, so a mission frame is asked for here, by
    /// <c>-runat &lt;frame&gt; "r_pix_capture &lt;file&gt;"</c> or by hand.
    /// </remarks>
    private static void RegisterPixCaptureCommand(ConsoleSystem console) =>
        console.Commands.Add(
            "r_pix_capture",
            "Takes a PIX GPU capture of the next frame into the named .wpix file (needs OPENIGI_PIX_CAPTURER, Direct3D 12).",
            context =>
            {
                if (context.Arguments.Count < 1)
                {
                    context.Print("Usage: r_pix_capture <file.wpix> [frames]");
                    return;
                }

                uint frames = context.Arguments.Count > 1 && uint.TryParse(context.Arguments[1], out uint count) ? count : 1;
                context.Print(TryCaptureNextFrames(Path.GetFullPath(context.Arguments[0]), frames));
            });

    private static string TryCaptureNextFrames(string file, uint frames)
    {
        if (Environment.GetEnvironmentVariable(PixCapturerVariable) is not { Length: > 0 } capturer
            || !NativeLibrary.TryLoad(capturer, out nint module)
            || !NativeLibrary.TryGetExport(module, "CaptureNextFrame", out nint export))
        {
            return $"PIX's capturer is not loaded; set {PixCapturerVariable} to WinPixGpuCapturer.dll before starting.";
        }

        int result = Marshal.GetDelegateForFunctionPointer<CaptureNextFrame>(export)(file, frames);
        return result >= 0
            ? $"PIX capture of {frames} frame(s) requested: {file}."
            : $"PIX refused the capture (0x{result:X8}).";
    }

    // HRESULT CaptureNextFrame(PCWSTR fileName, UINT32 numFrames), the export PIX's own PIXGpuCaptureNextFrames calls.
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int CaptureNextFrame([MarshalAs(UnmanagedType.LPWStr)] string fileName, uint frames);
}
