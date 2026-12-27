using Celeste.Mod.AmbrosiaHelper.Misc;
using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using Microsoft.Xna.Framework;
using MonoMod.RuntimeDetour;
using MonoMod.Cil;
using System;
using System.Collections.Generic;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

public static class PordLoader
{
    [OnLoad]
    public static void Load()
    {   
        coreModeSetterHook = new ILHook(
            typeof(Level).GetProperty("CoreMode").GetSetMethod(),
            Level_set_CoreMode
        );

        Everest.Events.Level.OnLoadEntity += OnLoadEntity;
        Everest.Events.Level.OnLoadBackdrop += OnLoadBackdrop;

        Everest.Events.Player.OnRegisterStates += RegisterPlayerStates;
    }

    [OnUnload]
    public static void Unload()
    {
        coreModeSetterHook?.Dispose();
        coreModeSetterHook = null;

        Everest.Events.Level.OnLoadEntity -= OnLoadEntity;
        Everest.Events.Level.OnLoadBackdrop -= OnLoadBackdrop;

        Everest.Events.Player.OnRegisterStates -= RegisterPlayerStates;
    }

    #region Important Hooks

    internal static ILHook coreModeSetterHook;

    internal static void Level_set_CoreMode(ILContext il)
    {
        ILCursor cursor = new ILCursor(il);

        if (!cursor.TryGotoNext(MoveType.After,
            i => i.MatchLdarg0(),
            i => i.MatchLdarg1(),
            i => i.MatchStfld<Level>("coreMode")
        ))
            throw new HookException(il);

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

    #endregion

    #region Pord Versions of Entities

    /* Todo list:

        Classes that are unfinished
        -Fireballs: Make lonn plugin, sprites, sfx
        -Rising Lava: lonn plugin, sfx
        -Sandwich Lava: Make it

        Classes that aren't in the list below
        -Core mode toggle
        -Core mode trigger
        -Core mode spinners
        -Pord barrier. 
         > this wouldn't replace a vanilla entity and would just be its own
           thing in lonn since firebarriers/iceblocks are separate anyway 

    */

    private static readonly Dictionary<string, string> pordEntities = new()
    {
        //{"wallBooster",  "AmbrosiaHelper/Pord/WallBooster"},
        //{"bounceBlock",  "AmbrosiaHelper/Pord/CoreBlock"},
        {"fireBall",     "AmbrosiaHelper/Pord/Fireball"},
        //{"bumper",       "AmbrosiaHelper/Pord/Bumper"},
        {"risingLava",   "AmbrosiaHelper/Pord/RisingLava"},
        {"sandwichLava", "AmbrosiaHelper/Pord/SandwichLava"},
    };

    public static bool CanIReplacePordEntities() => AmbrModule.Settings.ReplacePordEntities;

    public static bool OnLoadEntity(Level level, LevelData levelData, Vector2 offset, EntityData data)
    {
        if (CanIReplacePordEntities() && pordEntities.TryGetValue(data.Name, out string pordName))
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

    public static Backdrop OnLoadBackdrop(MapData map, BinaryPacker.Element child, BinaryPacker.Element above)
    {
        if (CanIReplacePordEntities() &&
            child.Name.Equals("heatwave", StringComparison.OrdinalIgnoreCase))
        {
            return new PordHeatwave();
        }
        return null;
    }

    #endregion

    #region Player States

    public static int StDestabilize { get; private set; } = -1;

    public static void RegisterPlayerStates(Player player)
    {
        StDestabilize = player.AddState("AmbrosiaHelper_Destabilize",
            DestabilizeUpdate, DestabilizeCoroutine, DestabilizeBegin, DestabilizeEnd
        );
    }

    public static int DestabilizeUpdate(Player player)
    {
        
    }

    #endregion
}