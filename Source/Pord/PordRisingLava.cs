using Celeste.Mod.Entities;
using Microsoft.Xna.Framework;
using Monocle;
using MonoMod;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

[CustomEntity("AmbrosiaHelper/Pord/RisingLava")]
public class PordRisingLava : RisingLava
{
    private AmbrSession.CoreModes currentMode;
    private readonly PordLerpComponent Lerp;

    internal static Color[] GetColors(AmbrSession.CoreModes mode) => mode switch
    {
        AmbrSession.CoreModes.Hot  => RisingLava.Hot,
        AmbrSession.CoreModes.Cold => RisingLava.Cold,
        AmbrSession.CoreModes.Pord => PordUtils.PordColors,
        _ => [Color.White, Color.White, Color.White]
    };

    public PordRisingLava(EntityData data, Vector2 offset) : this(data.Bool("intro", false)) {}
    public PordRisingLava(bool intro) : base(intro)
    {
        Add(Lerp = new PordLerpComponent(approachSpeed: 3f));
        Get<CoreModeListener>().OnChange = OnCoreModeListener;
    }

    public override void Added(Scene scene)
    {
        base.Added(scene);
        currentMode = AmbrModule.Session.CoreMode;
		loopSfx.Play("event:/AmbrosiaHelper/pord/rising_threat", "room_state", PordSelect(0f, 1f, 2f));
    }

    private void OnCoreModeListener(Session.CoreModes _)
	{
		//iceMode = mode == Session.CoreModes.Cold;
        currentMode = AmbrModule.Session.CoreMode;
		loopSfx.Param("room_state", PordSelect(0f, 1f, 2f));
	}

    [MonoModLinkTo("Monocle.Entity", "System.Void Update()")]
    public extern void Entity_Update();

    public override void Update()
	{
		delay -= Engine.DeltaTime;
		X = SceneAs<Level>().Camera.X;
		Player player = Scene.Tracker.GetEntity<Player>();
		Entity_Update();

		Visible = true;
		if (waiting)
		{
			loopSfx.Param("rising", 0f);
			if (!intro && player is not null && player.JustRespawned)
			{
				Y = Calc.Approach(Y, player.Y + 32f, Engine.DeltaTime*32f);
			}
			if ((currentMode == AmbrSession.CoreModes.Hot || !intro) && (player is null || !player.JustRespawned))
			{
				waiting = false;
			}
		}
		else
		{
			float cameraborder = SceneAs<Level>().Camera.Bottom - 12f;
			if (Top > cameraborder + 96f) Top = cameraborder + 96f;

			float speedMult = Top <= cameraborder ?
                Calc.ClampedMap(cameraborder-Top, 0f, 32f, 1f, 0.5f) : 
                Calc.ClampedMap(Top-cameraborder, 0f, 96f, 1f, 2f);

			if (delay <= 0f)
			{
				loopSfx.Param("rising", 1f);
				Y += -30f * speedMult * Engine.DeltaTime;
			}
		}

        Color[] colorsA = GetColors(Lerp.lerpPointA);
        Color[] colorsB = GetColors(Lerp.lerpPointB);

		bottomRect.SurfaceColor = Color.Lerp(colorsA[0], colorsB[0], Lerp.lerp);
		bottomRect.EdgeColor    = Color.Lerp(colorsA[1], colorsB[1], Lerp.lerp);
		bottomRect.CenterColor  = Color.Lerp(colorsA[2], colorsB[2], Lerp.lerp);
        bottomRect.Spikey           = Lerp.LerpBtwn(0f, 5f, 0f);
        bottomRect.UpdateMultiplier = Lerp.LerpBtwn(2f, 0f, 1f);
        //bottomRect.BigWaveAmplitude = Lerp.LerpBtwn(4f, 4f, 0f);
        bottomRect.Fade = PordSelect(32f, 128f, 64f);
	}
}