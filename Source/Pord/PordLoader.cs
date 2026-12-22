using static Celeste.Mod.AmbrosiaHelper.Exports;
using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

public static class PordLoader
{
    [OnLoad]   public static void Load()   => Everest.Events.Level.OnLoadEntity += OnLoadEntity;
    [OnUnload] public static void Unload() => Everest.Events.Level.OnLoadEntity -= OnLoadEntity;

    private static Dictionary<string, string> pordEntities = new()
    {
        /* core mode toggle? */
        /* spinners */
        /* pord barrier. 
           this wouldn't replace a vanilla entity and would just be its own
           thing in lonn since firebarriers/iceblocks are separate anyway 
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
        if (PordUtils.IsPordEnabled(level) && pordEntities.TryGetValue(entityData.Name, out string pordName))
        {
            entityData.Name = pordName; // This *should* work to get an EntityData that's the same as the original one with a different Name
            Level.LoadCustomEntity(entityData, level);
            return true;
        }
        return false;
    }
}