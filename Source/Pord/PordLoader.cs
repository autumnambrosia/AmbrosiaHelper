using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

public static class PordLoader
{
    [OnLoad]   public static void Load()   => Everest.Events.Level.OnLoadEntity += OnLoadEntity;
    [OnUnload] public static void Unload() => Everest.Events.Level.OnLoadEntity -= OnLoadEntity;

    private static readonly Dictionary<string, string> pordEntities = new()
    {
        /* Todo list:
        -core mode toggle?
        -spinners
        -pord barrier. 
           this wouldn't replace a vanilla entity and would just be its own
           thing in lonn since firebarriers/iceblocks are separate anyway 
        -also like pord heatwave, that's gonna be its own separate thing
        -core mode trigger but pord
        */
        {"wallBooster",  "AmbrosiaHelper/Pord/WallBooster"},
        {"bounceBlock",  "AmbrosiaHelper/Pord/CoreBlock"},
        {"fireball",     "AmbrosiaHelper/Pord/Fireball"},
        {"bumper",       "AmbrosiaHelper/Pord/Bumper"},
        {"risingLava",   "AmbrosiaHelper/Pord/RisingLava"},
        {"sandwichLava", "AmbrosiaHelper/Pord/SandwichLava"},
    };

    public static bool OnLoadEntity(Level level, LevelData levelData, Vector2 offset, EntityData entityData)
    {
        if (CanIReplacePordEntities(level) && pordEntities.TryGetValue(entityData.Name, out string pordName))
        {
            entityData.Name = pordName; // This *should* work to get an EntityData that's the same as the original one with a different Name
            Level.LoadCustomEntity(entityData, level);
            return true;
        }
        return false;
    }

    public static bool CanIReplacePordEntities(Level level)
    {
        return true; // TODO THIS IS HERE FOR DEBUGGING PURPOSES
        AreaData areadata = AreaData.Get(level.Session.Area);
        AmbrosiaMetadata md = AmbrosiaMetadata.TryGetMetadata(areadata);
        return md?.PordEnabled ?? false;
    }
}