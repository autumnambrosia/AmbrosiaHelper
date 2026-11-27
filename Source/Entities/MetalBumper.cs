using System;
using Celeste.Mod.Entities;
using Microsoft.Xna.Framework;
using Monocle;

namespace Celeste.Mod.AmbrosiaHelper.Entities;

// metal bumper? i hardly know h- *gets whacked with a metal bumper*
[CustomEntity("AmbrosiaHelper/MetalBumper")]
public class MetalBumper : Bumper {

    private bool isStatic;
    private Session.CoreModes coreOverride;

    public MetalBumper(EntityData data, Vector2 offset)
        : base(data, offset) {
        isStatic = data.Bool("static", true);
        coreOverride = data.Enum<Session.CoreModes>("coremode");

        sprite     = GFX.SpriteBank.CreateOn(sprite,     "AmbrosiaHelper_metalbumper");
        spriteEvil = GFX.SpriteBank.CreateOn(spriteEvil, "AmbrosiaHelper_metalbumper_evil");

        // I love stealing code
        Get<PlayerCollider>().OnCollide = NEW_OnPlayer;

        // We want hitting the bumper to not kill us in fire mode; we don't need this
        // (removing the component that gets inherited from regular Bumper)
        Remove(hitWiggler);

        if (isStatic) {
            // sine is from regular Bumper, we are removing the SineWave component.
            Remove(sine);
        }
    }

    public override void Added(Scene scene) {
        base.Added(scene);

        // This is placed after Added so that it can properly overwrite the core mode set in Added
        // None in this case means "abide by core mode".
        // Any other setting acts as an override and forces the bumper into one particular core mode
        if (coreOverride != Session.CoreModes.None) {
            Remove(Get<CoreModeListener>()); 
            OnChangeMode(coreOverride);
        }
    }

    // copied from vanilla bumper but i changed stuff
    // it was too new
    private void NEW_OnPlayer(Player player) {
        // The player can still collide with PlayerCollider even if it's respawning!
        // So: if it's still respawning, do nothing
        if (respawnTimer > 0f) return;

        respawnTimer = 0.5f;

        // # Explode launch
        Input.Rumble(RumbleStrength.Strong, RumbleLength.Medium);
        Celeste.Freeze(0.1f);

        // math part 2
        float hitAngle = (player.Center - Center).Angle();
        float outputAngle = MathF.Round(hitAngle / (MathF.Tau/8f)) * MathF.Tau/8f;
        // the 8-zone effect is done with dividing by τ/8 -> rounding -> multiplying by τ/8 back
        // now with a custom field so that it can be any number (because everyone loves customization for some reason)

        Vector2 normalvector = new Vector2(MathF.Cos(outputAngle), MathF.Sin(outputAngle));
        if (fireMode) normalvector = -normalvector;
        player.Speed = normalvector * 300f;

        // Maybe code something for bumperboosting too.
        // I'm honestly not sure if i want to have it or not

        sprite    .Play("hit", restart: true);
        spriteEvil.Play("hit", restart: true);
        light.Visible = bloom.Visible = false;

        Audio.Play("event:/game/09_core/pinballbumper_hit", Position);

        // All the effects nd shi
        SlashFx.Burst(player.Center, outputAngle);
        if (!player.Inventory.NoRefills) player.RefillDash();
        player.RefillStamina();
        player.dashCooldownTimer = 0.2f;
        player.StateMachine.State = 7; // maybe make it not do this?

        SceneAs<Level>().DirectionalShake(normalvector, 0.15f);
        SceneAs<Level>().Displacement.AddBurst(Center, 0.3f, 8f, 32f, 0.8f);
        SceneAs<Level>().Particles.Emit(fireMode ? P_FireHit : P_Launch, 12, Center + normalvector * 12f, Vector2.One * 3f, normalvector.Angle());
    }

    // vert cameo in my codemod??
    // say hi to vert
    
    // hi vert
}