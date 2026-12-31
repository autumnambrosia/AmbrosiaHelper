using Celeste.Mod.AmbrosiaHelper.Misc;
using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using Microsoft.Xna.Framework;
using Monocle;
using MonoMod.RuntimeDetour;
using MonoMod.Cil;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

public static class PordLoader
{
    [OnLoad]
    public static void Load()
    {   
        // Replacing vanilla entities.
        Everest.Events.Level.OnLoadEntity += OnLoadEntity;
        Everest.Events.Level.OnLoadBackdrop += OnLoadBackdrop;

        // More general hooks.
        coreModeSetterHook = new ILHook(
            typeof(Level).GetProperty("CoreMode").GetSetMethod(),
            Level_set_CoreMode
        );
        IL.Celeste.Player.NormalUpdate += Player_NormalUpdate; /* Hook for pord physics (like ice physics but pord) */

        origLoadLevelCoreModeHook = new ILHook(                /* Set level core mode to session core mode on retry */
            typeof(Level).GetMethod("orig_LoadLevel", BindingFlags.Public | BindingFlags.Instance),
            Level_orig_LoadLevel
        );
        Everest.Events.Level.OnTransitionTo += OnTransitionTo; /* Set session core mode (for retries/s+q) */

        // Player states
        Everest.Events.Player.OnRegisterStates += RegisterPlayerStates;
        IL.Celeste.Player.Render += Player_Render; /* StDestabilize; hook to set sprite color to green, because otherwise it'll reset every frame */
    }

    [OnUnload]
    public static void Unload()
    {
        // Replacing vanilla entities.
        Everest.Events.Level.OnLoadEntity -= OnLoadEntity;
        Everest.Events.Level.OnLoadBackdrop -= OnLoadBackdrop;

        // More general hooks.
        coreModeSetterHook?.Dispose();
        coreModeSetterHook = null;
        IL.Celeste.Player.NormalUpdate -= Player_NormalUpdate;

        origLoadLevelCoreModeHook?.Dispose();
        origLoadLevelCoreModeHook = null;
        Everest.Events.Level.OnTransitionTo -= OnTransitionTo;

        // Player states
        Everest.Events.Player.OnRegisterStates -= RegisterPlayerStates;
        IL.Celeste.Player.Render -= Player_Render;
    }

    [OnLoadContent]
    public static void LoadContent(bool firstLoad)
    {
        P_DestabilizeGas = new ParticleType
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

    #region General Hooks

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

        static float FrictionMultiplier() => AmbrModule.Session.CoreMode == AmbrSession.CoreModes.Pord ? 2.5f : 1f;
    }
    
    internal static ILHook origLoadLevelCoreModeHook;

    internal static void Level_orig_LoadLevel(ILContext il)
    {
        ILCursor cursor = new ILCursor(il);

        /*
        IL_032e: ldarg.0
        IL_032f: ldfld class Celeste.Session Celeste.Level::Session
        IL_0334: ldfld valuetype Celeste.Session/CoreModes Celeste.Session::CoreMode
        */
        if (!cursor.TryGotoNext(MoveType.After,
            i => i.MatchLdarg0(),
            i => i.MatchLdfld<Level>("Session"),
            i => i.MatchLdfld<Session>("CoreMode")
        ))
            throw new HookException(il);
        
        cursor.EmitDelegate(ReplaceCoreMode);

        static Session.CoreModes ReplaceCoreMode(Session.CoreModes mode) =>
            AmbrModule.Session.SessionCoreMode == AmbrSession.CoreModes.Pord ?
            COREMODE_PORD :
            mode;
    }

    internal static void OnTransitionTo(Level level, LevelData next, Vector2 direction)
    {
        AmbrModule.Session.SessionCoreMode = AmbrModule.Session.CoreMode;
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
        {"bigSpinner",   "AmbrosiaHelper/Pord/Bumper"},
        {"risingLava",   "AmbrosiaHelper/Pord/RisingLava"},
        {"sandwichLava", "AmbrosiaHelper/Pord/SandwichLava"},
    };

    public static bool CanIReplacePordEntities() => AmbrModule.Settings.ReplacePordEntities;

    public static bool OnLoadEntity(Level level, LevelData levelData, Vector2 offset, EntityData data)
    {
        Logger.Debug("AmbrosiaHelper/PordLoader", data.Name + " ;");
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

    internal static ParticleType P_DestabilizeGas; // Set in PordLoader.LoadContent

    public static void RegisterPlayerStates(Player player)
    {
        StDestabilize = player.AddState("Destabilize@AmbrosiaHelper",
            DestabilizeUpdate, null, DestabilizeBegin, DestabilizeEnd
        );
    }

    public static int DestabilizeUpdate(Player player)
    {
        (player.Scene as Level).Particles.Emit(
            type:     P_DestabilizeGas,
            position: player.Position + new Vector2(0f, -4f)
        );

        // player collides with ceiling
        if (player.CollideCheck<Solid>(player.Position - Vector2.UnitY))
        {
            player.Speed.Y = 160f;
            if (Input.MoveY.Value == 1) player.Speed.Y *= 1.75f;
            Audio.Play("event:/game/general/spring", player.Position);
        }

        // player collides with wall
        if (player.CollideCheck<Solid>(player.Position + new Vector2(-2f, 0f)) ||
            player.CollideCheck<Solid>(player.Position + new Vector2( 2f, 0f))) player.Speed.X *= 1.1f;

        if (player.Speed.Y <= -220f) return Player.StNormal;
        player.Speed.Y -= 10f;

        return StDestabilize;
    }

    /*
    public static IEnumerator DestabilizeCoroutine(Player player)
    {
        yield return null;
    }
    */

    public static void DestabilizeBegin(Player player)
    {
        player.Sprite.Play("fallSlow");
        // have some sfx event instance thing that like loops then you stop it in DestabilizeEnd?
    }

    public static void DestabilizeEnd(Player player)
    {
        Audio.Play("event:/game/04_cliffside/greenbooster_reappear", player.Position); // placeholder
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
                player.Sprite.Color = Color.Lime;
            }
            return player;
        }
    }

    #endregion
}