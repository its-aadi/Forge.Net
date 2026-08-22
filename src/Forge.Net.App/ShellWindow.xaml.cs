namespace Forge.Net.App;

using System.Windows;
using System.Windows.Controls;

public partial class ShellWindow : Window
{
    private bool _isNavigating;

    public ShellWindow()
    {
        InitializeComponent();
        AppNavigator.Initialize(this);
        ShowPage(new HomePage(), animate: false);
    }

    public void ShowPage(UserControl page, bool animate = true)
    {
        if (_isNavigating)
            return;

        if (!animate || PageHost.Content is not UserControl current)
        {
            PageHost.Content = page;
            UiTransitions.RunPageEnter(page);
            return;
        }

        _isNavigating = true;
        UiTransitions.RunPageExit(current, () =>
        {
            PageHost.Content = page;
            UiTransitions.RunPageEnter(page);
            _isNavigating = false;
        });
    }
}
