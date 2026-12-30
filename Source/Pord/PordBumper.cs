using Celeste.Mod.Entities;
using Microsoft.Xna.Framework;
using Monocle;
using MonoMod;
using System;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

[CustomEntity("AmbrosiaHelper/Pord/Bumper")]
public class PordBumper : Bumper
{
    //private readonly bool isStatic;
    private readonly AmbrSession.CoreModes coreOverride; // do i need this?
    private readonly bool useCoreSfx; // TODO make this like, work?

    private AmbrSession.CoreModes currentMode;

    private Sprite spritePord;
    
    private readonly ParticleType P_PordAmbience = new ParticleType(P_Ambience); // TODO
    private readonly ParticleType P_PordLaunch = new ParticleType(P_Launch);

    public PordBumper(EntityData data, Vector2 offset) : this(
        position:     data.Position + offset,
        node:         data.FirstNodeNullable(),
        isStatic:     data.Bool("isStatic", false),
        coreOverride: data.Enum<AmbrSession.CoreModes>("coreOverride", AmbrSession.CoreModes.None),
        useCoreSfx:   data.Bool("useCoreSfx", true)
    ) {}

    public PordBumper(Vector2 position, Vector2? node, bool isStatic, AmbrSession.CoreModes coreOverride, bool useCoreSfx) : base(position, node)
    {
        Get<PlayerCollider>().OnCollide = OnPlayerCollider;
        Add(spritePord = GFX.SpriteBank.Create("AmbrosiaHelper_pord_bumper"));
        if (isStatic) Remove(sine);

        this.useCoreSfx = useCoreSfx;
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
    }

    [MonoModLinkTo("Monocle.Entity", "System.Void Added(Monocle.Scene)")]
    public extern void Entity_Added(Scene scene);

    public override void Added(Scene scene)
	{
		Entity_Added(scene);
		//fireMode = SceneAs<Level>().CoreMode == Session.CoreModes.Hot;
        currentMode = coreOverride;
        OnCoreChange();
	}

    [MonoModLinkTo("Monocle.Entity", "System.Void Update()")]
    public extern void Entity_Update();

    public override void Update()
	{
        Entity_Update();

		if (respawnTimer > 0f)
		{
			respawnTimer -= Engine.DeltaTime;
			if (respawnTimer <= 0f)
			{
				light.Visible = bloom.Visible = true;
                
				sprite.Play("on");
				spriteEvil.Play("on");
				spritePord.Play("on");

				if (currentMode != AmbrSession.CoreModes.Hot) // or ==cold?
				{
					Audio.Play("event:/game/06_reflection/pinballbumper_reset", Position);
				}
			}
		}
		else if (Scene.OnInterval(0.05f))
		{
			float angle = Calc.Random.NextAngle();
			float length = PordSelect(12, 8, 10);

			SceneAs<Level>().Particles.Emit(
                type:          PordSelect(P_FireAmbience, P_Ambience, P_PordAmbience),
                amount:        1,
                position:      Center + Calc.AngleToVector(angle, length),
                positionRange: Vector2.One*2f,
                direction:     PordSelect(-MathF.PI / 2f, angle, angle)
            );
		}
		UpdatePosition();
    }

    private void OnPlayerCollider(Player player)
	{
        switch (currentMode)
        {
            case AmbrSession.CoreModes.Hot:
            {
                if (!SaveData.Instance.Assists.Invincible)
                {
                    Vector2 vector = (player.Center - Center).SafeNormalize();
                    hitDir = -vector;
                    hitWiggler.Start();

                    Audio.Play("event:/game/09_core/hotpinball_activate", Position);
                    respawnTimer = 0.6f;
                    player.Die(vector);
                    SceneAs<Level>().Particles.Emit(
                        type:          P_FireHit,
                        amount:        12,
                        position:      Center + vector * 12f,
                        positionRange: Vector2.One * 3f,
                        direction:     vector.Angle()
                    );
                }
            }
            break;
            case AmbrSession.CoreModes.Cold:
            {
                if (respawnTimer <= 0f)
                {
                    // maybe make this a ternary. idk kinda doesnt matter
                    if (SceneAs<Level>().Session.Area.ID == 9 /* || isCoreSfx */ )
                    {
                        Audio.Play("event:/game/09_core/pinballbumper_hit", Position);
                    }
                    else
                    {
                        Audio.Play("event:/game/06_reflection/pinballbumper_hit", Position);
                    }
                    respawnTimer = 0.6f;
                    Vector2 speedVector = player.ExplodeLaunch(Position, snapUp: false, sidesOnly: false);

                    sprite.Play("hit", restart: true);
                    spriteEvil.Play("hit", restart: true);
                    spritePord.Play("hit", restart: true);

                    light.Visible = bloom.Visible = false;

                    SceneAs<Level>().DirectionalShake(speedVector, 0.15f);
                    SceneAs<Level>().Displacement.AddBurst(Center, 0.3f, 8f, 32f, 0.8f);
                    SceneAs<Level>().Particles.Emit(
                        type:          P_Launch,
                        amount:        12,
                        position:      Center + speedVector * 12f,
                        positionRange: Vector2.One * 3f,
                        direction:     speedVector.Angle()
                    );
                }
            }
            break;
            case AmbrSession.CoreModes.Pord:
            {
                if (respawnTimer <= 0f)
                {
                    Audio.Play("event:/game/06_reflection/pinballbumper_hit", Position); // TODO sfx
                    respawnTimer = 0.6f;

                    Vector2 speedVector = player.ExplodeLaunch(Position, snapUp: false, sidesOnly: false); // make custom explodelaunch prob
                    speedVector.Y *= -1f;
                    player.StateMachine.State = PordLoader.StDestabilize;

                    sprite.Play("hit", restart: true);
                    spriteEvil.Play("hit", restart: true);
                    spritePord.Play("hit", restart: true);

                    light.Visible = bloom.Visible = false;

                    SceneAs<Level>().DirectionalShake(speedVector, 0.1f);
                    SceneAs<Level>().Displacement.AddBurst(Center, 0.5f, 8f, 32f, 0.8f);
                    SceneAs<Level>().Particles.Emit(
                        type:          P_PordLaunch,
                        amount:        15,
                        position:      Center + speedVector * 12f,
                        positionRange: Vector2.One * 3f,
                        direction:     speedVector.Angle()
                    );
                }
            }
            break;
        }
	}

    private void OnCoreModeListener(Session.CoreModes _)
    {
        currentMode = AmbrModule.Session.CoreMode;
        OnCoreChange();
    }

    private void OnCoreChange()
    {
        spriteEvil.Visible = currentMode == AmbrSession.CoreModes.Hot;
		sprite    .Visible = currentMode == AmbrSession.CoreModes.Cold;
		spritePord.Visible = currentMode == AmbrSession.CoreModes.Pord;
    }
}