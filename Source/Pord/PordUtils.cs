global using static Celeste.Mod.AmbrosiaHelper.Pord.PordUtils;

using Microsoft.Xna.Framework;
using Monocle;

namespace Celeste.Mod.AmbrosiaHelper.Pord;

internal static class PordUtils
{
    internal const int PORD = 0x64726F50;
    internal const Session.CoreModes COREMODE_PORD = (Session.CoreModes)PORD;

    /// <summary>
    /// To be used any time you would otherwise reference RisingLava.Hot or RisingLava.Cold.
    /// </summary>
    internal static Color[] PordColors = new Color[3]
    {
        Calc.HexToColor("#3dff47"),
        Calc.HexToColor("#63d636"),
        Calc.HexToColor("#2e9100")
    };

    /// <summary>
    /// Selects between either <c>hot</c>, <c>cold</c>, or <c>pord</c> depending on the state of the current core mode.
    /// </summary>
    internal static T PordSelect<T>(T hot, T cold, T pord) => PordSelect<T>(AmbrModule.Session.CoreMode, hot, cold, pord);

    /// <summary>
    /// Selects betweem either <c>hot</c>, <c>cold</c>, or <c>pord</c> depending on the state of <c>mode</c>.
    /// </summary>
    internal static T PordSelect<T>(AmbrSession.CoreModes mode, T hot, T cold, T pord) => mode switch
    {
        AmbrSession.CoreModes.Hot  => hot,
        AmbrSession.CoreModes.Cold => cold,
        AmbrSession.CoreModes.Pord => pord,
        _ => default
    };
}