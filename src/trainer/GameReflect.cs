using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace AnemoiaTrainer
{
    /// <summary>
    /// Field bridge to the game's own MonoBehaviour classes. The trainer ships
    /// as a separate assembly and touches game objects only through reflection,
    /// so a game update that renames a field degrades to "feature unavailable"
    /// instead of a load failure.
    /// </summary>
    internal static class GameReflect
    {
        private static readonly Dictionary<string, FieldInfo> Cache = new Dictionary<string, FieldInfo>();
        private static readonly Dictionary<string, MethodInfo> MethodCache = new Dictionary<string, MethodInfo>();

        public static Type Find(string typeName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t;
                try { t = asm.GetType(typeName, false); }
                catch { continue; }
                if (t != null) return t;
            }
            return null;
        }

        public static FieldInfo Field(Type t, string name)
        {
            if (t == null) return null;
            string key = t.FullName + "." + name;
            if (Cache.TryGetValue(key, out var f)) return f;
            f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public |
                               BindingFlags.NonPublic | BindingFlags.Static);
            Cache[key] = f;
            return f;
        }

        public static FieldInfo Field(string typeName, string name)
        {
            return Field(Find(typeName), name);
        }

        public static object Get(Component c, string name)
        {
            if (c == null) return null;
            var f = Field(c.GetType(), name);
            return f == null ? null : f.GetValue(c);
        }

        public static T Get<T>(Component c, string name, T fallback)
        {
            object v = Get(c, name);
            return v is T t ? t : fallback;
        }

        public static bool Set(Component c, string name, object value)
        {
            if (c == null) return false;
            var f = Field(c.GetType(), name);
            if (f == null) return false;
            try
            {
                f.SetValue(c, value);
                return true;
            }
            catch { return false; }
        }

        public static MethodInfo Method(Type t, string name)
        {
            if (t == null) return null;
            string key = t.FullName + "." + name;
            if (MethodCache.TryGetValue(key, out var m)) return m;
            m = t.GetMethod(name, BindingFlags.Instance | BindingFlags.Public |
                       BindingFlags.NonPublic | BindingFlags.Static);
            MethodCache[key] = m;
            return m;
        }

        public static object Call(Type t, object instance, string name, params object[] args)
        {
            var m = Method(t, name);
            if (m == null) return null;
            try { return m.Invoke(instance, args); }
            catch (TargetInvocationException e) { Debug.LogError("[Trainer] " + name + ": " + e.InnerException); }
            catch (Exception e) { Debug.LogError("[Trainer] " + name + ": " + e.Message); }
            return null;
        }

        public static Component FindComponent(string typeName)
        {
            Type t = Find(typeName);
            if (t == null) return null;
            var objs = UnityEngine.Object.FindObjectsOfType(t);
            return objs.Length == 0 ? null : objs[0] as Component;
        }

        public static Component[] FindComponents(string typeName)
        {
            Type t = Find(typeName);
            return t == null ? new Component[0] : UnityEngine.Object.FindObjectsOfType(t) as Component[];
        }
    }

    /// <summary>Persistent settings: key="value" lines in trainer.cfg.</summary>
    internal sealed class Config
    {
        private readonly Dictionary<string, string> _values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly string _path;

        public Config(string path)
        {
            _path = path;
            if (File.Exists(path))
            {
                foreach (string raw in File.ReadAllLines(path))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    _values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
                }
            }
        }

        public float GetFloat(string key, float fallback)
        {
            return _values.TryGetValue(key, out string s) &&
                   float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v)
                ? v : fallback;
        }

        public bool GetBool(string key, bool fallback)
        {
            return _values.TryGetValue(key, out string s)
                ? s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase)
                : fallback;
        }

        public int GetInt(string key, int fallback)
        {
            return _values.TryGetValue(key, out string s) && int.TryParse(s, out int v) ? v : fallback;
        }

        public string GetString(string key, string fallback)
        {
            return _values.TryGetValue(key, out string s) ? s : fallback;
        }

        public void Set(string key, object value)
        {
            _values[key] = Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        public void Save()
        {
            try
            {
                var lines = new List<string> { "# Anemoiapolis Trainer settings" };
                foreach (var kv in _values) lines.Add(kv.Key + "=" + kv.Value);
                File.WriteAllLines(_path, lines);
            }
            catch (Exception e) { Debug.LogError("[Trainer] save config: " + e.Message); }
        }
    }
}
