using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Forge.Net.Core.Cli;
using Forge.Net.Core.Models;
using Forge.Net.Core.Presets;
using Forge.Net.Templates;
using WinForms = System.Windows.Forms;
using MessageBox = System.Windows.MessageBox;

namespace Forge.Net.App;

public partial class SetupWizardPage : System.Windows.Controls.UserControl
{
    private int _step = 1;
    private readonly ObservableCollection<FeatureItem> _features = new();
    private bool _applyingPreset;
    private Storyboard? _activePulse;
    private double _trackLength;

    private static readonly SolidColorBrush AccentBrush = Brush("#3B82F6");
    private static readonly SolidColorBrush AccentSoftBrush = Brush("#DBEAFE");
    private static readonly SolidColorBrush MutedStrokeBrush = Brush("#CBD5E1");
    private static readonly SolidColorBrush MutedTextBrush = Brush("#94A3B8");
    private static readonly SolidColorBrush WhiteBrush = System.Windows.Media.Brushes.White;
    private static readonly SolidColorBrush DoneBrush = Brush("#0F172A");

    public SetupWizardPage()
    {
        InitializeComponent();
        FrameworkCombo.ItemsSource = TargetFrameworks.All;
        FrameworkCombo.SelectedItem = TargetFrameworks.Get(TargetFrameworkId.Net8);
        FrameworkCombo.SelectionChanged += (_, _) => RefreshFeatures();
        FolderBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        UpdatePathPreview();
        ProjectNameBox.TextChanged += (_, _) => UpdatePathPreview();
        FolderBox.TextChanged += (_, _) => UpdatePathPreview();
        WebApiRadio.Checked += (_, _) => OnProjectTypeChanged();
        MvcRadio.Checked += (_, _) => OnProjectTypeChanged();
        RefreshPresets();
        RefreshFeatures();
        ShowStep(1);
    }

    private static SolidColorBrush Brush(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }

    private ProjectType SelectedProjectType =>
        WebApiRadio.IsChecked == true ? ProjectType.WebApi : ProjectType.Mvc;

    private TargetFrameworkInfo SelectedFramework =>
        FrameworkCombo.SelectedItem as TargetFrameworkInfo
        ?? TargetFrameworks.Get(TargetFrameworkId.Net8);

    private void BackToHome_Click(object sender, RoutedEventArgs e) =>
        AppNavigator.NavigateToHome();

    private void BrowseFolder_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new WinForms.FolderBrowserDialog
        {
            Description = "Select output folder",
            UseDescriptionForTitle = true,
            SelectedPath = Directory.Exists(FolderBox.Text)
                ? FolderBox.Text
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };

