using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace AnemoiaTrainer
{
    /// <summary>
    /// Rendering knobs: FOV, render scale, frame rate cap, vsync, shadows,
    /// and HDRP camera anti-aliasing / exposure.
    /// </summary>
    public sealed class Graphics
    {
        private readonly TrainerRoot _root;
        private float _originalFov = -1f;
        private float _originalFar = -1f;
        private bool _scaleApplied;

        public Graphics(TrainerRoot root)
        {
            _root = root;
        }

        private static Camera Cam => Camera.main;

        private Camera _trackedCam;

        public void CaptureDefaults()
        {
            var cam = Cam;
            if (cam == null) return;
            if (!ReferenceEquals(cam, _trackedCam))
            {
                // a new scene brings a new camera: its own FOV is the "default"
                _trackedCam = cam;
                _originalFov = cam.fieldOfView;
                _originalFar = cam.farClipPlane;
                _scaleApplied = false;
            }
        }

        public void Apply()
        {
            var cam = Cam;
            if (cam != null)
            {
                CaptureDefaults();
                if (_root.FovOverride)
                {
                    cam.fieldOfView = _root.Fov;
                }
                else if (_originalFov > 0)
                {
                    cam.fieldOfView = _originalFov;
                }
                cam.farClipPlane = _root.FarClip;
            }

            QualitySettings.vSyncCount = _root.VSync ? 1 : 0;
            Application.targetFrameRate = _root.FpsCap;
        }

        public void ApplyRenderScale()
        {
            var cam = Cam;
            if (cam == null) return;
            try
            {
                if (_root.RenderScale >= 0.999f)
                {
                    if (_scaleApplied)
                    {
                        ScalableBufferManager.ResizeBuffers(1f, 1f);
                        _scaleApplied = false;
                    }
                    return;
                }
                ScalableBufferManager.ResizeBuffers(_root.RenderScale, _root.RenderScale);
                _scaleApplied = true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Trainer] render scale: " + e.Message);
            }
        }

        public void ApplyShadows(bool enabled)
        {
            QualitySettings.shadows = enabled ? ShadowQuality.All : ShadowQuality.Disable;
            QualitySettings.shadowDistance = enabled ? 80f : 0f;
        }

        public void ApplyFogDensity(float density)
        {
            RenderSettings.fogDensity = density;
            try
            {
                var volumes = UnityEngine.Object.FindObjectsOfType<Volume>();
                foreach (var v in volumes)
                {
                    if (v.sharedProfile == null) continue;
                    if (v.sharedProfile.TryGet(out Fog fog))
                    {
                        fog.meanFreePath.value = Mathf.Lerp(0.5f, 400f, 1f - density);
                    }
                }
            }
            catch { }
        }

        public void SetAA(int mode)
        {
            var cam = Cam;
            if (cam == null) return;
            try
            {
                if (!cam.TryGetComponent(out HDAdditionalCameraData hd))
                {
                    hd = cam.gameObject.AddComponent<HDAdditionalCameraData>();
                }
                hd.antialiasing = (HDAdditionalCameraData.AntialiasingMode)mode;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Trainer] AA: " + e.Message);
            }
        }

        public void ResetFov()
        {
            var cam = Cam;
            if (cam != null && _originalFov > 0) cam.fieldOfView = _originalFov;
            _root.FovOverride = false;
        }
    }
}


