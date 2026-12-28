using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Time;
using OpenIGI.Engine.Titles;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.Igi2.Scripting;
using OpenIGI.Game.Igi2.Weapons;
using Xunit;

namespace OpenIGI.Game.Igi2.Tests;

public sealed class PreviewNativeTests
{
    [Fact]
    public void Every_preview_registers_its_own_weapon_functions_over_the_loaded_tables()
    {
        Igi2Runtime runtime = new();
        VirtualFileSystem files = new();
        GameLoop playing = NewLoop();
        TitleSession active = TitleSession.Start(runtime.Modules, playing, files, new ResourceRegistry(files), loadTables: false);
        Igi2WeaponTables tables = active.Services.Require<Igi2WeaponTables>();

        for (int attempt = 0; attempt < 2; attempt++)
        {
            Igi2ScriptFunctions previous = active.Services.Require<Igi2ScriptFunctions>();
            Assert.True(previous.TryGet(Igi2HumanWeapons.AddWeaponNative, out Igi2ScriptFunction? add));
            Igi2HumanWeapons weapons = active.Services.Require<Igi2HumanWeapons>();
            GameLoop loop = NewLoop();
            TitleSession preview = TitleSession.Start(runtime.Modules, loop, files, new ResourceRegistry(files),
                loadTables: false, inherited: active.Services);
            Igi2ScriptFunctions functions = preview.Services.Require<Igi2ScriptFunctions>();

            Assert.NotSame(previous, functions);
            Assert.NotSame(weapons, preview.Services.Require<Igi2HumanWeapons>());
            Assert.Same(tables, preview.Services.Require<Igi2HumanWeapons>().Tables);
            Assert.True(previous.TryGet(Igi2HumanWeapons.AddWeaponNative, out Igi2ScriptFunction? unchanged));
            Assert.Same(add, unchanged);
            foreach (string name in new[] { Igi2HumanWeapons.AddWeaponNative, Igi2HumanWeapons.AddAmmoNative, Igi2HumanWeapons.AddAmmoForWeaponNative })
            {
                Assert.True(loop.Natives.TryResolve(name, out _), name);
                Assert.True(functions.TryGet(name, out _), name);
            }

            active.AdoptLoopServices(preview);
            Assert.Same(functions, active.Services.Require<Igi2ScriptFunctions>());
            Assert.Same(preview.Services.Require<Igi2HumanWeapons>(), active.Services.Require<Igi2HumanWeapons>());
            Assert.Same(tables, active.Services.Require<Igi2WeaponTables>());
        }

        GameLoop NewLoop() => new(new ManualTimeSource(1000), structuralTypes: runtime.Layout.StructuralTaskTypes);
    }
}
