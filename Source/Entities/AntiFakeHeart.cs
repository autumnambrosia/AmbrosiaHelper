using System;
using System.Linq;
using Celeste.Mod.Entities;
using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using Microsoft.Xna.Framework;
using Monocle;
using MonoMod;

#nullable enable

namespace Celeste.Mod.AmbrosiaHelper.Entities;

[CustomEntity("AmbrosiaHelper/AntiFakeHeart")]
[Tracked(false)]
public class AntiFakeHeart(EntityData data, Vector2 offset) : FakeHeart(data, offset)
{
    private bool collected
    {
        get { return !Collidable; }
        set
        {
            Collidable = !value;
            sprite.Color = Color.White * (value ? 0.25f : 1f);
            if (value)
            {
                sprite.Position = Vector2.Zero;
            }
            sprite.Play(value ? "idle" : "spin");
        }
    }

    internal static ParticleType P_AntiShine = new ParticleType(HeartGem.P_BlueShine)
    {
        Color = Calc.HexToColor("#e46d28"),
        Color2 = Color.Black,
        Direction = MathF.PI / 2f,
        DirectionRange = MathF.PI * 0.44f,
        LifeMin = 1f,
        LifeMax = 2f
    };

    private readonly bool removeHoldableCollider = data.Bool("removeHoldableCollider", false);

    public override void Awake(Scene scene)
    {
        base.Awake(scene);

        sprite = GFX.SpriteBank.CreateOn(sprite, "AmbrosiaHelper_antifakeheart");
        sprite.Play("spin");
        sprite.OnLoop = (string anim) =>
        {
            if (!collected && anim == "spin")
            {
                Audio.Play("event:/AmbrosiaHelper/antiheart_pulse", Position);
                ScaleWiggler.Start();
                SceneAs<Level>().Displacement.AddBurst(Position, 0.35f, 8f, 48f, 0.25f);
            }
        };

        if (removeHoldableCollider)
        {
            Remove(Get<HoldableCollider>());
        }
        else
        {
            Get<HoldableCollider>().OnCollide = AntiOnHoldable;
        }
        Get<PlayerCollider>().OnCollide = AntiOnPlayer;

        // i have no idea why the vertexlight is stored in a field but that's cool for us
        light.Color = Calc.HexToColor("#ff584c");
    }

    private static void SynchronizeHearts(Scene scene)
    {
        foreach (AntiFakeHeart afh in scene.Tracker.GetEntities<AntiFakeHeart>().Cast<AntiFakeHeart>())
        {
            afh.collected = false;
        }
    }

    private void SynchronizeHearts()
    {
        foreach (AntiFakeHeart afh in Scene.Tracker.GetEntities<AntiFakeHeart>().Cast<AntiFakeHeart>())
        {
            afh.collected = (afh == this);
        }
    }

    [MonoModLinkTo("Monocle.Entity", "System.Void Update()")]
    public extern void Entity_Update();

    public override void Update()
    {
        bounceSfxDelay -= Engine.DeltaTime;

        timer += Engine.DeltaTime;
        if (!collected)
        {
            sprite.Position = Vector2.UnitY * MathF.Sin(timer*2f)*2f + moveWiggleDir*moveWiggler.Value*-8f;
        }

        Entity_Update();
        if (!collected && Scene.OnInterval(0.1f))
        {
            SceneAs<Level>().Particles.Emit(P_AntiShine, 2, Center, Vector2.One * 8f);
        }
    }

    public override void Render()
    {
        if (!collected)
        {
            base.Render();
        }
        else
        {
            // Taken from DreamHeartGem.Render
            for (int i = 0; i < sprite.Height; i++)
            {
                sprite.DrawSubrect(
                    offset:    new Vector2(MathF.Sin(Scene.TimeActive*2f + i*0.4f), i),
                    rectangle: new Rectangle(0, i, (int)sprite.Width, 1)
                );
            }
        }

        // Entanglement line rendering is done in RemotePointbounce.Render
    }

    private void AntiOnHoldable(Holdable h)
    {
        if (!collected && h.Dangerous(crystalCollider))
        {
            Player entity = Scene.Tracker.GetEntity<Player>();
            AntiCollect(entity, h.GetSpeed().Angle());
        }
    }

