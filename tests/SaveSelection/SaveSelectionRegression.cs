using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using DIYLevelFastInit;

namespace UnityEngine
{
    public class Object
    {
        public static readonly List<Object> Live = new List<Object>();
        public static T[] FindObjectsOfType<T>() where T : Object
        {
            List<T> result = new List<T>();
            foreach (Object item in Live) if (item is T) result.Add((T)item);
            return result.ToArray();
        }
        public int GetInstanceID() { return GetHashCode(); }
    }
    public sealed class GameObject { public bool activeSelf = true; public bool activeInHierarchy { get { return activeSelf; } } }
    public static class Time { public static int frameCount = 10; }
}
public sealed class Suppressor
{
    private object owner;
    public Suppressor(object value) { owner = value; }
    public void Release() { owner = null; }
    public bool Released { get { return owner == null; } }
}
public sealed class T17EventSystem : UnityEngine.Object
{
    public readonly List<Suppressor> Tokens = new List<Suppressor>();
    public bool ThrowOnDisable;
    public T17EventSystem() { Live.Add(this); }
    public Suppressor Disable(UnityEngine.Object owner) { if (ThrowOnDisable) throw new Exception("injected disable failure"); Suppressor token = new Suppressor(owner); Tokens.Add(token); return token; }
    public void ReleaseSuppressor(Suppressor token) { token.Release(); Tokens.RemoveAll(x => x.Released); }
    public bool IsDisabled() { return Tokens.Exists(x => !x.Released); }
}
public sealed class SelectSaveDialog : UnityEngine.Object
{
    public int DLC = 15;
    public readonly UnityEngine.GameObject gameObject = new UnityEngine.GameObject();
    public T17EventSystem CachedEventSystem;
    public bool Busy, PendingForceClose, RestoreObserved;
    public int HideAttempts, HideCalls, CleanupCalls, ForceCloseCalls, Updates;
    public Action Hidden;
    public bool CanHide() { return !Busy; }
    public bool Hide(bool restoreInvokerState = true)
    {
        HideAttempts++;
        bool state, result = false;
        if (!OnDemandResources.TestHide(this, ref restoreInvokerState, ref result, out state)) return result;
        if (!CanHide()) return false;
        HideCalls++; CleanupCalls++; RestoreObserved = restoreInvokerState; gameObject.activeSelf = false;
        if (Hidden != null) Hidden();
        OnDemandResources.TestHideAfter(this, state, true);
        return true;
    }
    public void ForceClose()
    {
        if (!OnDemandResources.TestForceClose(this)) return;
        ForceCloseCalls++; PendingForceClose = true; Hide();
    }
    public void SaveUpdate() { Updates++; Busy = false; }
}
public sealed class SaveSlotElement { public int DLC = 15; public bool SaveGameReady; }
public sealed class T17FrontendFlow : UnityEngine.Object
{
    public static T17FrontendFlow Instance;
    public GameStateMessage.ClientSavePayload m_ClientSavePayload;
    public bool m_bShouldClientCountdown;
    public SelectSaveDialog m_OnlineClientSaveDialog, m_saveDialog;
    public bool WaitVisible;
    public bool ThrowHideWait;
    public int HideWaitCalls;
    private Suppressor wait;
    public void ShowWaitingForPlayers()
    {
        if (m_saveDialog != null) m_saveDialog.Hide();
        WaitVisible = true;
        if (wait == null) wait = m_saveDialog.CachedEventSystem.Disable(this);
    }
    public void HideWaitingForPlayers() { HideWaitCalls++; if (ThrowHideWait) throw new Exception("injected wait UI failure"); WaitVisible = false; if (wait != null) wait.Release(); wait = null; }
}
public enum GameState { LoadedCampaignMapSave }
public sealed class GameStateMessage : Team17.Online.Multiplayer.Messaging.Serialisable
{
    public GameState m_State;
    public object m_Machine;
    public sealed class ClientSavePayload { public int DLCID; }
}
namespace Team17.Online.Multiplayer.Messaging { public class Serialisable { } }
namespace Team17.Online
{
    public sealed class User { public string Machine, Engagement, GameState; }
    public sealed class Users { public int Count; public User[] _items = new User[0]; }
    public static class ServerUserSystem { public static Users m_Users = new Users(); }
}
namespace OC2DIYLevel.Extension
{
    public static class ConnectionStatusPublicizer
    {
        public static bool Online, Host;
        public static bool IsInSession() { return Online; }
        public static bool IsHost() { return Host; }
    }
}
namespace DIYLevelFastInit
{
    public sealed class TestLog { public void LogInfo(string message) { } }
    public static class FastInitPlugin { public static bool Syncing, InfoFilesPreparing; public static TestLog Log = new TestLog(); }
    internal static class ClientLoadGate
    {
        internal static bool HasCurrentTransition;
        internal static void RepeatSaveReady() { }
        internal static void Cancel(string reason) { HasCurrentTransition = false; }
    }
    internal static partial class OnDemandResources
    {
        private static SaveSelectionView _saveSelectionView;
        private static SelectSaveDialog _visibleSaveDialog;
        private static readonly SaveSelectionState SaveSelection = new SaveSelectionState();
        private static readonly HashSet<SaveSlotElement> SaveReadyCallbacks = new HashSet<SaveSlotElement>();
        private static readonly FieldInfo ClientSavePayload = typeof(T17FrontendFlow).GetField("m_ClientSavePayload");
        private static readonly FieldInfo ClientCountdown = typeof(T17FrontendFlow).GetField("m_bShouldClientCountdown");
        private static readonly FieldInfo OnlineSaveDialog = typeof(T17FrontendFlow).GetField("m_OnlineClientSaveDialog");
        private static readonly FieldInfo LocalSaveDialog = typeof(T17FrontendFlow).GetField("m_saveDialog");
        private static object _catalogBundles;
        private static int _selectionFrame = -1;
        internal static bool IsTransitioning, HasDiySaveSelection;
        private static void CancelServerPreparation(string reason) { }
        public static bool TestHide(SelectSaveDialog dialog, ref bool restore, ref bool result, out bool state) { return SaveDialogHidePrefix(dialog, ref restore, ref result, out state); }
        public static void TestHideAfter(SelectSaveDialog dialog, bool state, bool result) { SaveDialogHidePostfix(dialog, state, result); }
        public static bool TestForceClose(SelectSaveDialog dialog) { return SaveDialogForceClosePrefix(dialog); }

