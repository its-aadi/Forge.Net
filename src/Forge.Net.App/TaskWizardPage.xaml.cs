namespace Forge.Net.App;

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using Forge.Net.App.Services;
using Forge.Net.Core.Analysis;
using Forge.Net.Core.Models;
using Forge.Net.Core.Tasks;
using Forge.Net.Templates;
using Forge.Net.Templates.Tasks;
using MessageBox = System.Windows.MessageBox;

public partial class TaskWizardPage : System.Windows.Controls.UserControl
{
    private readonly ForgeProjectContext _context;
    private readonly string _taskId;
    private int _step = 1;
    private readonly ObservableCollection<PropertyRow> _properties = new();
    private TaskDiffPreviewResult? _pendingDiffPreview;
    private TaskOptions? _pendingOptions;

    public IReadOnlyList<string> PropertyTypes { get; } =
        ["string", "int", "long", "decimal", "double", "float", "bool", "DateTime", "DateOnly", "Guid", "byte", "short"];

    public TaskWizardPage(ForgeProjectContext context, string taskId, string taskName)
    {
        _context = context;
        _taskId = taskId;
        InitializeComponent();
        DataContext = this;
        TaskTitleText.Text = taskName;
        ConfigureForTask();
        ShowStep(1);
    }

    private void ConfigureForTask()
    {
        _properties.Clear();
        foreach (var p in PropertyDefinition.DefaultEntityProperties)
            _properties.Add(new PropertyRow { Name = p.Name, Type = p.Type, IsRequired = p.IsRequired });
        PropertiesList.ItemsSource = _properties;

        PropertiesPanel.Visibility = _taskId is TaskIds.Entity or TaskIds.Crud or TaskIds.DtoValidator or TaskIds.EfConfiguration
            ? Visibility.Visible
            : Visibility.Collapsed;

        OptionsPanel.Visibility = Visibility.Visible;

        IncludeEfCheck.Visibility = _context.HasEfCore && _taskId is TaskIds.Entity or TaskIds.Crud
            ? Visibility.Visible
            : Visibility.Collapsed;

        IncludeValidatorsCheck.Visibility = _taskId == TaskIds.Crud && _context.HasFluentValidation
            ? Visibility.Visible
            : Visibility.Collapsed;

        MediatRKindPanel.Visibility = _taskId == TaskIds.MediatRFeature ? Visibility.Visible : Visibility.Collapsed;
        SecondaryNamePanel.Visibility = _taskId == TaskIds.Controller ? Visibility.Visible : Visibility.Collapsed;
        FeaturePanel.Visibility = _taskId == TaskIds.AddFeature ? Visibility.Visible : Visibility.Collapsed;

        if (_taskId == TaskIds.AddFeature)
        {
            NameLabel.Visibility = Visibility.Collapsed;
            PrimaryNameBox.Visibility = Visibility.Collapsed;
            PropertiesPanel.Visibility = Visibility.Collapsed;
            var registry = ScaffoldingServices.CreateFeatureRegistry();
            FeatureCombo.ItemsSource = registry.GetAvailable(_context.ProjectType, _context.TargetFramework)
                .Where(f => !_context.HasFeature(f.Id))
                .OrderBy(f => f.Category)
                .ThenBy(f => f.Name)
                .ToList();
        }

        NameLabel.Text = _taskId switch
        {
            TaskIds.DtoValidator => "DTO name",
            TaskIds.MediatRFeature => "Feature name",
            TaskIds.Controller => "Entity name",
            TaskIds.Repository or TaskIds.EfConfiguration => "Entity name",
            _ => "Entity name"
        };

        if (_taskId == TaskIds.Controller)
            SecondaryNameBox.Text = TaskTemplateHelpers.Pluralize(PrimaryNameBox.Text);
    }

    private void ShowStep(int step)
    {
        var previous = _step;
        _step = step;

        if (previous == step)
            GetStepPanel(step).Visibility = Visibility.Visible;
        else
            UiTransitions.TransitionPanels(GetStepPanel(previous), GetStepPanel(step), step > previous);

        WizardBackButton.IsEnabled = true;
        WizardNextButton.Visibility = step == 1 ? Visibility.Visible : Visibility.Collapsed;
        AcceptButton.Visibility = step == 2 ? Visibility.Visible : Visibility.Collapsed;
        RejectButton.Visibility = step == 2 ? Visibility.Visible : Visibility.Collapsed;
        AcceptButton.IsEnabled = _pendingDiffPreview is { HasBlockingIssues: false };

        StepIndicatorText.Text = step switch
        {
            1 => "Step 1 of 3 — Configure",
            2 => "Step 2 of 3 — Review changes",
            _ => "Step 3 of 3 — Applied"
        };
    }

