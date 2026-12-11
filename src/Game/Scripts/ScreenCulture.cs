using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Domina.Game;

/// <summary>
/// The culture every figure on screen is written in: the invariant one, whatever the machine's is.
/// </summary>
/// <remarks>
/// <para>
/// The game's text is English, and an interpolated number takes the operating system's culture: on a Turkish
/// machine the rack read "every 1,10s". The core and the sim build with <c>InvariantGlobalization</c>; Godot
/// hosts this assembly with its own runtime settings, so the same is said here instead.
/// </para>
/// <para>
/// It runs when the assembly is loaded, before any scene does, so every scene gets it — the arena and the
/// roster opened on their own as well as the game. It is the default for threads and overrides none that
/// chose a culture. Nothing read back depends on it: the save is JSON, the journal and the settings name the
/// invariant culture or go through Godot. A translated build (docs/ROADMAP.md, phase 8) sets its own here.
/// </para>
/// </remarks>
internal static class ScreenCulture
{
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "The assembly is the game itself: Godot loads it and there is no Main to put this in.")]
    internal static void Set()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
    }
}
