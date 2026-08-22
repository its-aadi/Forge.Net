namespace Forge.Net.App;

using Forge.Net.Core.Analysis;

public static class AppNavigator
{
    public static ShellWindow? Shell { get; private set; }
    public static ForgeProjectContext? CurrentProject { get; private set; }

    public static void Initialize(ShellWindow shell) => Shell = shell;

    public static void NavigateToHome() => Shell?.ShowPage(new HomePage());

    public static void NavigateToSetupWizard() => Shell?.ShowPage(new SetupWizardPage());

    public static void NavigateToTaskHub(ForgeProjectContext context)
    {
        CurrentProject = context;
        Shell?.ShowPage(new TaskHubPage(context));
    }

    public static void NavigateToTaskWizard(ForgeProjectContext context, string taskId, string taskName)
    {
        CurrentProject = context;
        Shell?.ShowPage(new TaskWizardPage(context, taskId, taskName));
    }
}
