using Celeste.Mod.Entities;
using Microsoft.Xna.Framework;
using Monocle;
using MonoMod;
using System;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

[CustomEntity("AmbrosiaHelper/Pord/Fireball")]
public class PordFireball : FireBall
{
    private static readonly ParticleType P_PordTrail = new ParticleType(P_FireTrail)
    {
        Color = PordColors[0],
        Color2 = PordColors[2]
    };

    private AmbrSession.CoreModes currentMode;
    private readonly AmbrSession.CoreModes coreOverride;

    private static float Mod(float a, float n) => ((a%n)+n)%n;
    private T PordSelect<T>(T hot, T cold, T pord) => PordUtils.PordSelect<T>(currentMode, hot, cold, pord) ?? hot;

    public PordFireball(EntityData data, Vector2 offset) : this(
        nodes:        data.NodesWithPosition(offset),
        amount:       data.Int("amount", 1),
        index:        0,
        offset:       data.Float("offset"),
        speedMult:    data.Float("speed", 1f),
        coreOverride: data.Bool("notCoreMode") ? AmbrSession.CoreModes.Cold : data.Enum<AmbrSession.CoreModes>("coreOverride")
    ) {}

    public PordFireball(Vector2[] nodes, int amount, int index, float offset, float speedMult, AmbrSession.CoreModes coreOverride)
        : base(nodes, amount, index, offset, speedMult, coreOverride == AmbrSession.CoreModes.Cold)
    {
        this.coreOverride = coreOverride;

        if (coreOverride == AmbrSession.CoreModes.None)
        {
            Get<CoreModeListener>().OnChange = OnCoreModeListener;
        }
        else
        {
            Remove(Get<CoreModeListener>());
            currentMode = coreOverride;
            OnCoreChange();
        }
    
        sprite = GFX.SpriteBank.CreateOn(sprite, "AmbrosiaHelper_pord_fireball");

        // Two PlayerColliders get added in FireBall.ctor; there isn't much of a way to
        // differentiate them here so we just remove both of them then re-add both of them
        Remove(Get<PlayerCollider>());
        Remove(Get<PlayerCollider>());
        Add(new PlayerCollider(OnPlayer_Normal));
		Add(new PlayerCollider(OnPlayer_BounceHitbox, new Hitbox(16f, 6f, -8f, -3f)));
    }

    [MonoModLinkTo("Monocle.Entity", "System.Void Added(Monocle.Scene)")]
    public extern void Entity_Added(Scene scene);

    public override void Added(Scene scene)
	{
		Entity_Added(scene);
        
        currentMode = AmbrModule.Session.CoreMode;
        if (currentMode == AmbrSession.CoreModes.None) currentMode = AmbrSession.CoreModes.Hot;
        
		speedMult = PordSelect(1f, 0f, -0.5f);
		sprite.Play(PordSelect("hot", "ice", "pord"),
            restart:        false,
            randomizeFrame: true
        );
        
		if (index == 0)
		{
			for (int i = 1; i < amount; i++)
			{
				Scene.Add(new PordFireball(nodes, amount, i, offset, mult, coreOverride));
			}
		}

		if (trackSfx is not null && currentMode == AmbrSession.CoreModes.Hot)
		{
			PositionTrackSfx();
			trackSfx.Play("event:/env/local/09_core/fireballs_idle");
		}
	}

    [MonoModLinkTo("Monocle.Entity", "System.Void Update()")]
    public extern void Entity_Update();

    public override void Update()
	{
		if (SceneAs<Level>().Transitioning)
		{
			PositionTrackSfx();
			return;
		}
		Entity_Update();
        
		speedMult = Calc.Approach(speedMult, PordSelect(1f, 0.5f, -0.75f), 2f * Engine.DeltaTime);
		percent += speed * speedMult * Engine.DeltaTime;
		if (percent < 0f || percent >= 1f)
		{
			percent = Mod(percent, 1f);
			if (broken &&
                nodes[^1] != nodes[0]) // reminder to myself that this check is here for circular loops (think DT-10)
			{
				broken = false;
				Collidable = true;
				sprite.Play(PordSelect("hot", "ice", "pord"),
                    restart:        false,
                    randomizeFrame: true
                );
			}
		}

		Position = GetPercentPosition(percent);
		PositionTrackSfx();

		if (!broken && Scene.OnInterval(PordSelect<float>(0.05f, 0.08f, 0.035f)))
		{
			SceneAs<Level>().ParticlesBG.Emit(
                type:          PordSelect(P_FireTrail, P_IceTrail, P_PordTrail),
                amount:        1,
                position:      Center,
                positionRange: Vector2.One * 4f
            );
		}
	}

