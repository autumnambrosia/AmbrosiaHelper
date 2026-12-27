using MonoMod.ModInterop;

namespace Celeste.Mod.AmbrosiaHelper;

public static class Exports
{
    /// <summary>
    /// Some functions to hopefully make it easier for custom entities in other mods to support pord core mode.
    /// </summary>
    [ModExportName("AmbrosiaHelper.Pord")]
    public static class PordExports
    {
        /// <summary>
        /// Returns the value used for Pord in the AmbrSession.CoreModes enum.
        /// (This integer is also a representation of the string "Pord".)
        /// </summary>
        public static int Pord => 0x64726F50;

        /// <summary>
        /// Returns the current core mode as an integer (since I don't think I can export enums).
        /// None is 0; Hot is 1; Cold is 2; Pord is 1685221200 or 0x64726F50.
        /// <seealso cref="Pord"/>
        /// </summary>
        public static int GetCoreModeAsInt() => (int)AmbrModule.Session.CoreMode;

        /// <summary>
        /// Returns whether the current core mode is Pord.
        /// </summary>
        public static bool IsCoreModePord() => AmbrModule.Session.CoreMode == AmbrSession.CoreModes.Pord;
    }
}