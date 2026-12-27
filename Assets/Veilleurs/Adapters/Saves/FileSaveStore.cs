using System;
using System.IO;
using Newtonsoft.Json;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    public sealed class FileSaveStore : ISaveStore
    {
        private readonly string _path;

        public FileSaveStore(string path)
        {
            _path = path;
        }

        public bool Save(GameState state)
        {
            string draft = _path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                File.WriteAllText(draft, JsonConvert.SerializeObject(new SaveFile(SaveFile.CurrentFormat, state), GameJson.Settings));
                if (File.Exists(_path))
                {
                    File.Replace(draft, _path, null);
                }
                else
                {
                    File.Move(draft, _path);
                }

                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                return false;
            }
        }

        public LoadedSave Load()
        {
            if (!File.Exists(_path))
            {
                return new LoadedSave(LoadedSaveKind.Missing, null);
            }

            try
            {
                SaveFile file = JsonConvert.DeserializeObject<SaveFile>(File.ReadAllText(_path), GameJson.Settings);
                return file?.State == null || file.Format != SaveFile.CurrentFormat
                    ? new LoadedSave(LoadedSaveKind.Unreadable, null)
                    : new LoadedSave(LoadedSaveKind.Found, file.State);
            }
            catch (Exception error) when (error is JsonException || error is IOException || error is UnauthorizedAccessException)
            {
                return new LoadedSave(LoadedSaveKind.Unreadable, null);
            }
        }
    }
}
