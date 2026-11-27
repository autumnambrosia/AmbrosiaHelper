using System;
using System.Reflection;
using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using Microsoft.Xna.Framework;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using Monocle;

namespace Celeste.Mod.AmbrosiaHelper.Misc;

public static class StandaloneOverworldHooks
{
    internal static ILHook tc_MR_orig_Update;
    
    [OnLoad]
    internal static void Load()
    {
        /* turnstile cataract */
        tc_MR_orig_Update = new ILHook(
            typeof(MountainRenderer).GetMethod("orig_Update", BindingFlags.Public | BindingFlags.Instance),
            MountainRenderer_orig_Update
        );
    }

    [OnUnload]
    internal static void Unload()
    {
        /* turnstile cataract */
        tc_MR_orig_Update?.Dispose();
        tc_MR_orig_Update = null;
    }

    /* turnstile cataract ~ MountainRenderer.orig_Update */

    internal static void MountainRenderer_orig_Update(ILContext il)
    {
        ILCursor cursor = new ILCursor(il);

        /*
        IL_0323: call valuetype [FNA]Microsoft.Xna.Framework.Vector2 Monocle.Calc::XZ(valuetype [FNA]Microsoft.Xna.Framework.Vector3)
        IL_0328: call float32 Monocle.Calc::Angle(valuetype [FNA]Microsoft.Xna.Framework.Vector2)
        ^ fromAngle
        [dup]
        IL_032d: ldarg.0
        IL_032e: ldfld float32 Celeste.MountainRenderer::easeCameraRotationAngleTo
        ^ toAngle
        [replaceToAngle]
        */
        if (cursor.TryGotoNext(MoveType.Before,
            instr => instr.MatchLdarg0(),
            instr => instr.MatchLdfld<MountainRenderer>("easeCameraRotationAngleTo")
        ))
        {
            cursor.EmitDup();
            cursor.Index += 2;
            //cursor.EmitLdarg1();
            cursor.EmitDelegate(ReplaceToAngle);
        }
        
        static float ReplaceToAngle(float fromAngle, float toAngle) => DoesHookApply() ? toAngle+(MathF.Sign(fromAngle-toAngle)*MathF.Tau) : toAngle;
        static bool DoesHookApply()
        {
            // This makes it so that the rotation only applies on the actual chapter select screen (to my knowledge).
            // Otherwise, if you go to the map in question, return to the main menu, then go back into
            // the "CELESTE" title screen, then the camera will spin around unintentionally.
            // This behavior is visible in turnstile cataract, where this hook was ported from.
            if ((Engine.Scene as Overworld).Next is OuiTitleScreen) return false;

            if (SaveData.Instance is null) return false;
            AreaData areadata = AreaData.Get(SaveData.Instance.LastArea_Safe);

            AmbrosiaMetadata md = AmbrosiaMetadata.TryGetMetadata(areadata);
            return md?.ReverseMountainRotation ?? false;
        }
    }
}