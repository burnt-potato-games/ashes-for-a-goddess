// AI-assisted: Claude Code, 22.11.2026, JSON checkpoint save with a safe write and Continue (Phase 8). Reviewed by: pending.
using System;
using System.IO;
using Newtonsoft.Json;

namespace Ashes.Core
{
    /// <summary>
    /// Writes AshesSaveData as JSON (Newtonsoft Json) to save.json. Plain C#: the folder is passed in
    /// (GameManager uses Application.persistentDataPath; tests use a temp folder). The file is written to
    /// save.json.tmp first and then moved, so a crash while saving never leaves half a file.
    /// </summary>
    public sealed class SaveSystem
    {
        public const string FileName = "save.json";

        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore,
        };

        public SaveSystem(string folder)
        {
            Folder = folder;
        }

        public string Folder { get; }

        public string FilePath => Path.Combine(Folder, FileName);

        /// <summary>True when a checkpoint exists (the title screen shows Continue).</summary>
        public bool HasSave => File.Exists(FilePath);

        /// <summary>Why the last Load failed (empty when it worked).</summary>
        public string LastError { get; private set; } = "";

        public void Save(AshesSaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            Directory.CreateDirectory(Folder);
            data.Version = AshesSaveData.CurrentVersion;
            data.SavedAtUtc = DateTime.UtcNow.ToString("o");
            string json = JsonConvert.SerializeObject(data, Settings);
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, json);
            if (File.Exists(FilePath)) File.Delete(FilePath);
            File.Move(temp, FilePath);
        }

        /// <summary>Reads the checkpoint. False when there is none or it cannot be read (the file is kept).</summary>
        public bool TryLoad(out AshesSaveData data)
        {
            data = null;
            LastError = "";
            if (!HasSave)
            {
                LastError = "No save file.";
                return false;
            }
            try
            {
                data = JsonConvert.DeserializeObject<AshesSaveData>(File.ReadAllText(FilePath), Settings);
            }
            catch (Exception e) when (e is JsonException || e is IOException)
            {
                LastError = "Save file could not be read: " + e.Message;
                data = null;
                return false;
            }
            if (data == null)
            {
                LastError = "Save file is empty.";
                return false;
            }
            if (data.Version > AshesSaveData.CurrentVersion)
            {
                LastError = "Save file is from a newer version (" + data.Version + ").";
                data = null;
                return false;
            }
            data.Chapter = Math.Max(ChapterDefaults.FirstChapter, Math.Min(ChapterDefaults.Epilogue, data.Chapter));
            return true;
        }

        public void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
            if (File.Exists(FilePath + ".tmp")) File.Delete(FilePath + ".tmp");
        }
    }
}
