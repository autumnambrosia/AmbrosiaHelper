using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using Microsoft.Xna.Framework;
using MonoMod.RuntimeDetour;
using MonoMod.Cil;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

public static class PordLoader
{
    // oughhhhhhh
    /*
    internal static Hook Level_CoreMode_get;
    public delegate Session.CoreModes orig_Level_get_CoreMode();
    public static Session.CoreModes get_Level_CoreMode(orig_Level_get_CoreMode orig) => AmbrModule.Session.CoreMode switch
    {
        AmbrSession.CoreModes.Pord => Session.CoreModes.None,
        AmbrSession.CoreModes.None => orig(),
        _ => (Session.CoreModes)AmbrModule.Session.CoreMode
    };
    */

    internal static ILHook Level_CoreMode_set;

    /*
    internal delegate void orig_Level_set_CoreMode(Session.CoreModes value);
    
    internal static void set_Session_CoreMode(orig_Session_set_CoreMode orig, Session.CoreModes value)
    {
        AmbrModule.Session.CoreMode = (AmbrSession.CoreModes)value;
        //Session.SetFlag("AmbrosiaHelper_pord", AmbrModule.Session.CoreMode == AmbrSession.CoreModes.Pord);
        if ((int)value == PORD) value = Session.CoreModes.None;

        orig(value);
    }
    */

    internal static void set_Level_CoreMode(ILContext il)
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
        //Everest.Events.Level.OnTransitionTo += OnTransitionTo;
        Everest.Events.Level.OnLoadBackdrop += OnLoadBackdrop;
        //On.Celeste.UserIO.SaveRoutine += UserIO_SaveRoutine;

        /*
        Level_CoreMode_get = new Hook(
            typeof(Level).GetProperty("CoreMode").GetGetMethod(),
            typeof(PordLoader).GetMethod("get_Level_CoreMode", BindingFlags.Public | BindingFlags.Static)
        );
        */
        Level_CoreMode_set = new ILHook(
            typeof(Level).GetProperty("CoreMode").GetSetMethod(),
            set_Level_CoreMode
        );
    }

    [OnUnload]
    public static void Unload()
    {
        Everest.Events.Level.OnLoadEntity -= OnLoadEntity;
        //Everest.Events.Level.OnTransitionTo -= OnTransitionTo;
        Everest.Events.Level.OnLoadBackdrop -= OnLoadBackdrop;
        //On.Celeste.UserIO.SaveRoutine -= UserIO_SaveRoutine;

        /*
        Level_CoreMode_get?.Dispose();
        Level_CoreMode_get = null;
        */
        Level_CoreMode_set?.Dispose();
        Level_CoreMode_set = null;
    }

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
        //{"wallBooster",  "AmbrosiaHelper/Pord/WallBooster"},
        //{"bounceBlock",  "AmbrosiaHelper/Pord/CoreBlock"},
        {"fireBall",     "AmbrosiaHelper/Pord/Fireball"},
        //{"bumper",       "AmbrosiaHelper/Pord/Bumper"},
        //{"risingLava",   "AmbrosiaHelper/Pord/RisingLava"},
        //{"sandwichLava", "AmbrosiaHelper/Pord/SandwichLava"},
    };

    /*
    public static void OnTransitionTo(Level level, LevelData next, Vector2 direction)
    {
        level.Session.CoreMode = 
            AmbrModule.Session.CoreMode == AmbrSession.CoreModes.Pord ?
            Session.CoreModes.None :
            (Session.CoreModes)AmbrModule.Session.CoreMode;
    }
    */

    public static bool OnLoadEntity(Level level, LevelData levelData, Vector2 offset, EntityData data)
    {
        if (CanIReplacePordEntities(level.Session.Area) && pordEntities.TryGetValue(data.Name, out string pordName))
        {
            Logger.Info("AmbrosiaHelper/PordLoader", data.Name + " * " + pordName);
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
        if (CanIReplacePordEntities(map.Area) && child.Name.Equals("heatwave", StringComparison.OrdinalIgnoreCase))
        {
            return new PordHeatwave();
        }
        return null;
    }

    /*
    private static IEnumerator UserIO_SaveRoutine(On.Celeste.UserIO.orig_SaveRoutine orig, bool file, bool settings)
    {
        Fuckery();
        yield return new SwapImmediately(orig(file, settings));

        static void Fuckery()
        {
            if (SaveData.Instance.CurrentSession is not Session session) return;
            if (session.CoreMode == COREMODE_PORD)
            {
                AmbrosiaHelperModule.Session.
                session.CoreMode = Session.CoreModes.None;
            }
        }
    }
    */
}