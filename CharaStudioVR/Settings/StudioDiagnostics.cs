using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.XR;
using VRGIN.Core;

namespace KK_VR.Settings
{
    // Read-only diagnostics. No camera or quality settings are changed here.
    internal sealed class StudioDiagnostics : MonoBehaviour
    {
        private static ConfigEntry<bool> enabledConfig;
        private static ConfigEntry<int> interval;
        internal static bool Enabled { get { return enabledConfig.Value; } }
        internal static void Bind(ConfigFile config)
        {
            enabledConfig = config.Bind("Performance", "EnableDiagnostics", false, "Enable read-only rendering diagnostics; restart required to start collecting.");
            interval = config.Bind("Performance", "DiagnosticsIntervalSeconds", 10, new ConfigDescription("Seconds between diagnostic snapshots.", new AcceptableValueRange<int>(5, 120)));
        }
        private sealed class Counts
        {
            public Camera Camera;
            public int PreCull, PreRender, PostRender;
        }
        private readonly Dictionary<int, Counts> counts = new Dictionary<int, Counts>();
        private float started;
        private int startFrame;
        private bool subscribed;
        private void OnEnable()
        {
            started = Time.realtimeSinceStartup;
            startFrame = Time.frameCount;
            Camera.onPreCull += PreCull;
            Camera.onPreRender += PreRender;
            Camera.onPostRender += PostRender;
            subscribed = true;
        }
        private void OnDisable()
        {
            if (subscribed)
            {
                Camera.onPreCull -= PreCull;
                Camera.onPreRender -= PreRender;
                Camera.onPostRender -= PostRender;
                subscribed = false;
            }
            counts.Clear();
        }
        private Counts Get(Camera c)
        {
            int id = c.GetInstanceID();
            Counts v;
            if (!counts.TryGetValue(id, out v) || v.Camera != c)
                counts[id] = v = new Counts { Camera = c };
            return v;
        }
        private void PreCull(Camera c) { if (c) Get(c).PreCull++; }
        private void PreRender(Camera c) { if (c) Get(c).PreRender++; }
        private void PostRender(Camera c) { if (c) Get(c).PostRender++; }
        private void Update()
        {
            if (!Enabled) { enabled = false; return; }
            float now = Time.realtimeSinceStartup;
            float elapsed = now - started;
            if (elapsed < interval.Value) return;
            try { Dump(elapsed, Time.frameCount - startFrame); }
            catch (Exception e) { VRPlugin.Logger.LogWarning("[Diagnostics] Snapshot failed: " + e); }
            counts.Clear();
            started = Time.realtimeSinceStartup;
            startFrame = Time.frameCount;
        }
        private static string Layers(int mask)
        {
            var names = new List<string>();
            for (int i = 0; i < 32; i++)
                if ((mask & (1 << i)) != 0)
                {
                    string name = LayerMask.LayerToName(i);
                    names.Add(string.IsNullOrEmpty(name) ? i.ToString() : name);
                }
            return string.Join(",", names.ToArray());
        }
        private static string PathOf(Transform t)
        {
            string path = t.name;
            while (t.parent) { t = t.parent; path = t.name + "/" + path; }
            return path;
        }
        private void Dump(float seconds, int frames)
        {
            var b = new StringBuilder();
            b.AppendLine(string.Format("[Diagnostics] Window={0:F2}s Frames={1} AppFPS={2:F1}", seconds, frames, frames / seconds));
            b.AppendLine("XR Requested=" + StudioPerformance.StereoMode.Value + " Actual=" + ReadStatic(typeof(XRSettings), "stereoRenderingMode") + " enabled=" + XRSettings.enabled + " device=" + XRSettings.loadedDeviceName + " eyeTexture=" + XRSettings.eyeTextureWidth + "x" + XRSettings.eyeTextureHeight + " eyeTextureResolutionScale=" + ReadStatic(typeof(XRSettings), "eyeTextureResolutionScale") + " renderViewportScale=" + ReadStatic(typeof(XRSettings), "renderViewportScale"));
            b.AppendLine("Quality MSAA=" + QualitySettings.antiAliasing + " shadows=" + QualitySettings.shadows + " shadowResolution=" + QualitySettings.shadowResolution + " cascades=" + QualitySettings.shadowCascades + " distance=" + QualitySettings.shadowDistance);
            // Include inactive scene cameras, but not prefab/assets.
            var seen = new HashSet<int>();
            foreach (var c in Resources.FindObjectsOfTypeAll<Camera>())
            {
                if (!c || !c.gameObject.scene.IsValid() || !c.gameObject.scene.isLoaded) continue;
                seen.Add(c.GetInstanceID());
                Counts v;
                counts.TryGetValue(c.GetInstanceID(), out v);
                b.AppendLine("Camera id=" + c.GetInstanceID() + " path=" + PathOf(c.transform) + " enabled=" + c.enabled + " active=" + c.gameObject.activeInHierarchy + " stereoTarget=" + c.stereoTargetEye + " stereoEnabled=" + c.stereoEnabled + " CameraKiller=" + (c.GetComponent<CameraKiller>() != null));
                b.AppendLine(string.Format("  callbacks/sec preCull={0:F1} preRender={1:F1} postRender={2:F1}", (v == null ? 0 : v.PreCull) / seconds, (v == null ? 0 : v.PreRender) / seconds, (v == null ? 0 : v.PostRender) / seconds));
                b.AppendLine("  pixels=" + c.pixelWidth + "x" + c.pixelHeight + " path=" + c.renderingPath + " actualPath=" + c.actualRenderingPath + " allowMSAA=" + c.allowMSAA + " HDR=" + c.allowHDR + " depth=" + c.depth + " clear=" + c.clearFlags + " depthTexture=" + c.depthTextureMode);
                var rt = c.targetTexture;
                b.AppendLine("  RT=" + (rt ? rt.width + "x" + rt.height + " format=" + rt.format + " MSAA=" + rt.antiAliasing + " dimension=" + rt.dimension + " volumeDepth=" + rt.volumeDepth : "none") + " mask=0x" + c.cullingMask.ToString("X8") + " layers=" + Layers(c.cullingMask));
                foreach (var fx in c.GetComponents<MonoBehaviour>())
                {
                    if (!fx || !IsEffect(fx.GetType())) continue;
                    b.AppendLine("  Effect " + fx.GetType().FullName + " enabled=" + fx.enabled + " active=" + fx.isActiveAndEnabled);
                    if (fx.GetType().Name.IndexOf("Occlusion", StringComparison.OrdinalIgnoreCase) >= 0) DumpOcclusion(b, fx);
                }
            }
            foreach (var pair in counts)
                if (!seen.Contains(pair.Key)) b.AppendLine("Camera no longer in loaded scene id=" + pair.Key + " preCull=" + pair.Value.PreCull + " preRender=" + pair.Value.PreRender + " postRender=" + pair.Value.PostRender);
            foreach (var light in Resources.FindObjectsOfTypeAll<Light>())
            {
                if (!light || !light.gameObject.scene.IsValid() || !light.gameObject.scene.isLoaded) continue;
                b.AppendLine("Light " + PathOf(light.transform) + " enabled=" + light.enabled + " active=" + light.gameObject.activeInHierarchy + " type=" + light.type + " shadows=" + light.shadows + " resolution=" + light.shadowResolution + " customResolution=" + ReadMember(light, "shadowCustomResolution") + " mask=0x" + light.cullingMask.ToString("X8"));
            }
            VRPlugin.Logger.LogInfo(b.ToString());
        }
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private static bool IsEffect(Type type)
        {
            for (; type != null; type = type.BaseType)
                if (type.Name.EndsWith("Effect", StringComparison.Ordinal) || type.Name.Contains("AmbientOcclusion") || type.GetMethod("OnRenderImage", Members | BindingFlags.DeclaredOnly, null, new[] { typeof(RenderTexture), typeof(RenderTexture) }, null) != null) return true;
            return false;
        }
        private static string ReadStatic(Type type, string name)
        {
            try { var p = type.GetProperty(name, BindingFlags.Public | BindingFlags.Static); return p == null ? "unavailable" : Convert.ToString(p.GetValue(null, null)); }
            catch (Exception) { return "unavailable"; }
        }
        private static string ReadMember(object obj, string name)
        {
            try { var p = obj.GetType().GetProperty(name, Members); return p == null ? "unavailable" : Convert.ToString(p.GetValue(obj, null)); }
            catch (Exception) { return "unavailable"; }
        }
        private static bool Scalar(Type t) { return t.IsPrimitive || t.IsEnum || t == typeof(decimal); }
        private static void DumpOcclusion(StringBuilder b, MonoBehaviour fx)
        {
            // Inspect scalar instance fields only; avoid invoking unknown plugin getters.
            for (Type t = fx.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                foreach (var f in t.GetFields(Members | BindingFlags.DeclaredOnly))
                {
                    if (!Scalar(f.FieldType)) continue;
                    try { b.AppendLine("    AO field " + t.Name + "." + f.Name + "=" + f.GetValue(fx)); }
                    catch (Exception) { b.AppendLine("    AO field " + f.Name + "=unavailable"); }
                }
        }
    }
}
