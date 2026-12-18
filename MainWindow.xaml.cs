using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using System;
using System.Collections.ObjectModel;
using System.Configuration;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace KeyboardBrowser
{
    public partial class MainWindow : Window
    {
        private readonly BrowserData _data;
        private readonly ObservableCollection<BrowserTab> _tabs = new ObservableCollection<BrowserTab>();
        private CoreWebView2Environment _webViewEnv;
        private BrowserTab _activeTab;
        private bool _isLoadingSettings;

        public MainWindow()
        {
            InitializeComponent();

            _data = StorageService.Load();
            TabsList.ItemsSource = _tabs;
            BookmarksList.ItemsSource = _data.Bookmarks;
            HistoryList.ItemsSource = _data.History;

            _isLoadingSettings = true;
            KbNavCheckBox.IsChecked = _data.Settings.KeyboardNavigationEnabled;
            HomeUrlBox.Text = _data.Settings.HomeUrl;
            SearchTemplateBox.Text = _data.Settings.SearchTemplate;
            _isLoadingSettings = false;

            Loaded += async (_, __) =>
            {
                _webViewEnv = await CoreWebView2Environment.CreateAsync();
                await CreateTabAsync(_data.Settings.HomeUrl);
            };
        }

        private async Task CreateTabAsync(string url)
        {
            var webView = new WebView2
            {
                Visibility = Visibility.Collapsed
            };

            var tab = new BrowserTab
            {
                Title = "Загрузка...",
                Url = url,
                WebView = webView
            };

            _tabs.Add(tab);
            BrowserHost.Children.Add(webView);
            TabsList.SelectedItem = tab;

            await webView.EnsureCoreWebView2Async(_webViewEnv);
            tab.IsInitialized = true;

            var core = webView.CoreWebView2;
            await core.AddScriptToExecuteOnDocumentCreatedAsync(KeyboardScript.Script);
            await SyncKbNavSettingAsync(webView);

            webView.KeyDown += (_, args) =>
            {
                bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
                if (ctrl && args.Key == Key.L)
                {
                    args.Handled = true;
                    AddressBox.Focus();
                    AddressBox.SelectAll();
                }
                else if (ctrl && args.Key == Key.T)
                {
                    args.Handled = true;
                    var task = CreateTabAsync(_data.Settings.HomeUrl);
                }
                else if (ctrl && args.Key == Key.W)
                {
                    args.Handled = true;
                    CloseTab(tab);
                }
                else if (args.Key == Key.F5)
                {
                    args.Handled = true;
                    core.Reload();
                }
            };

            webView.NavigationStarting += (_, __) =>
            {
                if (tab == _activeTab)
                    LoadBar.Visibility = Visibility.Visible;
            };

            webView.NavigationCompleted += async (_, __) =>
            {
                if (tab == _activeTab)
                    LoadBar.Visibility = Visibility.Collapsed;

                await SyncKbNavSettingAsync(webView);
                tab.Url = core.Source;
                tab.Title = string.IsNullOrWhiteSpace(core.DocumentTitle) ? core.Source : core.DocumentTitle;
                TabsList.Items.Refresh();

                if (tab == _activeTab)
                {
                    AddressBox.Text = tab.Url;
                    Title = tab.Title + " — KeyboardBrowser";
                }

                if (!string.IsNullOrWhiteSpace(tab.Url) && !tab.Url.StartsWith("about:"))
                {
                    _data.History.Insert(0, new HistoryEntry
                    {
                        Title = tab.Title,
                        Url = tab.Url,
                        VisitedAt = DateTime.Now
                    });
                    StorageService.Save(_data);
                }
            };

            core.DocumentTitleChanged += (_, __) =>
            {
                tab.Title = string.IsNullOrWhiteSpace(core.DocumentTitle) ? core.Source : core.DocumentTitle;
                TabsList.Items.Refresh();
                if (tab == _activeTab)
                    Title = tab.Title + " — KeyboardBrowser";
            };

            NavigateTab(tab, url);
        }

        private void TabsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selected = TabsList.SelectedItem as BrowserTab;
            if (selected == null)
                return;

            _activeTab = selected;
            foreach (var t in _tabs)
                t.WebView.Visibility = t == selected ? Visibility.Visible : Visibility.Collapsed;

            AddressBox.Text = selected.Url;
            Title = selected.Title + " — KeyboardBrowser";
            selected.WebView.Focus();
        }

        private void NavigateTab(BrowserTab tab, string rawInput)
        {
            if (tab == null || !tab.IsInitialized)
                return;

            string target = NormalizeUrl(rawInput);
            tab.Url = target;
            tab.WebView.CoreWebView2.Navigate(target);
            tab.WebView.Focus();
        }

        private string NormalizeUrl(string input)
        {
            string trimmed = (input ?? "").Trim();
            if (string.IsNullOrEmpty(trimmed))
                return _data.Settings.HomeUrl;

            Uri abs;
            if (Uri.TryCreate(trimmed, UriKind.Absolute, out abs) &&
                (abs.Scheme == Uri.UriSchemeHttp || abs.Scheme == Uri.UriSchemeHttps))
                return abs.ToString();

            if (!trimmed.Contains(" ") && trimmed.Contains("."))
                return "https://" + trimmed;

            return string.Format(_data.Settings.SearchTemplate, Uri.EscapeDataString(trimmed));
        }

        private async Task SyncKbNavSettingAsync(WebView2 webView)
        {
            if (webView == null || webView.CoreWebView2 == null)
                return;

            string flag = _data.Settings.KeyboardNavigationEnabled ? "true" : "false";
            await webView.CoreWebView2.ExecuteScriptAsync(
                "if (window.__setKbNavEnabled) window.__setKbNavEnabled(" + flag + ");");
        }

        private void AddressBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                NavigateTab(_activeTab, AddressBox.Text);
                e.Handled = true;
            }
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.L)
            {
                AddressBox.Focus();
                AddressBox.SelectAll();
                e.Handled = true;
            }
            else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.T)
            {
                var task = CreateTabAsync(_data.Settings.HomeUrl);
                e.Handled = true;
            }
            else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.W && _activeTab != null)
            {
                CloseTab(_activeTab);
                e.Handled = true;
            }
            else if (e.Key == Key.F5 && _activeTab != null && _activeTab.IsInitialized)
            {
                _activeTab.WebView.CoreWebView2.Reload();
                e.Handled = true;
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            if (_activeTab != null && _activeTab.IsInitialized && _activeTab.WebView.CoreWebView2.CanGoBack)
                _activeTab.WebView.CoreWebView2.GoBack();
        }

        private void Forward_Click(object sender, RoutedEventArgs e)
        {
            if (_activeTab != null && _activeTab.IsInitialized && _activeTab.WebView.CoreWebView2.CanGoForward)
                _activeTab.WebView.CoreWebView2.GoForward();
        }

        private void Reload_Click(object sender, RoutedEventArgs e)
        {
            if (_activeTab != null && _activeTab.IsInitialized)
                _activeTab.WebView.CoreWebView2.Reload();
        }

        private void Home_Click(object sender, RoutedEventArgs e)
        {
            NavigateTab(_activeTab, _data.Settings.HomeUrl);
        }

        private async void NewTab_Click(object sender, RoutedEventArgs e)
        {
            await CreateTabAsync(_data.Settings.HomeUrl);
        }

        private void CloseTab_Click(object sender, RoutedEventArgs e)
        {
            var el = sender as FrameworkElement;
            var tab = el != null ? el.Tag as BrowserTab : null;
            if (tab != null)
                CloseTab(tab);
        }

        private void CloseTab(BrowserTab tab)
        {
            if (_tabs.Count == 1)
            {
                NavigateTab(tab, _data.Settings.HomeUrl);
                return;
            }

            int idx = _tabs.IndexOf(tab);
            _tabs.Remove(tab);
            BrowserHost.Children.Remove(tab.WebView);
            tab.WebView.Dispose();

            TabsList.SelectedIndex = Math.Max(0, Math.Min(idx, _tabs.Count - 1));
        }

        private void TogglePane(UIElement targetPane)
        {
            if (SidePanel.Visibility == Visibility.Visible && targetPane.Visibility == Visibility.Visible)
            {
                SidePanel.Visibility = Visibility.Collapsed;
                targetPane.Visibility = Visibility.Collapsed;
                return;
            }

            BookmarksPane.Visibility = Visibility.Collapsed;
            HistoryPane.Visibility = Visibility.Collapsed;
            SettingsPane.Visibility = Visibility.Collapsed;
            targetPane.Visibility = Visibility.Visible;
            SidePanel.Visibility = Visibility.Visible;
        }
        private void ToggleBookmarks_Click(object sender, RoutedEventArgs e)
        {
            TogglePane(BookmarksPane);
        }
        private void ToggleHistory_Click(object sender, RoutedEventArgs e)
        {
            TogglePane(HistoryPane);
        }
        private void ToggleSettings_Click(object sender, RoutedEventArgs e)
        {
            TogglePane(SettingsPane);
        }
        private void AddBookmark_Click(object sender, RoutedEventArgs e)
        {
            if (_activeTab == null || string.IsNullOrWhiteSpace(_activeTab.Url))
                return;
            bool exists = _data.Bookmarks.Any(b =>
            string.Equals(b.Url, _activeTab.Url, StringComparison.OrdinalIgnoreCase));
            if (exists)
                return;
            _data.Bookmarks.Insert(0, new BookmarkEntry
            {
                Title = string.IsNullOrWhiteSpace(_activeTab.Title) ? _activeTab.Url : _activeTab.Title,
                Url = _activeTab.Url
            });
            StorageService.Save(_data);
        }
        private void DeleteBookmark_Click(object sender, RoutedEventArgs e)
        {
            var el = sender as FrameworkElement;
            var entry = el != null ? el.Tag as BookmarkEntry : null;
            if (entry != null)
            {
                _data.Bookmarks.Remove(entry);
                StorageService.Save(_data);
            }
        }
        private void BookmarksList_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            var entry = BookmarksList.SelectedItem as BookmarkEntry;
            if (entry != null)
                NavigateTab(_activeTab, entry.Url);
        }
        private void HistoryList_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            var entry = HistoryList.SelectedItem as HistoryEntry;
            if (entry != null)
                NavigateTab(_activeTab, entry.Url);
        }
        private void ClearHistory_Click(object sender, RoutedEventArgs e)
        {
            _data.History.Clear();
            StorageService.Save(_data);
        }
        private async void KbNavCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (_isLoadingSettings)
                return;
            _data.Settings.KeyboardNavigationEnabled = KbNavCheckBox.IsChecked == true;
            StorageService.Save(_data);
            foreach (var tab in _tabs)
                await SyncKbNavSettingAsync(tab.WebView);
        }
        private void SaveSettings_Click(object sender, RoutedEventArgs e)
        {
            string home = (HomeUrlBox.Text ?? "").Trim();
            string search = (SearchTemplateBox.Text ?? "").Trim();
            if (!string.IsNullOrEmpty(home))
                _data.Settings.HomeUrl = home;
            if (!string.IsNullOrEmpty(search) && search.Contains("{0}"))
                _data.Settings.SearchTemplate = search;
            StorageService.Save(_data);
        }
    }
}