using UnityEngine;

namespace WildLens.Environment
{
    /// <summary>
    /// Keeps sign lettering readable (1.12.1). Sign text uses a depth-tested material ("WildLens/Sign Text") so it no longer shows
    /// through the board it is painted on. That material must sample the FONT'S OWN texture, which Unity may rebuild or re-create;
    /// if the saved reference were ever lost the letters would draw as solid blocks. On start this points the material back at the
    /// font's texture. It is one comparison per label and does nothing when the reference is already right.
    /// </summary>
    [RequireComponent(typeof(TextMesh))]
    public class SignTextFont : MonoBehaviour
    {
        private void Awake() { Sync(); }
        private void OnEnable() { Sync(); }

        private void Sync()
        {
            var tm = GetComponent<TextMesh>();
            var mr = GetComponent<MeshRenderer>();
            if (tm == null || mr == null || tm.font == null) return;
            var fontMat = tm.font.material;
            var mat = mr.sharedMaterial;
            if (fontMat == null) return;
            if (mat == null) { mr.sharedMaterial = fontMat; return; }
            if (mat == fontMat) return;
            var tex = fontMat.mainTexture;
            if (tex != null && mat.mainTexture != tex) mat.mainTexture = tex;
            // A material whose shader could not be loaded must never leave a sign blank or magenta: fall back to the font's own.
            if (mat.shader == null || !mat.shader.isSupported || mat.shader.name == "Hidden/InternalErrorShader") mr.sharedMaterial = fontMat;
        }
    }
}
