using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnemoiaTrainer
{
    /// <summary>
    /// Model placement: spawn primitives, clone whatever the player is aiming
    /// at, or instantiate one of the game's own prefabs, all in front of the
    /// camera. Everything spawned is tracked so it can be undone.
    ///
    /// Aiming resolves the hit collider up its parent chain to the owner
    /// object that is safe to instantiate; cloning a bare collider child would
    /// detach it from the transform that gives it its look and position.
    /// </summary>
    public sealed class Spawner
    {
        private readonly TrainerRoot _root;
        private readonly List<GameObject> _spawned = new List<GameObject>();
        private GameObject _last;
        private GameObject _lastAimed;
        private string _lastAimInfo = "无";

        public Spawner(TrainerRoot root)
        {
            _root = root;
        }

        public int Count { get { return _spawned.Count; } }

        public string LastAimInfo { get { return _lastAimInfo; } }

        public string[] Candidates { get { return _cachedCandidates; } }

        // ---- aiming --------------------------------------------------
        private static Camera Cam
        {
            get { return Camera.main; }
        }

        /// <summary>Raw hit at the crosshair, ignoring our own trainer objects.</summary>
        private RaycastHit? AimHit()
        {
            var cam = Cam;
            if (cam == null) return null;

            Vector3 origin = cam.transform.position + cam.transform.forward * 0.3f;
            RaycastHit[] hits = Physics.RaycastAll(origin, cam.transform.forward,
                _root.AimDistance, ~0, QueryTriggerInteraction.Collide);
            if (hits == null || hits.Length == 0) return null;

            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                if (h.collider == null) continue;
                var go = h.collider.gameObject;
                if (go.name.StartsWith("Trainer", StringComparison.Ordinal)) continue;
                if (IsTrainerObject(go.transform)) continue;
                return h;
            }
            return null;
        }

        private static bool IsTrainerObject(Transform t)
        {
            for (var cur = t; cur != null; cur = cur.parent)
            {
                if (cur.name.StartsWith("AnemoiaTrainer", StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// <summary>
        /// Walk up from the hit collider to the object worth copying: the
        /// highest ancestor that still belongs to the same visual instance,
        /// preferring the one that owns a MeshRenderer of matching bounds.
        /// </summary>
        private GameObject ResolveCloneTarget(RaycastHit hit)
        {
            Transform t = hit.collider.transform;
            GameObject best = t.gameObject;

            for (Transform cur = t; cur != null; cur = cur.parent)
            {
                // stop at scene roots that are obviously level containers
                if (cur.name.StartsWith("AnemoiaTrainer")) break;

                // prefer a node that renders geometry
                if (cur.GetComponent<MeshRenderer>() != null || cur.GetComponent<SkinnedMeshRenderer>() != null)
                {
                    best = cur.gameObject;
                }

                // never climb into the whole level
                if (cur.GetComponentInChildren<Renderer>(true) == null) continue;
                if (CountChildren(cur) > 400) break;
            }
            return best;
        }

        private static int CountChildren(Transform t)
        {
            int n = 0;
            foreach (var _ in t.GetComponentsInChildren<Transform>(true))
            {
                if (++n > 400) break;
            }
            return n;
        }

        public GameObject AimedObject()
        {
            var hit = AimHit();
            if (hit == null)
            {
                _lastAimInfo = "无";
                _lastAimed = null;
                return null;
            }
            _lastAimed = ResolveCloneTarget(hit.Value);
            _lastAimInfo = _lastAimed.name + " (" + (hit.Value.collider != null ? hit.Value.collider.gameObject.name : "?") + ")";
            return _lastAimed;
        }

        private Vector3 AimPoint(float distance)
        {
            var hit = AimHit();
            if (hit != null) return hit.Value.point;
            var cam = Cam;
            if (cam == null) return _root.Movement.Position + Vector3.forward * 2f;
            return cam.transform.position + cam.transform.forward * distance;
        }

        private GameObject Register(GameObject go, string label)
        {
            _spawned.Add(go);
            _last = go;
            _root.Toast("已放置 " + label);
            return go;
        }

        // ---- primitives ----------------------------------------------
        public void SpawnPrimitive(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = "Trainer " + type;
            go.transform.position = AimPoint(3.5f);
            go.transform.localScale = Vector3.one * _root.SpawnScale;
            go.transform.rotation = Quaternion.identity;
            Register(go, type.ToString());
        }

        // ---- cloning -------------------------------------------------
        public void CloneAimed()
        {
            var target = AimedObject();
            if (target == null)
            {
                _root.Toast("没有瞄准任何物体（把准星对准物体后再按 G）");
                return;
            }

            GameObject copy;
            try
            {
                copy = UnityEngine.Object.Instantiate(target);
            }
            catch (Exception e)
            {
                _root.Toast("复制失败: " + e.Message);
                return;
            }
            if (copy == null)
            {
                _root.Toast("复制失败: 该物体不可实例化");
                return;
            }

            copy.name = target.name + " (copy)";
            copy.transform.SetParent(null, true);

            Vector3 place = target.transform.position;
            var cam = Cam;
            Vector3 offset = cam != null ? cam.transform.forward : Vector3.forward;
            copy.transform.position = place + offset * (0.6f * _root.SpawnScale + 0.4f);
            copy.transform.rotation = target.transform.rotation;
            copy.transform.localScale = target.transform.localScale * _root.SpawnScale;
            copy.SetActive(true);

            if (_root.FreezeClones)
            {
                foreach (var mb in copy.GetComponentsInChildren<Behaviour>(true))
                {
                    if (mb == null) continue;
                    string n = mb.GetType().Name;
                    if (n == "TrainerRoot" || n.Contains("Trainer")) continue;
                    mb.enabled = false;
                }
                foreach (var rb in copy.GetComponentsInChildren<Rigidbody>(true))
                {
                    if (rb != null) rb.isKinematic = true;
                }
            }

            // make sure it is actually visible at its new position
            copy.transform.hasChanged = true;
            Register(copy, target.name);
            _root.LogLine("复制 " + target.name + " -> " + copy.name + " @ " +
                          copy.transform.position.ToString("0.0"));
        }

        /// <summary>Clone the object under the crosshair without needing a hit collider.</summary>
        public void CloneLastAimed()
        {
            if (_lastAimed != null && _lastAimed.activeInHierarchy)
            {
                CloneTarget(_lastAimed);
                return;
            }
            CloneAimed();
        }

        private void CloneTarget(GameObject target)
        {
            var copy = UnityEngine.Object.Instantiate(target);
            copy.name = target.name + " (copy)";
            var cam = Cam;
            Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward;
            copy.transform.position = target.transform.position + fwd * 1.2f;
            copy.SetActive(true);
            Register(copy, copy.name);
        }

        // ---- game prefabs --------------------------------------------
        private static readonly string[] PrefabHints =
        {
            "manakin", "Destructible", "ghost", "cartRollNoise", "propInfo"
        };

        public void SpawnFromScene(string componentName)
        {
            var c = GameReflect.FindComponent(componentName);
            if (c == null)
            {
                _root.Toast("场景里找不到 " + componentName);
                return;
            }
            var copy = UnityEngine.Object.Instantiate(c.gameObject);
            copy.name = componentName + " (spawned)";
            copy.transform.SetParent(null, true);
            copy.transform.position = AimPoint(3.5f);
            Register(copy, componentName);
        }

        private string[] _cachedCandidates = new string[0];
        private float _candidateRefresh;

        /// <summary>
        /// Scene lookups are expensive and unsafe to perform while Unity is
        /// drawing IMGUI, so the result is cached and refreshed on a timer.
        /// </summary>
        public string[] SceneCandidates()
        {
            float now = UnityEngine.Time.unscaledTime;
            if (now - _candidateRefresh < 3f) return _cachedCandidates;
            _candidateRefresh = now;

            var found = new List<string>();
            foreach (var hint in PrefabHints)
            {
                try
                {
                    if (GameReflect.FindComponent(hint) != null) found.Add(hint);
                }
                catch { }
            }
            _cachedCandidates = found.ToArray();
            return _cachedCandidates;
        }

        // ---- manipulation --------------------------------------------
        public void RotateLast(float degrees)
        {
            if (_last == null) return;
            _last.transform.Rotate(Vector3.up, degrees, Space.World);
        }

        public void ScaleLast(float factor)
        {
            if (_last == null) return;
            _last.transform.localScale *= factor;
        }

        public void DeleteLast()
        {
            if (_last == null) return;
            _spawned.Remove(_last);
            UnityEngine.Object.Destroy(_last);
            _last = _spawned.Count > 0 ? _spawned[_spawned.Count - 1] : null;
            _root.Toast("已删除上一个放置物");
        }

        public void DeleteAimed()
        {
            var target = AimedObject();
            if (target == null)
            {
                _root.Toast("没有瞄准任何物体");
                return;
            }
            if (_root.Player != null && target == _root.Player.gameObject) return;
            _spawned.Remove(target);
            UnityEngine.Object.Destroy(target);
            _root.Toast("已删除瞄准的物体");
        }

        public void ClearAll()
        {
            foreach (var go in _spawned)
            {
                if (go != null) UnityEngine.Object.Destroy(go);
            }
            _spawned.Clear();
            _last = null;
            _root.Toast("已清除全部放置物");
        }

        public void Track(GameObject go)
        {
            if (go != null) _spawned.Add(go);
        }
    }
}

