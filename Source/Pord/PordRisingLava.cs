using Celeste.Mod.Entities;
using Microsoft.Xna.Framework;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

[CustomEntity("AmbrosiaHelper/Pord/RisingLava")]
public class PordRisingLava : RisingLava
{
    private AmbrSession.CoreModes currentMode;

    public PordRisingLava(EntityData data, Vector2 offset) : this(data.Bool("intro", false)) {}
    public PordRisingLava(bool intro) : base(intro)
    {
        Add(new PordLerpComponent(approachSpeed: 4f));
    }
}