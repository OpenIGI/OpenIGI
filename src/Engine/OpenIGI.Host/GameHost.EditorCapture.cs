using OpenIGI.Core.Graphics;
using OpenIGI.Host.Editor;

namespace OpenIGI.Host;

/// <content>
/// Frames read back for the editor: what its automation asks to see, captured once the change it made (a camera moved,
/// an object placed) has been drawn.
/// </content>
public sealed partial class GameHost
{
    private readonly List<(int FramesLeft, TaskCompletionSource<EditorCapture> Done)> _editorCaptures = [];

    /// <summary>Asks for the window as it is drawn some frames from now.</summary>
    /// <param name="settleFrames">How many frames to let pass first.</param>
    /// <returns>The frame to come.</returns>
    internal Task<EditorCapture> RequestEditorCapture(int settleFrames)
    {
        TaskCompletionSource<EditorCapture> done = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _editorCaptures.Add((Math.Max(1, settleFrames), done));
        return done.Task;
    }

    // After the frame is drawn: each capture whose frames have passed reads the window back.
    private void AdvanceEditorCaptures()
    {
        for (int i = _editorCaptures.Count - 1; i >= 0; i--)
        {
            (int framesLeft, TaskCompletionSource<EditorCapture> done) = _editorCaptures[i];
            if (framesLeft > 1)
            {
                _editorCaptures[i] = (framesLeft - 1, done);
                continue;
            }

            _editorCaptures.RemoveAt(i);
            int width = _window.Width;
            int height = _window.Height;
            if (width <= 0 || height <= 0)
            {
                done.TrySetException(new InvalidOperationException("The window has no size to read back."));
                continue;
            }

            Bgra32[] pixels = new Bgra32[width * height];
            _device.CaptureFrame(width, height, pixels);
            done.TrySetResult(new EditorCapture(width, height, pixels));
        }
    }
}
