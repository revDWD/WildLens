using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using WildLens.Core;

namespace WildLens.Wildlife
{
    /// <summary>
    /// 1.11.1 runtime safety net: no animal (or pack small-life model) is ever drawn magenta in play, whatever the editor did to its materials.
    /// Called once when a model is placed (<see cref="WildlifeSpawner"/>, <c>MacroSubject</c>). Every material slot is tested once (healthy materials are
    /// remembered, so 20 birds that share a material cost one test): a slot is BAD when its material or shader is missing, the shader is the error
    /// shader or is not supported, or, under URP, none of the shader's passes is one URP draws (a shader with only built-in LightModes is drawn with
    /// the magenta error shader). A bad slot gets a shared lit material carrying the old texture and colour. The first bad slot of each species is logged
    /// once, with everything needed to find the cause. Never throws; does nothing for healthy models beyond the one-time test.
    /// </summary>
    public static class MaterialGuard
    {
        private static readonly HashSet<Material> Healthy = new HashSet<Material>();
        private static readonly HashSet<string> Logged = new HashSet<string>();
        private static bool _pipelineKnown, _urp;
        private static readonly string[] TextureProps = { "_BaseMap", "_MainTex", "_BaseColorMap", "_DiffuseMap", "_Diffuse", "_AlbedoTex" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Healthy.Clear(); Logged.Clear(); _pipelineKnown = false; }

        private static bool Urp
        {
            get
            {
                if (!_pipelineKnown)
                {
                    var rp = GraphicsSettings.currentRenderPipeline;
                    _urp = rp != null && rp.GetType().Name.IndexOf("Universal", System.StringComparison.Ordinal) >= 0;
                    _pipelineKnown = true;
                }
                return _urp;
            }
        }

        /// <summary>
        /// Checks every renderer under <paramref name="root"/> and repairs bad slots. <paramref name="label"/> names the species in the log; the three
        /// colours are the species' own (used when the old material gives none). Returns the number of slots replaced.
        /// </summary>
        public static int Check(GameObject root, string label, Color primary, Color secondary, Color accent)
        {
            if (root == null) return 0;
            int replaced = 0;
            try
            {
                var renderers = root.GetComponentsInChildren<Renderer>(true);
                for (int ri = 0; ri < renderers.Length; ri++)
                {
                    var r = renderers[ri];
                    if (r == null || !(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                    var mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        var m = mats[i];
                        if (m != null && Healthy.Contains(m)) continue;
                        string reason = Diagnose(m, out string modes);
                        if (reason == null) { if (m != null) Healthy.Add(m); continue; }

                        Texture tex = ReadTexture(m);
                        Color colour = ChooseColour(m, tex != null, primary, secondary, accent);
                        var rep = MaterialLibrary.GetTextured(tex, colour);
                        if (rep == null) continue;
                        mats[i] = rep;
                        changed = true;
                        replaced++;
                        LogOnce(label, r, i, m, reason, modes, tex);
                    }
                    if (changed) r.sharedMaterials = mats; // the property returns a copy: assign it back
                }
            }
            catch (System.Exception e) { LogFailureOnce(label, e); }
            return replaced;
        }

        /// <summary>Why a material cannot be drawn (null: it can, or we cannot tell, so it is left alone).</summary>
        private static string Diagnose(Material m, out string modes)
        {
            modes = "";
            if (m == null) return "empty slot";
            Shader sh = null;
            try { sh = m.shader; } catch (System.Exception) { return null; }
            if (sh == null) return "no shader";
            string name = sh.name ?? "";
            if (name == "Hidden/InternalErrorShader") return "error shader";
            try { if (!sh.isSupported) return "shader not supported here"; } catch (System.Exception) { return null; }
            if (!Urp) return null;
            try
            {
                int n = sh.passCount;
                if (n <= 0) return null;
                var tag = new ShaderTagId("LightMode");
                var sb = new StringBuilder();
                bool drawn = false;
                for (int i = 0; i < n; i++)
                {
                    string lm = sh.FindPassTagValue(i, tag).name ?? "";
                    if (UrpDraws(lm)) drawn = true;
                    if (i > 0) sb.Append(", ");
                    sb.Append(lm.Length == 0 ? "untagged" : lm);
                }
                if (drawn) return null;
                modes = sb.ToString();
                return "no pass URP draws";
            }
            catch (System.Exception) { return null; } // unknown: leave it alone
        }

        // The same rule as the editor's AnimalPrefabFactory.UrpDrawsLightMode.
        private static bool UrpDraws(string lightMode)
        {
            if (string.IsNullOrEmpty(lightMode)) return true;
            switch (lightMode)
            {
                case "SRPDefaultUnlit":
                case "UniversalForward":
                case "UniversalForwardOnly":
                case "UniversalGBuffer":
                case "LightweightForward":
                    return true;
                default:
                    return false;
            }
        }

        private static Texture ReadTexture(Material m)
        {
            if (m == null) return null;
            try
            {
                for (int i = 0; i < TextureProps.Length; i++)
                    if (m.HasProperty(TextureProps[i])) { var t = m.GetTexture(TextureProps[i]); if (t != null) return t; }
            }
            catch (System.Exception) { }
            return null;
        }

        private static Color ChooseColour(Material m, bool hasTexture, Color primary, Color secondary, Color accent)
        {
            Color c = primary;
            try
            {
                string n = m != null ? m.name ?? "" : "";
                int t = n.LastIndexOf("_Tint", System.StringComparison.Ordinal);
                if (t >= 0 && t + 5 < n.Length && char.IsDigit(n[t + 5])) c = n[t + 5] == '0' ? primary : n[t + 5] == '1' ? secondary : accent; // a tinted copy: the species' own colour
                else if (m != null && m.HasProperty("_BaseColor")) c = m.GetColor("_BaseColor");
                else if (m != null && m.HasProperty("_Color")) c = m.GetColor("_Color");
                else if (hasTexture) c = Color.white;
            }
            catch (System.Exception) { }
            c.a = 1f;
            return c;
        }

        private static void LogOnce(string label, Renderer r, int slot, Material m, string reason, string modes, Texture tex)
        {
            try
            {
                string key = string.IsNullOrEmpty(label) ? "(unnamed)" : label;
                if (!Logged.Add(key)) return;
                string sh = "none";
                try { if (m != null && m.shader != null) sh = m.shader.name; } catch (System.Exception) { }
                Debug.LogWarning($"[WildLens] Material guard: {key}: renderer '{r.name}' slot {slot} material '{(m != null ? m.name : "(none)")}' " +
                                 $"({(m != null ? "material present" : "material missing")}) shader '{sh}' ({reason}" +
                                 (modes.Length > 0 ? $": {modes}" : "") + $") → replaced at runtime with a lit material (texture '{(tex != null ? tex.name : "none")}'). " +
                                 "Please run WildLens ▸ Asset Audit Report and paste it.");
            }
            catch (System.Exception) { }
        }

        private static void LogFailureOnce(string label, System.Exception e)
        {
            try
            {
                if (Logged.Add("failure:" + label)) Debug.LogWarning($"[WildLens] Material guard could not check {label}: {e.Message}");
            }
            catch (System.Exception) { }
        }
    }
}
