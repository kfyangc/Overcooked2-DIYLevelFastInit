using System;
using System.Text;

namespace DIYLevelFastInit
{
    internal static partial class InfoBundleOptimizer
    {
        internal enum Result { Replaced, AlreadyOptimized, Unsupported, Failed, FastLayout }
    }

    /// <summary>ASCII framing keeps file names independent of both processes' console code pages.</summary>
    internal static class ConversionProtocol
    {
        internal const string Hello = "DIYLevelConverter/2/x64";
        internal const string Ready = "READY ";
        internal const string Start = "START";
        internal static string Encode(string text) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(text)); }
        internal static string Decode(string text) { return Encoding.UTF8.GetString(Convert.FromBase64String(text)); }
    }
}
