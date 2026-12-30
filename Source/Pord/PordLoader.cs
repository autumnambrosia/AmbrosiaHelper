using Celeste.Mod.AmbrosiaHelper.Misc;
using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using Microsoft.Xna.Framework;
using Monocle;
using MonoMod.RuntimeDetour;
using MonoMod.Cil;
using System;
using System.Collections;
using System.Collections.Generic;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

public static class PordLoader
{
    [OnLoad]
    public static void Load()
    {   
        Everest.Events.Level.OnLoadEntity += OnLoadEntity;
        Everest.Events.Level.OnLoadBackdrop += OnLoadBackdrop;

        coreModeSetterHook = new ILHook(
            typeof(Level).GetProperty("CoreMode").GetSetMethod(),
            Level_set_CoreMode
        );

        Everest.Events.Player.OnRegisterStates += RegisterPlayerStates;
        IL.Celeste.Player.NormalUpdate += Player_NormalUpdate; /* Hook for pord physics (like ice physics but pord) */
        IL.Celeste.Player.Render += Player_Render; /* Hook to set sprite color to green, because otherwise it'll reset every frame */
    }

    [OnUnload]
    public static void Unload()
    {
        Everest.Events.Level.OnLoadEntity -= OnLoadEntity;
        Everest.Events.Level.OnLoadBackdrop -= OnLoadBackdrop;

        coreModeSetterHook?.Dispose();
        coreModeSetterHook = null;

        Everest.Events.Player.OnRegisterStates -= RegisterPlayerStates;
        IL.Celeste.Player.NormalUpdate -= Player_NormalUpdate;
        IL.Celeste.Player.Render -= Player_Render;
    }

    [OnLoadContent]
    public static void LoadContent(bool firstLoad)
    {
        P_Destabilize = new ParticleType
        {
            SourceChooser = new Chooser<MTexture>([
                GFX.Game["particles/blob"],
                GFX.Game["particles/circle"],
                GFX.Game["particles/AmbrosiaHelper/blob7dither"],
                GFX.Game["particles/AmbrosiaHelper/blob5dither"]
            ]),
            Color = Calc.HexToColor("#78df5e"),
            Color2 = Calc.HexToColor("#95af59"),
            ColorMode = ParticleType.ColorModes.Blink,
            FadeMode = ParticleType.FadeModes.InAndOut,
            SpeedMin = 25f,
            SpeedMax = 50f,
            Direction = MathF.Tau / -4f,
            DirectionRange = MathF.Tau / 12f,
            LifeMin = 0.4f,
            LifeMax = 1.2f,
            Size = 1f,
            ScaleOut = true // ?
        };
    }

    #region Miscellaneous Hooks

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

    internal static void Player_NormalUpdate(ILContext il)
    {
        ILCursor cursor = new ILCursor(il);

        // Maybe change this to emit at like ~IL_050a instead of IL_0477
        if (!cursor.TryGotoNext(MoveType.Before,
            i => i.MatchLdarg0(),
            i => i.MatchLdfld<Player>("level"),
            i => i.MatchCallvirt<Level>("get_CoreMode")
        ))
            throw new HookException(il);

        cursor.EmitLdloc(5);
        cursor.EmitDelegate(FrictionMultiplier);
        cursor.EmitMul();
        cursor.EmitStloc(5);

        static float FrictionMultiplier() => AmbrModule.Session.CoreMode == AmbrSession.CoreModes.Pord ? 2f : 1f;
    }

    #endregion

    #region Pord Entities

    /* Todo list:

        Classes that are unfinished
        -Fireballs: Make lonn plugin, sprites, sfx
        -Rising Lava: lonn plugin, sfx
        -Sandwich Lava: lonn plugin, sfx, see if you can figure out the bug where it like doesnt have the solid there for some reason
        -Bumpers: everything (especially player state tho)

        Classes that haven't been created yet but i sorta have ideas for how it'll go
        -Wall Booster [+ coyote wall boosters in fire mode]

        I dont even know what to do for these yet
        -Core Block

        Classes that aren't in the list below
        -Core mode toggle
        -Core mode trigger like the one in everest that lets you set it to pord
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
        {"bumper",       "AmbrosiaHelper/Pord/Bumper"},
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
            Logger.Debug("AmbrosiaHelper/PordLoader", "Loaded PordHeatWave");
            return new PordHeatwave();
        }
        return null;
    }

    #endregion

    #region Player States

    public static int StDestabilize { get; private set; } = -1;

    internal static ParticleType P_Destabilize; // Set in PordLoader.LoadContent

    public static void RegisterPlayerStates(Player player)
    {
        /*
        StDestabilize = player.AddState("AmbrosiaHelper_Destabilize",
            DestabilizeUpdate, DestabilizeCoroutine, DestabilizeBegin, DestabilizeEnd
        );
        */
    }

    public static int DestabilizeUpdate(Player player)
    {
        (player.Scene as Level).Particles.Emit(
            type:     P_Destabilize,
            position: player.Position
        );
        return StDestabilize;
    }

    public static IEnumerator DestabilizeCoroutine(Player player)
    {
        yield return null;
    }

    public static void DestabilizeBegin(Player player)
    {
        
    }

    public static void DestabilizeEnd(Player player)
    {
        
    }

    internal static void Player_Render(ILContext il)
    {
        ILCursor cursor = new ILCursor(il);

        // Maybe I should be TryGotoingNextBestFit or something because people hook
        // this method a lot but like I looked at il hook viewer it's fiiiiiinee—💥
        if (!cursor.TryGotoNext(MoveType.After,
            i => i.MatchStfld<GraphicsComponent>("Color"),
            i => i.MatchLdarg0(),
            i => i.MatchLdfld<Player>("reflection")
        ))
            throw new HookException(il);

        cursor.Index--;
        cursor.EmitDelegate(SetSpriteColor);

        static Player SetSpriteColor(Player player) 
        {
            if (player.StateMachine.State == StDestabilize)
            {
                player.Sprite.Color = Color.Green;
            }
            return player;
        }
    }

    #endregion
}