using Celeste.Mod.Backdrops;
using Microsoft.Xna.Framework;
using Monocle;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

[CustomBackdrop("AmbrosiaHelper/Pord/Heatwave")]
public class PordHeatwave : HeatWave
{
	/*
	Guide on what all (most) of the field names in vanilla HeatWave mean because god these names are terrible.
	...and also because I'm not good at comprehending things right now so writing this should make it easier to understand.

	- show: bool for if the styleground is visible and core mode is active
	- wasShow: the state of `show` on the previous frame
	- fade: float from [0,1] fading the opacity of the styleground in general
	- heat: float from [0,1] fading the opacity of any hot mode effects
	- currentColors: Color[2] that controls the colors of the particles
	- colorLerp: float from [0,1] fading the particle colors from 0=cold to 1=hot	
	*/

	// I made some properties that are just aliases/mirrors of HeatWave fields so that I can actually read my code.

	private bool isVisible { get => show; set => show = value; }
	private bool wasVisibleLastFrame { get => wasShow; set => wasShow = value; }

	private float stylegroundFade { get => fade; set => fade = value; }
	private float heatEffectsFade { get => heat; set => heat = value; }

	private Color[] currentParticleColors { get => currentColors; set => currentColors = value; }
	private float particleColorLerp { get => colorLerp; set => colorLerp = value; }
	
	// The logic here is that because there are three core modes, we can't just have a value from 0-1 to lerp between Hot and Cold;
	// instead we keep the 0-1 lerp but change the endpoints of the lerp depending on the core mode.
	// This is the same sort of logic present in <see cref="PordLerpComponent"/>, but Backdrops can't have components.
	private AmbrSession.CoreModes particleLerpA;
	private AmbrSession.CoreModes particleLerpB;

	public PordHeatwave(BinaryPacker.Element bp) : this() {}
	public PordHeatwave() : base()
	{
		particleLerpA = AmbrSession.CoreModes.None;
		particleLerpB = AmbrSession.CoreModes.None;
	}

	private static Color[] GetParticleColors(AmbrSession.CoreModes mode) => mode switch
	{
		AmbrSession.CoreModes.None => [Color.White, Color.White],
		AmbrSession.CoreModes.Hot  => hotColors,
		AmbrSession.CoreModes.Cold => coldColors,
		AmbrSession.CoreModes.Pord => [
			Calc.HexToColor("#b1fa87"),
			Calc.HexToColor("#648000")
		],
		_ => [Color.White, Color.White]
	};

	private static Color[] GetMistColors(AmbrSession.CoreModes mode) => mode switch
	{
		AmbrSession.CoreModes.None => [Color.White, Color.White],
		AmbrSession.CoreModes.Hot  => [
			Calc.HexToColor("#f1b22b"),
			Calc.HexToColor("#f12b3a")
		],
		AmbrSession.CoreModes.Cold => [
			Calc.HexToColor("#639bff"),
			Calc.HexToColor("#5fcde4")
		],
		AmbrSession.CoreModes.Pord => [
			Calc.HexToColor("#75ff63"),
			Calc.HexToColor("#c7e45f")
		],
		_ => [Color.White, Color.White]
	};

	// i love copying from decomp :yum:
	public override void Update(Scene scene)
	{
		if (scene is not Level level) return;
		AmbrSession.CoreModes coremode = AmbrModule.Session.CoreMode;

		isVisible = IsVisible(level) && coremode != AmbrSession.CoreModes.None;

		if (isVisible)
		{
			if (!wasVisibleLastFrame)
			{
				particleColorLerp = 1f;
				particleLerpA = coremode;
				particleLerpB = coremode;
				level.NextColorGrade(PordSelect("hot", "cold", "AmbrosiaHelper/pord"), 1f);
			}
			else
			{
				level.SnapColorGrade(PordSelect("hot", "cold", "AmbrosiaHelper/pord"));
			}

			if (particleLerpB != coremode) particleLerpB = coremode;
			if (particleLerpA != particleLerpB)
			{
				particleColorLerp = Calc.Approach(particleColorLerp, 1f, Engine.DeltaTime*2f);
			}
			for (int i = 0; i < currentParticleColors.Length; i++)
			{
				currentParticleColors[i] = Color.Lerp(
					GetParticleColors(particleLerpA)[i],
					GetParticleColors(particleLerpB)[i],
					particleColorLerp
				);
			}

			if (particleColorLerp == 1f)
			{
				particleLerpA = particleLerpB;
				particleColorLerp = 0f;
			}
		}
		else
		{
			level.NextColorGrade("none", 1f);
		}

		for (int j = 0; j < particles.Length; j++)
		{
			if (particles[j].Percent >= 1f)
			{
				Reset(j, 0f);
			}

			particles[j].Percent += Engine.DeltaTime / particles[j].Duration;
			particles[j].Position += particles[j].Direction * particles[j].Speed * PordSelect(1f, 0.25f, -0.75f) * Engine.DeltaTime;
			particles[j].Direction.Rotate(particles[j].Spin * Engine.DeltaTime);
			if (coremode == AmbrSession.CoreModes.Hot)
			{
				particles[j].Position.Y -= 10f * Engine.DeltaTime;
			}
		}

		stylegroundFade = Calc.Approach(stylegroundFade, isVisible ? 1f : 0f, Engine.DeltaTime);
		heatEffectsFade = Calc.Approach(heatEffectsFade, (isVisible && coremode == AmbrSession.CoreModes.Hot) ? 1f : 0f, Engine.DeltaTime*2f);

		mist1.Color = Color.Lerp(
			GetMistColors(particleLerpA)[0],
			GetMistColors(particleLerpB)[0],
			particleColorLerp
		);
		mist2.Color = Color.Lerp(
			GetMistColors(particleLerpA)[1],
			GetMistColors(particleLerpB)[1],
			particleColorLerp
		);
		mist1.Color *= stylegroundFade * 0.7f;
		mist2.Color *= stylegroundFade * 0.7f;

		mist1.Speed = new Vector2(4f, -20f) * heatEffectsFade;
		mist2.Speed = new Vector2(4f, -40f) * heatEffectsFade;
		mist1.Update(scene);
		mist2.Update(scene);

		if (heatEffectsFade > 0f)
		{
			Distort.WaterSineDirection = -1f;
			Distort.WaterAlpha = heatEffectsFade * 0.5f;
		}
		else
		{
			Distort.WaterAlpha = 1f;
		}
		wasVisibleLastFrame = isVisible;
	}
}