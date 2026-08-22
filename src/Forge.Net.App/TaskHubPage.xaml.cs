namespace Forge.Net.App;

using System.Windows;
using System.Windows.Controls;
using Forge.Net.App.Services;
using Forge.Net.Core.Analysis;
using Forge.Net.Templates;

public partial class TaskHubPage : UserControl
{
    private readonly ForgeProjectContext _context;

    public TaskHubPage(ForgeProjectContext context)
    {
        _context = context;
        InitializeComponent();
        Loaded += (_, _) => BindProject();
    }

    private void BindProject()
    {
        ProjectNameText.Text = _context.ProjectName;
        ProjectMetaText.Text = $"{_context.ProjectType} · {_context.Framework.DisplayName}";
        ProjectPathText.Text = _context.SolutionPath;

        FeatureChipsPanel.Children.Clear();
        if (_context.EnabledFeatures.Count == 0)
        {
            FeatureChipsPanel.Children.Add(new TextBlock
            {
                Text = "Baseline only (no optional integrations detected)",
                Style = (Style)FindResource("HintText")
            });
        }
        else
        {
            foreach (var feature in _context.EnabledFeatures)
                FeatureChipsPanel.Children.Add(CreateChip(feature));
        }

        var registry = TaskServices.CreateTaskRegistry();
        TaskCardsList.ItemsSource = registry.GetAvailability(_context);
    }

    private static Border CreateChip(string text)
    {
        return new Border
        {
            Style = (Style)Application.Current.FindResource("FeatureChip"),
            Child = new TextBlock
            {
                Text = text,
                Style = (Style)Application.Current.FindResource("FeatureChipText")
            }
        };
    }

    private void BackToHome_Click(object sender, RoutedEventArgs e) =>
        AppNavigator.NavigateToHome();

    private void ChangeProject_Click(object sender, RoutedEventArgs e) =>
        AppNavigator.NavigateToHome();

    private void RunTask_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string taskId })
            return;

        var registry = TaskServices.CreateTaskRegistry();
        var task = registry.Get(taskId);
        RecentProjectsStore.Add(_context.SolutionPath);
        AppNavigator.NavigateToTaskWizard(_context, taskId, task.Descriptor.Name);
    }
}
