namespace Celeste.Mod.AmbrosiaHelper;

public class AmbrSession : EverestModuleSession
{
    public enum CoreModes
    {
        None = 0,
        Hot = 1,
        Cold = 2,
        Pord = PORD
    }

    public CoreModes CoreMode { get; set; } = CoreModes.None;
}