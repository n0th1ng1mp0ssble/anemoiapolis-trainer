using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AnemoiaTrainer
{
    /// <summary>
    /// Root behaviour. Lives on a DontDestroyOnLoad object so it survives scene
    /// transitions, rediscovers the player each scene, and draws the menu.
    /// </summary>
    public class TrainerRoot : MonoBehaviour
    {
        // ---- state exposed to the feature modules ----------------------
        public Component Player { get; private set; }
        public string PlayerTypeName { get; private set; }

        public float Speed = 6f;
        public float FlySpeed = 18f;
        public float Gravity = 22f;
        public bool Noclip;
        public bool FlyMode;

        public float LightIntensity = 1f;
        public Color LightColor = Color.white;
        public bool LightOverride;
        public float SpawnLightPower = 1f;
        public float Ambient = 1f;
        public float FogDensity = 0.02f;
        public bool FollowActive;

        public float Fov = 70f;
        public bool FovOverride;
        public float FarClip = 600f;
        public int FpsCap = 0;
        public bool VSync;
        public float RenderScale = 1f;
        public bool Shadows = true;
        public int AntiAliasing = 2;

        public float TimeScale = 1f;
        public float GhostAggression = 1f;
        public float GhostMinSpeed = 1.4f;
        public float GhostTurnSpeed = 2f;
        public float GhostMaxDistance = 30f;
        public float GhostRubberBand = 12f;
        public float GrappleRange = 25f;
        public float LaunchForce = 18f;
        public float SpawnScale = 1f;
        public bool FreezeClones = true;
        public float AimDistance = 30f;

        public Vector3 SavedPosition;
        public Quaternion SavedRotation;
        public bool HasSavedPosition;

        // ---- subsystems -----------------------------------------------
        public Movement Movement { get; private set; }
        public Lights Lights { get; private set; }
        public Graphics Graphics { get; private set; }
        public Spawner Spawner { get; private set; }
        public SceneSwitcher Scenes { get; private set; }
        public bool KeepGroundedWhileFlying = true;
        public Fun Fun { get; private set; }

        private Config _config;
        private string _rootDir;
        private string _logPath;

        private bool _menuOpen;
        private bool _hudVisible = true;
        private Rect _window = new Rect(30, 30, 430, 640);
        private int _tab;
        private float _toastUntil;
        private string _toastText = "";
        private readonly List<string> _log = new List<string>();

        private float _rediscoverTimer;
        private int _frame;

        // ------------------------------------------------------------------
        private static TrainerRoot _instance;

        public static bool Exists { get { return _instance != null; } }

        public static void Launch(string rootDir)
        {
            if (_instance != null) return;
            var go = new GameObject("AnemoiaTrainer");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<TrainerRoot>();
            _instance.Init(rootDir);
        }

        /// <summary>Called by the BepInEx plugin right after the component exists.</summary>
        public void LaunchFromPlugin(string rootDir)
        {
            _instance = this;
            Init(rootDir);
        }

        public static TrainerRoot Instance { get { return _instance; } }

        /// <summary>Driven by the BepInEx plugin's own Update (its object lives forever).</summary>
        public void PluginTick()
        {
            Update();
        }

        private void Init(string rootDir)
        {
            _rootDir = rootDir;
            _logPath = Path.Combine(rootDir, "trainer.log");
            LogLine("trainer initialising in " + rootDir);

            Movement = new Movement(this);
            Lights = new Lights(this);
            Graphics = new Graphics(this);
            Spawner = new Spawner(this);
            Scenes = new SceneSwitcher(this);
            Fun = new Fun(this);

            try
            {
                _config = new Config(Path.Combine(rootDir, "trainer.cfg"));
                LoadConfig(_config);
            }
            catch (Exception e)
            {
                LogLine("config load failed: " + e.Message);
            }

            Graphics.CaptureDefaults();
            RediscoverPlayer();
            Graphics.Apply();
            LogLine("trainer ready, player=" + (Player != null ? PlayerTypeName : "none"));

        }

        // ------------------------------------------------------------------
        // Lifecycle
        // ------------------------------------------------------------------
        private void Update()
        {
            _updateCalls++;
            try { UpdateInner(); }
            catch (Exception e) { LogOnce("Update", e); }
        }

        private int _updateCalls;

        private readonly System.Collections.Generic.List<Behaviour> _pausedInput = new System.Collections.Generic.List<Behaviour>();

        private void SetMenuOpen(bool open)
        {
            if (_menuOpen == open) return;
            _menuOpen = open;

            if (open)
            {
                PausePlayerInput();
                MouseFreedom.Release();
            }
            else
            {
                MouseFreedom.Restore();
                ResumePlayerInput();
            }
            LogLine(open ? "菜单已打开（鼠标已释放）" : "菜单已关闭（鼠标交还游戏）");
        }

        /// <summary>
        /// While the menu is open the game must not keep re-locking the cursor or
        /// reading mouse motion, otherwise the trainer and the player controller
        /// fight over input and neither responds.
        /// </summary>
        private void PausePlayerInput()
        {
            _pausedInput.Clear();
            var p = Player;
            if (p == null) return;
            foreach (var mb in p.GetComponents<Behaviour>())
            {
                if (mb == null || mb is TrainerRoot) continue;
                string n = mb.GetType().Name;
                if (n == "MouseLook" || n == "NewPlayerFPS" || n == "fpsCamera")
                {
                    if (mb.enabled)
                    {
                        mb.enabled = false;
                        _pausedInput.Add(mb);
                    }
                }
            }
        }

        private void ResumePlayerInput()
        {
            for (int i = 0; i < _pausedInput.Count; i++)
            {
                if (_pausedInput[i] != null) _pausedInput[i].enabled = true;
            }
            _pausedInput.Clear();
        }

        private void UpdateInner()
        {
            _frame++;
            MouseFreedom.Tick();
            _rediscoverTimer += Time.unscaledDeltaTime;
            if (_rediscoverTimer > 1.5f || Player == null)
            {
                _rediscoverTimer = 0f;
                if (Player == null)
                {
                    string before = PlayerTypeName;
                    RediscoverPlayer();
                    if (Player != null && before != PlayerTypeName)
                    {
                        LogLine("player found: " + PlayerTypeName + " in scene " +
                                SceneManager.GetActiveScene().name);
                    }
                    else if (Player != null && _frame % 60 == 0)
                    {
                        LogLine("player ok: " + PlayerTypeName + " at " +
                                Player.transform.position.ToString("0.0"));
                    }
                }
            }

            HandleHotkeys();
            try { Scenes.TrackScene(); } catch { }

            float dt = Time.unscaledDeltaTime;

            if (Noclip) Movement.ApplyNoclip(dt);
            else if (Movement.Body != null && Movement.Body.velocity.sqrMagnitude > 400f)
            {
                // recover from extreme launches
                Movement.Body.velocity = Vector3.ClampMagnitude(Movement.Body.velocity, 60f);
            }

            Lights.Tick();
            Lights.TickFollow();
            Fun.Tick(dt);

            if (FovOverride) Graphics.Apply();
        }

        private void LateUpdate()
        {
            try { LateUpdateInner(); }
            catch (Exception e) { LogOnce("LateUpdate", e); }
        }

        private readonly List<string> _reported = new List<string>();

        private void LogOnce(string where, Exception e)
        {
            string key = where + "|" + e.Message;
            if (_reported.Contains(key)) return;
            _reported.Add(key);
            LogLine("ERROR in " + where + ": " + e.Message);
        }

        private void LateUpdateInner()
        {
            // keep the render settings in sync with the sliders
            if (_frame % 30 == 0)
            {
                Lights.SetAmbient(Ambient);
                Graphics.ApplyRenderScale();
            }
        }

        private void RediscoverPlayer()
        {
            var candidates = new[]
            {
                "NewPlayerFPS", "fpsCamera", "PlayerControl", "Player", "playerMovement"
            };
            foreach (var name in candidates)
            {
                var c = GameReflect.FindComponent(name);
                if (c != null)
                {
                    Player = c;
                    PlayerTypeName = name;
                    return;
                }
            }
            // fall back to whatever the main camera is attached to
            var cam = Camera.main;
            if (cam != null && cam.transform.parent != null)
            {
                foreach (var mb in cam.transform.root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    var n = mb.GetType().Name;
                    if (n.Contains("Player") || n.Contains("player"))
                    {
                        Player = mb;
                        PlayerTypeName = n;
                        return;
                    }
                }
            }
            if (Player != null && ReferenceEquals(Player, null))
            {
                Player = null;
                PlayerTypeName = null;
            }
        }

        // ------------------------------------------------------------------
        // Hotkeys (edge triggered through legacy Input; the game reads its own
        // Input System actions, so polling here is side-effect free)
        // ------------------------------------------------------------------
        private void HandleHotkeys()
        {
            if (Pressed(TrainerKey.F1)) SetMenuOpen(!_menuOpen);
            if (Pressed(TrainerKey.F2)) _hudVisible = !_hudVisible;
            if (_menuOpen && Pressed(TrainerKey.Escape)) SetMenuOpen(false);

            if (Pressed(TrainerKey.F3)) ToggleNoclip();
            if (Pressed(TrainerKey.F4)) ToggleNoclip();
            if (Pressed(TrainerKey.F5)) Movement.SavePosition();
            if (Pressed(TrainerKey.F6)) Lights.SpawnPointLight();
            if (Pressed(TrainerKey.F7)) Lights.SpawnFollowLight();
            if (Pressed(TrainerKey.F8)) Spawner.CloneAimed();
            if (Pressed(TrainerKey.F9)) Movement.LoadPosition();
            if (Pressed(TrainerKey.F10)) Fun.ToggleChaos();
            if (Pressed(TrainerKey.F11)) Spawner.DeleteLast();
            if (Pressed(TrainerKey.F12)) Scenes.GoMainMenu();

            // letter-key aliases so the trainer works even where the F row is
            // filtered by the engine
            if (Pressed(TrainerKey.KeyM)) SetMenuOpen(!_menuOpen);
            if (Pressed(TrainerKey.KeyF)) ToggleNoclip();
            if (Pressed(TrainerKey.KeyG)) Spawner.CloneAimed();
            if (Pressed(TrainerKey.KeyB)) Spawner.DeleteLast();
            if (Pressed(TrainerKey.KeyN)) Scenes.GoMainMenu();
            if (Pressed(TrainerKey.KeyH)) Fun.ToggleChaos();
            if (Pressed(TrainerKey.KeyK)) Lights.SpawnPointLight();
            if (Pressed(TrainerKey.KeyJ)) Lights.SpawnFollowLight();
            if (Pressed(TrainerKey.KeyP)) Movement.SavePosition();
            if (Pressed(TrainerKey.KeyO)) Movement.LoadPosition();

            if (Pressed(TrainerKey.PageUp)) Movement.StepUp(1.5f);
            if (Pressed(TrainerKey.PageDown)) Movement.StepUp(-1.5f);
            if (Pressed(TrainerKey.Insert)) TeleportForward(8f);
            if (Pressed(TrainerKey.Home)) TeleportForward(30f);

            if (Pressed(TrainerKey.Delete)) Spawner.ClearAll();
            if (Pressed(TrainerKey.End)) Lights.ClearSpawned();

            if (Pressed(TrainerKey.LeftBracket)) AdjustSpeed(-0.5f);
            if (Pressed(TrainerKey.RightBracket)) AdjustSpeed(0.5f);
        }

        private static bool Pressed(TrainerKey k)
        {
            return TrainerInput.Pressed(k);
        }

        private void AdjustSpeed(float delta)
        {
            Speed = Mathf.Clamp(Speed + delta, 0.2f, 80f);
            Movement.ApplySpeed();
            Toast("速度 " + Speed.ToString("0.0"));
        }

        private void TeleportForward(float distance)
        {
            Movement.TeleportToAim(distance);
            Toast("已向前传送");
        }

        public void FlyToAim()
        {
            if (!Noclip)
            {
                Noclip = true;
                Movement.EnableNoclip();
            }
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 target = cam.transform.position + cam.transform.forward * 6f;
            Vector3 delta = target - Movement.Position;
            Movement.MovePlayerTo(Movement.Position + delta);
            Toast("已飞到准星前方");
        }

        /// <summary>Called when the player vanished mid-noclip (scene change).</summary>
        public void OnNoclipLost()
        {
            if (!Noclip) return;
            Noclip = false;
            FlyMode = false;
            LogLine("玩家对象消失，已自动关闭穿墙");
        }

        public void ToggleNoclip()
        {
            Noclip = !Noclip;
            if (Noclip)
            {
                Movement.EnableNoclip();
            }
            else
            {
                FlyMode = false;
                Movement.DisableNoclip();
            }
            Toast(Noclip ? "穿墙：开（WASD 平移 / Space 上 / Ctrl 下 / Shift 加速）" : "穿墙：关");
        }

        public void ToggleFly()
        {
            ToggleNoclip();
        }

        public float SpeedScale()
        {
            return Mathf.Max(0.1f, Speed / 6f);
        }

        // ------------------------------------------------------------------
        // UI
        // ------------------------------------------------------------------
        public void Toast(string msg)
        {
            _toastText = msg;
            _toastUntil = Time.unscaledTime + 2.5f;
            LogLine(msg);
        }

        public void LogLine(string msg)
        {
            string line = DateTime.Now.ToString("HH:mm:ss") + "  " + msg;
            _log.Add(line);
            if (_log.Count > 200) _log.RemoveAt(0);
            try { File.AppendAllText(_logPath, line + "\n", new System.Text.UTF8Encoding(true)); }
            catch { }
            if (TrainerPlugin.Log != null)
            {
                try { TrainerPlugin.Log.LogMessage(msg); }
                catch { }
            }
            Debug.Log("[Trainer] " + msg);
        }

        private void OnGUI()
        {
            try { OnGuiInner(); }
            catch (Exception e) { LogOnce("OnGUI", e); }
        }

        private void OnGuiInner()
        {
            EnsureStyle();

            if (_hudVisible)
            {
                GUI.Label(new Rect(12, 8, 900, 22), "Anemoiapolis Trainer  |  " + L.T("hud"));
            }

            if (Time.unscaledTime < _toastUntil)
            {
                GUI.Label(new Rect(Screen.width / 2f - 260, Screen.height - 80, 520, 30),
                    _toastText, _center);
            }

            if (_menuOpen)
            {
                _window = GUI.Window(0x7A11, _window, DrawWindow,
                    L.T("title") + "   (M " + L.T("close") + ")");
            }
        }

        private GUIStyle _center;

        private void EnsureStyle()
        {
            if (_center != null) return;
            _center = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 16
            };
            _center.normal.textColor = Color.yellow;
        }

        private void DrawWindow(int id)
        {
            GUILayout.BeginVertical();

            string scene = SceneManager.GetActiveScene().name;
            GUILayout.Label(L.T("scene") + ": " + scene + "    " + L.T("player") + ": " +
                            (Player != null ? PlayerTypeName : L.T("notfound")));
            GUILayout.Label(L.T("pos") + ": " + Movement.Position.ToString("0.0"));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("lan") + ": " + (L.English ? "EN" : "中文"), GUILayout.Width(90)))
            {
                L.English = !L.English;
                if (_config != null) { _config.Set("language", L.English ? "en" : "zh"); _config.Save(); }
            }
            GUILayout.Label(Noclip ? "[NOCLIP]" : "", GUILayout.Width(80));
            GUILayout.EndHorizontal();

            _tab = GUILayout.Toolbar(_tab, new[]
            {
                L.T("tab.move"), L.T("tab.light"), L.T("tab.gfx"),
                L.T("tab.spawn"), L.T("tab.scene"), L.T("tab.fun")
            });

            switch (_tab)
            {
                case 0: DrawMovement(); break;
                case 1: DrawLights(); break;
                case 2: DrawGraphics(); break;
                case 3: DrawSpawn(); break;
                case 4: DrawScenes(); break;
                case 5: DrawFun(); break;
            }

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("save"))) SaveConfig();
            if (GUILayout.Button(L.T("reset"))) ResetAll();
            GUILayout.EndHorizontal();

            GUILayout.EndVertical();
            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }

        private void DrawMovement()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Noclip ? L.T("noclip.off") : L.T("noclip.on"))) ToggleNoclip();
            if (GUILayout.Button(L.T("fly.aim"))) FlyToAim();
            GUILayout.EndHorizontal();

            if (Noclip) GUILayout.Label(L.T("noclip.hint"));

            GUILayout.Label(L.T("speed") + ": " + Speed.ToString("0.0"));
            Speed = GUILayout.HorizontalSlider(Speed, 0.2f, 40f);
            if (GUILayout.Button(L.T("speed.apply"))) Movement.ApplySpeed();

            GUILayout.Label(L.T("flyspeed") + ": " + FlySpeed.ToString("0.0"));
            FlySpeed = GUILayout.HorizontalSlider(FlySpeed, 2f, 80f);

            GUILayout.Label(L.T("gravity") + ": " + Gravity.ToString("0.0"));
            Gravity = GUILayout.HorizontalSlider(Gravity, 0f, 60f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("gravity.apply"))) Movement.ApplyGravity();
            if (GUILayout.Button(L.T("gravity.zero"))) { Gravity = 0f; Movement.ApplyGravity(); }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("pos.save"))) Movement.SavePosition();
            if (GUILayout.Button(L.T("pos.load"))) Movement.LoadPosition();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("tp8"))) TeleportForward(8f);
            if (GUILayout.Button(L.T("tp30"))) TeleportForward(30f);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("up"))) Movement.StepUp(1.5f);
            if (GUILayout.Button(L.T("down"))) Movement.StepUp(-1.5f);
            GUILayout.EndHorizontal();
        }

        private void DrawLights()
        {
            GUILayout.Label(L.T("light.count") + ": " + Lights.Scene.Count +
                            "    " + L.T("light.placed") + ": " + Lights.Spawned.Count);

            bool ov = GUILayout.Toggle(LightOverride, L.T("light.override"));
            if (ov != LightOverride)
            {
                LightOverride = ov;
                if (!ov) Lights.ReleaseOverrides();
            }

            GUILayout.Label(L.T("light.intensity") + ": " + LightIntensity.ToString("0.00"));
            LightIntensity = GUILayout.HorizontalSlider(LightIntensity, 0f, 5f);

            GUILayout.Label(L.T("light.red"));
            LightColor.r = GUILayout.HorizontalSlider(LightColor.r, 0f, 1f);
            GUILayout.Label(L.T("light.green"));
            LightColor.g = GUILayout.HorizontalSlider(LightColor.g, 0f, 1f);
            GUILayout.Label(L.T("light.blue"));
            LightColor.b = GUILayout.HorizontalSlider(LightColor.b, 0f, 1f);
            GUILayout.Label(L.T("light.color") + ": " + ColorUtility.ToHtmlStringRGB(LightColor));

            GUILayout.Label(L.T("light.newpower") + ": " + SpawnLightPower.ToString("0.0"));
            SpawnLightPower = GUILayout.HorizontalSlider(SpawnLightPower, 0.1f, 5f);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("light.point"))) Lights.SpawnPointLight();
            if (GUILayout.Button(L.T("light.spot"))) Lights.SpawnSpotLight();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("light.follow"))) Lights.SpawnFollowLight();
            if (GUILayout.Button(L.T("light.clear"))) Lights.ClearSpawned();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("light.off"))) Lights.RemoveSceneLights();
            if (GUILayout.Button(L.T("light.on"))) Lights.EnableSceneLights();
            GUILayout.EndHorizontal();

            GUILayout.Label(L.T("light.ambient") + ": " + Ambient.ToString("0.00"));
            Ambient = GUILayout.HorizontalSlider(Ambient, 0f, 4f);
            if (GUILayout.Button(L.T("light.applyamb"))) Lights.SetAmbient(Ambient);

            GUILayout.Label(L.T("light.fog") + ": " + FogDensity.ToString("0.000"));
            FogDensity = GUILayout.HorizontalSlider(FogDensity, 0f, 0.2f);
            if (GUILayout.Button(L.T("light.applyfog"))) Graphics.ApplyFogDensity(FogDensity);
        }

        private void DrawGraphics()
        {
            GUILayout.Label(L.T("gfx.fov") + ": " + Fov.ToString("0"));
            Fov = GUILayout.HorizontalSlider(Fov, 30f, 140f);
            FovOverride = GUILayout.Toggle(FovOverride, L.T("gfx.fovoverride"));
            if (GUILayout.Button(L.T("gfx.fovreset"))) Graphics.ResetFov();

            GUILayout.Label(L.T("gfx.far") + ": " + FarClip.ToString("0"));
            FarClip = GUILayout.HorizontalSlider(FarClip, 50f, 3000f);

            GUILayout.Label(L.T("gfx.scale") + ": " + RenderScale.ToString("0.00"));
            RenderScale = GUILayout.HorizontalSlider(RenderScale, 0.4f, 1f);
            if (GUILayout.Button(L.T("gfx.scaleapply"))) Graphics.ApplyRenderScale();

            GUILayout.Label(L.T("gfx.fps") + ": " +
                            (FpsCap <= 0 ? L.T("gfx.unlimited") : FpsCap.ToString()));
            FpsCap = Mathf.RoundToInt(GUILayout.HorizontalSlider(FpsCap, 0f, 360f) / 30f) * 30;

            bool vs = GUILayout.Toggle(VSync, L.T("gfx.vsync"));
            if (vs != VSync) { VSync = vs; Graphics.Apply(); }

            bool sh = GUILayout.Toggle(Shadows, L.T("gfx.shadows"));
            if (sh != Shadows) { Shadows = sh; Graphics.ApplyShadows(sh); }

            GUILayout.Label(L.T("gfx.aa"));
            int aa = GUILayout.Toolbar(AntiAliasing,
                new[] { L.T("gfx.aa0"), "FXAA", "TAA", "SMAA" });
            if (aa != AntiAliasing) { AntiAliasing = aa; Graphics.SetAA(aa); }

            if (GUILayout.Button(L.T("gfx.apply"))) Graphics.Apply();
        }

        private void DrawSpawn()
        {
            GUILayout.Label(L.T("spawn.count") + ": " + Spawner.Count);
            GUILayout.Label(L.T("spawn.aim") + ": " +
                            (string.IsNullOrEmpty(Spawner.LastAimInfo) ? L.T("spawn.none") : Spawner.LastAimInfo));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("spawn.refresh"))) Spawner.AimedObject();
            if (GUILayout.Button(L.T("spawn.clone")))
            {
                Spawner.AimedObject();
                Spawner.CloneAimed();
            }
            GUILayout.EndHorizontal();

            GUILayout.Label(L.T("spawn.scale") + ": " + SpawnScale.ToString("0.0"));
            SpawnScale = GUILayout.HorizontalSlider(SpawnScale, 0.1f, 5f);
            FreezeClones = GUILayout.Toggle(FreezeClones, L.T("spawn.freeze"));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("spawn.cube"))) Spawner.SpawnPrimitive(PrimitiveType.Cube);
            if (GUILayout.Button(L.T("spawn.sphere"))) Spawner.SpawnPrimitive(PrimitiveType.Sphere);
            if (GUILayout.Button(L.T("spawn.cylinder"))) Spawner.SpawnPrimitive(PrimitiveType.Cylinder);
            GUILayout.EndHorizontal();

            GUILayout.Label(L.T("spawn.props") + ":");
            var cands = Spawner.Candidates;
            if (cands == null || cands.Length == 0)
            {
                GUILayout.Label(L.T("spawn.noprops"));
            }
            else
            {
                for (int i = 0; i < cands.Length; i += 3)
                {
                    GUILayout.BeginHorizontal();
                    for (int j = i; j < i + 3 && j < cands.Length; j++)
                    {
                        if (GUILayout.Button(cands[j])) Spawner.SpawnFromScene(cands[j]);
                    }
                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("spawn.rot"))) Spawner.RotateLast(90f);
            if (GUILayout.Button(L.T("spawn.big"))) Spawner.ScaleLast(1.2f);
            if (GUILayout.Button(L.T("spawn.small"))) Spawner.ScaleLast(0.8f);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("spawn.del"))) Spawner.DeleteLast();
            if (GUILayout.Button(L.T("spawn.delaim"))) Spawner.DeleteAimed();
            if (GUILayout.Button(L.T("spawn.clear"))) Spawner.ClearAll();
            GUILayout.EndHorizontal();
        }

        private Vector2 _sceneScroll;
        private string _sceneFilter = "";

        private void DrawScenes()
        {
            GUILayout.Label(L.T("lvl.current") + ": " + Scenes.Current);
            GUILayout.Label(L.T("lvl.status") + ": " + Scenes.Status);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("lvl.rescan"))) Scenes.Refresh();
            if (GUILayout.Button(L.T("lvl.prev"))) Scenes.GoPrevious();
            if (GUILayout.Button(L.T("lvl.next"))) Scenes.GoNext();
            GUILayout.EndHorizontal();
            if (GUILayout.Button(L.T("lvl.menu"))) Scenes.GoMainMenu();

            GUILayout.Space(4);
            GUILayout.Label(L.T("lvl.filter"));
            _sceneFilter = GUILayout.TextField(_sceneFilter ?? "", 24);

            GUILayout.Label(L.T("lvl.list"));
            _sceneScroll = GUILayout.BeginScrollView(_sceneScroll, GUILayout.Height(230));
            var list = Scenes.Scenes;
            int shown = 0;
            for (int i = 0; i < list.Count; i++)
            {
                string name = list[i];
                if (!string.IsNullOrEmpty(_sceneFilter) &&
                    name.IndexOf(_sceneFilter, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }
                shown++;
                string label = (name == Scenes.Current ? "> " : "  ") + name;
                if (GUILayout.Button(label)) Scenes.GoToLevel(name);
            }
            if (shown == 0) GUILayout.Label(L.T("lvl.empty"));
            GUILayout.EndScrollView();
        }

        private void DrawFun()
        {
            GUILayout.Label(L.T("fun.timescale") + ": " + TimeScale.ToString("0.00"));
            TimeScale = GUILayout.HorizontalSlider(TimeScale, 0.05f, 4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("fun.applytime"))) Fun.ApplyTimeScale();
            if (GUILayout.Button(L.T("fun.normaltime"))) Fun.ResetTime();
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            GUILayout.Label(L.T("fun.ghost"));
            GUILayout.Label(L.T("fun.aggr") + ": " + GhostAggression.ToString("0.0"));
            GhostAggression = GUILayout.HorizontalSlider(GhostAggression, 0f, 5f);
            GUILayout.Label(L.T("fun.minspeed") + ": " + GhostMinSpeed.ToString("0.0"));
            GhostMinSpeed = GUILayout.HorizontalSlider(GhostMinSpeed, 0f, 10f);
            GUILayout.Label(L.T("fun.turn") + ": " + GhostTurnSpeed.ToString("0.0"));
            GhostTurnSpeed = GUILayout.HorizontalSlider(GhostTurnSpeed, 0f, 10f);
            GUILayout.Label(L.T("fun.dist") + ": " + GhostMaxDistance.ToString("0"));
            GhostMaxDistance = GUILayout.HorizontalSlider(GhostMaxDistance, 1f, 100f);
            GUILayout.Label(L.T("fun.rubber") + ": " + GhostRubberBand.ToString("0"));
            GhostRubberBand = GUILayout.HorizontalSlider(GhostRubberBand, 0f, 60f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("fun.apply"))) Fun.ApplyGhostTuning();
            if (GUILayout.Button(L.T("fun.freeze"))) Fun.FreezeGhosts();
            if (GUILayout.Button(L.T("fun.summon"))) Fun.SummonGhostToPlayer();
            GUILayout.EndHorizontal();

            GUILayout.Label(L.T("fun.grapple") + ": " + GrappleRange.ToString("0"));
            GrappleRange = GUILayout.HorizontalSlider(GrappleRange, 5f, 200f);
            if (GUILayout.Button(L.T("fun.applygrapple"))) Fun.ApplyGrapple();

            GUILayout.Label(L.T("fun.launchforce") + ": " + LaunchForce.ToString("0"));
            LaunchForce = GUILayout.HorizontalSlider(LaunchForce, 5f, 60f);
            if (GUILayout.Button(L.T("fun.launch"))) Fun.LaunchPlayer();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("fun.fire"))) Fun.FireProjectiles(8, true);
            if (GUILayout.Button(L.T("fun.spray"))) Fun.FireProjectiles(30, false);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("fun.ragdoll"))) Fun.Ragdoll();
            if (GUILayout.Button(L.T("fun.unragdoll"))) Fun.UndoRagdoll();
            if (GUILayout.Button(L.T("fun.explode"))) Fun.Explode();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(L.T("fun.flood"))) Fun.Flood(1.5f);
            if (GUILayout.Button(L.T("fun.drain"))) Fun.Flood(0f);
            if (GUILayout.Button(L.T("fun.inspect"))) Fun.HighlightAimed();
            GUILayout.EndHorizontal();
            if (GUILayout.Button(L.T("fun.chaos"))) Fun.ToggleChaos();
        }

        private void LoadConfig(Config c)
        {
            Speed = c.GetFloat("speed", Speed);
            FlySpeed = c.GetFloat("flySpeed", FlySpeed);
            Gravity = c.GetFloat("gravity", Gravity);
            LightIntensity = c.GetFloat("lightIntensity", LightIntensity);
            SpawnLightPower = c.GetFloat("spawnLightPower", SpawnLightPower);
            Fov = c.GetFloat("fov", Fov);
            FarClip = c.GetFloat("farClip", FarClip);
            FpsCap = c.GetInt("fpsCap", FpsCap);
            VSync = c.GetBool("vsync", VSync);
            RenderScale = c.GetFloat("renderScale", RenderScale);
            Shadows = c.GetBool("shadows", Shadows);
            SpawnScale = c.GetFloat("spawnScale", SpawnScale);
            GrappleRange = c.GetFloat("grappleRange", GrappleRange);
            LaunchForce = c.GetFloat("launchForce", LaunchForce);
            string envLang = System.Environment.GetEnvironmentVariable("TRAINER_LANG");
            L.English = (!string.IsNullOrEmpty(envLang) ? envLang : c.GetString("language", "zh")) == "en";
        }

        private void SaveConfig()
        {
            if (_config == null) return;
            _config.Set("speed", Speed);
            _config.Set("flySpeed", FlySpeed);
            _config.Set("gravity", Gravity);
            _config.Set("lightIntensity", LightIntensity);
            _config.Set("spawnLightPower", SpawnLightPower);
            _config.Set("fov", Fov);
            _config.Set("farClip", FarClip);
            _config.Set("fpsCap", FpsCap);
            _config.Set("vsync", VSync ? 1 : 0);
            _config.Set("renderScale", RenderScale);
            _config.Set("shadows", Shadows ? 1 : 0);
            _config.Set("spawnScale", SpawnScale);
            _config.Set("grappleRange", GrappleRange);
            _config.Set("launchForce", LaunchForce);
            _config.Set("language", L.English ? "en" : "zh");
            _config.Save();
            Toast("设置已保存到 trainer.cfg");
        }

        private void ResetAll()
        {
            Noclip = false;
            FlyMode = false;
            Movement.DisableNoclip();
            Speed = 6f;
            Gravity = 22f;
            Movement.ApplySpeed();
            Movement.ApplyGravity();
            LightOverride = false;
            Lights.ReleaseOverrides();
            TimeScale = 1f;
            Fun.ResetTime();
            Graphics.ResetFov();
            Graphics.ApplyRenderScale();
            Graphics.Apply();
            Toast("已重置");
        }
    }
}






