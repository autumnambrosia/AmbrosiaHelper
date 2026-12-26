using Monocle;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

/// <summary>
/// Handles some logic for lerping between three or more core modes.
/// </summary>
public class PordLerpComponent : Component
{
    internal AmbrSession.CoreModes lerpPointA;
    internal AmbrSession.CoreModes lerpPointB;
    internal float lerp;

    internal readonly float approachSpeed;

    public PordLerpComponent(float approachSpeed = 1f) : base(true, false)
    {
        this.approachSpeed = approachSpeed;
        lerpPointA = AmbrModule.Session.CoreMode;
        lerpPointB = AmbrModule.Session.CoreMode;
    }

    public override void Update()
    {
        base.Update();
        AmbrSession.CoreModes coremode = AmbrModule.Session.CoreMode;

        if (lerpPointB != coremode) lerpPointB = coremode;
        if (lerpPointA != lerpPointB)
        {
            lerp = Calc.Approach(lerp, 1f, Engine.DeltaTime*approachSpeed);
        }
        if (lerp == 1f)
        {
            lerpPointA = lerpPointB;
            lerp = 0f;
        }
    }
}