        private static int assertions;
        private static void Assert(bool ok, string message) { assertions++; if (!ok) throw new Exception(message); }
        private static SelectSaveDialog Setup()
        {
            ResetSaveSelection(); SaveReadyCallbacks.Clear(); UnityEngine.Object.Live.Clear();
            IsTransitioning = ClientLoadGate.HasCurrentTransition = false;
            FastInitPlugin.InfoFilesPreparing = false;
            OC2DIYLevel.Extension.ConnectionStatusPublicizer.Online = OC2DIYLevel.Extension.ConnectionStatusPublicizer.Host = false;
            T17FrontendFlow.Instance = new T17FrontendFlow();
            SelectSaveDialog dialog = new SelectSaveDialog { CachedEventSystem = new T17EventSystem() };
            T17FrontendFlow.Instance.m_saveDialog = dialog; _visibleSaveDialog = dialog;
            SaveSelection.ObserveRequest(T17FrontendFlow.Instance, 15);
            return dialog;
        }
        private sealed class Driver : IDisposable
        {
            private readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
            internal Driver(IEnumerator root) { stack.Push(root); }
            internal bool Step()
            {
                while (stack.Count != 0)
                {
                    IEnumerator top = stack.Peek();
                    if (!top.MoveNext()) { ((IDisposable)top).Dispose(); stack.Pop(); continue; }
                    IEnumerator child = top.Current as IEnumerator;
                    if (child != null) { stack.Push(child); continue; }
                    return true;
                }
                return false;
            }
            public void Dispose() { while (stack.Count != 0) ((IDisposable)stack.Pop()).Dispose(); }
        }
        internal static void Run()
        {
            SelectSaveDialog dialog = Setup();
            T17EventSystem second = new T17EventSystem();
            Suppressor external = dialog.CachedEventSystem.Disable(T17FrontendFlow.Instance);
            SaveSlotElement slot = new SaveSlotElement(); SaveSelectionCallback callback;
            Assert(SaveReadyPrefix(slot, out callback), "First confirmation rejected");
            SaveSelectionView owner = CaptureSaveSelectionView();
            Assert(owner != null && dialog.CachedEventSystem.IsDisabled() && second.IsDisabled(), "Input lock not acquired before original callback");
            T17FrontendFlow.Instance.ShowWaitingForPlayers();
            Assert(dialog.gameObject.activeSelf && dialog.HideCalls == 0, "Original waiting UI hid retained dialog");
            slot.SaveGameReady = true; SaveReadyFinalizer(slot, callback, null);
            Assert(SaveSelection.IsConfirmed(T17FrontendFlow.Instance), "Successful callback not confirmed");
            T17FrontendFlow.Instance.HideWaitingForPlayers(); external.Release();
            Assert(dialog.CachedEventSystem.IsDisabled(), "Official slot/wait unlock released our input lock");
            SaveSelectionCallback duplicate;
            Assert(!SaveReadyPrefix(slot, out duplicate) && duplicate == null, "Repeated confirmation reacquired ownership");
            Assert(!DontSavePrefix(dialog, out duplicate), "Confirmed choice allowed Don't Save again");
            Assert(!dialog.Hide(false) && dialog.gameObject.activeSelf, "Retained dialog accepted early hide");
            EndSaveSelectionView(owner, false);
            Assert(!dialog.CachedEventSystem.IsDisabled() && !second.IsDisabled(), "Scene release leaked input tokens");
            Assert(dialog.gameObject.activeSelf && dialog.HideCalls == 0, "Scene release restored invoker or closed UI early");
            Console.WriteLine("PASS: first confirmation locks every live event system before the original waiting call; repeated callbacks/early Hide cannot close it; releasing game-owned locks preserves our ownership.");

            dialog = Setup(); dialog.Busy = true; bool current = true;
            T17FrontendFlow.Instance.m_ClientSavePayload = new GameStateMessage.ClientSavePayload { DLCID = 15 };
            T17FrontendFlow.Instance.m_bShouldClientCountdown = true;
            using (Driver driver = new Driver(FinishSaveSelection(() => current, "test")))
            {
                Assert(driver.Step(), "Busy save was not awaited");
                Assert(dialog.gameObject.activeSelf && dialog.HideCalls == 0 && dialog.CleanupCalls == 0, "Busy wait closed or cleaned save UI");
                Assert(dialog.CachedEventSystem.IsDisabled(), "Busy save lacked input lock");
                Assert(T17FrontendFlow.Instance.m_ClientSavePayload == null && !T17FrontendFlow.Instance.m_bShouldClientCountdown, "Old client countdown/payload was retained");
                dialog.SaveUpdate();
                Assert(!driver.Step(), "Save Update completion could not pass CanHide wait");
            }
            owner = CaptureSaveSelectionView();
            Assert(dialog.Updates == 1 && dialog.gameObject.activeSelf && dialog.CleanupCalls == 0 && owner != null, "Completed save dialog did not remain visible for loading");
            IsTransitioning = true; EndSaveSelectionView(owner, true);
            Assert(dialog.HideCalls == 1 && dialog.RestoreObserved, "Failure restoration lost invoker while resource pins still pending");
            Assert(!dialog.CachedEventSystem.IsDisabled() && CaptureSaveSelectionView() == null, "Failure restoration leaked owner");

            dialog = Setup(); dialog.Busy = true;
            using (Driver driver = new Driver(FinishSaveSelection(() => current, "dispose")))
            {
                Assert(driver.Step(), "Disposed save wait never started");
                driver.Dispose();
                Assert(CaptureSaveSelectionView() == null && !dialog.CachedEventSystem.IsDisabled(), "Disposed wait retained input lock");
                Assert(dialog.HideCalls == 0 && dialog.CleanupCalls == 0, "Disposal forced a busy save closed");
                dialog.SaveUpdate(); Assert(dialog.CanHide(), "Save Update stopped after disposed wait");
            }
            Console.WriteLine("PASS: actual production FinishSaveSelection waits CanHide without Hide/CleanUp, permits save Update completion, clears stale handshake UI, and restores/disposes safely while native preparation may still drain.");

            dialog = Setup();
            Assert(DontSavePrefix(dialog, out callback), "First Don't Save rejected"); owner = CaptureSaveSelectionView();
            Assert(dialog.CachedEventSystem.IsDisabled() && owner.HasDontSaveScope, "Don't Save did not lock before original body");
            Assert(!DontSavePrefix(dialog, out duplicate) && duplicate == null, "Nested Don't Save replaced original scope");
            dialog.ForceClose();
            Assert(dialog.ForceCloseCalls == 0 && !dialog.PendingForceClose && dialog.gameObject.activeSelf, "Don't Save scheduled per-frame force-close retries");
            T17FrontendFlow.Instance.ShowWaitingForPlayers(); DontSavePostfix(dialog, callback); DontSaveFinalizer(dialog, callback, null);
            Assert(!owner.HasDontSaveScope && SaveSelection.IsConfirmed(T17FrontendFlow.Instance), "Don't Save scope/confirmation not finalized");
            Assert(dialog.gameObject.activeSelf && dialog.CachedEventSystem.IsDisabled(), "Don't Save released UI before scene");
            dialog.ForceClose();
            Assert(dialog.ForceCloseCalls == 1 && !dialog.gameObject.activeSelf && CaptureSaveSelectionView() == null, "Real disconnect/invite ForceClose was blocked");

            dialog = Setup(); Assert(DontSavePrefix(dialog, out callback), "Exception fixture could not start");
            Exception expected = new Exception("save callback failed");
            Assert(ReferenceEquals(expected, DontSaveFinalizer(dialog, callback, expected)), "Exception was swallowed");
            Assert(CaptureSaveSelectionView() == null && !dialog.CachedEventSystem.IsDisabled() && !dialog.gameObject.activeSelf, "Failed Don't Save retained its input lock/UI");
            Console.WriteLine("PASS: Don't Save preserves its normal callback while narrowly suppressing its synchronous ForceClose; duplicate/error paths are owned and real disconnect/invite closure remains available.");

            dialog = Setup(); Assert(DontSavePrefix(dialog, out callback), "Old-owner fixture failed");
            SaveSelectionCallback old = callback; SaveSelectionView oldView = CaptureSaveSelectionView();
            ResetSaveSelection();
            Assert(DontSavePrefix(dialog, out callback), "New owner after cancellation rejected"); owner = CaptureSaveSelectionView();
            Assert(!ReferenceEquals(owner, oldView), "New request reused cancelled owner");
            DontSaveFinalizer(dialog, old, expected); EndSaveSelectionView(oldView, true);
            Assert(ReferenceEquals(owner, CaptureSaveSelectionView()) && owner.HasDontSaveScope && dialog.CachedEventSystem.IsDisabled(), "Old finally released new UI scope");
            DontSavePostfix(dialog, old);
            Assert(!SaveSelection.IsConfirmed(T17FrontendFlow.Instance), "Old callback confirmed a new request");
            DontSavePostfix(dialog, callback); DontSaveFinalizer(dialog, callback, null);
            Assert(SaveSelection.IsConfirmed(T17FrontendFlow.Instance), "New owner could not confirm");
            Assert(!ObserveSaveRequest(T17FrontendFlow.Instance, 0), "Official request recognized as DIY");
            Assert(CaptureSaveSelectionView() == null && !dialog.CachedEventSystem.IsDisabled() && dialog.RestoreObserved, "Official request inherited held UI/input");

            dialog = Setup(); SaveReadyPrefix(slot = new SaveSlotElement(), out callback);
            old = callback; oldView = CaptureSaveSelectionView(); ResetSaveSelection();
            owner = HoldSaveSelectionView(T17FrontendFlow.Instance, dialog); SaveSelection.ObserveRequest(T17FrontendFlow.Instance, 15);
            slot.SaveGameReady = true; SaveReadyFinalizer(slot, old, null);
            Assert(ReferenceEquals(owner, CaptureSaveSelectionView()) && dialog.CachedEventSystem.IsDisabled(), "Old save-ready finalizer released new view");
            Assert(!SaveSelection.IsConfirmed(T17FrontendFlow.Instance), "Stale save-ready callback confirmed new revision");

            dialog = Setup(); owner = HoldSaveSelectionView(T17FrontendFlow.Instance, dialog); SaveSelectionView replacement = null;
            dialog.Hidden = () => { dialog.gameObject.activeSelf = true; replacement = HoldSaveSelectionView(T17FrontendFlow.Instance, dialog); };
            EndSaveSelectionView(owner, true);
            Assert(replacement != null && ReferenceEquals(replacement, CaptureSaveSelectionView()) && !ReferenceEquals(owner, replacement), "Old Hide callback finally cleared a new owner");
            Assert(dialog.CachedEventSystem.IsDisabled(), "Old release removed new callback input lock");
            Console.WriteLine("PASS: stale callback exceptions, stale native-drain owners, official requests, and reentrant Hide callbacks cannot clear a newer dialog lock or confirm a newer request.");

            dialog = Setup(); dialog.DLC = 0; slot = new SaveSlotElement { DLC = 0 };
            Assert(SaveReadyPrefix(slot, out callback) && callback == null, "Official save-ready path changed");
            Assert(DontSavePrefix(dialog, out callback) && callback == null, "Official Don't Save path changed");
            Assert(CaptureSaveSelectionView() == null && !dialog.CachedEventSystem.IsDisabled(), "Official callbacks acquired DIY locks");
            Assert(dialog.Hide() && dialog.RestoreObserved, "Official Hide behavior changed");
            Console.WriteLine("PASS: official DLC callbacks/Hide remain on the original path.");

            dialog = Setup(); second = new T17EventSystem { ThrowOnDisable = true }; slot = new SaveSlotElement();
            bool threw = false;
            try { SaveReadyPrefix(slot, out callback); } catch (Exception) { threw = true; }
            Assert(threw && SaveReadyCallbacks.Count == 0, "Failed Hold retained the save-ready reentrancy guard");
            Assert(CaptureSaveSelectionView() == null && !dialog.CachedEventSystem.IsDisabled(), "Failed Hold retained an earlier event-system token");
            second.ThrowOnDisable = false; dialog.gameObject.activeSelf = true;
            Assert(SaveReadyPrefix(slot, out callback), "Confirmation could not retry after Disable failure");
            slot.SaveGameReady = true; SaveReadyFinalizer(slot, callback, null);
            Assert(SaveSelection.IsConfirmed(T17FrontendFlow.Instance) && dialog.CachedEventSystem.IsDisabled(), "Retried confirmation did not acquire and retain its own lock");
            Console.WriteLine("PASS: injected Disable failure after a partial Hold releases earlier tokens and the callback guard, permitting a successful retry.");

            dialog = Setup(); T17FrontendFlow.Instance.ThrowHideWait = true; threw = false;
            using (Driver driver = new Driver(FinishSaveSelection(() => true, "throw")))
                try { driver.Step(); } catch (Exception) { threw = true; }
            Assert(threw && CaptureSaveSelectionView() == null && !dialog.CachedEventSystem.IsDisabled(), "Finish failure before returning a new owner leaked its lock");
            Assert(dialog.HideCalls == 1 && dialog.RestoreObserved, "Finish failure did not restore the original invoker");

            dialog = Setup(); dialog.Busy = true; current = true;
            using (Driver driver = new Driver(FinishSaveSelection(() => current, "cancel")))
            {
                Assert(driver.Step(), "Cancellation wait did not start"); current = false;
                Assert(!driver.Step(), "Cancellation was blocked behind a busy save");
            }
            Assert(CaptureSaveSelectionView() == null && !dialog.CachedEventSystem.IsDisabled() && dialog.CleanupCalls == 0, "Cancelled busy save retained input or was force-cleaned");

            dialog = Setup(); external = dialog.CachedEventSystem.Disable(T17FrontendFlow.Instance);
            owner = HoldSaveSelectionView(T17FrontendFlow.Instance, dialog); EndSaveSelectionView(owner, false);
            Assert(dialog.CachedEventSystem.IsDisabled() && !external.Released, "Our release removed an unrelated official suppressor");
            external.Release();
            Console.WriteLine("PASS: Finish startup exceptions, cancellation during a busy save, and unrelated official suppressors preserve their separate cleanup contracts.");

            dialog = Setup(); dialog.Busy = true; current = true; SaveSelectionView captured = null;
            using (Driver driver = new Driver(FinishSaveSelection(() => current, "captured owner", owned => captured = owned)))
            {
                Assert(driver.Step() && captured != null && ReferenceEquals(captured, CaptureSaveSelectionView()), "Finish did not capture its own owner before the first wait");
                oldView = captured; EndSaveSelectionView(oldView, true);
                owner = HoldSaveSelectionView(T17FrontendFlow.Instance, dialog);
                SaveSelection.ObserveRequest(T17FrontendFlow.Instance, 15); current = false;
                Assert(!driver.Step(), "Old Finish did not exit after cancellation");
                EndSaveSelectionView(captured, true);
                Assert(ReferenceEquals(captured, oldView) && !ReferenceEquals(captured, owner)
                    && ReferenceEquals(owner, CaptureSaveSelectionView()) && dialog.CachedEventSystem.IsDisabled(),
                    "Old Finish or caller finally captured and released the newer dialog owner");
            }
            Console.WriteLine("PASS: Finish captures its exact owner before yielding; cancellation followed by a newer view cannot make the old caller's finally acquire/release that new owner.");
            dialog = Setup(); FastInitPlugin.InfoFilesPreparing = true;
            Assert(!SelectionPrefix(), "Startup source replacement permitted new DIY save selection");
            FastInitPlugin.InfoFilesPreparing = false;
            Console.WriteLine("PASS: " + assertions + " assertions against production SaveSelection, SaveSelectionState and SaveSelectionView sources with fake Unity UI only; no native UI/game launch.");
        }
    }
}
internal static class Program
{
    private static int Main()
    {
        try { OnDemandResources.Run(); return 0; }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
