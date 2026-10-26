using System;
using System.Collections.Generic;
using UnityEngine;

namespace IndigiTrail.Heritage
{
    /// <summary>
    /// Pure progress state: no PlayerPrefs, no Firestore, no scene dependencies.
    /// The future authenticated cloud bridge will use ExportJson/TryImportJson.
    /// </summary>
    public sealed class HeritageJournalProgress
    {
        public const int SchemaVersion = 1;

        [Serializable]
        private sealed class Snapshot
        {
            public int schemaVersion;
            public string[] unlockedEntryIds;
        }

        private readonly HashSet<string> unlocked =
            new HashSet<string>(StringComparer.Ordinal);

        public int UnlockedCount { get { return unlocked.Count; } }

        public bool IsUnlocked(string entryId)
        {
            return !string.IsNullOrEmpty(entryId) && unlocked.Contains(entryId);
        }

        /// <returns>True only for the first unlock of a valid catalog ID.</returns>
        public bool TryUnlock(string entryId)
        {
            return HeritageJournalCatalog.Contains(entryId) && unlocked.Add(entryId);
        }

        public int GetUnlockedCount(HeritageJournalChapter chapter)
        {
            int count = 0;
            foreach (HeritageJournalEntry entry in HeritageJournalCatalog.GetByChapter(chapter))
                if (unlocked.Contains(entry.Id)) count++;
            return count;
        }

        /// <summary>Returns a new sorted list; callers cannot mutate internal state.</summary>
        public IReadOnlyList<string> GetUnlockedIds()
        {
            var ids = new List<string>(unlocked);
            ids.Sort(StringComparer.Ordinal);
            return ids.AsReadOnly();
        }

        public string ExportJson()
        {
            var ids = new List<string>(unlocked);
            ids.Sort(StringComparer.Ordinal);
            return JsonUtility.ToJson(new Snapshot
            {
                schemaVersion = SchemaVersion,
                unlockedEntryIds = ids.ToArray()
            });
        }

        /// <summary>
        /// Validates entire JSON before touching state. Rejects unknown IDs and
        /// unsupported schemas rather than silently discarding discoveries.
        /// merge=true is appropriate when reconciling the same learner's saves.
        /// replace is reserved for a future verified account-specific load.
        /// </summary>
        public bool TryImportJson(string json, bool merge, out bool changed)
        {
            changed = false;
            if (string.IsNullOrWhiteSpace(json)) return false;

            Snapshot snapshot;
            try
            {
                snapshot = JsonUtility.FromJson<Snapshot>(json);
            }
            catch (Exception)
            {
                return false;
            }

            if (snapshot == null || snapshot.schemaVersion != SchemaVersion ||
                snapshot.unlockedEntryIds == null)
                return false;

            var incoming = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in snapshot.unlockedEntryIds)
            {
                if (!HeritageJournalCatalog.Contains(id))
                    return false;
                incoming.Add(id);
            }

            if (merge)
            {
                foreach (string id in incoming)
                    if (unlocked.Add(id)) changed = true;
                return true;
            }

            if (unlocked.SetEquals(incoming)) return true;
            unlocked.Clear();
            unlocked.UnionWith(incoming);
            changed = true;
            return true;
        }
    }
}
