using MonoMod.Cil;
using System;

namespace Celeste.Mod.AmbrosiaHelper.Misc;

public class HookException : Exception
{
    public HookException(string message) : base(message) {}
    public HookException(ILContext il) : base("AmbrosiaHelper failed to hook " + il.Method.FullName) {}
}