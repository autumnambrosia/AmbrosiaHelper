// the result of looking at like 3 other mods for reference

namespace Celeste.Mod.AmbrosiaHelper;

public class AmbrosiaYaml
{
    public AmbrosiaMetadata AmbrosiaHelper { get; set; } = new AmbrosiaMetadata();
}

public class AmbrosiaMetadata
{
    public static AmbrosiaMetadata TryGetMetadata(AreaData areadata)
    {
        if (!Everest.Content.TryGet($"Maps/{areadata.SID}.meta", out ModAsset asset)) return null;
        if (!(asset?.PathVirtual?.StartsWith("Maps") ?? false)) return null;
        if (!(asset?.TryDeserialize(out AmbrosiaYaml meta) ?? false)) return null;
        return meta?.AmbrosiaHelper;
    }

    public bool ReverseMountainRotation { get; set; } = false;
    
    public bool PordEnabled { get; set; } = false;
}