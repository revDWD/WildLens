using System;
using System.IO;
using UnityEngine;
using WildLens.Core;
using WildLens.Data;
using WildLens.Journal;

namespace WildLens
{
    /// <summary>
    /// Scene-level composition root. Owns long-lived services (species database, journal) and global UI state
    /// (whether a menu is open, which pauses the world and frees the cursor). Other systems find it via Instance.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class WildLensGame : MonoBehaviour
    {
        [SerializeField] private SpeciesDatabase speciesDatabase;
        [Tooltip("Journal file name inside persistentDataPath/WildLens/.")]
        [SerializeField] private string journalFileName = "journal.json";

        public static WildLensGame Instance { get; private set; }

        public SpeciesDatabase Species { get; private set; }
        public JournalService Journal { get; private set; }

        public bool IsUiOpen { get; private set; }
        /// <summary>Frame on which a menu closed; input that closed it shouldn't be reused that frame.</summary>
        public int UiClosedFrame { get; private set; } = -1;
        public event Action<bool> UiOpenChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[WildLens] Duplicate WildLensGame found; destroying the extra one.");
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Species = speciesDatabase != null ? speciesDatabase : SpeciesDatabase.CreateRuntimeDefault();
            string path = Path.Combine(Application.persistentDataPath, "WildLens", journalFileName);
            Journal = new JournalService(Species, path);
            Journal.Load();
            Time.timeScale = 1f;
            GameSettings.Load();  // the player's options (1.12): saved volume, look, quality and window mode hold in every session
            GameSettings.Apply();
        }

        /// <summary>
        /// 1.13.1: one frame after the scene starts (so the animals, rain, mist and spray made in other Start methods exist), every renderer is checked once for a
        /// material that cannot be drawn (magenta) and repaired, and the Console gets one line saying what it was (see <see cref="WildLens.Wildlife.MaterialGuard.CheckScene"/>).
        /// </summary>
        private System.Collections.IEnumerator Start()
        {
            yield return null;
            if (Instance == this) WildLens.Wildlife.MaterialGuard.CheckScene(gameObject.scene);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                Time.timeScale = 1f;
            }
        }

        public void SetUiOpen(bool open)
        {
            if (IsUiOpen == open) return;
            IsUiOpen = open;
            if (!open) UiClosedFrame = Time.frameCount;
            Time.timeScale = open ? 0f : 1f;
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
            UiOpenChanged?.Invoke(open);
        }

        [ContextMenu("Reset Journal")]
        private void ResetJournal()
        {
            if (Journal != null) Journal.ResetJournal();
            else Debug.Log("[WildLens] Enter Play mode to reset the journal.");
        }
    }
}
