using System.Linq;
using Celeste.Mod.Entities;
using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Monocle;

namespace Celeste.Mod.AmbrosiaHelper.Entities;

[CustomEntity("AmbrosiaHelper/BoostHoney")]
[Tracked]
public class BoostHoney : Entity
{
    public enum Directions
    {
        Up = 0,
    	Left = -1,
    	Right = 1,
        Down = 3
    }

    private          Directions boostDir;       // The direction that the arrows are currently pointing. Determined mostly based off of core mode.
    private readonly Directions orientationDir; // The direction that the honey is oriented. (Honey on floors is Up, on walls is Left/Right, etc.)
    private readonly Directions fallbackDir;    // The direction put into the Direction field on the entity.

    private readonly bool useCoreMode;

    private Vector2 speedVector;
    private LavaRect lavarect; // Component!

    public float graceTimer;
    private readonly float maxGraceTimer;
    private readonly bool resetGraceTimerOnJump;

    private Color arrowSpriteColor;

    private bool IsVertical() => IsVertical(orientationDir);
    private bool IsVertical(Directions x) => x switch
    {
        Directions.Up   => true,
        Directions.Down => true,
        _ => false
    };

    public BoostHoney(EntityData data, Vector2 offset) : base(data.Position + offset)
    {
        fallbackDir = data.Enum<Directions>("fallbackDir");
        orientationDir = data.Enum<Directions>("placementDir");

        useCoreMode = data.Bool("useCoreMode");
        maxGraceTimer = float.Abs(data.Float("graceTimer", 0.08f));
        resetGraceTimerOnJump = data.Float("graceTimer", 0.08f) < 0f;

        Depth = Depths.Below;
        Collider = orientationDir switch {
            Directions.Up    => new Hitbox(data.Width, 4f, 0f, -4f),
            Directions.Down  => new Hitbox(data.Width, 4f, 0f, 0f),
            Directions.Left  => new Hitbox(4f, data.Height, -4f),
            Directions.Right => new Hitbox(4f, data.Height),
            _                => new Hitbox(data.Width, data.Height)
        };

        if (useCoreMode) Add(new CoreModeListener(OnCoreChange));
        
        Add(new StaticMover {
            OnShake         = StaticMover_OnShake,
            SolidChecker    = StaticMover_IsRiding,
            JumpThruChecker = StaticMover_IsRiding,
            OnEnable  = () => Active = Visible = Collidable = true,
            OnDisable = () => Active = Visible = Collidable = false
        });

        Add(lavarect = new LavaRect(Collider.Width, Collider.Height, 4));
        lavarect.Position = Collider.Position; // Make it go in the right spot since we're changing stuff based off direction

        // gonna be honest i just put like random numbers into this one
        lavarect.SmallWaveAmplitude = 0.5f;
        lavarect.BigWaveAmplitude = 0.75f;
        lavarect.CurveAmplitude = 0f;

        // generating the arrow tiles
        // math time
        int length = (int)(IsVertical() ? Width : Height);
        Vector2 offsetUnit = IsVertical() ? Vector2.UnitX : Vector2.UnitY;
        int startPos = length%8 / 2;
        
        for (int i = 0; i < length; i += 8) {
            Image tile = new Image(GFX.Game[$"objects/AmbrosiaHelper/boosthoney/{(int)boostDir}"]);
            tile.Position = Collider.Position + (offsetUnit * (i + startPos)) + DetermineTileJustification(boostDir);

            if (data.Bool("flipVertically", false) && IsVertical()) tile.Effects = SpriteEffects.FlipVertically;
            Add(tile);
        }
    }

	public override void Added(Scene scene) {
		base.Added(scene);

        // I had the code copied twice here and there but i could literally just call the method here
        Session.CoreModes mode = useCoreMode ? SceneAs<Level>().CoreMode : Session.CoreModes.None;
        OnCoreChange(mode);
    }

    public override void Update()
    {
        base.Update();

        if (graceTimer >= 0f) graceTimer -= Engine.DeltaTime;
        if (CollideCheck<Player>()) graceTimer = maxGraceTimer;

        UpdateArrowSpriteColor();
    }

