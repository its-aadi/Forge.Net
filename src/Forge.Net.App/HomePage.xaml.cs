namespace Forge.Net.App;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Forge.Net.App.Services;
using Forge.Net.Core.Analysis;
using Microsoft.Win32;
using MessageBox = System.Windows.MessageBox;

public partial class HomePage : UserControl
{
    public HomePage()
    {
        InitializeComponent();
        Loaded += (_, _) => RefreshRecent();
    }

    private void RefreshRecent()
    {
        var entries = RecentProjectsStore.Load();
        RecentList.ItemsSource = entries;
        EmptyRecentText.Visibility = entries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        RecentList.Visibility = entries.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void CreateProject_Click(object sender, RoutedEventArgs e) =>
        AppNavigator.NavigateToSetupWizard();

    private void OpenProject_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open Forge.NET solution",
            Filter = "Solution files (*.sln)|*.sln|All files (*.*)|*.*"
        };

        if (dialog.ShowDialog() != true)
            return;

        OpenSolution(dialog.FileName);
    }

    private void RecentList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (RecentList.SelectedItem is not RecentProjectEntry entry)
            return;

        RecentList.SelectedItem = null;
        OpenSolution(entry.Path);
    }

    private void OpenSolution(string path)
    {
        var result = SolutionAnalyzer.Analyze(path);
        if (!result.Success || result.Context is null)
        {
            MessageBox.Show(
                string.Join(Environment.NewLine, result.Errors),
                "Could not open solution",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        RecentProjectsStore.Add(result.Context.SolutionPath);
        AppNavigator.NavigateToTaskHub(result.Context);
    }
}
