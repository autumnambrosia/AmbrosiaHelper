using Celeste.Mod.Entities;
using Microsoft.Xna.Framework;
using Monocle;
using MonoMod;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

[CustomEntity("AmbrosiaHelper/Pord/SandwichLava")]
public class PordSandwichLava : SandwichLava
{
    private readonly PordLerpComponent Lerp;
    
    private NegaBlock topSolid;
    private NegaBlock bottomSolid;

    public PordSandwichLava(EntityData data, Vector2 offset) : this(data.Position.X + offset.X) {}
    public PordSandwichLava(float startX) : base(startX)
    {
        Add(Lerp = new PordLerpComponent(approachSpeed: 3f));
        Get<CoreModeListener>().OnChange = OnCoreModeListener;
    }

    public override void Awake(Scene scene)
    {
        base.Awake(scene);
		loopSfx.Play("event:/AmbrosiaHelper/pord/rising_threat", "room_state", PordSelect(0f, 1f, 2f)); // TODO make sfx

        scene.Add(topSolid = new NegaBlock(Position + topRect.Position - Vector2.UnitY, topRect.Width, topRect.Height));
        scene.Add(bottomSolid = new NegaBlock(Position + bottomRect.Position + Vector2.UnitY, bottomRect.Width, bottomRect.Height));
        topSolid.Visible = bottomSolid.Visible = false;
        topSolid.Collidable = bottomSolid.Collidable = AmbrModule.Session.CoreMode == AmbrSession.CoreModes.Pord;
    }

    private void OnCoreModeListener(Session.CoreModes _)
	{
		//iceMode = mode == Session.CoreModes.Cold;
        //currentMode = AmbrModule.Session.CoreMode;
        topSolid.Collidable = bottomSolid.Collidable = AmbrModule.Session.CoreMode == AmbrSession.CoreModes.Pord;
		loopSfx.Param("room_state", PordSelect(0f, 1f, 2f));
	}

    [MonoModLinkTo("Monocle.Entity", "System.Void Update()")]
    public extern void Entity_Update();

    // Pretty similar stuff to PordRisingLava.Update here.
    public override void Update()
	{
		if (Scene is not Level level) return;
		delay -= Engine.DeltaTime;
		topSolid.X = bottomSolid.X = this.X = level.Camera.X;
		Entity_Update();

		Visible = true;
		if (Waiting)
		{
			Y = Calc.Approach(Y, centerY, Engine.DeltaTime*128f);
			loopSfx.Param("rising", 0f);

			Player player = Scene.Tracker.GetEntity<Player>();
			if (player is not null && 
                player.X >= startX &&
                !player.JustRespawned &&
                player.StateMachine.State != Player.StDummy)
			{
				Waiting = false;
			}
		}
		else if (!leaving && delay <= 0f)
		{
			loopSfx.Param("rising", 1f);
            
            float yVel = PordSelect(-20f, 20f, 0f) * Engine.DeltaTime;
            this.Y += yVel;
            topSolid.Y += yVel;
            bottomSolid.Y += yVel;
		}

		topRect.Position.Y = Calc.Approach(topRect.Position.Y,
            (leaving ? -512f : 0f) - topRect.Height - 160f,
            (leaving ? 256f : 64f) * Engine.DeltaTime
        );
		bottomRect.Position.Y = Calc.Approach(bottomRect.Position.Y,
            leaving ? 512f : 0f,
            (leaving ? 256f : 64f)*Engine.DeltaTime
        );

        Color[] colorsA = PordRisingLava.GetColors(Lerp.lerpPointA);
        Color[] colorsB = PordRisingLava.GetColors(Lerp.lerpPointB);

		topRect.SurfaceColor = bottomRect.SurfaceColor = Color.Lerp(colorsA[0], colorsB[0], Lerp.lerp);
		topRect.EdgeColor    = bottomRect.EdgeColor    = Color.Lerp(colorsA[1], colorsB[1], Lerp.lerp);
		topRect.CenterColor  = bottomRect.CenterColor  = Color.Lerp(colorsA[2], colorsB[2], Lerp.lerp);
		topRect.Spikey             = bottomRect.Spikey             = Lerp.LerpBtwn(0f, 5f, 0f);
        topRect.UpdateMultiplier   = bottomRect.UpdateMultiplier   = Lerp.LerpBtwn(2f, 0f, 1f);

        topRect.SmallWaveAmplitude = bottomRect.SmallWaveAmplitude = Lerp.LerpBtwn(2f, 2f, 0f);
        topRect.BigWaveAmplitude   = bottomRect.BigWaveAmplitude   = Lerp.LerpBtwn(2f, 2f, 0f);
        topRect.CurveAmplitude     = bottomRect.CurveAmplitude     = Lerp.LerpBtwn(4f, 4f, 0f);
        topRect.Fade = bottomRect.Fade = PordSelect(32f, 128f, 64f);
	}
}