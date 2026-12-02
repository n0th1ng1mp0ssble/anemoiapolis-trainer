using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace AnemoiaTrainer
{
    /// <summary>
    /// Light control: enumerate scene lights, override their colour/intensity,
    /// add new lights at the crosshair, and drive global/ambient intensity.
    /// </summary>
    public sealed class Lights
    {
        private readonly TrainerRoot _root;
        private readonly List<Light> _spawned = new List<Light>();
        private readonly Dictionary<Light, Color> _originalColors = new Dictionary<Light, Color>();
        private readonly Dictionary<Light, float> _originalIntensity = new Dictionary<Light, float>();
        private Light _follow;

        public Lights(TrainerRoot root)
        {
            _root = root;
        }

        private const int ScanInterval = 120;
        private int _frame;
        private List<Light> _scene = new List<Light>();

        public IReadOnlyList<Light> Scene => _scene;
        public IReadOnlyList<Light> Spawned => _spawned;

        public void Tick()
        {
            _frame++;
            if (_frame % ScanInterval == 0)
            {
                _scene = new List<Light>(UnityEngine.Object.FindObjectsOfType<Light>());
            }

            if (!_root.LightOverride) return;

            // scene lights are only rewritten a few times per second; touching
            // dozens of lights every frame costs more than it gains
            bool push = (_frame % 10) == 0;
            foreach (var l in _scene)
            {
                if (l == null) continue;
                if (!_originalColors.ContainsKey(l))
                {
                    _originalColors[l] = l.color;
                    _originalIntensity[l] = l.intensity;
                }
                if (!push) continue;
                l.color = _root.LightColor;
                l.intensity = Mathf.Max(0.01f, _originalIntensity[l] * _root.LightIntensity);
            }
            foreach (var l in _spawned)
            {
                if (l == null) continue;
                l.color = _root.LightColor;
                l.intensity = _root.LightIntensity * 4f;
            }
        }

        /// <summary>Restore original colours when the override is switched off.</summary>
        public void ReleaseOverrides()
        {
            foreach (var kv in _originalColors)
            {
                if (kv.Key == null) continue;
                kv.Key.color = kv.Value;
                float i;
                if (_originalIntensity.TryGetValue(kv.Key, out i)) kv.Key.intensity = i;
            }
            _originalColors.Clear();
            _originalIntensity.Clear();
        }

        public void SetAmbient(float intensity)
        {
            RenderSettings.ambientIntensity = intensity;
        }

        public void SetSkyTint(Color c)
        {
            RenderSettings.ambientLight = c;
        }

        // ---- spawning -------------------------------------------------
        private Vector3 SpawnPoint(float distance)
        {
            Camera cam = Camera.main;
            if (cam == null) return _root.Movement.Position + Vector3.up;
            RaycastHit hit;
            Vector3 origin = cam.transform.position + cam.transform.forward * 0.4f;
            if (Physics.Raycast(origin, cam.transform.forward, out hit, distance))
            {
                return hit.point + hit.normal * 0.2f;
            }
            return cam.transform.position + cam.transform.forward * distance;
        }

        private Light CreateLight(Vector3 pos, LightType type, Color color, float range, float intensity)
        {
            var go = new GameObject("Trainer Light");
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            ConfigureHDRP(l);
            return l;
        }

        /// <summary>
        /// HDRP punctual lights carry their real intensity in HDAdditionalLightData.
        /// </summary>
        private static void ConfigureHDRP(Light l)
        {
            try
            {
                if (!l.TryGetComponent(out HDAdditionalLightData hd))
                {
                    hd = l.gameObject.AddComponent<HDAdditionalLightData>();
                }
                hd.intensity = Mathf.Max(10f, l.intensity * 400f);
                hd.enableSpotReflector = false;
                hd.affectDiffuse = true;
                hd.affectSpecular = true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Trainer] HDRP light setup skipped: " + e.Message);
            }
        }

        public void SpawnPointLight()
        {
            var l = CreateLight(SpawnPoint(4f), LightType.Point, _root.LightColor,
                12f, 3f * _root.SpawnLightPower);
            _spawned.Add(l);
            _root.Toast("已放置点光源");
        }

        public void SpawnSpotLight()
        {
            var l = CreateLight(SpawnPoint(3f), LightType.Spot, _root.LightColor,
                25f, 4f * _root.SpawnLightPower);
            l.spotAngle = 55f;
            Camera cam = Camera.main;
            if (cam != null) l.transform.rotation = cam.transform.rotation;
            try
            {
                l.transform.Rotate(Vector3.right, 90f, Space.Self);
            }
            catch { }
            _spawned.Add(l);
            _root.Toast("已放置聚光灯");
        }

        public void SpawnFollowLight()
        {
            if (_follow != null) return;
            _follow = CreateLight(_root.Movement.Position + Vector3.up * 2f, LightType.Point,
                _root.LightColor, 14f, 2.5f * _root.SpawnLightPower);
            _spawned.Add(_follow);
            _root.Toast("随身光源已开启");
        }

        public void TickFollow()
        {
            if (_follow == null) return;
            _root.FollowActive = true;
            _follow.transform.position = _root.Movement.Position + Vector3.up * 2.2f;
        }

        public void ClearSpawned()
        {
            foreach (var l in _spawned)
            {
                if (l != null) UnityEngine.Object.Destroy(l.gameObject);
            }
            _spawned.Clear();
            _follow = null;
            _root.FollowActive = false;
            _root.Toast("已清除全部放置光源");
        }

        public void RemoveSceneLights()
        {
            foreach (var l in _scene)
            {
                if (l != null) l.enabled = false;
            }
            _root.Toast("已关闭场景光源");
        }

        public void EnableSceneLights()
        {
            foreach (var l in _scene)
            {
                if (l != null) l.enabled = true;
            }
            _root.Toast("已恢复场景光源");
        }
    }
}

