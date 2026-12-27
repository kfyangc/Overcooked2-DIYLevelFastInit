using System;

namespace BepInEx
{
    static class Paths { internal static string CachePath; }
}

namespace UnityEngine
{
    enum HideFlags { DontUnloadUnusedAsset }

    class Object
    {
        public string name;
        public HideFlags hideFlags;
        public static void DestroyImmediate(Object value) { }
    }

    class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : new() => new T();
    }
}

namespace LevelEditorStub
{
    class LevelSetInfoSO : UnityEngine.ScriptableObject
    {
        private string baseUID;
        public string BaseForTest { get => baseUID; set => baseUID = value; }
        public string levelSetName, levelSetNameZH, author, uid, version;
        public LevelInfoSO[] levelInfos;
    }

    class LevelInfoSO : UnityEngine.ScriptableObject
    {
        public string levelName, levelNameZH, sceneName;
        public string[] dependencies;
        public LevelConfigSetupPerPlayerCountSO config_1p, config_2p, config_3p, config_4p;
    }

    class LevelConfigSetupPerPlayerCountSO : UnityEngine.ScriptableObject
    {
        public int orderLifeTime, timeBetweenOrders, plateReturnTime, roundTime;
        public float survivalTimeMultiplier;
        public int m_OneStarScore, m_TwoStarScore, m_ThreeStarScore, m_FourStarScore;
    }
}

namespace DIYLevelFastInit
{
    static class LevelDirectorySnapshot { internal struct FileStamp { } }
    static class FastInitPlugin { internal static readonly Logger Log = new Logger(); }
    class Logger
    {
        internal void LogInfo(string text) { }
        internal void LogWarning(string text) => throw new Exception(text);
        internal void LogError(string text) => throw new Exception(text);
    }
}
