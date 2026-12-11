using System;
using System.Reflection;
using DIYLevelFastInit;
using HarmonyLib;
using OC2DIYLevel.Extension;
using Team17.Online.Multiplayer;
using Team17.Online.Multiplayer.Connection;
using Team17.Online.Multiplayer.Messaging;

internal static class NetworkRegression
{
    private static int checks;
    private static void Check(bool value, string description)
    { if (!value) throw new Exception("FAIL: " + description); checks++; }
    private static LevelLoadByNameMessage Message(string scene)
    {
        LevelLoadByNameMessage message = new LevelLoadByNameMessage();
        message.Initialise(GameState.LoadKitchen, GameState.LoadedKitchen, scene, true);
        return message;
    }
    private static Mailbox Reset()
    {
        ClientLoadGate.Cancel("test reset");
        ClientMessenger.Sent.Clear();
        ConnectionStatusPublicizer.Host = false;
        ConnectionStatusPublicizer.Session = true;
        FastInitPlugin.InfoFilesPreparing = FastInitPlugin.Loading = false;
        OnDemandResources.CatalogReady = true;
        OnDemandResources.InstalledScenes.Clear();
        OnDemandResources.NativeStarts = OnDemandResources.Begins = OnDemandResources.InstalledLookups = 0;
        OnDemandResources.PendingScene = null;
        OnDemandResources.NativeDone = false;
        OnDemandResources.NativeWaiting = false;
        OnDemandResources.Pins = false;
        OnDemandResources.ServerCancels = 0;
        OnDemandResources.SaveResets = 0;
        OnDemandResources.CurrentView = new OnDemandResources.SaveSelectionView();
        OnDemandResources.ViewReleases = 0;
        OnDemandResources.FinishDone = true;
        OnDemandResources.FinishWaiting = OnDemandResources.FinishCreateView = false;
        FastInitPlugin.Instance = new FastInitPlugin();
        Mailbox.Client = new Mailbox(new Client());
        return Mailbox.Client;
    }
    private static void BeginNative(Mailbox mailbox)
    {
        mailbox.Receive(MessageType.LevelLoadByName, Message("s_test"));
        for (int i = 0; i < 10 && !OnDemandResources.NativeWaiting; i++) FastInitPlugin.Instance.Work.Tick();
        Check(OnDemandResources.NativeWaiting && OnDemandResources.Pins && ClientLoadGate.Running, "native preparation did not suspend");
    }
    private static void Drain()
    {
        OnDemandResources.NativeDone = true;
        for (int i = 0; i < 20 && ClientLoadGate.Running; i++) FastInitPlugin.Instance.Work.Tick();
        Check(!ClientLoadGate.Running && !OnDemandResources.Pins, "native preparation did not drain");
    }
    private static void SaveAllowed(bool expected, string description)
    {
        int before = ClientMessenger.Sent.Count;
        ClientMessenger.GameState(GameState.LoadedCampaignMapSave);
        Check((ClientMessenger.Sent.Count == before + 1) == expected, description);
    }
    private static bool Active()
    {
        return (bool)typeof(ClientLoadGate).GetProperty("HasCurrentTransition", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null, null);
    }
    private static void CancelBeforeNativeCompletes()
    {
        Mailbox mailbox = Reset();
        BeginNative(mailbox);
        SaveAllowed(false, "pending DIY preparation admitted stale save-ready");
        ClientLoadGate.Cancel("another scene requested");
        Check(OnDemandResources.Pins && OnDemandResources.PendingScene != null, "cancellation must not prematurely clear native pins");
        SaveAllowed(true, "cancelled native wait blocked a replacement vanilla save-ready");
        Drain();
        Check(mailbox.Deliveries == 0, "cancelled request replayed after native completion");
        Console.WriteLine("PASS: cancellation immediately releases state filtering while native work remains pinned until drain.");
    }
    private static void ReconnectAndVanillaReplacement()
    {
        Mailbox mailbox = Reset();
        BeginNative(mailbox);
        Client oldPeer = Boundary.CurrentClient();
        oldPeer.Reset();
        Check(OnDemandResources.ServerCancels == 1 && OnDemandResources.SaveResets == 1, "current peer reset did not invalidate preparation");
        oldPeer.Connection = new NetworkConnection();
        SaveAllowed(true, "old native work blocked a new connection on the same Client instance");
        Drain();
        Check(mailbox.Deliveries == 0, "old connection replayed after reconnect");

        mailbox = Reset();
        BeginNative(mailbox);
        mailbox.Receive(MessageType.LevelLoadByName, Message("vanilla"));
        SaveAllowed(true, "vanilla replacement inherited the old DIY transition filter");
        Check(OnDemandResources.Pins, "vanilla replacement prematurely released native work");
        Drain();
        Check(mailbox.Deliveries == 1, "vanilla replacement was deferred or old DIY replayed");
        Console.WriteLine("PASS: reconnect and vanilla replacement cannot inherit filtering from cancelled native work.");
    }
    private static void IdentityChanges()
    {
        Mailbox mailbox = Reset(); BeginNative(mailbox);
        Client peer = Boundary.CurrentClient(); NetworkConnection connection = peer.Connection;
        peer.Connection = new NetworkConnection(); SaveAllowed(true, "connection identity mismatch blocked state");
        peer.Connection = connection;
        Mailbox.Client = new Mailbox(peer); SaveAllowed(true, "mailbox identity mismatch blocked state");
        Mailbox.Client = new Mailbox(new Client()); SaveAllowed(true, "peer identity mismatch blocked state");
        Mailbox.Client = mailbox;
        ConnectionStatusPublicizer.Host = true; SaveAllowed(true, "host role inherited remote filtering");
        ConnectionStatusPublicizer.Host = false; ConnectionStatusPublicizer.Session = false;
        SaveAllowed(true, "offline role inherited remote filtering");
        ConnectionStatusPublicizer.Session = true;
        SaveAllowed(false, "current remote identity lost its transition filter");
        ClientLoadGate.Cancel("identity test complete"); Drain();
        Console.WriteLine("PASS: mailbox, peer, connection, host, and session identity boundaries are isolated.");
    }
    private static void HandoffAndSceneArrival()
    {
        Mailbox mailbox = Reset(); BeginNative(mailbox);
        Boundary.Gate("SceneLoaded", "s_test");
        Check(Active(), "scene notification completed preparation before handoff");
        Drain();
        Check(mailbox.Deliveries == 1 && Active(), "successful replay lost the transition in Prepare.finally");
        Check(ClientMessenger.Sent.Count == 1 && ClientMessenger.Sent[0] == GameState.LoadKitchen, "loading start was not sent exactly once");
        SaveAllowed(false, "post-handoff stale save-ready was admitted before target scene arrival");
        int before = ClientMessenger.Sent.Count;
        ClientMessenger.GameState(GameState.LoadedKitchen);
        Check(ClientMessenger.Sent.Count == before + 1, "real kitchen-ready signal was suppressed");
        Boundary.Gate("SceneLoaded", "unrelated"); Check(Active(), "unrelated scene ended the transition");
        Boundary.Gate("SceneLoaded", "S_TEST"); Check(!Active(), "target scene did not release transition");
        SaveAllowed(true, "target scene completion left stale filtering");

        mailbox = Reset(); BeginNative(mailbox); Drain();
        Boundary.CurrentClient().Reset();
        Check(!Active(), "post-handoff reset retained the transition");

        mailbox = Reset(); BeginNative(mailbox); Drain();
        mailbox.Receive(MessageType.LevelLoadByName, Message("vanilla"));
        Check(!Active(), "post-handoff vanilla replacement retained the transition");
        SaveAllowed(true, "post-handoff vanilla replacement blocked its own save-ready");

        mailbox = Reset(); BeginNative(mailbox);
        mailbox.OnDelivered = () => Boundary.Gate("SceneLoaded", "s_test");
        Drain();
        Check(!Active(), "synchronous target scene arrival was lost during replay cleanup");

        mailbox = Reset(); BeginNative(mailbox);
        mailbox.OnLoadingScene = () =>
        {
            Boundary.Gate("SceneLoaded", "s_test");
            SaveAllowed(true, "completed scene retained save-ready filtering inside replay");
        };
        Drain();
        Check(!Active(), "target scene before original start acknowledgement retained transition");
        Check(ClientMessenger.Sent.FindAll(state => state == GameState.LoadKitchen).Count == 1,
            "target scene before original start acknowledgement duplicated loading start");
        Console.WriteLine("PASS: handoff retains filtering through cleanup, allows real kitchen-ready, and target arrival/reset releases it.");
    }
    private static void RetiredPeerAndQueueCleanup()
    {
        Reset();
        new Client().Reset();
        Check(OnDemandResources.ServerCancels == 0 && OnDemandResources.SaveResets == 0, "retired peer reset changed current session state");
        object mailbox = new object(), peer = new object(), connection = new object();
        ClientLoadQueue queue = new ClientLoadQueue();
        queue.Enqueue(mailbox, peer, connection, null, Message("s_old"), "old", 1, true);
        object old = queue.Pending;
        queue.Enqueue(mailbox, peer, connection, null, Message("s_new"), "new", 2, true);
        object current = queue.Pending;
        queue.GetType().GetMethod("CancelRequest", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(queue, new[] { old });
        Check(ReferenceEquals(queue.Pending, current), "old preparation finally cancelled the replacement request");
        queue.Deliver(queue.Pending, item => { });
        Check(queue.Pending == null && queue.Replaying == null, "successful queue replay leaked its pending scope");
        queue.Cancel();
        Check(queue.AllowsState(GameState.LoadedCampaignMapSave), "post-handoff cancellation retained save filter");
        queue.Enqueue(mailbox, peer, connection, null, Message("s_failure"), "failure", 3, true);
        try { queue.Deliver(queue.Pending, item => { throw new InvalidOperationException("expected"); }); }
        catch (InvalidOperationException) { }
        Check(queue.Pending == null && queue.Replaying == null && queue.AllowsState(GameState.LoadedCampaignMapSave), "failed handoff retained transition filter");
        Console.WriteLine("PASS: retired peer lifecycle and old-request cleanup cannot mutate the current session; failed handoff releases filtering.");
    }
    private static void ReentrantReplacement()
    {
        Mailbox mailbox = Reset(); BeginNative(mailbox);
        mailbox.OnDelivered = () =>
        {
            mailbox.OnDelivered = null;
            mailbox.Receive(MessageType.LevelLoadByName, Message("s_replacement"));
        };
        Drain();
        Check(mailbox.Deliveries == 2 && Active(), "old replay finally discarded a reentrant replacement transition");
        Boundary.Gate("SceneLoaded", "s_test");
        Check(Active(), "old target scene completed the replacement transition");
        Boundary.Gate("SceneLoaded", "s_replacement");
        Check(!Active(), "replacement scene did not complete its own transition");
        Console.WriteLine("PASS: a reentrant replacement survives the previous request's replay/finally cleanup.");
    }
    private static void OwnedViewCancellation()
    {
        Mailbox mailbox = Reset();
        OnDemandResources.SaveSelectionView owned = OnDemandResources.CurrentView;
        BeginNative(mailbox);
        ClientLoadGate.Cancel("owned save view cancellation");
        Check(owned.Released && OnDemandResources.CurrentView == null && OnDemandResources.ViewReleases == 1,
            "client cancel did not immediately release its owned save view");
        Check(OnDemandResources.Pins, "client view release prematurely unpinned native work");
        OnDemandResources.SaveSelectionView replacement = new OnDemandResources.SaveSelectionView();
        OnDemandResources.CurrentView = replacement;
        Drain();
        Check(!replacement.Released && ReferenceEquals(replacement, OnDemandResources.CurrentView)
            && OnDemandResources.ViewReleases == 1, "old client finally released a replacement save view");

        mailbox = Reset();
        owned = OnDemandResources.CurrentView;
        BeginNative(mailbox);
        Boundary.CurrentClient().Connection = new NetworkConnection();
        replacement = new OnDemandResources.SaveSelectionView();
        OnDemandResources.CurrentView = replacement;
        ClientLoadGate.Cancel("obsolete connection");
        Check(!replacement.Released && ReferenceEquals(replacement, OnDemandResources.CurrentView),
            "obsolete client identity released the new connection's save view");
        Drain();
        Check(!replacement.Released && ReferenceEquals(replacement, OnDemandResources.CurrentView),
            "obsolete client finally released the new connection's save view");
        Console.WriteLine("PASS: cancellation releases the owned save view, keeps native pins, and old identity/finally cannot release a replacement view.");
    }
    private static void ViewCreatedDuringSaveWait()
    {
        Mailbox mailbox = Reset();
        OnDemandResources.CurrentView = null;
        OnDemandResources.FinishCreateView = true;
        OnDemandResources.FinishDone = false;
        mailbox.Receive(MessageType.LevelLoadByName, Message("s_test"));
        for (int i = 0; i < 10 && !OnDemandResources.FinishWaiting; i++) FastInitPlugin.Instance.Work.Tick();
        OnDemandResources.SaveSelectionView owned = OnDemandResources.CurrentView;
        Check(OnDemandResources.FinishWaiting && owned != null && !OnDemandResources.NativeWaiting,
            "save phase did not create and suspend with its owned view");
        ClientLoadGate.Cancel("cancel inside save phase");
        Check(owned.Released && OnDemandResources.CurrentView == null,
            "client save-phase cancellation did not release the created owned view");
        OnDemandResources.SaveSelectionView replacement = new OnDemandResources.SaveSelectionView();
        OnDemandResources.CurrentView = replacement;
        OnDemandResources.FinishDone = true;
        Drain();
        Check(!replacement.Released && ReferenceEquals(replacement, OnDemandResources.CurrentView),
            "old client save continuation captured and released a newer view");
        Check(mailbox.Deliveries == 0 && !OnDemandResources.NativeWaiting,
            "cancelled save waiter started native preparation or replayed");
        Console.WriteLine("PASS: a view created inside FinishSaveSelection is captured before its yield; old resumed client work cannot release a new view.");
    }
    private static void StartupDeferral()
    {
        Mailbox mailbox = Reset();
        OnDemandResources.CatalogReady = false;
        OnDemandResources.InstalledScenes.Add("s_startup");
        FastInitPlugin.InfoFilesPreparing = FastInitPlugin.Loading = true;
        LevelLoadByNameMessage borrowed = Message("s_startup");
        mailbox.Receive(MessageType.LevelLoadByName, borrowed);
        ClientLoadQueue queue = (ClientLoadQueue)typeof(ClientLoadGate).GetField("Queue", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        Check(queue.Pending != null && !ReferenceEquals(queue.Pending.Message, borrowed) && queue.Pending.Message.m_Scene == "s_startup", "startup request was not copied before returning the borrowed message");
        borrowed.m_Scene = "s_mutated"; borrowed.UseLoadingScreen = false; borrowed.m_StartLoadGameState = GameState.Other;
        for (int i = 0; i < 5; i++) FastInitPlugin.Instance.Work.Tick();
        Check(OnDemandResources.InstalledLookups == 1 && mailbox.Deliveries == 0 && OnDemandResources.NativeStarts == 0, "startup filesystem classification released native/game callbacks early");
        Check(OnDemandResources.PendingScene == null && OnDemandResources.Begins == 0 && ClientLoadGate.Running, "startup queue set pending scene and would pause catalog discovery");
        Check(ClientMessenger.Sent.Count == 1 && ClientMessenger.Sent[0] == GameState.LoadKitchen, "startup request did not announce the copied start-loading state once");
        Check(queue.Pending.Message.m_Scene == "s_startup" && queue.Pending.Message.UseLoadingScreen, "borrowed registry mutation changed the retained startup request");
        FastInitPlugin.InfoFilesPreparing = false;
        for (int i = 0; i < 3; i++) FastInitPlugin.Instance.Work.Tick();
        Check(OnDemandResources.NativeStarts == 0 && OnDemandResources.PendingScene == null && mailbox.Deliveries == 0, "conversion completion bypassed unfinished catalog loading");
        OnDemandResources.CatalogReady = true; FastInitPlugin.Loading = false;
        Drain();
        Check(OnDemandResources.NativeStarts == 1 && OnDemandResources.Begins == 1 && mailbox.Deliveries == 1, "ready catalog did not prepare/replay startup request exactly once");
        Check(ClientMessenger.Sent.FindAll(x => x == GameState.LoadKitchen).Count == 1, "startup replay duplicated start-loading acknowledgement");
        Console.WriteLine("PASS: startup without a catalog copies and acknowledges an installed DIY request, keeps pending scene/native work unset until conversion plus catalog completion, then prepares/replays once.");
    }
    private static void StartupCancellationAndOfficial()
    {
        foreach (bool reconnect in new[] { false, true })
        {
            Mailbox mailbox = Reset();
            OnDemandResources.CatalogReady = false; OnDemandResources.InstalledScenes.Add("s_startup_cancel");
            FastInitPlugin.InfoFilesPreparing = FastInitPlugin.Loading = true;
            mailbox.Receive(MessageType.LevelLoadByName, Message("s_startup_cancel"));
            for (int i = 0; i < 4; i++) FastInitPlugin.Instance.Work.Tick();
            Check(OnDemandResources.NativeStarts == 0 && OnDemandResources.PendingScene == null, "startup cancellation fixture entered native preparation");
            if (reconnect)
            {
                Client peer = Boundary.CurrentClient(); peer.Reset(); peer.Connection = new NetworkConnection();
            }
            else ClientLoadGate.Cancel("startup request cancelled");
            FastInitPlugin.InfoFilesPreparing = FastInitPlugin.Loading = false; OnDemandResources.CatalogReady = true;
            Drain();
            Check(mailbox.Deliveries == 0 && OnDemandResources.NativeStarts == 0 && OnDemandResources.Begins == 0,
                "cancelled/reconnected startup request started native work or replayed");
            SaveAllowed(true, "cancelled startup request retained filtering for a new official save");
        }
        Mailbox original = Reset();
        OnDemandResources.CatalogReady = false; FastInitPlugin.InfoFilesPreparing = FastInitPlugin.Loading = true;
        original.Receive(MessageType.LevelLoadByName, Message("s_sushi_1_1"));
        Check(original.Deliveries == 1 && !ClientLoadGate.Running && OnDemandResources.NativeStarts == 0,
            "official scene outside installed DIY paths was deferred during startup");
        Check(OnDemandResources.PendingScene == null, "official startup message acquired a DIY pending scene");
        FastInitPlugin.InfoFilesPreparing = FastInitPlugin.Loading = false;
        Console.WriteLine("PASS: startup cancellation/reconnect never prepares or replays stale requests, and official scenes keep their original callback path while the startup barrier is active.");
    }
    public static int Main()
    {
        try
        {
            ClientLoadGate.Install(new Harmony());
            CancelBeforeNativeCompletes();
            ReconnectAndVanillaReplacement();
            IdentityChanges();
            HandoffAndSceneArrival();
            RetiredPeerAndQueueCleanup();
            ReentrantReplacement();
            OwnedViewCancellation();
            ViewCreatedDuringSaveWait();
            StartupDeferral();
            StartupCancellationAndOfficial();
            Console.WriteLine("PASS: " + checks + " network transition assertions against production ClientLoadGate.cs and ClientLoadQueue.cs.");
            Console.WriteLine("LIMIT: game/native/Harmony runtime, actual UI, Steam networking, and real bundle lifetimes are boundary fakes; gameplay remains required.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
