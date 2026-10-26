using System;
using System.Collections.Generic;
using UnityEngine;

namespace IndigiTrail.Heritage
{
    /// <summary>
    /// Phase 1 global runtime journal. Persists across Unity scene transitions
    /// in the same game session, but DOES NOT save to disk or Firebase yet.
    /// No quest integration, UI, or assessment locks are active in Phase 1.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HeritageJournalManager : MonoBehaviour
    {
        private const string RuntimeObjectName = "__IndigiTrailHeritageJournal";
        private static HeritageJournalManager instance;
        private static bool isQuitting;
        private readonly HeritageJournalProgress progress = new HeritageJournalProgress();

        /// <summary>Fires once for each newly unlocked entry. No duplicate events.</summary>
        public event Action<HeritageJournalEntry> EntryUnlocked;

        /// <summary>Fires once if imported progress changes the unlocked IDs.</summary>
        public event Action ProgressChangedFromImport;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            instance = null;
            isQuitting = false;
        }

        /// <summary>Creates itself on first access; never needs to be placed in a scene.</summary>
        public static HeritageJournalManager Instance
        {
            get
            {
                if (isQuitting) return null;
                if (instance != null) return instance;

                instance = FindObjectOfType<HeritageJournalManager>();
                if (instance != null) return instance;

                GameObject root = new GameObject(RuntimeObjectName);
                return root.AddComponent<HeritageJournalManager>();
            }
        }

        public int UnlockedCount { get { return progress.UnlockedCount; } }
        public int TotalEntryCount { get { return HeritageJournalCatalog.Entries.Count; } }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void OnApplicationQuit()
        {
            isQuitting = true;
        }

        public bool IsUnlocked(string entryId)
        {
            return progress.IsUnlocked(entryId);
        }

        public int GetUnlockedCount(HeritageJournalChapter chapter)
        {
            return progress.GetUnlockedCount(chapter);
        }

        public IReadOnlyList<string> GetUnlockedEntryIds()
        {
            return progress.GetUnlockedIds();
        }

        public bool TryUnlock(string entryId)
        {
            HeritageJournalEntry entry;
            if (!HeritageJournalCatalog.TryGet(entryId, out entry))
                return false;

            if (!progress.TryUnlock(entryId))
                return false;

            Action<HeritageJournalEntry> callback = EntryUnlocked;
            if (callback != null) callback(entry);
            return true;
        }

        public string ExportProgressJson()
        {
            return progress.ExportJson();
        }

        /// <summary>
        /// Safe default: merge known IDs from the SAME LEARNER. No external
        /// persistence is performed. Only use replaceExisting=true after the
        /// future save bridge has verified the account and loaded its snapshot.
        /// </summary>
        public bool TryImportProgressJson(string json, bool replaceExisting = false)
        {
            bool changed;
            bool ok = progress.TryImportJson(json, !replaceExisting, out changed);
            if (ok && changed)
            {
                Action callback = ProgressChangedFromImport;
                if (callback != null) callback();
            }
            return ok;
        }
    }
}
