using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using Microsoft.Xna.Framework;
using MonoMod.RuntimeDetour;
using MonoMod.Cil;
using System;
using System.Collections.Generic;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

public static class PordLoader
{
    // oughhhhhhh
    internal static ILHook coreModeSetterHook;

    internal static void Level_set_CoreMode(ILContext il)
    {
        ILCursor cursor = new ILCursor(il);

        if (!cursor.TryGotoNext(MoveType.After,
            i => i.MatchLdarg0(),
            i => i.MatchLdarg1(),
            i => i.MatchStfld<Level>("coreMode")
        ))
            throw new Exception("AmbrosiaHelper failed to hook Level.set_CoreMode");

        cursor.Index--;
        cursor.EmitLdarg0();
        cursor.EmitDelegate(DoStuff);

        static Session.CoreModes DoStuff(Session.CoreModes value, Level level)
        {
            AmbrModule.Session.CoreMode = (AmbrSession.CoreModes)value;
            level.Session.SetFlag("AmbrosiaHelper_pord", AmbrModule.Session.CoreMode == AmbrSession.CoreModes.Pord);
            /* anything else i might want to do here... */
            return value == COREMODE_PORD ? Session.CoreModes.None : value;
        }
    }

    [OnLoad]
    public static void Load()
    {   
        Everest.Events.Level.OnLoadEntity += OnLoadEntity;
        Everest.Events.Level.OnLoadBackdrop += OnLoadBackdrop;

        coreModeSetterHook = new ILHook(
            typeof(Level).GetProperty("CoreMode").GetSetMethod(),
            Level_set_CoreMode
        );
    }

    [OnUnload]
    public static void Unload()
    {
        Everest.Events.Level.OnLoadEntity -= OnLoadEntity;
        Everest.Events.Level.OnLoadBackdrop -= OnLoadBackdrop;

        coreModeSetterHook?.Dispose();
        coreModeSetterHook = null;
    }

    private static readonly Dictionary<string, string> pordEntities = new()
    {
        /* Todo list:
        -core mode toggle?
        -core mode trigger for pord
        -spinners
        -pord barrier. 
           this wouldn't replace a vanilla entity and would just be its own
           thing in lonn since firebarriers/iceblocks are separate anyway 
        -ACTUALLY MAKE LOENN PLUGINS LOL
        */
        //{"wallBooster",  "AmbrosiaHelper/Pord/WallBooster"},
        //{"bounceBlock",  "AmbrosiaHelper/Pord/CoreBlock"},
        {"fireBall",     "AmbrosiaHelper/Pord/Fireball"},
        //{"bumper",       "AmbrosiaHelper/Pord/Bumper"},
        {"risingLava",   "AmbrosiaHelper/Pord/RisingLava"},
        //{"sandwichLava", "AmbrosiaHelper/Pord/SandwichLava"},
    };

    public static bool OnLoadEntity(Level level, LevelData levelData, Vector2 offset, EntityData data)
    {
        if (CanIReplacePordEntities(level.Session.Area) && pordEntities.TryGetValue(data.Name, out string pordName))
        {
            Logger.Debug("AmbrosiaHelper/PordLoader", data.Name + " * " + pordName);
            //data.Name = pordName; // This *should* work to get an EntityData that's the same as the original one with a different Name
            Level.LoadCustomEntity(new EntityData
            {
                Name = pordName,
                ID = data.ID,
                Level = levelData,
                Position = data.Position,
                Origin = data.Origin,
                Width = data.Width,
                Height = data.Height,
                Nodes = data.Nodes,
                Values = data.Values
            }, level);
            return true;
        }
        return false;
    }

    public static bool CanIReplacePordEntities(AreaKey area)
    {
        //. also TODO maybe make this do a mapdataprocessor instead of a metadata thing ,.,
        return true; // TODO THIS IS HERE FOR DEBUGGING PURPOSES
        AreaData areadata = AreaData.Get(area);
        AmbrosiaMetadata md = AmbrosiaMetadata.TryGetMetadata(areadata);
        return md?.PordEnabled ?? false;
    }

    public static Backdrop OnLoadBackdrop(MapData map, BinaryPacker.Element child, BinaryPacker.Element above)
    {
        if (CanIReplacePordEntities(map.Area) &&
            child.Name.Equals("heatwave", StringComparison.OrdinalIgnoreCase))
        {
            return new PordHeatwave();
        }
        return null;
    }
}