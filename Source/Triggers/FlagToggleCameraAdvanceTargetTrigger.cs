using Celeste.Mod.Entities;
using Microsoft.Xna.Framework;
using Monocle;
using MonoMod;

namespace Celeste.Mod.AmbrosiaHelper.Triggers;

// :/

[CustomEntity("AmbrosiaHelper/FlagToggleAdvanceCameraTargetTrigger")]
[Tracked(true)]
public class FlagToggleCameraAdvanceTargetTrigger : CameraAdvanceTargetTrigger
{
    private readonly string flagX;
    private readonly string flagY;
    private readonly bool invertedX;
    private readonly bool invertedY;

    /*
    private bool prevX;
    private bool prevY;
    */
    
    public FlagToggleCameraAdvanceTargetTrigger(EntityData data, Vector2 offset) : base(data, offset)
    {
        flagX = data.Attr("flagX");
        flagY = data.Attr("flagY");
        invertedX = data.Bool("invertedX");
        invertedY = data.Bool("invertedY");
    }

    /*
    public override void Added(Scene scene)
    {
        base.Added(scene);
        prevX = SceneAs<Level>().Session.GetFlag(flagX) ^ invertedX;
        prevY = SceneAs<Level>().Session.GetFlag(flagY) ^ invertedY;
    }
    */

    public override void OnStay(Player player)
    {
        //no base.OnStay()
        bool x = SceneAs<Level>().Session.GetFlag(flagX) ^ invertedX;
        bool y = SceneAs<Level>().Session.GetFlag(flagY) ^ invertedY;
        if (x||y) player.CameraAnchor = Target;

        if (x)
        {
            player.CameraAnchorLerp.X = MathHelper.Clamp(LerpStrength.X * GetPositionLerp(player, PositionModeX), 0f, 1f);
            player.CameraAnchorIgnoreY = XOnly;
        }
        else if (!InsideOtherCameraTrigger())
        {
            player.CameraAnchorLerp.X = 0f;
            player.CameraAnchorIgnoreY = false;
        }

        if (y)
        {
            player.CameraAnchorLerp.Y = MathHelper.Clamp(LerpStrength.Y * GetPositionLerp(player, PositionModeY), 0f, 1f);
            player.CameraAnchorIgnoreX = YOnly;
        }
        else if (!InsideOtherCameraTrigger())
        {
            player.CameraAnchorLerp.Y = 0f;
            player.CameraAnchorIgnoreX = false;
        }
    }

    [MonoModLinkTo("Celeste.Trigger", "System.Void OnLeave(Celeste.Player)")]
    public extern void Trigger_OnLeave(Player player);

    public override void OnLeave(Player player)
	{
		Trigger_OnLeave(player);
		if (!InsideOtherCameraTrigger())
		{
			player.CameraAnchorLerp = Vector2.Zero;
		}
	}

    private bool InsideOtherCameraTrigger()
    {
        foreach (CameraTargetTrigger target in Scene.Tracker.GetEntities<CameraTargetTrigger>())
		{
			if (target.PlayerIsInside) return true;
		}
        foreach (CameraAdvanceTargetTrigger advtarget in Scene.Tracker.GetEntities<CameraAdvanceTargetTrigger>())
		{
			if (advtarget.PlayerIsInside) return true;
		}
        foreach (FlagToggleCameraAdvanceTargetTrigger exptarget in Scene.Tracker.GetEntities<FlagToggleCameraAdvanceTargetTrigger>())
		{
            if (exptarget == this) continue;
			if (exptarget.PlayerIsInside) return true;
		}
        return false;
    }

    /*
    public override void Added(Scene scene) 
    {
        base.Added(scene);
        FlagOnThatThang();
    }

    public override void Update()
    {
        base.Update();
        FlagOnThatThang();
    }

    public void FlagOnThatThang()
    {
        Collidable = SceneAs<Level>().Session.GetFlag(flag) ^ inverted;
    }
    */
}