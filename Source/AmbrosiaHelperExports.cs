using MonoMod.ModInterop;

namespace Celeste.Mod.AmbrosiaHelper;

public static class Exports
{
    [ModExportName("AmbrosiaHelper.Pord")]
    public static class PordExports
    {
        /// <summary>
        /// This returns the value used for Pord in the Session.CoreModes enum.
        /// (This integer is also a representation of the string "Pord".)
        /// </summary>
        public static int Pord => 0x64726F50;

        /*
        /// <summary>
        /// This returns whether Pord mechanics have been enabled in the current map.
        /// </summary>
        public static bool IsPordEnabled(Level level)
        {
            AreaData areadata = AreaData.Get(level.Session.Area);
            AmbrosiaMetadata md = AmbrosiaMetadata.TryGetMetadata(areadata);
            return md?.PordEnabled ?? false;
        }
        */
    }
}