    private void OnPlayer_Normal(Player player)
    {
        if (broken) return;
        switch (currentMode)
        {
            case AmbrSession.CoreModes.Hot:
            {
                KillPlayer(player);
            }
            break;
            case AmbrSession.CoreModes.Cold:
            {
                if (player.Bottom > Y+4f) 
                {
                    KillPlayer(player);
                }
            }
            break;
            case AmbrSession.CoreModes.Pord:
            {
                CorePointBounce(player, Position);
                Audio.Play("event:/game/09_core/iceball_break", Position); // TODO MAKE CUSTOM SFX
                hitDir = (player.Center - Center).SafeNormalize();
                hitWiggler.Start();
            }
            break;
        }
    }

    // Just Player.PointBounce but it actually respects core inventory
    internal static void CorePointBounce(Player p, Vector2 from)
    {
        if (p.StateMachine.State == Player.StDash)  p.StateMachine.State = 0;
        if (p.StateMachine.State == Player.StBoost) p.CurrentBooster?.PlayerReleased();

        if (!p.Inventory.NoRefills) p.RefillDash();
        p.RefillStamina();

        Vector2 vector = (p.Center - from).SafeNormalize();
        if (vector.Y > -0.2f && vector.Y <= 0.4f) vector.Y = -0.2f;

        p.Speed = vector * 220f;
        p.Speed.X *= 1.5f;

        if (MathF.Abs(p.Speed.X) < 100f)
        {
            if (p.Speed.X == 0f)
            {
                p.Speed.X = (0 - p.Facing) * 100f;
            }
            else
            {
                p.Speed.X = MathF.Sign(p.Speed.X) * 100f;
            }
        }
    }

    /*
        if (currentMode == CoreModes.Hot)
		{
			KillPlayer(player);
		}
		else if (currentMode == CoreModes.Cold && player.Bottom > Y + 4f)
		{
			KillPlayer(player);
		}
        else if (currentMode == CoreModes.Pord)
        {
            player.PointBounce(Position);
            Audio.Play("event:/game/09_core/iceball_break", Position);

            hitDir = (player.Center - Center).SafeNormalize();
            hitWiggler.Start();
        }
    */

    private void OnPlayer_BounceHitbox(Player player)
    {
        if (currentMode == AmbrSession.CoreModes.Cold &&
            !broken &&
            player.Bottom <= Y + 4f &&
            player.Speed.Y >= 0f)
		{
			Audio.Play("event:/game/09_core/iceball_break", Position);
			sprite.Play("shatter");
			SceneAs<Level>().Particles.Emit(
                type:          P_IceBreak,
                amount:        18,
                position:      Center,
                positionRange: Vector2.One * 6f
            );
			broken = true;
			Collidable = false;
			player.Bounce(Y - 2f);
		}
    }

    // We don't care about Level.CoreMode really, so scrap the argument here and just check our core mode
    private void OnCoreModeListener(Session.CoreModes _)
    {
        currentMode = AmbrModule.Session.CoreMode;
        if (currentMode == AmbrSession.CoreModes.None) currentMode = AmbrSession.CoreModes.Hot;
        OnCoreChange();
    }

    private void OnCoreChange()
    {
        if (!broken)
		{
			sprite.Play(PordSelect<string>("hot", "ice", "pord"),
                restart:        false,
                randomizeFrame: true
            );
		}

		if (index == 0 && trackSfx is not null)
		{
			if (currentMode != AmbrSession.CoreModes.Hot)
			{
				trackSfx.Stop();
				return;
			}
			PositionTrackSfx();
			trackSfx.Play("event:/env/local/09_core/fireballs_idle");
		}
    }
}