    // TODO i wanted to make the arrow sprites get brighter when the grace timer is active and it does do that
    // but it's hard to notice at times and idk. maybe think about making it affect the lavarect instead
    private void UpdateArrowSpriteColor()
    {
        Color color = graceTimer>=0f ? Color.White : arrowSpriteColor;

        foreach (Component comp in Components)
        {
            if (comp is Image spr)
            {
                if (spr.Color == color) return;
                spr.Color = color;
            }
        }
    }

    private Directions DetermineBoostDirection(Session.CoreModes mode) {
        if (mode == Session.CoreModes.None || !useCoreMode) return fallbackDir;
        if (mode == Session.CoreModes.Hot) return Directions.Up;
        if (mode == (Session.CoreModes)0x64726F50) return Directions.Down;
        // past this point core mode is cold
        if (!IsVertical()) return orientationDir;
        if (fallbackDir != Directions.Up) return fallbackDir;
        return Directions.Right;
    }

    // See if you need to balance these values to make gp better
    private Vector2 DetermineSpeedVector() => boostDir switch {
        Directions.Up    => new Vector2(  0f, -170f),
        Directions.Left  => new Vector2(-85f,    0f),
        Directions.Right => new Vector2( 85f,    0f),
        Directions.Down  => new Vector2(  0f,  200f),
        _ => Vector2.Zero
    };

    private Vector2 DetermineTileJustification(Directions arrowDir) => orientationDir switch {
        Directions.Up    when IsVertical(arrowDir)       =>     Vector2.Zero,
        _                when IsVertical(orientationDir) => new Vector2( 1, -3),
        Directions.Left  when IsVertical(arrowDir)       => new Vector2(-2,  2),
        Directions.Right when IsVertical(arrowDir)       => new Vector2( 0,  2),
        _ => Vector2.Zero
    };

    // uhh i made this its own function because i was gonna use it multiple times but then i removed the other time so now its just here ig.
    private static Color[] GetLavaRectColors(Session.CoreModes mode) => mode switch {
        Session.CoreModes.Hot  => RisingLava.Hot,
        Session.CoreModes.Cold => [
            Calc.HexToColor("#20d7f0"), // copied from RisingLava.Cold but changed color 0 to stand out less
            Calc.HexToColor("#4ca2eb"),
            Calc.HexToColor("#0151d0")
        ],
        (Session.CoreModes)0x64726F50 => [
            Calc.HexToColor("#3dff47"),
            Calc.HexToColor("#63d636"),
            Calc.HexToColor("#2e9100")
        ],
        _ => [
            Calc.HexToColor("#fcff33"),
            Calc.HexToColor("#f2d729"),
            Calc.HexToColor("#d19900")
        ]
    };

    #region Components

    private void OnCoreChange(Session.CoreModes mode) {
        Color[] colors = GetLavaRectColors(mode);
        
        lavarect.SurfaceColor = colors[1];
        lavarect.EdgeColor    = colors[1];
        lavarect.CenterColor  = colors[2];

        arrowSpriteColor = colors[0];

        Directions newdir = DetermineBoostDirection(mode);
        foreach (Component component in Components) {
            if (component is Image tile) {
                tile.Texture = GFX.Game[$"objects/AmbrosiaHelper/boosthoney/{(int)newdir}"];

                // This SUCKS
                tile.Position -= DetermineTileJustification(boostDir);
                tile.Position += DetermineTileJustification(newdir);
            }
        }

        boostDir = newdir;
        speedVector = DetermineSpeedVector();
    }

    private void StaticMover_OnShake(Vector2 shake) {
        // TODO this felt like kind of janky so see if you can maybe fix it but it's fine if you dont because it's like fine anyway
        // lavarect.Position = Collider.Position + shake;
        lavarect.Position = Collider.Position;
    }

    private bool StaticMover_IsRiding(Solid solid) => orientationDir switch {
        Directions.Up    => CollideCheckOutside(solid, Position + Vector2.UnitY),
        Directions.Down  => CollideCheckOutside(solid, Position - Vector2.UnitY),
        Directions.Left  => CollideCheckOutside(solid, Position + Vector2.UnitX),
        Directions.Right => CollideCheckOutside(solid, Position - Vector2.UnitX),
        _ => false
    };

