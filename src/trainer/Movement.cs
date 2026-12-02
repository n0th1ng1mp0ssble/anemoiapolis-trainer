using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnemoiaTrainer
{
    /// <summary>
    /// Movement features: noclip / fly / speed / gravity / teleport.
    ///
    /// Noclip does not merely switch off rigidbody gravity: the game's own
    /// controller (NewPlayerFPS) keeps driving gravity and collision while it
    /// is enabled, so noclip disables that controller outright and moves the
    /// rigidbody itself. Keys are read through the new Input System because the
    /// game ships with the legacy input manager disabled.
    /// </summary>
    public sealed class Movement
    {
        private readonly TrainerRoot _root;

        // noclip bookkeeping
        private bool _noclipActive;
        private readonly List<KeyValuePair<Behaviour, bool>> _suspended = new List<KeyValuePair<Behaviour, bool>>();
        private RigidbodyConstraints _savedConstraints;
        private float _savedDrag;
        private float _savedAngularDrag;
        private float _savedGravity = 22f;
        private float _savedInputGravity = 22f;
        private bool _savedGravityKnown;
        private float _movedDistance;
        private float _logTimer;

        public Movement(TrainerRoot root)
        {
            _root = root;
        }

        public Component Player { get { return _root.Player; } }

        public Transform PlayerTransform
        {
            get { return Player != null ? Player.transform : null; }
        }

        public Rigidbody Body
        {
            get
            {
                var t = PlayerTransform;
                return t == null ? null : t.GetComponent<Rigidbody>();
            }
        }

        public bool NoclipActive { get { return _noclipActive; } }

        // ---- speed ---------------------------------------------------
        private const float VanillaRunMultiplier = 1.6f;

        public void ApplySpeed()
        {
            var p = Player;
            if (p == null) return;
            GameReflect.Set(p, "speed", _root.Speed);
            GameReflect.Set(p, "runMultiplier", VanillaRunMultiplier * _root.SpeedScale());
            GameReflect.Set(p, "moveSpeed", _root.Speed);
            var wheel = GameReflect.FindComponent("wheelDirectional");
            if (wheel != null) GameReflect.Set(wheel, "defaultWalkSpeed", _root.Speed);
        }

        // ---- gravity -------------------------------------------------
        public void ApplyGravity()
        {
            var p = Player;
            if (p == null) return;
            GameReflect.Set(p, "gravity", _root.Gravity);
            GameReflect.Set(p, "inputGravity", _root.Gravity);
        }

        // ---- noclip --------------------------------------------------
        public void EnableNoclip()
        {
            if (_noclipActive) return;
            var body = Body;
            if (body == null) return;

            _noclipActive = true;

            // suspend the game's controller so it cannot re-apply gravity,
            // ground checks or collision resolution
            _suspended.Clear();
            var p = Player;
            if (p != null)
            {
                Suspend(p as Behaviour);
                foreach (var mb in p.GetComponents<Behaviour>())
                {
                    string n = mb.GetType().Name;
                    if (n == "NewPlayerFPS" || n == "MouseLook" || n.Contains("Player"))
                    {
                        Suspend(mb);
                    }
                }
            }

            // snapshot the controller's gravity values so they can be put back
            _savedGravityKnown = false;
            if (p != null)
            {
                object g = GameReflect.Get(p, "gravity");
                float gf;
                if (g is float) { gf = (float)g; _savedGravity = gf; _savedGravityKnown = true; }
                object ig = GameReflect.Get(p, "inputGravity");
                if (ig is float) { _savedInputGravity = (float)ig; }
                else { _savedInputGravity = _savedGravity; }
            }

            _savedConstraints = body.constraints;
            _savedDrag = body.drag;
            _savedAngularDrag = body.angularDrag;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.useGravity = false;
            body.drag = 0f;
            body.angularDrag = 0f;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = false;

            _root.Toast("穿墙开启：WASD 平移 / Q 上升 / E 下降 / Shift 加速");
        }

        public void DisableNoclip()
        {
            if (!_noclipActive) return;
            _noclipActive = false;

            // re-enable whatever we switched off
            for (int i = 0; i < _suspended.Count; i++)
            {
                var b = _suspended[i].Key;
                if (b != null) b.enabled = _suspended[i].Value;
            }
            _suspended.Clear();

            // safety net: the player may have been replaced since noclip began,
            // leaving the controller disabled with no tracked handle. Re-enable
            // the known controller types by lookup so movement always comes back.
            foreach (var c in GameReflect.FindComponents("NewPlayerFPS"))
            {
                var b = c as Behaviour;
                if (b != null && !b.enabled) b.enabled = true;
            }
            foreach (var c in GameReflect.FindComponents("MouseLook"))
            {
                var b = c as Behaviour;
                if (b != null && !b.enabled) b.enabled = true;
            }

            var body = Body;
            if (body != null)
            {
                body.isKinematic = false;
                body.constraints = _savedConstraints;
                body.drag = _savedDrag;
                body.angularDrag = _savedAngularDrag;
                body.useGravity = true;
                body.velocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }

            // restore the controller's gravity fields (it keeps re-applying them)
            var p = Player;
            if (p != null)
            {
                if (_savedGravityKnown) GameReflect.Set(p, "gravity", _savedGravity);
                GameReflect.Set(p, "inputGravity", _savedInputGravity);
            }
            _root.Toast("穿墙关闭");
        }

        private void Suspend(Behaviour b)
        {
            if (b == null) return;
            if (b is TrainerRoot) return;
            for (int i = 0; i < _suspended.Count; i++)
            {
                if (ReferenceEquals(_suspended[i].Key, b)) return;   // already tracked
            }
            _suspended.Add(new KeyValuePair<Behaviour, bool>(b, b.enabled));
            b.enabled = false;
        }

        public void ApplyNoclip(float deltaTime)
        {
            if (!_noclipActive) return;

            var body = Body;
            var t = PlayerTransform;
            if (body == null || t == null)
            {
                // player object went away (scene change): stop cleanly
                DisableNoclip();
                _root.OnNoclipLost();
                return;
            }

            Camera cam = Camera.main;
            Vector3 fwd = cam != null ? cam.transform.forward : t.forward;
            Vector3 right = cam != null ? cam.transform.right : t.right;

            Vector3 dir = Vector3.zero;
            if (TrainerInput.Held(TrainerKey.W)) dir += fwd;
            if (TrainerInput.Held(TrainerKey.S)) dir -= fwd;
            if (TrainerInput.Held(TrainerKey.D)) dir += right;
            if (TrainerInput.Held(TrainerKey.A)) dir -= right;
            if (TrainerInput.Held(TrainerKey.Q)) dir += Vector3.up;
            if (TrainerInput.Held(TrainerKey.E)) dir -= Vector3.up;

            float speed = _root.FlySpeed;
            if (TrainerInput.Held(TrainerKey.LeftShift)) speed *= 3f;

            if (dir.sqrMagnitude > 0.0001f)
            {
                Vector3 step = dir.normalized * speed * deltaTime;
                body.MovePosition(body.position + step);
                _movedDistance += step.magnitude;
            }

            // light telemetry so the log proves noclip is translating the player
            _logTimer += deltaTime;
            if (_logTimer > 10f)
            {
                _logTimer = 0f;
                _root.LogLine("穿墙中 pos=" + t.position.ToString("0.0") +
                              " 累计移动=" + _movedDistance.ToString("0") + "m");
            }

            // keep the camera glued to the body and stop any residual fall
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.useGravity = false;

            // level the body so upward motion does not drift
            t.rotation = Quaternion.Euler(0f, t.eulerAngles.y, 0f);

            // keep the (disabled) controller thinking it is grounded so that
            // re-enabling it does not snap the player downward
            if (_root.KeepGroundedWhileFlying && Player != null)
            {
                GameReflect.Set(Player, "isGrounded", true);
            }
        }

        // ---- teleport -------------------------------------------------
        public void TeleportToAim(float distance)
        {
            var p = Player;
            var body = Body;
            Camera cam = Camera.main;
            if (p == null || cam == null) return;

            Vector3 target = cam.transform.position + cam.transform.forward * distance;
            RaycastHit hit;
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, distance))
            {
                target = hit.point + hit.normal * 0.6f;
            }
            MovePlayerTo(target);
        }

        public void MovePlayerTo(Vector3 target)
        {
            var body = Body;
            var t = PlayerTransform;
            if (t == null) return;
            if (body != null)
            {
                body.velocity = Vector3.zero;
                body.position = target;
            }
            t.position = target;
        }

        public void SavePosition()
        {
            var t = PlayerTransform;
            if (t == null) return;
            _root.SavedPosition = t.position;
            _root.SavedRotation = t.rotation;
            _root.HasSavedPosition = true;
            _root.Toast("已记录当前位置");
        }

        public void LoadPosition()
        {
            if (!_root.HasSavedPosition) return;
            MovePlayerTo(_root.SavedPosition);
            _root.Toast("已返回记录位置");
        }

        public void StepUp(float height)
        {
            var t = PlayerTransform;
            if (t == null) return;
            MovePlayerTo(t.position + Vector3.up * height);
        }

        public Vector3 Position
        {
            get
            {
                var t = PlayerTransform;
                return t == null ? Vector3.zero : t.position;
            }
        }
    }
}