        if (dialog.ShowDialog() == WinForms.DialogResult.OK)
            FolderBox.Text = dialog.SelectedPath;
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (_step > 1)
            ShowStep(_step - 1);
    }

    private void NextButton_Click(object sender, RoutedEventArgs e)
    {
        if (_step == 1 && !ValidateStep1())
            return;

        if (_step < 5)
            ShowStep(_step + 1);
    }

    private async void CreateButton_Click(object sender, RoutedEventArgs e)
    {
        CreateButton.IsEnabled = false;
        try
        {
            var options = new ScaffoldOptions
            {
                ProjectName = ProjectNameBox.Text.Trim(),
                OutputFolder = FolderBox.Text.Trim(),
                ProjectType = SelectedProjectType,
                TargetFramework = SelectedFramework.Id,
                SelectedFeatures = _features.Where(f => f.IsSelected).Select(f => f.Id).ToList()
            };

            LogBox.Clear();
            AppendLog($"Generating {options.ProjectName} ({SelectedFramework.DisplayName}, {options.ProjectType})...");

            var generator = ScaffoldingServices.CreateGenerator();
            var result = generator.Generate(options);

            foreach (var warning in result.Warnings)
                AppendLog($"Warning: {warning}");

            if (!result.Success)
            {
                foreach (var error in result.Errors)
                    AppendLog($"Error: {error}");
                MessageBox.Show(string.Join(Environment.NewLine, result.Errors), "Generation failed",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            AppendLog($"Created {result.WrittenFiles.Count} files at:");
            AppendLog(result.SolutionRoot!);

            var sln = Path.Combine(result.SolutionRoot!, $"{options.ProjectName}.sln");
            var buildOk = true;

            if (RestoreCheck.IsChecked == true || BuildCheck.IsChecked == true)
            {
                AppendLog("Running dotnet restore...");
                var restore = await DotNetCliRunner.RestoreAsync(sln, AppendLog);
                if (!restore.Succeeded)
                {
                    buildOk = false;
                    AppendLog("Restore failed.");
                }
                else if (BuildCheck.IsChecked == true)
                {
                    AppendLog("Running dotnet build...");
                    var build = await DotNetCliRunner.BuildAsync(sln, AppendLog);
                    buildOk = build.Succeeded;
                    AppendLog(buildOk ? "Build succeeded." : "Build failed.");
                }
                else
                {
                    AppendLog("Restore succeeded.");
                }
            }

            AppendLog("Done.");

            var slnPath = Path.Combine(result.SolutionRoot!, $"{options.ProjectName}.sln");
            var hub = MessageBox.Show(
                $"Project created at:\n{result.SolutionRoot}\n\nOpen in Task Hub to run repetitive tasks?",
                buildOk ? "Success" : "Created with errors",
                MessageBoxButton.YesNo,
                buildOk ? MessageBoxImage.Information : MessageBoxImage.Warning);

            if (hub == MessageBoxResult.Yes)
            {
                var analysis = Forge.Net.Core.Analysis.SolutionAnalyzer.Analyze(slnPath);
                if (analysis.Success && analysis.Context is not null)
                {
                    Forge.Net.App.Services.RecentProjectsStore.Add(slnPath);
                    AppNavigator.NavigateToTaskHub(analysis.Context);
                    return;
                }
            }

            var open = MessageBox.Show(
                $"Open project folder?",
                "Open folder",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (open == MessageBoxResult.Yes)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = result.SolutionRoot,
                    UseShellExecute = true
                });
            }
        }
        catch (Exception ex)
        {
            AppendLog(ex.ToString());
            MessageBox.Show(ex.Message, "Unexpected error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            CreateButton.IsEnabled = true;
        }
    }

    private void PresetCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_applyingPreset) return;
        if (PresetCombo.SelectedItem is not PresetOption preset) return;

        PresetDescription.Text = preset.Description;
        ApplyPreset(preset);
    }

    private void ApplyPreset(PresetOption preset)
    {
        _applyingPreset = true;
        try
        {
            var ids = preset.FeatureIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var feature in _features)
                feature.IsSelected = ids.Contains(feature.Id);
        }
        finally
        {
            _applyingPreset = false;
        }
    }

    private void SaveCustomPreset_Click(object sender, RoutedEventArgs e)
    {
        var name = $"Custom {DateTime.Now:yyyy-MM-dd HH:mm}";
        var ids = _features.Where(f => f.IsSelected).Select(f => f.Id).ToList();
        PresetCatalogExtensions.SaveCustomPreset(
            name,
            "Custom feature selection saved from the wizard.",
            SelectedProjectType,
            SelectedFramework.Id,
            ids);

        RefreshPresets();
        MessageBox.Show($"Saved preset \"{name}\".", "Saved", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void OnProjectTypeChanged()
    {
        RefreshPresets();
        RefreshFeatures();
    }

    private bool ValidateStep1()
    {
        if (string.IsNullOrWhiteSpace(ProjectNameBox.Text))
        {
            MessageBox.Show("Enter a project name.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (string.IsNullOrWhiteSpace(FolderBox.Text) || !Directory.Exists(FolderBox.Text))
        {
            MessageBox.Show("Choose a valid output folder.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        return true;
    }

    private void ShowStep(int step)
    {
        var previous = _step;
        _step = step;

        if (previous == step)
            GetStepPanel(step).Visibility = Visibility.Visible;
        else
            UiTransitions.TransitionPanels(GetStepPanel(previous), GetStepPanel(step), step > previous);

        BackButton.IsEnabled = step > 1;
        NextButton.Visibility = step < 5 ? Visibility.Visible : Visibility.Collapsed;
        CreateButton.Visibility = step == 5 ? Visibility.Visible : Visibility.Collapsed;

        AnimateStepFlow(previous, step);

        if (step == 4)
        {
            RefreshPresets();
            RefreshFeatures();
        }

        if (step == 5)
            UpdateSummary();
    }

    private FrameworkElement GetStepPanel(int step) => step switch
    {
        1 => Step1Panel,
        2 => Step2Panel,
        3 => Step3Panel,
        4 => Step4Panel,
        5 => Step5Panel,
        _ => Step1Panel
    };

    private void StepFlowRoot_SizeChanged(object sender, SizeChangedEventArgs e) => LayoutTrack();

    private void LayoutTrack()
    {
        if (StepFlowRoot.ActualWidth <= 0)
            return;

        // Track runs from the center of node 1 to the center of node 5 (equal columns).
        var inset = StepFlowRoot.ActualWidth / 10.0;
        TrackBase.Margin = new Thickness(inset, 0, inset, 0);
        ProgressFill.Margin = new Thickness(inset, 0, 0, 0);
        _trackLength = Math.Max(0, StepFlowRoot.ActualWidth - inset * 2);
        SetProgressWidth(_step, animate: false);
    }

    private void AnimateStepFlow(int fromStep, int toStep)
    {
        ApplyNodeStyles(toStep);
        SetProgressWidth(toStep, animate: true);
        PulseActiveNode(toStep);
    }

    private void SetProgressWidth(int step, bool animate)
    {
        if (_trackLength <= 0)
            LayoutTrack();

        var targetWidth = _trackLength * Math.Clamp(step - 1, 0, 4) / 4.0;
        ProgressFill.BeginAnimation(FrameworkElement.WidthProperty, null);

        if (!animate)
        {
            ProgressFill.Width = targetWidth;
            return;
        }

        var animation = new DoubleAnimation
        {
            To = targetWidth,
            Duration = TimeSpan.FromMilliseconds(420),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        };
        ProgressFill.BeginAnimation(FrameworkElement.WidthProperty, animation);
    }

    private void ApplyNodeStyles(int activeStep)
    {
        var nodes = new[] { Node1, Node2, Node3, Node4, Node5 };
        var texts = new[] { Node1Text, Node2Text, Node3Text, Node4Text, Node5Text };
        var labels = new[] { Label1, Label2, Label3, Label4, Label5 };
        var glows = new[] { Node1Glow, Node2Glow, Node3Glow, Node4Glow, Node5Glow };
        var scales = new[] { Node1Scale, Node2Scale, Node3Scale, Node4Scale, Node5Scale };

        for (var i = 0; i < 5; i++)
        {
            var stepNum = i + 1;
            var node = nodes[i];
            var text = texts[i];
            var label = labels[i];
            var glow = glows[i];
            var scale = scales[i];

            glow.BeginAnimation(UIElement.OpacityProperty, null);
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            scale.ScaleX = 1;
            scale.ScaleY = 1;
            glow.Opacity = 0;

            if (stepNum < activeStep)
            {
                node.Fill = AccentBrush;
                node.Stroke = AccentBrush;
                text.Text = "✓";
                text.Foreground = WhiteBrush;
                label.Foreground = DoneBrush;
                label.FontWeight = FontWeights.SemiBold;
            }
            else if (stepNum == activeStep)
            {
                node.Fill = AccentSoftBrush;
                node.Stroke = AccentBrush;
                text.Text = stepNum.ToString();
                text.Foreground = AccentBrush;
                label.Foreground = AccentBrush;
                label.FontWeight = FontWeights.SemiBold;
            }
            else
            {
                node.Fill = WhiteBrush;
                node.Stroke = MutedStrokeBrush;
                text.Text = stepNum.ToString();
                text.Foreground = MutedTextBrush;
                label.Foreground = MutedTextBrush;
                label.FontWeight = FontWeights.Normal;
            }
        }
    }

    private void PulseActiveNode(int activeStep)
    {
        _activePulse?.Stop();

        var glow = activeStep switch
        {
            1 => Node1Glow,
            2 => Node2Glow,
            3 => Node3Glow,
            4 => Node4Glow,
            _ => Node5Glow
        };
        var scale = activeStep switch
        {
            1 => Node1Scale,
            2 => Node2Scale,
            3 => Node3Scale,
            4 => Node4Scale,
            _ => Node5Scale
        };

        var storyboard = new Storyboard();

        var popX = new DoubleAnimationUsingKeyFrames();
        popX.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        popX.KeyFrames.Add(new EasingDoubleKeyFrame(1.16, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(180)),
            new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 }));
        popX.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(420)),
            new CubicEase { EasingMode = EasingMode.EaseOut }));
        Storyboard.SetTarget(popX, scale);
        Storyboard.SetTargetProperty(popX, new PropertyPath(ScaleTransform.ScaleXProperty));

        var popY = popX.Clone();
        Storyboard.SetTarget(popY, scale);
        Storyboard.SetTargetProperty(popY, new PropertyPath(ScaleTransform.ScaleYProperty));

        var glowIn = new DoubleAnimationUsingKeyFrames();
        glowIn.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        glowIn.KeyFrames.Add(new LinearDoubleKeyFrame(0.28, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(160))));
        glowIn.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(700))));
        Storyboard.SetTarget(glowIn, glow);
        Storyboard.SetTargetProperty(glowIn, new PropertyPath(UIElement.OpacityProperty));

        storyboard.Children.Add(popX);
        storyboard.Children.Add(popY);
        storyboard.Children.Add(glowIn);
        _activePulse = storyboard;
        storyboard.Begin();
    }

    private void RefreshPresets()
    {
        var presets = PresetCatalogExtensions.GetPresetOptions(SelectedProjectType, SelectedFramework.Id);
        var current = PresetCombo.SelectedItem as PresetOption;
        PresetCombo.ItemsSource = presets;

        _applyingPreset = true;
        try
        {
            PresetCombo.SelectedItem = current is not null
                ? presets.FirstOrDefault(p => p.Name.Equals(current.Name, StringComparison.OrdinalIgnoreCase))
                : presets.FirstOrDefault();
        }
        finally
        {
            _applyingPreset = false;
        }

        if (PresetCombo.SelectedItem is PresetOption selected)
            PresetDescription.Text = selected.Description;
    }

    private void RefreshFeatures()
    {
        var selected = _features.Where(f => f.IsSelected).Select(f => f.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        _features.Clear();

        var registry = ScaffoldingServices.CreateFeatureRegistry();
        foreach (var feature in registry.GetAvailable(SelectedProjectType, SelectedFramework.Id))
        {
            _features.Add(new FeatureItem
            {
                Id = feature.Id,
                Category = feature.CategoryDisplay,
                Display = $"{feature.Name} — {feature.Description}",
                IsSelected = selected.Contains(feature.Id)
            });
        }

        var view = CollectionViewSource.GetDefaultView(_features);
        view.GroupDescriptions.Clear();
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(FeatureItem.Category)));
        FeaturesList.ItemsSource = view;

        if (PresetCombo.SelectedItem is PresetOption preset)
            ApplyPreset(preset);
    }

    private void UpdateSummary()
    {
        var selected = string.Join(", ", _features.Where(f => f.IsSelected).Select(f => f.Id));
        if (string.IsNullOrWhiteSpace(selected))
            selected = "(none)";

        var presetName = (PresetCombo.SelectedItem as PresetOption)?.Name ?? "Custom";

        SummaryText.Text =
            $"Project: {ProjectNameBox.Text.Trim()}\n" +
            $"Folder: {Path.Combine(FolderBox.Text.Trim(), ProjectNameBox.Text.Trim())}\n" +
            $"Type: {SelectedProjectType}\n" +
            $"Target: {SelectedFramework.DisplayName}\n" +
            $"Preset: {presetName}\n" +
            $"Features: {selected}";
    }

    private void UpdatePathPreview()
    {
        var name = string.IsNullOrWhiteSpace(ProjectNameBox.Text) ? "{ProjectName}" : ProjectNameBox.Text.Trim();
        var folder = string.IsNullOrWhiteSpace(FolderBox.Text) ? "{Folder}" : FolderBox.Text.Trim();
        PathPreviewText.Text = $"Will create: {Path.Combine(folder, name)}";
    }

    private void AppendLog(string message)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => AppendLog(message));
            return;
        }

        LogBox.AppendText(message + Environment.NewLine);
        LogBox.ScrollToEnd();
    }

    private sealed class FeatureItem : INotifyPropertyChanged
    {
        private bool _isSelected;

        public required string Id { get; init; }
        public required string Category { get; init; }
        public required string Display { get; init; }

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                OnPropertyChanged();
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
