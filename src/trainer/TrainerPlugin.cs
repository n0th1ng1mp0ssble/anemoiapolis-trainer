using System;
using BepInEx;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AnemoiaTrainer
{
    /// <summary>
    /// BepInEx entry point.
    ///
    /// BepInEx runs the plugin Awake while Unity is still building the first
    /// scene, so objects created there can end up in a scene that is about to
    /// be unloaded (they then never receive Update). The trainer is therefore
    /// installed on the first sceneLoaded callback instead, which is a point
    /// where the target scene is fully live.
    /// </summary>
    [BepInPlugin(Guid, "Anemoiapolis Trainer", "1.0.0")]
    public class TrainerPlugin : BaseUnityPlugin
    {
        public const string Guid = "anemoia.trainer";

        internal static ManualLogSource Log;
        internal static string RootDir;
        private static bool _hooked;

        private void Awake()
        {
            Log = Logger;
            RootDir = Paths.GameRootPath;
            Log.LogMessage("Anemoiapolis Trainer loading, root=" + RootDir);

            if (_hooked) return;
            _hooked = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Log.LogMessage("waiting for first scene");
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (TrainerRoot.Instance != null) return;
            try
            {
                Install(scene.name);
            }
            catch (Exception e)
            {
                Log.LogError("install failed: " + e);
            }
        }

        private static void Install(string sceneName)
        {
            var go = new GameObject("AnemoiaTrainerRuntime");
            var root = go.AddComponent<TrainerRoot>();
            root.LaunchFromPlugin(RootDir);
            SceneManager.MoveGameObjectToScene(go, SceneManager.GetActiveScene());
            UnityEngine.Object.DontDestroyOnLoad(go);
            Log.LogMessage("trainer installed in scene '" + sceneName +
                           "' activeInHierarchy=" + go.activeInHierarchy);
        }
    }
}
