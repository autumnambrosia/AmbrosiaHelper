namespace Celeste.Mod.AmbrosiaHelper;

public class AmbrSettings : EverestModuleSettings {
    [SettingSubText("AmbrosiaHelper_IndicateAllCoreBlocks_desc")]
    public bool IndicateAllCoreBlocks { get; set; } = false;
    
    /*
    [SettingSubText("AmbrosiaHelper_IndicateAllMoveBlocks_desc")]
    public bool IndicateAllMoveBlocks { get; set; } = false;
    */

    [SettingSubText("AmbrosiaHelper_ReplacePordEntities_desc")]
    public bool ReplacePordEntities { get; set; } = false;
}