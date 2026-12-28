using OpenIGI.Host;
using OpenIGI.Host.Editor;
using OpenIGI.Platform.Headless;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using OpenIGI.UI;
using OpenIGI.UI.Layout;
using Xunit;

namespace OpenIGI.Desktop.Tests;

[Collection(AiScenarioSupport.CollectionName)]
public sealed class EditorLifetimeTests
{
    [RequiresGameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_reopened_editor_is_released_once_on_stop_or_direct_disposal(bool explicitStop)
    {
        using AiScenarioSupport support = new();
        using HeadlessGameWindow window = new();
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        GameHost host = support.Host(device, window, "-lockstep", "-skipcutscene");
        EditorFactoryProbe factory = new();
        try
        {
            host.EditorFactory = factory;
            host.Start();
            Assert.True(host.RequestEditor());
            Assert.True(host.Step());
            Assert.True(host.IsEditorOpen);
            EditorProbe first = Assert.Single(factory.Sessions);

            first.Host.Close();
            Assert.True(host.Step());
            Assert.False(host.IsEditorOpen);
            Assert.Equal(1, first.Disposals);

            Assert.True(host.RequestEditor());
            Assert.True(host.Step());
            Assert.True(host.IsEditorOpen);
            Assert.Equal(2, factory.Sessions.Count);
            Assert.Equal(0, factory.Sessions[1].Disposals);
            if (explicitStop)
            {
                host.Stop();
                Assert.False(host.IsEditorOpen);
                Assert.Equal(1, factory.Sessions[1].Disposals);
            }
        }
        finally
        {
            host.Dispose();
        }

        Assert.False(host.IsEditorOpen);
        Assert.All(factory.Sessions, static session => Assert.Equal(1, session.Disposals));
    }

    private sealed class EditorFactoryProbe : IEditorFactory
    {
        public List<EditorProbe> Sessions { get; } = [];

        public IEditorSession Open(IEditorHost host)
        {
            EditorProbe editor = new(host);
            Sessions.Add(editor);
            return editor;
        }
    }

    private sealed class EditorProbe(IEditorHost host) : IEditorSession
    {
        public IEditorHost Host => host;
        public int Disposals { get; private set; }
        public UiRect? Viewport => null;
        public bool IsPlaying => false;
        public string? RunCommand(IReadOnlyList<string> arguments) => null;
        public void StopPlaying() { }
        public void Frame(float elapsedSeconds, bool hasInput) { }
        public void Draw(UiPainter painter) { }
        public void Dispose() => Disposals++;
    }
}
