using Celeste.Mod.Entities;
using Microsoft.Xna.Framework;
using Monocle;
using MonoMod;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

[CustomEntity("AmbrosiaHelper/Pord/Fireball")]
public class PordFireBall : FireBall
{
    // intended both to track the session core mode and any "not core mode"/core mode override states
    public enum CoreModes
    {
        Default = 0,
        Hot = 1,
        Cold = 2,
        Pord = PORD
    }

    private static ParticleType P_PordTrail = new ParticleType(P_FireTrail); // TODO make it

    /*
    // just found out the vanilla FireSpeed/IceSpeed constants dont even do anything lol
    private const float PordSpeed = -45f;
    private const float PordSpeedMult = -0.75f;
    */

    private CoreModes currentMode;
    private readonly CoreModes coreOverride;

    private static float Mod(float a, float n) => ((a%n)+n)%n;
    
    private T PordSelect<T>(object hot, object cold, object pord) => currentMode switch
    {
        CoreModes.Hot  => (T)hot,
        CoreModes.Cold => (T)cold,
        CoreModes.Pord => (T)pord,
        _ => default
    };

    public PordFireBall(EntityData data, Vector2 offset) : this(
        nodes:        data.NodesWithPosition(offset),
        amount:       data.Int("amount", 1),
        index:        0,
        offset:       data.Float("offset"),
        speedMult:    data.Float("speed", 1f),
        coreOverride: data.Bool("notCoreMode") ? CoreModes.Cold : data.Enum<CoreModes>("coreOverride")
    ) {}

    public PordFireBall(Vector2[] nodes, int amount, int index, float offset, float speedMult, CoreModes coreOverride)
        : base(nodes, amount, index, offset, speedMult, coreOverride == CoreModes.Cold)
    {
        this.coreOverride = coreOverride;

        if (coreOverride == CoreModes.Default)
        {
            Get<CoreModeListener>().OnChange = OnPordChange;
        }
        else
        {
            Remove(Get<CoreModeListener>());
            OnPordChange((Session.CoreModes)coreOverride);
        }
    
        sprite = GFX.SpriteBank.CreateOn(sprite, "AmbrosiaHelper_pord_fireball");

        // Two PlayerColliders get added in FireBall.ctor; there isn't much of a way to differentiate
        // them here but we want to replace both of them anyway so we can just remove one twice
        Remove(Get<PlayerCollider>());
        Remove(Get<PlayerCollider>());
        Add(new PlayerCollider(OnPlayer_Normal));
		Add(new PlayerCollider(OnBounce, new Hitbox(16f, 6f, -8f, -3f)));
    }

    [MonoModLinkTo("Monocle.Entity", "System.Void Added(Monocle.Scene)")]
    public extern void Entity_Added(Scene scene);

    public override void Added(Scene scene)
	{
		Entity_Added(scene);
        
        currentMode = (CoreModes)SceneAs<Level>().CoreMode;
		speedMult = PordSelect<float>(1f, 0f, -0.5f);
		sprite.Play(PordSelect<string>("hot", "ice", "pord"),
            restart:        false,
            randomizeFrame: true
        );
        
		if (index == 0)
		{
			for (int i = 1; i < amount; i++)
			{
				Scene.Add(new PordFireBall(nodes, amount, i, offset, mult, coreOverride));
			}
		}

		if (trackSfx is not null && currentMode == CoreModes.Hot)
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
        
		speedMult = Calc.Approach(speedMult, PordSelect<float>(1f, 0.5f, -0.75f), 2f * Engine.DeltaTime);
		percent += speed * speedMult * Engine.DeltaTime;
		if (percent < 0f || percent >= 1f)
		{
			percent = Mod(percent, 1f); // TODO make modulo like. Work with negative numbers
			if (broken &&
                nodes[^1] != nodes[0]) // reminder to myself that this check is here for circular loops (think DT-10)
			{
				broken = false;
				Collidable = true;
				sprite.Play(PordSelect<string>("hot", "ice", "pord"),
                    restart:        false,
                    randomizeFrame: true
                );
			}
		}

		Position = GetPercentPosition(percent);
		PositionTrackSfx();

		if (!broken && Scene.OnInterval(PordSelect<float>(0.05f, 0.08f, 0.06f)))
		{
			SceneAs<Level>().ParticlesBG.Emit(
                type:          PordSelect<ParticleType>(P_FireTrail, P_IceTrail, P_PordTrail),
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
            case CoreModes.Hot:
            {
                KillPlayer(player);
            }
            break;
            case CoreModes.Cold:
            {
                if (player.Bottom > Y+4f) 
                {
                    KillPlayer(player);
                }
            }
            break;
            case CoreModes.Pord:
            {
                player.PointBounce(Position);
                Audio.Play("event:/game/09_core/iceball_break", Position); // TODO MAKE CUSTOM SFX
                hitDir = (player.Center - Center).SafeNormalize();
                hitWiggler.Start();
            }
            break;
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

    /*
    private void OnPlayer_BounceHitbox(Player player)
    {
        if (currentMode == CoreModes.Cold &&
            !broken &&
            player.Bottom <= Y + 4f &&
            player.Speed.Y >= 0f)
		{
            // Player bounced on the top of an iceball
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
    */

    private void OnPordChange(Session.CoreModes mode)
    {
        currentMode = (CoreModes)mode;
        
		if (!broken)
		{
			sprite.Play(PordSelect<string>("hot", "ice", "pord"),
                restart:        false,
                randomizeFrame: true
            );
		}

		if (index == 0 && trackSfx is not null)
		{
			if (currentMode != CoreModes.Hot)
			{
				trackSfx.Stop();
				return;
			}
			PositionTrackSfx();
			trackSfx.Play("event:/env/local/09_core/fireballs_idle");
		}
    }
}