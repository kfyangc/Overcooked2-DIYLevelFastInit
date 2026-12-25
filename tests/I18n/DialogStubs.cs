using System;
using System.Collections.Generic;
using LevelEditorStub;

namespace BepInEx
{
    internal static class Paths { public static string PluginPath => AppContext.BaseDirectory; }
    internal class PluginInfo { public readonly PluginInfo Metadata; public string Version => "test"; public PluginInfo() { Metadata = this; } }
}
namespace BepInEx.Bootstrap
{
    internal static class Chainloader
    {
        public static Dictionary<string, PluginInfo> PluginInfos = new() { { "dev.gua.overcooked.diylevel", new PluginInfo() } };
    }
}
namespace BepInEx.Logging
{
    [Flags] public enum LogLevel { Error = 1, Fatal = 2 }
    public interface ILogListener { }
    public class LogEventArgs { public object Data => null; public LogLevel Level => LogLevel.Error; public LogEventArgs Source => this; public string SourceName => ""; }
}
namespace LevelEditorStub
{
    internal class LevelInfoSO { public string sceneName, levelName, levelNameZH; }
    internal class LevelSetInfoSO { public string levelSetName, levelSetNameZH, version; public LevelInfoSO[] levelInfos; }
}
namespace OC2DIYLevel
{
    internal static class PseudoPrefabManager { public static bool isInCustomLevel { get; set; } }
    internal static class DIYLevelAssetBundleManager { public static List<KeyValuePair<string, LevelSetInfoSO>> levelSetInfos = new(); }
}
namespace OC2DIYLevel.Extension
{
    internal static class ConnectionStatusPublicizer
    {
        internal static bool Online, Host;
        public static bool IsInSession() => Online;
        public static bool IsHost() => Host;
    }
}
namespace Team17.Online
{
    internal static class ClientUserSystem { public static List<int> m_Users = new() { 1, 2 }; }
}
namespace UnityEngine
{
    internal static class GameObject { public static object Find(string name) => typeof(GameObject); }
    internal static class Time { internal static float unscaledTime = 1; }
    internal static class GUIUtility
    {
        internal static int Writes;
        internal static bool Deny, Ignore;
        internal static string Buffer = "original";
        internal static string systemCopyBuffer
        {
            get => Buffer;
            set
            {
                Writes++;
                if (Deny) throw new InvalidOperationException();
                if (!Ignore) Buffer = value;
            }
        }
    }
}

internal class T17DialogBox
{
    internal delegate void DialogEvent();
    internal delegate void DialogEventInfo(T17DialogBox dialog);
    internal enum Symbols { Error, Warning }
    internal bool IsActive, Queued;
    internal object m_DeclineButton = new object();
    internal bool activeInHierarchy => IsActive;
    internal T17DialogBox gameObject => this;
    internal string Message, Confirm, Decline;
    internal DialogEvent OnCancel, OnConfirm, OnDecline;
    internal DialogEventInfo OnUpdate;
    internal void Initialize(string title, string message, string confirm, string decline, string cancel, Symbols symbol,
        bool translateTitle, bool translateMessage, bool pause)
    {
        Message = message;
        Confirm = confirm;
        Decline = decline;
        OnConfirm = OnDecline = OnCancel = null;
        OnUpdate = null;
    }
    internal void SetMessage(string message, bool translate) { Message = message; }
    internal void Show() { IsActive = !Queued; }
}
internal static class T17DialogBoxManager
{
    internal static object Instance => typeof(T17DialogBoxManager);
    internal static bool HasAnyOpenDialogs() => Next != null && Next.IsActive;
    internal static T17DialogBox Next;
    internal static T17DialogBox GetDialog(bool solo) => Next;
}

namespace DIYLevelFastInit.ResourceFailures
{
    internal static class FailureDialogLayout { internal static bool IsApplied(T17DialogBox box) => true; internal static void Apply(T17DialogBox box) { } }
    internal class FailureInfo { internal string SceneName { get; set; } }
    internal static class FailureGate { internal static FailureInfo First { get; set; } internal static bool Active => First != null; }
    internal static class BlockerLog
    {
        internal const string SourceTag = "test";
        internal static void Info(params string[] args) { }
        internal static void Warning(params string[] args) { }
        internal static void Error(params string[] args) => throw new Exception(string.Join(" ", args));
    }
}

internal static class LoadingScreenFlow { internal static bool IsLoading { get; set; } }
internal static class DisconnectionHandler { public static Action SessionConnectionLostEvent = null; }

namespace DIYLevelFastInit
{
    internal static class ClientLoadGate { internal static bool Tracing { get; set; } }
    internal static class OnDemandResources
    {
        internal static bool HasDiySaveSelection { get; set; }
        internal static bool IsTransitioning { get; set; }
    }
    internal static class InfoBundleOptimizer
    {
        internal static string[] Recovery;
        internal static string[] TakeRecoveryWarning()
        {
            var result = Recovery;
            Recovery = null;
            return result;
        }
    }
}
