using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.Serialization.Json;

namespace KeyboardBrowser
{
    public static class StorageService
    {
        private static readonly string DataFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "KeyboardBrowser",
            "data.json");

        public static BrowserData Load()
        {
            try
            {
                if (!File.Exists(DataFilePath))
                    return new BrowserData();

                using (var stream = File.OpenRead(DataFilePath))
                {
                    var serializer = new DataContractJsonSerializer(typeof(BrowserData));
                    var loaded = serializer.ReadObject(stream) as BrowserData;
                    return Normalize(loaded);
                }
            }
            catch
            {
                return new BrowserData();
            }
        }

        public static void Save(BrowserData data)
        {
            try
            {
                string dir = Path.GetDirectoryName(DataFilePath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                using (var stream = File.Create(DataFilePath))
                {
                    var serializer = new DataContractJsonSerializer(typeof(BrowserData));
                    serializer.WriteObject(stream, Normalize(data));
                }
            }
            catch
            {
            }
        }

        private static BrowserData Normalize(BrowserData data)
        {
            if (data == null)
                data = new BrowserData();
            if (data.Settings == null)
                data.Settings = new BrowserSettings();
            if (data.History == null)
                data.History = new ObservableCollection<HistoryEntry>();
            if (data.Bookmarks == null)
                data.Bookmarks = new ObservableCollection<BookmarkEntry>();
            return data;
        }
    }
}