    private FrameworkElement GetStepPanel(int step) => step switch
    {
        1 => ConfigurePanel,
        2 => PreviewPanel,
        3 => RunPanel,
        _ => ConfigurePanel
    };

    private IReadOnlyList<PropertyDefinition> GetProperties() =>
        _properties
            .Where(p => !string.IsNullOrWhiteSpace(p.Name))
            .Select(p => new PropertyDefinition { Name = p.Name.Trim(), Type = p.Type, IsRequired = p.IsRequired })
            .ToList();

    private TaskOptions BuildOptions()
    {
        var name = PrimaryNameBox.Text.Trim();
        var properties = GetProperties();

        return _taskId switch
        {
            TaskIds.Entity => new EntityTaskOptions
            {
                EntityName = name,
                Properties = properties,
                IncludeEfPersistence = IncludeEfCheck.IsChecked == true
            },
            TaskIds.DtoValidator => new DtoValidatorTaskOptions
            {
                DtoName = name,
                Properties = properties
            },
            TaskIds.MediatRFeature => new MediatRFeatureTaskOptions
            {
                FeatureName = name,
                Kind = MediatRKindCombo.SelectedIndex == 1 ? MediatRFeatureKind.Query : MediatRFeatureKind.Command,
                EntityName = name
            },
            TaskIds.Controller => new ControllerTaskOptions
            {
                EntityName = name,
                ControllerName = SecondaryNameBox.Text.Trim()
            },
            TaskIds.Crud => new CrudTaskOptions
            {
                EntityName = name,
                Properties = properties,
                IncludeEfPersistence = IncludeEfCheck.IsChecked == true,
                IncludeValidators = IncludeValidatorsCheck.IsChecked == true
            },
            TaskIds.Repository => new RepositoryTaskOptions
            {
                EntityName = name
            },
            TaskIds.EfConfiguration => new EfConfigurationTaskOptions
            {
                EntityName = name,
                Properties = properties
            },
            TaskIds.AddFeature => new AddFeatureTaskOptions
            {
                FeatureId = (FeatureCombo.SelectedItem as FeatureDescriptor)?.Id ?? string.Empty
            },
            _ => throw new InvalidOperationException($"Unknown task '{_taskId}'.")
        };
    }

    private void AddProperty_Click(object sender, RoutedEventArgs e) =>
        _properties.Add(new PropertyRow { Name = string.Empty, Type = "string", IsRequired = true });

