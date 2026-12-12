using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using Unity.XR.OpenVR;
using UnityEngine;
using VRGIN.Core;

namespace KK_VR.Settings
{
    // Opt-in overrides: default values preserve the original Studio behaviour.
    internal sealed class StudioPerformance : MonoBehaviour
    {
        private const string Section = "Performance";
        internal static ConfigEntry<OpenVRSettings.StereoRenderingModes> StereoMode;
        private static ConfigEntry<bool> redundant, shadows, ssao, dof, blur, bloom, disableAll;
        private static ConfigEntry<int> cascades, msaa, auxiliaryFPS;
        private static ConfigEntry<ShadowResolution> resolution;
        private static ConfigEntry<float> distance;
        private static ConfigEntry<string> auxiliaryNames;
        private readonly Dictionary<Camera, float> nextRender = new Dictionary<Camera, float>();
        private readonly List<Camera> paused = new List<Camera>();
        private readonly List<Camera> expired = new List<Camera>();
        private readonly HashSet<string> logged = new HashSet<string>();
        private float nextScan;
        private Camera[] cameras = new Camera[0];

        internal static void Bind(ConfigFile config)
        {
            StudioDiagnostics.Bind(config);
            StereoMode = config.Bind(Section, "StereoRenderingMode", OpenVRSettings.StereoRenderingModes.MultiPass, "Experimental SinglePassInstanced; restart required. Shader compatibility is not guaranteed.");
            redundant = config.Bind(Section, "DisableRedundantCameras", false, "Disable image effects on cameras already suppressed by VRGIN CameraKiller; preserves GUI camera operation.");
            shadows = config.Bind(Section, "OverrideShadows", false, "Apply the following global shadow settings (Unity world units, not metres).");
            cascades = config.Bind(Section, "ShadowCascades", 2, "Allowed: 0, 2, 4.");
            resolution = config.Bind(Section, "ShadowResolution", ShadowResolution.High, "Global shadow resolution override.");
            distance = config.Bind(Section, "ShadowDistance", 20f, new ConfigDescription("Shadow distance in Unity world units.", new AcceptableValueRange<float>(0f, 1000f)));
            ssao = config.Bind(Section, "EnableSSAO", true, "False suppresses matching VR camera effects.");
            dof = config.Bind(Section, "EnableDepthOfField", true, "False suppresses matching VR camera effects.");
            blur = config.Bind(Section, "EnableMotionBlur", true, "False suppresses matching VR camera effects.");
            bloom = config.Bind(Section, "EnableBloom", true, "False suppresses matching VR camera effects.");
            disableAll = config.Bind(Section, "DisableAllImageEffects", false, "Diagnostic: suppress recognised image effects on the VR camera.");
            msaa = config.Bind(Section, "MSAA", -1, "-1 preserves original; 0, 2, 4, 8 override global MSAA and VR camera allowMSAA.");
            auxiliaryFPS = config.Bind(Section, "AuxiliaryCameraFPS", 0, new ConfigDescription("0 disables throttling; positive values limit explicitly named mono RenderTexture cameras.", new AcceptableValueRange<int>(0, 120)));
            auxiliaryNames = config.Bind(Section, "AuxiliaryCameraNames", "", "Exact camera GameObject names separated by semicolons. Empty means no cameras are throttled.");
        }

        private static bool IsEffect(Type type)
        {
            for (; type != null; type = type.BaseType)
                if (type.Name.EndsWith("Effect", StringComparison.Ordinal) || type.Name.Contains("AmbientOcclusion") ||
                    type.GetMethod("OnRenderImage", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly, null, new[] { typeof(RenderTexture), typeof(RenderTexture) }, null) != null)
                    return true;
            return false;
        }