    private void AntiOnPlayer(Player player)
    {
        if (collected || SceneAs<Level>().Frozen) return;
        
        switch (player.DashAttacking)
        {
            case true:
                // player is dash attacking
                player.PointBounce(Center);
                if (bounceSfxDelay <= 0f)
                {
                    Audio.Play("event:/AmbrosiaHelper/antiheart_bounce", Position);
                    bounceSfxDelay = 0.1f;
                }
                moveWiggler.Start();
                ScaleWiggler.Start();
                moveWiggleDir = (Center - player.Center).SafeNormalize(Vector2.UnitY);
                break;
            case false:
                // player is not dash attackings
                Input.Rumble(RumbleStrength.Medium, RumbleLength.Medium);
                AntiCollect(player, player.Speed.Angle());
                break;
        }
    }

    private void AntiCollect(Player player, float angle)
    {
        if (collected) return;
        if (player.Get<RemotePointbounce>() is null)
        {
            player.Add(new RemotePointbounce());
        }
        
        SynchronizeHearts();
        player.Get<RemotePointbounce>().entangledHeart = this;

        //Collidable = false;
        //respawnTimer = 3f;
        player?.RefillDash();
        player?.StartJumpGraceTime(); // coyote time!

        Audio.Play("event:/AmbrosiaHelper/antiheart_entangle", Position);
        Celeste.Freeze(0.05f);
        SceneAs<Level>().Shake();
        SceneAs<Level>().Displacement.AddBurst(
            position:   Position,
            duration:   0.3f,
            radiusFrom: 16f,
            radiusTo:   24f,
            alpha:      0.5f
        );
        SlashFx.Burst(Position, angle);
    }

    [OnLoad]
    public static void Load()
    {
        Everest.Events.Player.OnRegisterStates += RegisterComponent;
        On.Celeste.Player.DashEnd += Player_DashEnd;
    }

    [OnUnload]
    public static void Unload()
    {
        Everest.Events.Player.OnRegisterStates -= RegisterComponent;
        On.Celeste.Player.DashEnd -= Player_DashEnd;
    } 

    public static void RegisterComponent(Player player)
    {
        player.Add(new RemotePointbounce());
    }

    public static void Player_DashEnd(On.Celeste.Player.orig_DashEnd orig, Player self)
    {
        orig(self);
        if (self.Get<RemotePointbounce>()?.entangledHeart is not AntiFakeHeart afh) return;

        Vector2 ehlp = afh.Position;
        
        self.PointBounce(ehlp);
        Audio.Play("event:/AmbrosiaHelper/antiheart_bounce", ehlp);
        afh.moveWiggler.Start();
        afh.ScaleWiggler.Start();
        afh.moveWiggleDir = (afh.Center - self.Center).SafeNormalize(Vector2.UnitY);

        self.Get<RemotePointbounce>().entangledHeart = null;
        SynchronizeHearts(self.Scene);
    }
}

internal class RemotePointbounce : Component
{
    public RemotePointbounce() : base(false, true) {}
    public AntiFakeHeart? entangledHeart = null;

    private readonly ParticleType P_Entanglement = new ParticleType
    {
        Color = Calc.HexToColor("#f3581a"),
        Color2 = Calc.HexToColor("#f3951a"),
        ColorMode = ParticleType.ColorModes.Blink,
        FadeMode = ParticleType.FadeModes.InAndOut,  
        DirectionRange = MathF.Tau / 10f,
        Size = 1f,
        LifeMin = 0.1f,
        LifeMax = 0.2f,
        SpeedMin = 30f,
        SpeedMax = 60f
    };

    public override void Render()
    {
        base.Render();
        if (entangledHeart is not AntiFakeHeart afh) return;
        if (Scene.Tracker.GetEntity<Player>() is not Player player) return;

        if (Scene.OnInterval(0.05f))
        {
            // Particles drawn on top of the player
            SceneAs<Level>().Particles.Emit(AntiFakeHeart.P_AntiShine, 2, player.Center + new Vector2(0f, -2f), Vector2.One * 4f);

            // Line of particles drawn between an entangled antiheart and the player
            int particleCount = (int)MathF.Ceiling(Vector2.Distance(player.Center, afh.Center) / (MathF.Sin(Scene.TimeActive)+4f));
            float angle = (player.Center - afh.Center).Angle();

            for (int p = 0; p < particleCount; p++)
            {
                SceneAs<Level>().Particles.Emit(
                    type:     new ParticleType(P_Entanglement){Direction = angle},
                    position: Vector2.Lerp(afh.Center, player.Center, (float)p/particleCount)
                );
            }
        }
    }
}