    private void RemoveProperty_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: PropertyRow row })
            return;

        if (_properties.Count <= 1)
        {
            row.Name = string.Empty;
            row.Type = "string";
            row.IsRequired = true;
            return;
        }

        _properties.Remove(row);
    }

    private void WizardBack_Click(object sender, RoutedEventArgs e)
    {
        if (_step == 1)
        {
            AppNavigator.NavigateToTaskHub(_context);
            return;
        }

        if (_step == 2)
        {
            _pendingDiffPreview = null;
            _pendingOptions = null;
            ShowStep(1);
            return;
        }

        if (_step > 1)
            ShowStep(_step - 1);
    }

    private void WizardNext_Click(object sender, RoutedEventArgs e)
    {
        if (_step != 1)
            return;

        var options = BuildOptions();
        var generator = TaskServices.CreateTaskGenerator();
        var diffPreview = generator.PreviewDiffs(_context, _taskId, options);
        if (!diffPreview.Success)
        {
            MessageBox.Show(string.Join(Environment.NewLine, diffPreview.Errors), "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _pendingOptions = options;
        _pendingDiffPreview = diffPreview;
        BindDiffPreview(diffPreview);
        ShowStep(2);
    }

    private void BindDiffPreview(TaskDiffPreviewResult diffPreview)
    {
        var items = diffPreview.Files
            .Select(f => new DiffFileItem(f))
            .ToList();

        DiffFileList.ItemsSource = items;

        var adds = diffPreview.Files.Count(f => f.Kind == TaskFileChangeKind.Add);
        var mods = diffPreview.Files.Count(f => f.Kind == TaskFileChangeKind.Modify);
        var blocked = diffPreview.Files.Count(f => f.Kind == TaskFileChangeKind.Blocked);

        DiffSummaryText.Text = diffPreview.HasBlockingIssues
            ? $"{diffPreview.Files.Count} file(s): {adds} new, {mods} modified, {blocked} blocked — resolve blocked files before accepting."
            : $"{diffPreview.Files.Count} file(s): {adds} new, {mods} modified. Existing files are updated in place; missing files are created.";

        if (items.Count > 0)
        {
            DiffFileList.SelectedIndex = 0;
            ShowSelectedDiff(items[0]);
        }
        else
        {
            DiffViewer.Clear();
            DiffFileTitle.Text = "Diff";
        }
    }

    private void DiffFileList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DiffFileList.SelectedItem is DiffFileItem item)
            ShowSelectedDiff(item);
    }

    private void ShowSelectedDiff(DiffFileItem item)
    {
        DiffFileTitle.Text = item.RelativePath;
        var text = item.Source.DiffText;
        if (item.Source.BlockReason is not null)
            text = $"!!! BLOCKED: {item.Source.BlockReason}{Environment.NewLine}{Environment.NewLine}{text}";
        DiffViewer.Text = text;
    }

    private void Reject_Click(object sender, RoutedEventArgs e)
    {
        _pendingDiffPreview = null;
        _pendingOptions = null;
        ShowStep(1);
    }

    private void Accept_Click(object sender, RoutedEventArgs e)
    {
        if (_pendingDiffPreview is null || _pendingOptions is null)
            return;

        if (_pendingDiffPreview.HasBlockingIssues)
        {
            MessageBox.Show(
                "Some files could not be updated. Review blocked diffs and adjust configuration.",
                "Cannot apply",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        AcceptButton.IsEnabled = false;
        RejectButton.IsEnabled = false;

        try
        {
            LogBox.Clear();
            AppendLog($"Applying task '{_taskId}' on {_context.ProjectName}...");

            var generator = TaskServices.CreateTaskGenerator();
            var result = generator.ExecuteOperations(
                _context,
                _pendingDiffPreview.Operations,
                _pendingOptions);

            foreach (var warning in result.Warnings)
                AppendLog($"Warning: {warning}");

            if (!result.Success)
            {
                foreach (var error in result.Errors)
                    AppendLog($"Error: {error}");
                MessageBox.Show(string.Join(Environment.NewLine, result.Errors), "Task failed",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            foreach (var file in result.WrittenFiles)
                AppendLog($"Created: {file}");
            foreach (var file in result.PatchedFiles)
                AppendLog($"Patched: {file}");

            AppendLog("Done.");
            RecentProjectsStore.Add(_context.SolutionPath);
            _pendingDiffPreview = null;
            _pendingOptions = null;
            ShowStep(3);

            var open = MessageBox.Show(
                "Changes applied successfully.\n\nOpen solution folder?",
                "Success",
                MessageBoxButton.YesNo,
                MessageBoxImage.Information);

            if (open == MessageBoxResult.Yes)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = _context.SolutionRoot,
                    UseShellExecute = true
                });
            }

            AppNavigator.NavigateToTaskHub(_context);
        }
        finally
        {
            AcceptButton.IsEnabled = true;
            RejectButton.IsEnabled = true;
        }
    }

    private void AppendLog(string message)
    {
        LogBox.AppendText(message + Environment.NewLine);
        LogBox.ScrollToEnd();
    }

    private sealed class DiffFileItem(TaskFileDiff source)
    {
        public TaskFileDiff Source { get; } = source;

        public string RelativePath => Source.RelativePath;

        public string DisplayName => Source.Kind switch
        {
            TaskFileChangeKind.Add => "[new]",
            TaskFileChangeKind.Modify => "[modified]",
            TaskFileChangeKind.Blocked => "[blocked]",
            _ => "[file]"
        } + " " + Path.GetFileName(Source.RelativePath);
    }

    private sealed class PropertyRow : INotifyPropertyChanged
    {
        private string _name = string.Empty;
        private string _type = "string";
        private bool _isRequired = true;

        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }

        public string Type
        {
            get => _type;
            set { _type = value; OnPropertyChanged(); }
        }

        public bool IsRequired
        {
            get => _isRequired;
            set { _isRequired = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
