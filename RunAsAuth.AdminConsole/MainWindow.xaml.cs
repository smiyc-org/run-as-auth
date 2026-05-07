using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using RunAsAuth.Shared.Models;

namespace RunAsAuth.AdminConsole;

public partial class MainWindow : Window
{
    private List<InstalledApp> _allApps = new();
    private ObservableCollection<InstalledApp> _filteredApps = new();
    private ProtectedAppConfig _config = new();

    public MainWindow()
    {
        InitializeComponent();
        AppGrid.ItemsSource = _filteredApps;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        SetStatus("Loading installed applications...");
        _config = ConfigManager.Load();

        _allApps = await Task.Run(() => InstalledAppScanner.Scan().ToList());

        // Mark apps that are already protected
        var protectedPaths = _config.ProtectedApps
            .Where(p => p.Enabled)
            .Select(p => p.ExecutablePath)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var app in _allApps)
            app.IsProtected = protectedPaths.Contains(app.ExecutablePath);

        ApplyFilter();
        SetStatus($"Loaded {_allApps.Count} installed applications.");
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        SearchPlaceholder.Visibility = string.IsNullOrEmpty(SearchBox.Text)
            ? Visibility.Visible : Visibility.Collapsed;
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var filter = SearchBox.Text.Trim();
        _filteredApps.Clear();

        foreach (var app in _allApps)
        {
            if (string.IsNullOrEmpty(filter) ||
                app.DisplayName.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                app.Publisher.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                _filteredApps.Add(app);
            }
        }
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        _allApps.Clear();
        _filteredApps.Clear();
        await Task.Run(() => _allApps = InstalledAppScanner.Scan().ToList());
        _config = ConfigManager.Load();

        var protectedPaths = _config.ProtectedApps
            .Select(p => p.ExecutablePath)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var app in _allApps)
            app.IsProtected = protectedPaths.Contains(app.ExecutablePath);

        ApplyFilter();
        SetStatus($"Refreshed — {_allApps.Count} apps.");
    }

    private void AppGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var count = AppGrid.SelectedItems.Count;
        SelectionLabel.Text = count > 0 ? $"{count} selected" : string.Empty;

        if (count == 1 && AppGrid.SelectedItem is InstalledApp app)
            LoadAuditLog(app);
        else
            AuditGrid.ItemsSource = null;
    }

    private void LoadAuditLog(InstalledApp app)
    {
        AuditLabel.Text = $"Recent auth events — {app.DisplayName}";
        AuditGrid.ItemsSource = AuditViewer.GetRecentEvents(app.ExecutablePath);
    }

    private void ProtectSelectedButton_Click(object sender, RoutedEventArgs e)
    {
        foreach (InstalledApp item in AppGrid.SelectedItems)
            item.IsProtected = true;

        AppGrid.Items.Refresh();
        SetStatus($"Marked {AppGrid.SelectedItems.Count} app(s) for protection. Click Save to write config.");
    }

    private void RemoveProtectionButton_Click(object sender, RoutedEventArgs e)
    {
        foreach (InstalledApp item in AppGrid.SelectedItems)
            item.IsProtected = false;

        AppGrid.Items.Refresh();
        SetStatus("Protection removed from selected apps. Click Save to write config.");
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var adminUpn = Environment.UserName;

        // Rebuild protected apps list from current UI state
        var existingByPath = _config.ProtectedApps
            .ToDictionary(p => p.ExecutablePath, StringComparer.OrdinalIgnoreCase);

        var newList = _allApps
            .Where(a => a.IsProtected)
            .Select(a => existingByPath.TryGetValue(a.ExecutablePath, out var existing)
                ? existing  // Preserve original AddedBy/AddedAt
                : ConfigManager.BuildEntry(a, adminUpn))
            .ToList();

        _config.ProtectedApps = newList;
        ConfigManager.Save(_config);
        SetStatus($"Saved — {newList.Count} protected app(s).");
    }

    private void ExportConfigButton_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Title = "Export Config",
            Filter = "JSON files (*.json)|*.json",
            FileName = "config.json"
        };

        if (dlg.ShowDialog() != true) return;

        var json = ConfigManager.ExportJson(_config);
        File.WriteAllText(dlg.FileName, json);
        SetStatus($"Config exported to {dlg.FileName}");
    }

    private void SetStatus(string message) => StatusBarText.Text = message;
}
