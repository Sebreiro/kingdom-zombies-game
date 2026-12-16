using System.Diagnostics.CodeAnalysis;

// The Godot source generator owns this exact method. Its native-load failure report writes to the console,
// which BannedSymbols otherwise bans; adjacent Console calls in handwritten code still fail.
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = (
        "~M:GodotPlugins.Game.Main.InitializeFromGameProject(Sys" +
                "tem.IntPtr,System.IntPtr,System.IntPtr,System.Int32)"), Justification = (
                        "Godot 4.7.2 source generator owns this method; its native-load failure " +
                                "report writes to the console"))]
