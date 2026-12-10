using System.Text.Json.Nodes;
using OpenIGI.Core.Numerics;
using OpenIGI.Mcp;
using static OpenIGI.Editor.Automation.ToolSchema;

namespace OpenIGI.Editor.Automation.Tools;

/// <summary>Seeing the work: pictures of the world from any point of view, and the level from above.</summary>
public static class ViewTools
{
    private const string Group = "view";

    /// <summary>Gets the tools.</summary>
    /// <returns>The tools.</returns>
    public static IEnumerable<AutomationTool> All()
    {
        yield return new FunctionTool(
            "view_render",
            Group,
            ToolEffect.Reads,
            "Draws the world as the game would, from an eye point looking at a target (both in metres), and returns the picture. Look at your work from where a player would stand, and from above at an angle, before calling something finished. "
            + "Give 'at' (an object to look at) instead of 'target' to frame an object from 'distance' metres away.",
            Object(
                null,
                ("eye", Vector3("Where the eye is, in metres."), false),
                ("target", Vector3("What it looks at, in metres."), false),
                ("at", ObjectRef("An object to frame, instead of eye and target."), false),
                ("distance", Number("With 'at': metres from the object (default 25)."), false),
                ("width", Integer("Pixels across (default 1024, at most 1920)."), false),
                ("height", Integer("Pixels down (default 576, at most 1080)."), false),
                ("fov", Number("Horizontal field of view in degrees on a 4:3 picture (default 90, the game's own lens)."), false)),
            RenderAsync);

        yield return new FunctionTool(
            "view_overhead",
            Group,
            ToolEffect.Reads,
            "Draws the whole level from straight above as a map, and gives the rectangle of the world it covers in metres, so positions can be read off it: x runs west to east across, y south to north up the picture.",
            Object(null, ("size", Integer("The longest side in pixels (default 1024, at most 2048)."), false)),
            OverheadAsync);
    }

    private static async Task<ToolOutcome> RenderAsync(AutomationContext context, ToolArguments arguments, CancellationToken cancellation)
    {
        Vector3d eye;
        Vector3d target;
        if (arguments.OptionalString("at") is { } reference)
        {
            Core.Missions.MissionTask task = context.Resolve(reference);
            target = Core.Missions.TaskPlacement.PositionMetres(task) ?? throw new ToolException($"'{task.Label}' has no position to look at.");
            double distance = arguments.OptionalNumber("distance") ?? 25;
            eye = target + new Vector3d(distance * 0.6, -distance * 0.6, distance * 0.5);
            target += new Vector3d(0, 0, 1.5);
        }
        else
        {
            eye = arguments.Vector("eye");
            target = arguments.Vector("target");
        }

        int width = Math.Clamp(arguments.OptionalInteger("width") ?? 1024, 64, 1920);
        int height = Math.Clamp(arguments.OptionalInteger("height") ?? 576, 64, 1080);
        byte[] png = await context.World.RenderViewAsync(eye, target, width, height, CameraLens.TangentOf(arguments.OptionalNumber("fov") ?? 90)).ConfigureAwait(true)
            ?? throw new ToolException("This host cannot draw the world (it has no picture); use view_overhead or run the editor with a window.");
        return new ToolOutcome(
            $"Rendered {width}x{height} from [{eye.X:0.#}, {eye.Y:0.#}, {eye.Z:0.#}].",
            new JsonObject { ["eye"] = ObjectJson.Metres(eye), ["target"] = ObjectJson.Metres(target) })
        {
            Images = [new McpImage(png)],
        };
    }

    private static async Task<ToolOutcome> OverheadAsync(AutomationContext context, ToolArguments arguments, CancellationToken cancellation)
    {
        int size = Math.Clamp(arguments.OptionalInteger("size") ?? 1024, 128, 2048);
        (byte[] png, double west, double south, double east, double north) = await context.World.RenderOverheadAsync(size).ConfigureAwait(true)
            ?? throw new ToolException("This host cannot draw the level from above.");
        return new ToolOutcome(
            $"The level from above: x {west:0} to {east:0} m, y {south:0} to {north:0} m.",
            new JsonObject { ["west"] = west, ["south"] = south, ["east"] = east, ["north"] = north })
        {
            Images = [new McpImage(png)],
        };
    }
}
