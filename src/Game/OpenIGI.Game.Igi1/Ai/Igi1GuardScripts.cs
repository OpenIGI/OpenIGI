using OpenIGI.Game.Ai;
using OpenIGI.Scripting.Qsc;
using OpenIGI.Scripting.Qvm;

namespace OpenIGI.Game.Igi1.Ai;

/// <summary>The standing guard used as the starting point for a newly authored soldier.</summary>
internal static class Igi1GuardScripts
{
    /// <summary>Gets the default handlers and the empty idle and alarm branches that take the guard's orders.</summary>
    public static GuardScriptFormat Format { get; } = new(QvmProgram.IgiVersion, UsesSquads: false)
    {
        StandingGuard = QscCompiler.Compile(QscParser.ParseScript("""
            if (AIFunction_GetCurrentEventType() == AIEVENT_CREATE)
            {
                AIFunction_DefaultHandler();
            }
            else if (AIFunction_GetCurrentEventType() == AIEVENT_IDLE)
            {
            }
            else if (AIFunction_GetCurrentEventType() == AIEVENT_ALARMON)
            {
            }
            else if (AIFunction_GetCurrentEventType() == AIEVENT_COMBAT)
            {
                AIFunction_DefaultHandler();
            }
            else
            {
                AIFunction_DefaultHandler();
            }
            """, QvmProgram.IgiVersion)),
    };
}
