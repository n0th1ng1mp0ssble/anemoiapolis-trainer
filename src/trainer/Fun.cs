using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnemoiaTrainer
{
    /// <summary>
    /// Playful extras: time scaling, ghost AI tweaks, grapple range, projectile
    /// storms, water level, rag-doll physics and a randomised "chaos" switch.
    /// </summary>
    public sealed class Fun
    {
        private readonly TrainerRoot _root;
        private readonly List<Rigidbody> _ragdoll = new List<Rigidbody>();
        private bool _chaos;
        private float _chaosTimer;
        private System.Random _rng = new System.Random();
        private Component _ghost;

        public Fun(TrainerRoot root)
        {
            _root = root;
        }

        // ---- time -----------------------------------------------------
        public void ApplyTimeScale()
        {
            Time.timeScale = Mathf.Clamp(_root.TimeScale, 0.02f, 5f);
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
            _timeApplied = true;
        }

        public void ResetTime()
        {
            _root.TimeScale = 1f;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        // ---- ghost (the chase AI) -------------------------------------
        private Component Ghost()
        {
            if (_ghost == null) _ghost = GameReflect.FindComponent("ghost");
            return _ghost;
        }

        public void ApplyGhostTuning()
        {
            var g = Ghost();
            if (g == null)
            {
                _root.Toast("当前场景没有幽灵 AI");
                return;
            }
            GameReflect.Set(g, "aggression", _root.GhostAggression);
            GameReflect.Set(g, "minSpeed", _root.GhostMinSpeed);
            GameReflect.Set(g, "turnspeed", _root.GhostTurnSpeed);
            GameReflect.Set(g, "maxDistanceTarget", _root.GhostMaxDistance);
            GameReflect.Set(g, "rubberBandDist", _root.GhostRubberBand);
            _root.Toast("幽灵参数已调整");
        }

        public void FreezeGhosts()
        {
            int n = 0;
            foreach (var g in GameReflect.FindComponents("ghost"))
            {
                if (g == null) continue;
                var bh = g as Behaviour;
                if (bh != null) bh.enabled = false;
                n++;
            }
            _root.Toast(n > 0 ? "已冻结 " + n + " 个幽灵" : "当前场景没有幽灵 AI");
        }

        public void SummonGhostToPlayer()
        {
            var g = Ghost();
            if (g == null)
            {
                _root.Toast("当前场景没有幽灵 AI");
                return;
            }
            var body = g.GetComponent<Rigidbody>();
            Vector3 pos = _root.Movement.Position + Camera.main.transform.forward * 3f;
            if (body != null) BodyMove(body, pos);
            g.transform.position = pos;
            _root.Toast("幽灵已被召唤到面前");
        }

        private static void BodyMove(Rigidbody body, Vector3 pos)
        {
            try
            {
                body.position = pos;
                body.velocity = Vector3.zero;
            }
            catch { }
        }

        // ---- grapple ---------------------------------------------------
        public void ApplyGrapple()
        {
            var cam = GameReflect.FindComponent("fpsCamera");
            if (cam != null) GameReflect.Set(cam, "maxGrappleDist", _root.GrappleRange);
            foreach (var h in GameReflect.FindComponents("grappleHook"))
            {
                GameReflect.Set(h, "wiggleTimeSpeed", 6f);
            }
            _root.Toast("抓钩射程：" + _root.GrappleRange.ToString("0") + " 米");
        }

        // ---- projectiles ----------------------------------------------
        public void FireProjectiles(int count, bool aimed)
        {
            Vector3 origin = _root.Movement.Position + Vector3.up * 1.4f;
            Vector3 dir = Camera.main != null ? Camera.main.transform.forward : Vector3.forward;
            for (int i = 0; i < count; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Trainer Projectile";
                go.transform.position = origin + dir * 0.8f +
                    (aimed ? Vector3.zero : UnityEngine.Random.insideUnitSphere * 0.6f);
                go.transform.localScale = Vector3.one * 0.25f;
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 2f;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                Vector3 v = dir * 30f +
                            (aimed ? Vector3.zero : UnityEngine.Random.insideUnitSphere * 10f);
                rb.velocity = v;
                _root.Spawner.Track(go);
                UnityEngine.Object.Destroy(go, 12f);
            }
        }

        // ---- physics fun ---------------------------------------------
        public void Ragdoll()
        {
            _ragdoll.Clear();
            int n = 0;

            // only objects near the player: converting the whole level would
            // stall the frame and make the level fall apart off-screen
            Vector3 center = _root.Movement.Position;
            const float radius = 25f;

            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>())
            {
                if (r == null || r.transform.parent != null) continue;
                var go = r.gameObject;
                if (go.GetComponent<Rigidbody>() != null) continue;
                if (go.GetComponent<Light>() != null) continue;
                if (go.name.StartsWith("Trainer") || go.name.StartsWith("AnemoiaTrainer")) continue;
                if ((go.transform.position - center).sqrMagnitude > radius * radius) continue;

                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 5f;
                _ragdoll.Add(rb);
                n++;
                if (n >= 120) break;
            }
            _root.Toast(n > 0 ? "已对 " + n + " 个附近物体启用物理" : "附近没有可用物体");
        }

        public void UndoRagdoll()
        {
            foreach (var rb in _ragdoll)
            {
                if (rb != null) UnityEngine.Object.Destroy(rb);
            }
            _ragdoll.Clear();
            _root.Toast("已撤销刚体");
        }

        public void Explode()
        {
            Vector3 center = _root.Movement.Position + Vector3.up;
            foreach (var rb in UnityEngine.Object.FindObjectsOfType<Rigidbody>())
            {
                Vector3 d = rb.worldCenterOfMass - center;
                float dist = Mathf.Max(0.5f, d.magnitude);
                if (dist > 14f) continue;
                rb.AddForce((d / dist + Vector3.up * 0.3f) * (140f / dist), ForceMode.Impulse);
            }
            _root.Toast("爆炸！");
        }

        public void LaunchPlayer()
        {
            var body = _root.Movement.Body;
            Vector3 dir = (Camera.main != null ? Camera.main.transform.forward : Vector3.forward) + Vector3.up;
            if (body != null)
            {
                body.AddForce(dir.normalized * _root.LaunchForce, ForceMode.Impulse);
            }
            _root.Toast("发射！");
        }

        // ---- water -----------------------------------------------------
        public void Flood(float height)
        {
            foreach (var w in GameReflect.FindComponents("waterScript"))
            {
                GameReflect.Set(w, "height", height);
            }
            _root.Toast("水位设为 " + height.ToString("0.0"));
        }

        // ---- discovery -------------------------------------------------
        public void HighlightAimed()
        {
            var aim = RayFromCamera(_root.AimDistance);
            if (aim == null)
            {
                _root.Toast("没有瞄准任何物体");
                return;
            }
            _root.Toast("目标: " + aim.name);
        }

        private GameObject RayFromCamera(float dist)
        {
            Camera cam = Camera.main;
            if (cam == null) return null;
            return Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, dist)
                ? hit.collider.gameObject
                : null;
        }

        public void ToggleChaos()
        {
            _chaos = !_chaos;
            _chaosTimer = 0f;
            _root.Toast(_chaos ? "混乱模式：开" : "混乱模式：关");
        }

        private bool _timeApplied;

        /// <summary>Re-assert the time scale after a scene load resets it.</summary>
        public void KeepTimeScale()
        {
            if (Mathf.Approximately(Time.timeScale, Mathf.Clamp(_root.TimeScale, 0.02f, 5f))) return;
            if (!_timeApplied && Mathf.Approximately(_root.TimeScale, 1f)) return;
            Time.timeScale = Mathf.Clamp(_root.TimeScale, 0.02f, 5f);
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
            _timeApplied = true;
        }

        public void Tick(float delta)
        {
            KeepTimeScale();
            if (!_chaos) return;
            _chaosTimer += delta;
            if (_chaosTimer < 3f) return;
            _chaosTimer = 0f;

            switch (_rng.Next(0, 6))
            {
                case 0:
                    _root.TimeScale = (float)(0.3 + _rng.NextDouble() * 2.0);
                    ApplyTimeScale();
                    break;
                case 1:
                    FireProjectiles(6, false);
                    break;
                case 2:
                    _root.Lights.SpawnPointLight();
                    break;
                case 3:
                    Explode();
                    break;
                case 4:
                    _root.LightColor = UnityEngine.Random.ColorHSV(0f, 1f, 0.8f, 1f, 0.7f, 1f);
                    _root.LightOverride = true;
                    break;
                case 5:
                    _root.Spawner.SpawnPrimitive((PrimitiveType)_rng.Next(0, 3));
                    break;
            }
        }
    }
}