    private bool StaticMover_IsRiding(JumpThru jumpThru) {
        if (orientationDir != Directions.Up) return false;
        return CollideCheck(jumpThru, Position + Vector2.UnitY);
    }

    #endregion

    #region Hooks

    [OnLoad]
    internal static void Load() {
        On.Celeste.Player.Jump += Honey_Jump;
        On.Celeste.Player.WallJump += Honey_WallJump;
        //On.Celeste.Player.ClimbJump += Honey_ClimbJump;
        On.Celeste.Player.SuperJump += Honey_SuperJump;
        On.Celeste.Player.SuperWallJump += Honey_SuperWallJump;

        // Literally just for extra audio effects
        // 
        On.Celeste.Player.ClimbBegin += Honey_ClimbBegin;
        //IL.Celeste.Player.OnCollideV += Honey_OnCollideV;
    }

    [OnUnload]
    internal static void Unload() {
        On.Celeste.Player.Jump -= Honey_Jump;
        On.Celeste.Player.WallJump -= Honey_WallJump;
        //On.Celeste.Player.ClimbJump -= Honey_ClimbJump;
        On.Celeste.Player.SuperJump -= Honey_SuperJump;
        On.Celeste.Player.SuperWallJump -= Honey_SuperWallJump;

        On.Celeste.Player.ClimbBegin -= Honey_ClimbBegin;
        //IL.Celeste.Player.OnCollideV -= Honey_OnCollideV;
    }

    internal static void FuckassHookThing(Player player)
    {
        foreach (BoostHoney bh in player.Scene.Tracker.GetEntities<BoostHoney>().Cast<BoostHoney>()) {
            if (bh.graceTimer >= 0f)
            {
                player.Speed += bh.speedVector;
                if (bh.speedVector.Y > 0f) player.varJumpTimer = 0f; // (Reset jump timer if you're moving downwards so the boost works better)

                Audio.Play("event:/AmbrosiaHelper/honey_jump", bh.Center);
                Audio.Play("event:/char/madeline/jump_super", player.Center);
                player.launched = true;

                if (bh.resetGraceTimerOnJump) bh.graceTimer = 0f;
            }
        }
    }

    // Dude like literally every hook is the same there's gotta be a better way to do this
    internal static void Honey_Jump(On.Celeste.Player.orig_Jump orig, Player self, bool particles, bool playSfx) {
        orig(self, particles, playSfx);
        FuckassHookThing(self);
    }

    internal static void Honey_WallJump(On.Celeste.Player.orig_WallJump orig, Player self, int dir) {
        orig(self, dir);
        FuckassHookThing(self);
    }

    internal static void Honey_SuperJump(On.Celeste.Player.orig_SuperJump orig, Player self) {
        orig(self);
        FuckassHookThing(self);
    }

    internal static void Honey_SuperWallJump(On.Celeste.Player.orig_SuperWallJump orig, Player self, int dir) {
        orig(self, dir);
        FuckassHookThing(self);
    }

    internal static void FuckassHookThing2(Player self) {
        foreach (BoostHoney bh in self.Scene.Tracker.GetEntities<BoostHoney>().Cast<BoostHoney>()) {
            if (bh.graceTimer > 0f) {
                Audio.Play("event:/AmbrosiaHelper/honey_enter", bh.Center);
            }
        }
    }

    internal static void Honey_ClimbBegin(On.Celeste.Player.orig_ClimbBegin orig, Player self) {
        orig(self);
        FuckassHookThing2(self);
    }

    // half-written il hook i gave up on because it was going to be for
    // literally a single sound effect and i decided it wasn't worth it
    /*
    internal static void Honey_OnCollideV(ILContext il) {
        ILCursor cursor = new ILCursor(il);

        if (!cursor.TryGotoNextBestFit(MoveType.After, 
            instr => instr.MatchConvR4(),
            instr => instr.MatchCallvirt<Player>("Play")
        )) {
            return;
        }

        cursor.EmitDelegate(FuckassHookThing3);
        cursor.EmitBrfalse();
        cursor.EmitCallvirt();
    }

    internal static bool FuckassHookThing3() {
        Player player = Scene.Tracker.GetEntity<Player>();
        if (CollideCheck<Player>()) {
            return true;
        }
        return false;
    }
    */

    #endregion
}