global using Mod = DeepResourcesDev.Mod;

namespace DeepResourcesDev;

public sealed class Mod : Verse.Mod
{
    public static Mod Instance { get; private set; }
    public Mod(ModContentPack content) : base(content)
    {
        Instance = this;
        Log.Message($"[{BuildMetadata.ModName}] {BuildMetadata.Summary}".Colorize(Color.cyan));
    }
}
