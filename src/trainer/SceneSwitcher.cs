using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AnemoiaTrainer
{
    /// <summary>
    /// Scene switching. The game keeps progression in its own level system
    /// (LevelSystem.LoadScene manages saves, transitions and the elevator), so
    /// that path is preferred when available. When it is not, the trainer can
    /// still hard-load a build scene through SceneManager for sandbox use.
    /// </summary>
    public sealed class SceneSwitcher
    {
        private readonly TrainerRoot _root;
        private readonly List<string> _scenes = new List<string>();
        private string _lastScene = "";
        private string _status = "";

        public SceneSwitcher(TrainerRoot root)
        {
            _root = root;
            Refresh();
        }

        public IList<string> Scenes { get { return _scenes; } }
        public string Current { get { return SceneManager.GetActiveScene().name; } }
        public string Status { get { return _status; } }

        /// <summary>Collect every build scene the executable knows about.</summary>
        public void Refresh()
        {
            _scenes.Clear();
            int count = 0;
            try { count = SceneManager.sceneCountInBuildSettings; }
            catch { count = 0; }

            for (int i = 0; i < count; i++)
            {
                string path = "";
                try { path = SceneUtility.GetScenePathByBuildIndex(i); }
                catch { continue; }
                if (string.IsNullOrEmpty(path)) continue;
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (!string.IsNullOrEmpty(name) && !_scenes.Contains(name)) _scenes.Add(name);
            }

            _scenes.Sort(StringComparer.OrdinalIgnoreCase);
            _lastScene = Current;
            _status = "发现 " + _scenes.Count + " 个场景";
            _root.LogLine(_status);
        }

        private static Component LevelSystem()
        {
            return GameReflect.FindComponent("LevelSystem");
        }

        /// <summary>Switch through the game's own loader so progression stays consistent.</summary>
        public bool GoToLevel(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return false;
            var ls = LevelSystem();
            if (ls == null)
            {
                return HardLoad(sceneName);
            }

            object result = null;
            try
            {
                // LoadScene(string) and LoadScene(LevelDataFile) exist; try the
                // string form first, then a level-data lookup.
                var methods = ls.GetType().GetMethods(BindingFlags.Instance |
                    BindingFlags.Public | BindingFlags.NonPublic);
                foreach (var m in methods)
                {
                    if (m.Name != "LoadScene") continue;
                    var ps = m.GetParameters();
                    if (ps.Length == 1 && ps[0].ParameterType == typeof(string))
                    {
                        result = m.Invoke(ls, new object[] { sceneName });
                        _status = "关卡系统已加载 " + sceneName;
                        _root.Toast(_status);
                        return true;
                    }
                }
            }
            catch (Exception e)
            {
                _root.LogLine("LevelSystem 失败: " + (e.InnerException != null ? e.InnerException.Message : e.Message));
            }

            return HardLoad(sceneName);
        }

        public bool HardLoad(string sceneName)
        {
            try
            {
                if (!Application.CanStreamedLevelBeLoaded(sceneName))
                {
                    _status = "无法加载场景 " + sceneName;
                    _root.Toast(_status);
                    return false;
                }
                _status = "直接加载场景 " + sceneName;
                _root.Toast(_status);
                SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
                return true;
            }
            catch (Exception e)
            {
                _status = "加载失败: " + e.Message;
                _root.Toast(_status);
                return false;
            }
        }

        public void GoNext()
        {
            var list = _scenes;
            if (list.Count == 0) { Refresh(); list = _scenes; }
            if (list.Count == 0) { _root.Toast("没有可用场景列表"); return; }
            int idx = list.IndexOf(Current);
            int next = (idx < 0 ? 0 : idx + 1) % list.Count;
            GoToLevel(list[next]);
        }

        public void GoPrevious()
        {
            var list = _scenes;
            if (list.Count == 0) { Refresh(); list = _scenes; }
            if (list.Count == 0) { _root.Toast("没有可用场景列表"); return; }
            int idx = list.IndexOf(Current);
            int prev = idx <= 0 ? list.Count - 1 : idx - 1;
            GoToLevel(list[prev]);
        }

        public void GoMainMenu()
        {
            foreach (var s in _scenes)
            {
                if (s.IndexOf("MainMenu", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    GoToLevel(s);
                    return;
                }
            }
            HardLoad("0000_MainMenu");
        }

        public void TrackScene()
        {
            string now = Current;
            if (now == _lastScene) return;
            _lastScene = now;
            _root.LogLine("场景切换 -> " + now);
        }
    }
}

