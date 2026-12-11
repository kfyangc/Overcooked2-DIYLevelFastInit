using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using DIYLevelFastInit;
using Team17.Online;
using Team17.Online.Multiplayer;
using Team17.Online.Multiplayer.Connection;
using Team17.Online.Multiplayer.Messaging;

public enum GameState { LoadKitchen = 5, LoadedKitchen = 6, LoadedCampaignMapSave = 33, Other = 40 }
public class LevelLoadByNameMessage : Serialisable
{
    public GameState m_StartLoadGameState, m_HideLoadingScreenGameState;
    public string m_Scene;
    public bool UseLoadingScreen;
    public void Initialise(GameState start, GameState stop, string scene, bool screen)
    { m_StartLoadGameState = start; m_HideLoadingScreenGameState = stop; m_Scene = scene; UseLoadingScreen = screen; }
}
internal class Mailbox
{
    public static Mailbox Client;
    private Client m_Peer;
    internal int Deliveries;
    internal Action OnDelivered;
    internal Action OnLoadingScene;
    internal Mailbox(Client peer) { m_Peer = peer; }
    internal void Receive(MessageType type, Serialisable payload)
    { OnMessageReceived(null, type, payload, 12345, true); }
    private void OnMessageReceived(IOnlineMultiplayerSessionUserId sessionUserId, MessageType type,
        Serialisable message, uint sequence, bool bReliable)
    {
        bool run = (bool)Boundary.Gate("ReceivePrefix", this, sessionUserId, type, message, sequence, bReliable);
        if (!run) return;
        Deliveries++;
        if (type == MessageType.LevelLoadByName)
        {
            if (OnLoadingScene != null) OnLoadingScene();
            ClientMessenger.GameState(((LevelLoadByNameMessage)message).m_StartLoadGameState);
        }
        if (OnDelivered != null) OnDelivered();
    }
}
internal static class ClientMessenger
{
    internal static readonly List<GameState> Sent = new List<GameState>();
    public static void GameState(GameState state)
    {
        if ((bool)Boundary.Gate("GameStatePrefix", state)) Sent.Add(state);
    }
}
public static class NetworkUtils { }
public static class ClientUserSystem { public static string s_LocalMachineId = "Two"; }
public class MultiplayerController
{
    public bool Paused;
    public static bool IsSynchronisationActive() { return false; }
    public void StopSynchronisation() { }
    public void SetLatencyMeasurePaused(bool paused)
    {
        Paused = paused;
        if (Mailbox.Client != null) Boundary.CurrentClient().Connection.Paused = paused;
    }
}
public static class GameUtils
{
    internal static MultiplayerController Controller = new MultiplayerController();
    public static T RequestManager<T>() where T : class { return Controller as T; }
}
public static class DisconnectionHandler
{
    public static void HandleSessionConnectionLost() { }
    public static void HandleLocalDisconnection() { }
    public static void HandleKickMessage() { }
    public static void OnlineMultiplayerConnectionModeErrorCallback() { }
}
namespace HarmonyLib
{
    public sealed class Harmony { public void Patch(MethodInfo original, HarmonyMethod prefix) { } }
    public sealed class HarmonyMethod { public HarmonyMethod(Type type, string name) { } }
    public static class AccessTools
    {
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        public static FieldInfo Field(Type type, string name) { return type.GetField(name, Flags); }
        public static MethodInfo Method(Type type, string name) { return type.GetMethod(name, Flags); }
        public static MethodInfo Method(Type type, string name, Type[] parameters)
        { return type.GetMethod(name, Flags, null, parameters, null); }
    }
}
namespace Team17.Online { public interface IOnlineMultiplayerSessionUserId { } }
namespace Team17.Online.Multiplayer.Messaging
{
    public interface Serialisable { }
    public enum MessageType { LevelLoadByName, LevelLoadByIndex, Other }
}
namespace Team17.Online.Multiplayer.Connection
{
    public class NetworkConnection
    {
        public bool Paused;
        public bool GetLatencyTestPaused() { return Paused; }
    }
}
namespace Team17.Online.Multiplayer
{
    public class Client
    {
        private NetworkConnection m_ServerConnection = new NetworkConnection();
        public NetworkConnection Connection { get { return m_ServerConnection; } set { m_ServerConnection = value; } }
        public void Reset() { Boundary.Gate("DisconnectPrefix", this, typeof(Client).GetMethod("Reset")); m_ServerConnection = null; }
        public void HandleConnectionLost() { }
        public void HandleLocalLoopbackConnectionLost() { }
        public void HandleDisconnectMessage() { }
    }
}
namespace OC2DIYLevel { public static class DIYLevelAssetBundleManager { public static bool IsInitialized = true; } }
namespace OC2DIYLevel.Extension
{
    public static class ConnectionStatusPublicizer
    {
        public static bool Host, Session = true;
        public static bool IsHost() { return Host; }
        public static bool IsInSession() { return Session; }
    }
}
namespace DIYLevelFastInit
{
    internal sealed class Box<T> { internal T Value; }
    internal sealed class TestLog
    {
        public void LogInfo(string value) { }
        public void LogDebug(string value) { }
        public void LogWarning(string value) { }
    }
    internal sealed class FastInitPlugin
    {
        internal static FastInitPlugin Instance = new FastInitPlugin();
        internal static readonly TestLog Log = new TestLog();
        internal static bool InfoFilesPreparing, Loading;
        internal Coroutine Work;
        internal void StartCoroutine(IEnumerator work) { Work = new Coroutine(work); }
    }
    internal static class FastInitHost { internal static IEnumerator Guard(IEnumerator work, string name) { return work; } }
    internal static class OnDemandResources
    {
        internal sealed class SaveSelectionView { internal bool Released; }
        internal static SaveSelectionView CurrentView;
        internal static int ViewReleases;
        internal static bool FinishDone = true, FinishWaiting, FinishCreateView;
        internal static SaveSelectionView CaptureSaveSelectionView() { return CurrentView; }
        internal static void EndSaveSelectionView(SaveSelectionView expected, bool restore)
        {
            if (expected == null || !ReferenceEquals(expected, CurrentView)) return;
            expected.Released = true;
            CurrentView = null;
            ViewReleases++;
        }
        internal static string PendingScene;
        internal static bool NativeDone, NativeWaiting, Pins;
        internal static bool CatalogReady = true;
        internal static readonly HashSet<string> InstalledScenes = new HashSet<string>();
        internal static int InstalledLookups, NativeStarts, Begins;
        internal static int ServerCancels, SaveResets;
        internal static bool HasDiySaveSelection = false;
        internal static bool IsClientTransition
        { get { return PendingScene != null && !OC2DIYLevel.Extension.ConnectionStatusPublicizer.Host && OC2DIYLevel.Extension.ConnectionStatusPublicizer.Session; } }
        internal static bool TryFindScenePath(string scene, out string path) { path = scene; return CatalogReady && scene.StartsWith("s_"); }
        internal static bool TryFindInstalledScenePath(string scene, out string path)
        {
            InstalledLookups++; path = scene;
            return !string.IsNullOrEmpty(scene) && scene.IndexOfAny(new[] { '/', '\\', ':' }) < 0 && InstalledScenes.Contains(scene);
        }
        internal static void BeginClientPreparation(string scene) { Begins++; PendingScene = scene; }
        internal static void EndClientPreparation(bool handedOff) { if (!handedOff) PendingScene = null; }
        internal static void ResetSaveSelection() { SaveResets++; }
        internal static void CancelServerPreparation(string reason) { ServerCancels++; }
        internal static IEnumerator FinishSaveSelection(Func<bool> current, string context, Action<SaveSelectionView> capture = null)
        {
            if (FinishCreateView && CurrentView == null) CurrentView = new SaveSelectionView();
            if (capture != null) capture(CurrentView);
            FinishWaiting = true;
            try { while (!FinishDone) yield return null; }
            finally { FinishWaiting = false; }
        }
        internal static IEnumerator PrepareClientLevel(string path, string scene, Func<bool> current, Box<bool> ready)
        {
            NativeStarts++;
            Pins = true;
            NativeWaiting = true;
            try
            {
                while (!NativeDone) yield return null;
                ready.Value = current();
            }
            finally { Pins = false; NativeWaiting = false; }
        }
    }
}
internal sealed class Coroutine
{
    private readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
    internal Coroutine(IEnumerator work) { stack.Push(work); }
    internal bool Tick()
    {
        while (stack.Count != 0)
        {
            IEnumerator work = stack.Peek();
            if (!work.MoveNext()) { stack.Pop(); IDisposable done = work as IDisposable; if (done != null) done.Dispose(); continue; }
            IEnumerator nested = work.Current as IEnumerator;
            if (nested != null) stack.Push(nested);
            else return true;
        }
        return false;
    }
}
internal static class Boundary
{
    internal static object Gate(string name, params object[] args)
    {
        MethodInfo method = typeof(ClientLoadGate).GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (method == null) throw new Exception("Missing gate method: " + name);
        return method.Invoke(null, args);
    }
    internal static Client CurrentClient()
    { return (Client)typeof(Mailbox).GetField("m_Peer", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Mailbox.Client); }
}
