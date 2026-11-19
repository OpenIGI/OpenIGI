using OpenIGI.Scripting.Qsc;

namespace OpenIGI.Editor.Core.Missions;

/// <summary>Makes tasks and reads and sets their values by parameter name: the small vocabulary a mission is built in.</summary>
/// <remarks>
/// Every parameter is looked up by the name its type declares, so a level whose declaration lacks one is left as it is
/// rather than given a value the original would read as the wrong field.
/// </remarks>
public static class MissionTaskValues
{
    /// <summary>Makes a task with every parameter its type declares, at the declared defaults.</summary>
    /// <param name="document">The mission whose declarations it takes.</param>
    /// <param name="type">Its type.</param>
    /// <param name="label">Its label.</param>
    /// <param name="id">Its id, or -1 for none.</param>
    /// <returns>The task, not yet in the mission.</returns>
    public static MissionTask New(MissionDocument document, string type, string label, int id)
    {
        ArgumentNullException.ThrowIfNull(document);
        MissionTask task = new(type, label, id);
        document.ApplyDeclaration(task);
        return task;
    }

    /// <summary>Gets a parameter's numbers.</summary>
    /// <param name="task">The task.</param>
    /// <param name="parameter">The parameter's name.</param>
    /// <returns>Its numbers, or <see langword="null"/> when it has no such parameter or it holds no numbers.</returns>
    public static double[]? Numbers(MissionTask task, string parameter)
    {
        ArgumentNullException.ThrowIfNull(task);
        return task.FindParameter(parameter) is { } found && found.TryGetNumbers(out double[] values) ? values : null;
    }

    /// <summary>Sets a parameter's numbers, when the task has it.</summary>
    /// <param name="document">The mission.</param>
    /// <param name="task">The task.</param>
    /// <param name="parameter">The parameter's name.</param>
    /// <param name="values">The numbers.</param>
    public static void Set(MissionDocument document, MissionTask task, string parameter, params double[] values)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(task);
        if (task.FindParameter(parameter) is { } found)
        {
            document.SetArguments(task, parameter, found.WithNumbers(values));
        }
    }

    /// <summary>Sets a parameter's text, when the task has it.</summary>
    /// <param name="document">The mission.</param>
    /// <param name="task">The task.</param>
    /// <param name="parameter">The parameter's name.</param>
    /// <param name="text">The text.</param>
    public static void Text(MissionDocument document, MissionTask task, string parameter, string text)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(task);
        if (task.FindParameter(parameter) is not null)
        {
            document.SetArguments(task, parameter, [new QscStringLiteral(text)]);
        }
    }
}
