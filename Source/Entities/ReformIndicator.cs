using System;
using System.Collections.Generic;
using Celeste.Mod.Entities;
using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using Microsoft.Xna.Framework;
using Monocle;

namespace Celeste.Mod.AmbrosiaHelper.Entities;

[CustomEntity("AmbrosiaHelper/ReformIndicator")]
public class ReformIndicator : Entity {
    private BounceBlock block;
    private float blockX;
    private float blockY;
    //private MoveBlock? moveblock;

    private List<Image> hotImages = [];
    private List<Image> coldImages = [];

    private bool spawnedByModSetting = false;

    public ReformIndicator(EntityData data, Vector2 offset) : base(data.Position + offset) {
        Depth = Depths.Solids + 10;
        Collider = new Hitbox(16,16,-8,-8);
        Add(new CoreModeListener(ToggleSprite));
    }

    public override void Awake(Scene scene) {
        base.Awake(scene);

        // prevents duplicates w/ already placed indicator + mod setting enabled
        if (!spawnedByModSetting && AmbrModule.Settings.IndicateAllCoreBlocks) RemoveSelf();

        // Apparently this can crash "sometimes"..? I can't replicate it.
        _ = Scene.Tracker.GetEntitiesTrackIfNeeded<BounceBlock>();
        block = CollideFirst<BounceBlock>();
        if (block is null) {RemoveSelf(); return;}

        // maybe do some thing with storing block x/y/w/h in fields
        blockX = block.X;
        blockY = block.Y;
        Position = block.Position;
        Collidable = false;
        //Collider = block.Collider;

        // i have to do this twice and add a coremodelistener to make the outline line up because the sprites for hot and cold mode are different
        foreach (Image i in block.hotImages){
            Rectangle cr = i.Texture.ClipRect;
            Image image = new Image(
                GFX.Game["objects/AmbrosiaHelper/core_outline"].GetSubtexture(cr.X-582, cr.Y-2589, 8, 8) // magic number for the location of the sprite in the atlas
            ){
                Position = i.Position,
                Visible = !block.iceMode
            };
            hotImages.Add(image);
            Add(image);
        }
        foreach (Image i in block.coldImages) {
            Rectangle cr = i.Texture.ClipRect;
            //Logger.Debug("AmbrosiaHelper/ReformIndicator", $"{cr.X},{cr.Y}");
            Image image = new Image(
                GFX.Game["objects/AmbrosiaHelper/core_outline"].GetSubtexture(cr.X-821, cr.Y-2138, 8, 8)
            ){
                Position = i.Position,
                Visible = block.iceMode
            };
            coldImages.Add(image);
            Add(image);
        }
    }

    private void ToggleSprite(Session.CoreModes mode) {
        foreach (Image hotImage in hotImages) {
			hotImage.Visible = mode != Session.CoreModes.Cold;
		}
		foreach (Image coldImage in coldImages) {
			coldImage.Visible = mode == Session.CoreModes.Cold;
		}
    }

    public override void Render() {
        base.Render();
        if (block is null) return;

        float progress = Calc.ClampedMap(
            val:    block.respawnTimer,
            min:    0f, 1.6f,
            newMin: 1f, 0f
        );
        
        float drawX = blockX + block.Width/8 + 1;
        float drawY = blockY + (block.Height-6) / 2;
        float drawWidth = (block.Width*3f/4f) - 2; // block.Width - (block.Width/4 + 2)

        Draw.HollowRect(
            x:      drawX,
            y:      drawY,
            width:  drawWidth,
            height: 6,
            color:  Color.White
        );
        Draw.Rect(
            x:      drawX,
            y:      drawY,
            width:  drawWidth * progress,
            height: 6,
            color:  Color.White
        );
    }

    // stuff for the indicate all core blocks modsetting
    // TODO maybe move this sort of stuff to a different class? i lowkey forgot why i wanted to do this. maybe it was the switch gate thing actually

    [OnLoad]   public static void Load()   => Everest.Events.Level.OnLoadEntity += OnLoadEntity;
    [OnUnload] public static void Unload() => Everest.Events.Level.OnLoadEntity -= OnLoadEntity;

    public static bool OnLoadEntity(Level level, LevelData levelData, Vector2 offset, EntityData entityData) {
        //|| entityData.Name == "AmbrosiaHelper/ChillingCoreBlock")
        if (AmbrModule.Settings.IndicateAllCoreBlocks && entityData.Name == "bounceBlock") {
            level.Add(new ReformIndicator(new EntityData() {
                Name = "AmbrosiaHelper/ReformIndicator",
                Position = entityData.Position,
                Values = []
            }, offset){
                spawnedByModSetting = true
            });
        }
        return false;
    }
}