using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EscapeRoom
{
    /// <summary>
    /// Token IDs come from StreamingAssets/tokens.json, so changing a number there changes which marker
    /// the game reacts to - no Inspector or code changes needed. In a build the file is in
    /// "<Game>_Data/StreamingAssets/tokens.json" and can be edited there too.
    ///
    /// Applied automatically after every scene load (before any Start()). Entries with id -1 are ignored,
    /// so the Inspector values stay in use for them.
    /// Other scripts can ask for an ID: TokenConfig.Id("key").
    /// </summary>
    public static class TokenConfig
    {
        public const string FileName = "tokens.json";

        [Serializable]
        public class Entry
        {
            public string name;
            public int id = -1;
            public string role;
        }

        [Serializable]
        class FileData
        {
            public Entry[] tokens;
        }

        static readonly Dictionary<string, int> Ids = new(StringComparer.OrdinalIgnoreCase);

        public static string FilePath => Path.Combine(Application.streamingAssetsPath, FileName);
        public static bool Loaded { get; private set; }

        /// <summary>ID of a token by name ("ring", "lab", "server", "key", "hand", "hint"), or fallback.</summary>
        public static int Id(string name, int fallback = -1) =>
            Ids.TryGetValue(name, out int id) && id >= 0 ? id : fallback;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            Load();
            ApplyToScene();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyToScene();

        /// <summary>(Re)reads tokens.json.</summary>
        public static void Load()
        {
            Ids.Clear();
            Loaded = false;
            if (!File.Exists(FilePath))
            {
                Debug.LogWarning($"[EscapeRoom] {FilePath} not found - using the token IDs set in the Inspector.");
                return;
            }
            try
            {
                var data = JsonUtility.FromJson<FileData>(File.ReadAllText(FilePath));
                if (data?.tokens != null)
                    foreach (var t in data.tokens)
                        if (!string.IsNullOrWhiteSpace(t.name)) Ids[t.name.Trim()] = t.id;
                Loaded = true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[EscapeRoom] Could not read {FilePath}: {e.Message} - using the Inspector values.");
            }
        }

        /// <summary>Writes the IDs from tokens.json into the objects of the loaded scene(s).</summary>
        public static void ApplyToScene()
        {
            if (!Loaded) return;
            int ring = Id("ring"), lab = Id("lab"), server = Id("server"), hand = Id("hand"), hint = Id("hint");

            foreach (var v in UnityEngine.Object.FindObjectsByType<BirdViewController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (lab >= 0) v.labTokenId = lab;
                if (server >= 0) v.serverTokenId = server;
                if (ring >= 0) v.ringTokenId = ring;
            }

            foreach (var p in UnityEngine.Object.FindObjectsByType<SwitchPuzzle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (hand >= 0) p.handTokenId = hand;
                if (ring >= 0) p.ringTokenId = ring;
            }

            foreach (var input in UnityEngine.Object.FindObjectsByType<TangibleInput>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (lab >= 0) input.leftSimulatedId = lab;
                if (server >= 0) input.rightSimulatedId = server;
                if (ring >= 0) input.ringSimulatedId = ring;
                if (hand >= 0) input.handSimulatedId = hand;
                if (hint >= 0) input.hintSimulatedId = hint;
            }

            foreach (var hud in UnityEngine.Object.FindObjectsByType<GameHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (hint >= 0) hud.hintTokenId = hint;
            }

            Debug.Log($"[EscapeRoom] Token IDs from {FileName}: ring={ring}, lab={lab}, server={server}, key={Id("key")}, hand={hand}, hint={hint}");
        }
    }
}
