using System;
using MonoMod.ModInterop;

namespace Celeste.Mod.AmbrosiaHelper;

public class AmbrModule : EverestModule {
    public static AmbrModule Instance { get; private set; }

    public override Type SettingsType => typeof(AmbrSettings);
    public static AmbrSettings Settings => (AmbrSettings) Instance._Settings;

    public override Type SessionType => typeof(AmbrSession);
    public static AmbrSession Session => (AmbrSession) Instance._Session;

    public override Type SaveDataType => typeof(AmbrSaveData);
    public static AmbrSaveData SaveData => (AmbrSaveData) Instance._SaveData;

    public AmbrModule() {
        Instance = this;
#if DEBUG
        Logger.SetLogLevel("AmbrosiaHelper", LogLevel.Debug);
#else
        Logger.SetLogLevel("AmbrosiaHelper", LogLevel.Info);
#endif
    }

    public override void Load()
    {
        LifecycleMethods.OnLoad();
        typeof(Exports.PordExports).ModInterop();
    }

    public override void LoadContent(bool firstLoad)
    {
        LifecycleMethods.OnLoadContent(firstLoad);
    }

    public override void Unload()
    {
        LifecycleMethods.OnUnload();
    }
}