        private void Filter(Camera camera, bool all)
        {
            foreach (var effect in camera.GetComponents<MonoBehaviour>())
            {
                if (!effect || !effect.enabled || !IsEffect(effect.GetType())) continue;
                var name = effect.GetType().Name.ToLowerInvariant();
                if (all || (!ssao.Value && (name.Contains("ambientocclusion") || name.Contains("amplifyocclusion") || name.Contains("ssao") || name.Contains("hbao") || name.Contains("gtao"))) ||
                    (!dof.Value && (name.Contains("depthoffield") || name.Contains("dof"))) ||
                    (!blur.Value && name.Contains("motionblur")) || (!bloom.Value && name.Contains("bloom")))
                {
                    effect.enabled = false;
                    LogOnce("Disabled effect: " + camera.name + " / " + effect.GetType().FullName);
                }
            }
        }

        private void LogOnce(string message)
        {
            if (logged.Add(message)) VRPlugin.Logger.LogInfo("[Performance] " + message);
        }

        private void LateUpdate()
        {
            RestorePaused();
            if (!VR.Camera || !VR.Camera.SteamCam) return;
            var vr = VR.Camera.SteamCam.GetComponent<Camera>();
            if (!vr) return;
            if (shadows.Value)
            {
                int c = cascades.Value;
                if (c == 0 || c == 2 || c == 4) if (QualitySettings.shadowCascades != c) QualitySettings.shadowCascades = c;
                if (QualitySettings.shadowResolution != resolution.Value) QualitySettings.shadowResolution = resolution.Value;
                if (QualitySettings.shadowDistance != distance.Value) QualitySettings.shadowDistance = distance.Value;
            }
            int aa = msaa.Value;
            if (aa == 0 || aa == 2 || aa == 4 || aa == 8)
            {
                if (QualitySettings.antiAliasing != aa) QualitySettings.antiAliasing = aa;
                if (vr.allowMSAA != (aa != 0)) vr.allowMSAA = aa != 0;
            }
            float now = Time.realtimeSinceStartup;
            if (now >= nextScan)
            {
                nextScan = now + 1f;
                cameras = FindObjectsOfType<Camera>();
                foreach (var camera in cameras)
                    if (camera) LogOnce("Camera: " + camera.name + " / RT=" + (camera.targetTexture ? camera.targetTexture.width + "x" + camera.targetTexture.height : "none") + " / stereo=" + camera.stereoTargetEye);
                expired.Clear();
                foreach (var pair in nextRender) if (!pair.Key) expired.Add(pair.Key);
                foreach (var camera in expired) nextRender.Remove(camera);
            }
            if (disableAll.Value || !ssao.Value || !dof.Value || !blur.Value || !bloom.Value) Filter(vr, disableAll.Value);
            if (redundant.Value)
                foreach (var camera in cameras)
                    if (camera && camera != vr && !camera.targetTexture && camera.GetComponent<CameraKiller>()) Filter(camera, true);
            if (auxiliaryFPS.Value <= 0 || string.IsNullOrWhiteSpace(auxiliaryNames.Value)) return;
            var names = auxiliaryNames.Value.Split(';');
            foreach (var camera in cameras)
            {
                if (!camera || camera == vr || !camera.enabled || !camera.targetTexture || camera.stereoTargetEye != StereoTargetEyeMask.None) continue;
                if (!Array.Exists(names, n => n.Trim() == camera.name)) continue;
                float due;
                if (!nextRender.TryGetValue(camera, out due) || now >= due)
                {
                    nextRender[camera] = now + 1f / auxiliaryFPS.Value;
                    continue;
                }
                camera.enabled = false;
                paused.Add(camera);
            }
        }

        // Restore after automatic rendering, before the next frame's game Update.
        private System.Collections.IEnumerator Start()
        {
            if (StudioDiagnostics.Enabled) gameObject.AddComponent<StudioDiagnostics>();
            while (true)
            {
                yield return new WaitForEndOfFrame();
                RestorePaused();
            }
        }
        private void RestorePaused()
        {
            foreach (var camera in paused) if (camera) camera.enabled = true;
            paused.Clear();
        }
        private void OnDisable() { RestorePaused(); }
    }
}
