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

    /// <summary>
    /// Akin to <see cref="Level.CoreMode"/>. Stores the current core mode of the level.
    /// </summary>
    public CoreModes CoreMode { get; set; } = CoreModes.None;

    /// <summary>
    /// Akin to <see cref="Session.CoreMode"/>. Stores the current core mode in the session; <see cref="CoreMode"/> will be set to this on retry/save+quit.
    /// </summary>
    public CoreModes SessionCoreMode { get; set; } = CoreModes.None;
}