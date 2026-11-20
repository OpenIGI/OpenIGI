using OpenIGI.UI.Editor.Input;

namespace OpenIGI.Editor;

/// <summary>The session's notices: a note in the corner, and an error kept in the status bar a while.</summary>
internal sealed partial class EditorSession
{
    // A notification in the corner; errors also stay in the status bar a while, where they can be read again.
    private void Notify(string message, bool isError = false)
    {
        _root.Toasts.BottomInset = _theme.StatusBarHeight;
        _root.Toasts.Show(message, isError ? ToastKind.Error : ToastKind.Info, isError ? 8f : 5f);
        if (isError)
        {
            _notice = message;
            _noticeIsError = true;
            _noticeSeconds = 8f;
        }
    }

    private string? _notice;
    private bool _noticeIsError;
    private float _noticeSeconds;
}
