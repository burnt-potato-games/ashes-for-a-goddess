// AI-assisted: Claude Code, 17.11.2026, Ashes > Data > Import (CSV → SO_ tables) and Ashes > Data > Validate (Phase 4; offline trees Phase 7, 18.11.2026). Reviewed by: pending.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ashes.Data;
using UnityEditor;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Reads Assets/_Project/Data/CSV/*.csv (layout in DataImport) and writes the SO_ assets in Assets/_Project/Data.
    /// Adding a row = a new CSV line + Ashes > Data > Import. Import always runs the data check afterwards.
    /// </summary>
    public static class CsvImporter
    {
        public const string DataFolder = "Assets/_Project/Data";
        public const string CsvFolder = DataFolder + "/CSV";
        public const string CharactersPath = DataFolder + "/SO_Characters.asset";
        public const string ScenesPath = DataFolder + "/SO_Scenes.asset";
        public const string CluesPath = DataFolder + "/SO_Clues.asset";
        public const string FallbackLinesPath = DataFolder + "/SO_FallbackLines.asset";
        public const string LoreBiblePath = DataFolder + "/SO_LoreBible.asset";
        public const string OfflineTreesPath = DataFolder + "/SO_OfflineTrees.asset";

        // Tables with no CSV yet still get an empty asset, so later phases can reference them.
        private static readonly (string path, System.Type type)[] EmptyTables =
        {
            (DataFolder + "/SO_Barks.asset", typeof(BarkTable)),
            (DataFolder + "/SO_DanceCharts.asset", typeof(DanceChartTable)),
            (DataFolder + "/SO_Cutscenes.asset", typeof(CutsceneTable)),
        };

        [MenuItem("Ashes/Data/Import")]
        public static void ImportMenu()
        {
            Import();
        }

        [MenuItem("Ashes/Data/Validate")]
        public static void ValidateMenu()
        {
            Validate();
        }

        /// <summary>Batch entry: -executeMethod Ashes.EditorTools.CsvImporter.ImportAll</summary>
        public static void ImportAll()
        {
            Import();
        }

        /// <summary>Imports every CSV table; returns the number of errors (import + data check).</summary>
        public static int Import()
        {
            var errors = new List<string>();
            List<CharacterCard> characters = DataImport.Characters(Read("Characters"), Read("CharacterSecrets"), Read("CharacterValues"), Read("SpoilerKeywords"), errors);
            List<SceneCard> scenes = DataImport.Scenes(Read("Scenes"), Read("SceneBeats"), errors);
            List<ClueData> clues = DataImport.Clues(Read("Clues"), errors);
            List<FallbackLine> lines = DataImport.FallbackLines(Read("FallbackLines"), errors);
            string lore = DataImport.LoreBibleText(Read("LoreBible"));
            List<OfflineNode> trees = DataImport.OfflineTrees(Read("OfflineTrees"), errors);
            List<BarkData> barks = DataImport.Barks(Read("Barks"), errors);
            LoadOrCreate<BarkTable>(DataFolder + "/SO_Barks.asset").SetRows(barks);

            LoadOrCreate<CharacterTable>(CharactersPath).SetRows(characters);
            LoadOrCreate<SceneTable>(ScenesPath).SetRows(scenes);
            LoadOrCreate<ClueTable>(CluesPath).SetRows(clues);
            LoadOrCreate<FallbackLineTable>(FallbackLinesPath).SetRows(lines);
            LoadOrCreate<LoreBible>(LoreBiblePath).SetText(lore);
            LoadOrCreate<OfflineTreeTable>(OfflineTreesPath).SetRows(trees);
            foreach ((string path, System.Type type) in EmptyTables)
            {
                if (AssetDatabase.LoadAssetAtPath<ScriptableObject>(path) == null)
                {
                    AssetDatabase.CreateAsset(ScriptableObject.CreateInstance(type), path);
                }
            }
            AssetDatabase.SaveAssets();

            foreach (string error in errors)
            {
                Debug.LogError("[Ashes Data] Import: " + error);
            }
            Debug.Log("[Ashes Data] Imported " + characters.Count + " characters, " + scenes.Count + " scenes, " + clues.Count +
                      " clues, " + lines.Count + " fallback lines, " + trees.Count + " offline tree nodes, lore bible " + WordCount(lore) + " words.");
            return errors.Count + Validate();
        }

        /// <summary>Checks the imported assets; returns the number of errors (warnings are not counted).</summary>
        public static int Validate()
        {
            CharacterTable characters = AssetDatabase.LoadAssetAtPath<CharacterTable>(CharactersPath);
            SceneTable scenes = AssetDatabase.LoadAssetAtPath<SceneTable>(ScenesPath);
            ClueTable clues = AssetDatabase.LoadAssetAtPath<ClueTable>(CluesPath);
            FallbackLineTable lines = AssetDatabase.LoadAssetAtPath<FallbackLineTable>(FallbackLinesPath);
            LoreBible lore = AssetDatabase.LoadAssetAtPath<LoreBible>(LoreBiblePath);
            OfflineTreeTable trees = AssetDatabase.LoadAssetAtPath<OfflineTreeTable>(OfflineTreesPath);
            if (characters == null || scenes == null || clues == null || lines == null || lore == null)
            {
                Debug.LogError("[Ashes Data] Validate: data assets missing; run Ashes > Data > Import first.");
                return 1;
            }

            List<DataIssue> issues = DataValidator.Check(characters.Rows, scenes.Rows, clues.Rows, lines.Rows, lore.Text, trees != null ? trees.Rows : null);
            int errorCount = issues.Count(i => i.Severity == DataIssueSeverity.Error);
            foreach (DataIssue issue in issues)
            {
                if (issue.Severity == DataIssueSeverity.Error)
                {
                    Debug.LogError("[Ashes Data] " + issue);
                }
                else
                {
                    Debug.LogWarning("[Ashes Data] " + issue);
                }
            }
            Debug.Log("[Ashes Data] Validate: " + errorCount + " errors, " + (issues.Count - errorCount) + " warnings.");
            return errorCount;
        }

        private static string Read(string table)
        {
            string path = Path.Combine(CsvFolder, table + ".csv");
            if (!File.Exists(path))
            {
                Debug.LogWarning("[Ashes Data] Missing " + path + " (table left empty).");
                return "";
            }
            return File.ReadAllText(path);
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static int WordCount(string text)
        {
            return (text ?? "").Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries).Length;
        }
    }
}
