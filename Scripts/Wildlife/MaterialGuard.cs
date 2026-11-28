using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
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
    /// <para>1.13.1: the same test now also runs (1) on every particle renderer WildLens makes (<see cref="CheckParticles"/>: a particle renderer without a
    /// material draws magenta squares), and (2) ONCE over every renderer of the scene just after it starts (<see cref="CheckScene"/>: scenery, small life,
    /// props, particles; each shared material is judged once, so thousands of renderers cost a few dozen tests), with ONE grouped Console line that names
    /// what was replaced, plus a line on the terrain's detail meshes and tree prototypes (drawn by the terrain, so no renderer scan can see them). Nothing
    /// here runs again after that pass: no per-frame work, no allocation after start.</para>
    /// </summary>
    public static class MaterialGuard
    {
        private static readonly HashSet<Material> Healthy = new HashSet<Material>();
        private static readonly HashSet<string> Logged = new HashSet<string>();
        private static bool _pipelineKnown, _urp;
        private static readonly string[] TextureProps = { "_BaseMap", "_MainTex", "_BaseColorMap", "_DiffuseMap", "_Diffuse", "_AlbedoTex" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Healthy.Clear(); Logged.Clear(); _pipelineKnown = false;
            ParticleCopies.Clear(); _plainParticle = null; _particleShader = null; _particleShaderSought = false;
            SceneVerdict.Clear(); SceneReason.Clear();
        }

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
        public static string Diagnose(Material m, out string modes)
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
            // URP's own shaders are never judged by the pass test: if it failed on one of them the test would be wrong, not the shader.
            if (name.StartsWith("Universal Render Pipeline/", System.StringComparison.Ordinal) || name.StartsWith("Hidden/Universal", System.StringComparison.Ordinal)) return null;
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

        // ------------------------------------------------------------------ 1.13.1: particles

        private static Shader _particleShader;
        private static bool _particleShaderSought;
        private static readonly Dictionary<Material, Material> ParticleCopies = new Dictionary<Material, Material>();
        private static Material _plainParticle;

        /// <summary>An unlit, alpha-blended particle shader the active pipeline draws, or null when none is in the build.</summary>
        private static Shader ParticleShader
        {
            get
            {
                if (_particleShaderSought && _particleShader != null) return _particleShader;
                _particleShaderSought = true;
                string[] names = Urp
                    ? new[] { "Universal Render Pipeline/Particles/Unlit", "Sprites/Default", "Legacy Shaders/Particles/Alpha Blended" }
                    : new[] { "Legacy Shaders/Particles/Alpha Blended", "Particles/Standard Unlit", "Sprites/Default" };
                for (int i = 0; i < names.Length; i++)
                {
                    var sh = Shader.Find(names[i]);
                    if (sh == null) continue;
                    bool ok = true;
                    try { ok = sh.isSupported && sh.name != "Hidden/InternalErrorShader"; } catch (System.Exception) { }
                    if (ok) { _particleShader = sh; break; }
                }
                return _particleShader;
            }
        }

        /// <summary>A soft, transparent particle material carrying the old texture and colour (shared per bad material; one plain one for empty slots).</summary>
        private static Material ParticleReplacement(Material old)
        {
            if (old == null) { if (_plainParticle != null) return _plainParticle; }
            else if (ParticleCopies.TryGetValue(old, out var done) && done != null) return done;
            var sh = ParticleShader;
            if (sh == null) return null;
            var m = new Material(sh) { name = "WL_GuardParticle_" + (old != null ? old.name : "plain") };
            Texture tex = ReadTexture(old);
            Color c = new Color(1f, 1f, 1f, 0.35f);
            try
            {
                if (old != null && old.HasProperty("_BaseColor")) c = old.GetColor("_BaseColor");
                else if (old != null && old.HasProperty("_Color")) c = old.GetColor("_Color");
                else if (old != null && old.HasProperty("_TintColor")) c = old.GetColor("_TintColor");
            }
            catch (System.Exception) { }
            if (tex == null) c.a = Mathf.Min(c.a, 0.25f); // a square without a texture: keep it faint
            if (tex != null) { if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex); }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", c * 0.5f);
            if (m.HasProperty("_Surface"))
            {
                // URP particles: transparent, alpha blended, no depth write (the same settings the builder gives rain and mist).
                m.SetFloat("_Surface", 1f);
                if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
                if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            m.renderQueue = (int)RenderQueue.Transparent;
            if (old == null) _plainParticle = m; else ParticleCopies[old] = m;
            return m;
        }

        /// <summary>
        /// 1.13.1: call once on a particle renderer WildLens has just made and given its material. A missing or undrawable material (magenta squares) is
        /// replaced by a soft unlit particle material with the old texture and colour; when no particle shader exists at all the renderer is switched off
        /// (nothing is better than magenta). Logged once per label. Returns true when it had to act.
        /// </summary>
        public static bool CheckParticles(ParticleSystemRenderer r, string label)
        {
            if (r == null) return false;
            try
            {
                var m = r.sharedMaterial;
                if (m != null && Healthy.Contains(m)) return false;
                string reason = Diagnose(m, out string modes);
                if (reason == null) { if (m != null) Healthy.Add(m); return false; }
                var rep = ParticleReplacement(m);
                if (rep != null) { r.sharedMaterial = rep; Healthy.Add(rep); } else r.enabled = false;
                string key = "particles:" + (string.IsNullOrEmpty(label) ? r.name : label);
                if (Logged.Add(key))
                    Debug.LogWarning($"[WildLens] Material guard (particles): {label}: material '{(m != null ? m.name : "(none)")}' shader '{ShaderName(m)}' ({reason}" +
                                     (modes.Length > 0 ? $": {modes}" : "") + ") → " + (rep != null ? $"replaced with '{rep.shader.name}'" : "no particle shader in this build, so the particles are switched off"));
                return true;
            }
            catch (System.Exception e) { LogFailureOnce("particles " + label, e); return false; }
        }

        private static string ShaderName(Material m)
        {
            try { return m != null && m.shader != null ? m.shader.name : "none"; } catch (System.Exception) { return "none"; }
        }

        // ------------------------------------------------------------------ 1.13.1: the whole scene, once

        private const int MaxExamples = 15;
        private static readonly Color PlainColour = new Color(0.46f, 0.43f, 0.36f, 1f); // a quiet earth tone for a slot that had nothing to copy
        private static readonly Dictionary<Material, Material> SceneVerdict = new Dictionary<Material, Material>(); // judged material → itself (fine) or its replacement
        private static readonly Dictionary<Material, string> SceneReason = new Dictionary<Material, string>();
        private static readonly List<Material> Slots = new List<Material>(8);
        private static readonly List<GameObject> Roots = new List<GameObject>(16);
        private static readonly List<Renderer> Found = new List<Renderer>(4096);

        /// <summary>
        /// 1.13.1: one pass over every renderer in <paramref name="scene"/> (inactive ones too: small life that is hidden now comes out later). Each shared
        /// material is judged once. Bad slots on mesh and skinned renderers get a lit copy with the old texture and colour, on particle renderers a soft
        /// particle copy; other renderer kinds are only reported. Then ONE Console line: a warning naming up to 15 examples (object path → shader, and
        /// why), or a plain line saying that everything can be drawn, followed by the terrain's own line. Returns the number of slots replaced.
        /// </summary>
        public static int CheckScene(Scene scene)
        {
            int replaced = 0, renderersTouched = 0, checkedRenderers = 0, reportedOnly = 0;
            StringBuilder examples = null;
            int exampleCount = 0;
            HashSet<Material> exampled = null;
            bool emptyExampled = false;
            try
            {
                if (!scene.IsValid() || !scene.isLoaded) return 0;
                Roots.Clear();
                scene.GetRootGameObjects(Roots);
                for (int g = 0; g < Roots.Count; g++)
                {
                    if (Roots[g] == null) continue;
                    Found.Clear();
                    Roots[g].GetComponentsInChildren(true, Found);
                    for (int ri = 0; ri < Found.Count; ri++)
                    {
                        var r = Found[ri];
                        if (r == null) continue;
                        bool particle = r is ParticleSystemRenderer;
                        bool body = r is MeshRenderer || r is SkinnedMeshRenderer;
                        checkedRenderers++;
                        Slots.Clear();
                        r.GetSharedMaterials(Slots);
                        bool changed = false, hasMeshKnown = false, hasMesh = false;
                        for (int i = 0; i < Slots.Count; i++)
                        {
                            var m = Slots[i];
                            Material verdict;
                            string reason;
                            if (m == null)
                            {
                                // An empty slot matters only where something is drawn with it: a mesh, or a particle renderer's first slot (its second is the trail's).
                                if (particle) { if (i > 0) continue; }
                                else if (body)
                                {
                                    if (!hasMeshKnown) { hasMesh = HasMesh(r); hasMeshKnown = true; }
                                    if (!hasMesh) continue;
                                }
                                else continue;
                                reason = "empty slot";
                                verdict = particle ? ParticleReplacement(null) : MaterialLibrary.GetTextured(null, PlainColour);
                            }
                            else
                            {
                                if (Healthy.Contains(m)) continue;
                                if (!SceneVerdict.TryGetValue(m, out verdict))
                                {
                                    reason = Diagnose(m, out string modes);
                                    if (reason == null) { Healthy.Add(m); continue; }
                                    if (modes.Length > 0) reason += ": " + modes;
                                    SceneReason[m] = reason;
                                    if (particle) verdict = ParticleReplacement(m);
                                    else if (body)
                                    {
                                        Texture tex = ReadTexture(m);
                                        verdict = MaterialLibrary.GetTextured(tex, SceneColour(m, tex != null));
                                    }
                                    else verdict = null; // a line, trail, sprite or billboard renderer: reported, not touched
                                    SceneVerdict[m] = verdict;
                                    if (verdict != null) Healthy.Add(verdict);
                                }
                                else SceneReason.TryGetValue(m, out reason);
                            }

                            if (verdict != null) { Slots[i] = verdict; changed = true; replaced++; } else reportedOnly++;
                            bool fresh = m == null ? !emptyExampled : (exampled == null || !exampled.Contains(m));
                            if (fresh && exampleCount < MaxExamples)
                            {
                                if (m == null) emptyExampled = true; else { if (exampled == null) exampled = new HashSet<Material>(); exampled.Add(m); }
                                if (examples == null) examples = new StringBuilder(1024);
                                examples.Append("\n  • ").Append(PathOf(r.transform)).Append(" [").Append(r.GetType().Name).Append(" slot ").Append(i).Append("] material '")
                                        .Append(m != null ? m.name : "(none)").Append("' → shader '").Append(ShaderName(m)).Append("' (").Append(reason ?? "cannot be drawn").Append(')')
                                        .Append(verdict != null ? "" : particle ? ": no particle shader in this build, left as it was" : ": reported only, this kind of renderer is not repaired");
                                exampleCount++;
                            }
                        }
                        if (changed) { r.sharedMaterials = Slots.ToArray(); renderersTouched++; }
                    }
                }
                Found.Clear(); Roots.Clear(); Slots.Clear();

                int distinct = SceneVerdict.Count + (emptyExampled ? 1 : 0);
                if (replaced > 0 || reportedOnly > 0)
                    Debug.LogWarning($"[WildLens] Material guard (scene): replaced {replaced} materials on {renderersTouched} renderers ({distinct} different bad materials" +
                                     (reportedOnly > 0 ? $", {reportedOnly} more slots reported only" : "") + $"; {checkedRenderers} renderers checked): object path → shader, for up to {MaxExamples}:" +
                                     (examples != null ? examples.ToString() : "") + "\nPlease paste this line: it says what was magenta.");
                else
                    Debug.Log($"[WildLens] Material guard (scene): {checkedRenderers} renderers checked, {Healthy.Count} materials: every one can be drawn. " +
                              "(If something is still magenta it is not a renderer's material: see the terrain line that follows, and send a close-up.)");
            }
            catch (System.Exception e) { LogFailureOnce("the scene", e); }
            try { LogTerrain(); } catch (System.Exception e) { LogFailureOnce("the terrain", e); }
            return replaced;
        }

        private static bool HasMesh(Renderer r)
        {
            if (r is SkinnedMeshRenderer smr) return smr.sharedMesh != null;
            var mf = r.GetComponent<MeshFilter>();
            return mf != null && mf.sharedMesh != null;
        }

        private static Color SceneColour(Material m, bool hasTexture)
        {
            Color c = hasTexture ? Color.white : PlainColour;
            try
            {
                if (m.HasProperty("_BaseColor")) c = m.GetColor("_BaseColor");
                else if (m.HasProperty("_Color")) c = m.GetColor("_Color");
            }
            catch (System.Exception) { }
            c.a = 1f;
            return c;
        }

        private static string PathOf(Transform t)
        {
            if (t == null) return "(none)";
            string path = t.name;
            int depth = 0;
            for (var p = t.parent; p != null && depth < 6; p = p.parent, depth++) path = p.name + "/" + path;
            return path;
        }

        /// <summary>
        /// 1.13.1: the terrain draws its detail meshes (grass and flowers from the Environment Kit) and tree prototypes itself, so no renderer scan sees them and
        /// nothing here can repair them in play (they are assets). One line says what they are and which of them cannot be drawn; the builder is what fixes
        /// them (a detail mesh whose material is not safe is not drawn with its own material: see KitPlacement).
        /// </summary>
        private static void LogTerrain()
        {
            var terrains = Terrain.activeTerrains;
            if (terrains == null || terrains.Length == 0) return;
            var sb = new StringBuilder(512);
            var problems = new StringBuilder(256);
            int meshDetails = 0, trees = 0, bad = 0;
            var instProp = typeof(DetailPrototype).GetProperty("useInstancing"); // Unity 2022.2+
            for (int ti = 0; ti < terrains.Length; ti++)
            {
                var data = terrains[ti] != null ? terrains[ti].terrainData : null;
                if (data == null) continue;
                var details = data.detailPrototypes;
                for (int i = 0; details != null && i < details.Length; i++)
                {
                    var d = details[i];
                    if (d == null || !d.usePrototypeMesh || d.prototype == null) continue;
                    meshDetails++;
                    bool instanced = false;
                    try { instanced = instProp != null && instProp.GetValue(d, null) is bool b && b; } catch (System.Exception) { }
                    sb.Append(sb.Length > 0 ? "; " : "").Append("detail ").Append(i).Append(" '").Append(d.prototype.name).Append("' ").Append(instanced ? "(own material, instanced)" : "(terrain's own shader)");
                    var rs = d.prototype.GetComponentsInChildren<Renderer>(true);
                    for (int ri = 0; ri < rs.Length; ri++)
                    {
                        var mats = rs[ri].sharedMaterials;
                        for (int mi = 0; mi < mats.Length; mi++)
                        {
                            var m = mats[mi];
                            sb.Append(" [").Append(ShaderName(m)).Append(m != null && !m.enableInstancing ? ", GPU instancing off" : "").Append(']');
                            if (!instanced) continue; // the terrain's own shader draws it: its material is only a source of texture
                            string reason = Diagnose(m, out _);
                            if (reason == null && m != null && !m.enableInstancing) reason = "GPU instancing is off on a material the terrain draws instanced";
                            if (reason == null) continue;
                            bad++;
                            problems.Append("\n  • detail mesh '").Append(d.prototype.name).Append("' material '").Append(m != null ? m.name : "(none)").Append("' → shader '").Append(ShaderName(m)).Append("' (").Append(reason).Append(')');
                        }
                    }
                }
                var protos = data.treePrototypes;
                for (int i = 0; protos != null && i < protos.Length; i++)
                {
                    var prefab = protos[i] != null ? protos[i].prefab : null;
                    if (prefab == null) continue;
                    trees++;
                    var rs = prefab.GetComponentsInChildren<Renderer>(true);
                    for (int ri = 0; ri < rs.Length; ri++)
                    {
                        var mats = rs[ri].sharedMaterials;
                        for (int mi = 0; mi < mats.Length; mi++)
                        {
                            string reason = Diagnose(mats[mi], out _);
                            if (reason == null) continue;
                            bad++;
                            problems.Append("\n  • tree prototype '").Append(prefab.name).Append("' material '").Append(mats[mi] != null ? mats[mi].name : "(none)").Append("' → shader '").Append(ShaderName(mats[mi])).Append("' (").Append(reason).Append(')');
                        }
                    }
                }
            }
            if (meshDetails == 0 && trees == 0) return; // generated billboard grass only: drawn by the terrain's own shader, nothing to report
            string head = $"[WildLens] Material guard (terrain): {meshDetails} detail meshes, {trees} tree prototypes";
            if (bad > 0)
                Debug.LogWarning(head + $": {bad} materials the terrain cannot draw (these are MAGENTA patches in the grass; Rebuild with WildLens 1.13.1 or later, which no longer draws such a mesh with its own material):" +
                                 problems + "\n  " + sb);
            else Debug.Log(head + ": every material can be drawn. " + sb);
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
