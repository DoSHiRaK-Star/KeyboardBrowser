using System;
using System.Collections.ObjectModel;
using Microsoft.Web.WebView2.Wpf;

namespace KeyboardBrowser
{
    public class HistoryEntry
    {
        public string Title { get; set; } = "";
        public string Url { get; set; } = "";
        public DateTime VisitedAt { get; set; } = DateTime.Now;
    }

    public class BookmarkEntry
    {
        public string Title { get; set; } = "";
        public string Url { get; set; } = "";
    }

    public class BrowserSettings
    {
        public string HomeUrl { get; set; } = "https://example.com";
        public string SearchTemplate { get; set; } = "https://duckduckgo.com/?q={0}";
        public bool KeyboardNavigationEnabled { get; set; } = true;
    }

    public class BrowserData
    {
        public BrowserSettings Settings { get; set; } = new BrowserSettings();
        public ObservableCollection<HistoryEntry> History { get; set; } = new ObservableCollection<HistoryEntry>();
        public ObservableCollection<BookmarkEntry> Bookmarks { get; set; } = new ObservableCollection<BookmarkEntry>();
    }

    public class BrowserTab
    {
        public string Title { get; set; } = "Новая вкладка";
        public string Url { get; set; } = "";
        public WebView2 WebView { get; set; }
        public bool IsInitialized { get; set; }
    }
}
