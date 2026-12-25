global using static Celeste.Mod.AmbrosiaHelper.Pord.PordUtils;

using Microsoft.Xna.Framework;
using Monocle;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

internal static class PordUtils
{
    internal const int PORD = 0x64726F50;
    internal const Session.CoreModes COREMODE_PORD = (Session.CoreModes)PORD;

    internal static Color[] PordColors = new Color[3]
    {
        Calc.HexToColor("#3dff47"),
        Calc.HexToColor("#63d636"),
        Calc.HexToColor("#2e9100")
    };
}