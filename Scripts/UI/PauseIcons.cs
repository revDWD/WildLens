using UnityEngine;

namespace WildLens.UI
{
    /// <summary>
    /// 1.14: sprites from the director's icon pack for the pause card, found by the builder (<c>PackFittings.FitPauseIcons</c>) and kept here in the
    /// generated scene, because a package cannot ship or look up pack art at runtime. <see cref="PauseMenuView"/> reads it once when it is made. Absent, or
    /// with an empty slot, the card looks exactly as it did before. Holds data only: no Update, nothing on screen of its own.
    /// </summary>
    [AddComponentMenu("")]
    public class PauseIcons : MonoBehaviour
    {
        [Tooltip("Shown beside the pause card's Settings row (a cog). Empty: no icon.")]
        public Sprite settings;
    }
}
