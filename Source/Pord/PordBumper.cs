using Celeste.Mod.Entities;
using Microsoft.Xna.Framework;
using Monocle;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

[CustomEntity("AmbrosiaHelper/Pord/Bumper")]
public class PordBumper : Bumper
{
    private Sprite spritePord;

    public PordBumper(EntityData data, Vector2 offset) : this(data.Position + offset, data.FirstNodeNullable()) {}
    public PordBumper(Vector2 position, Vector2? node) : base(position, node)
    {
        
    }

    // TODO like do the rest of the anything
}