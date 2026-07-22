namespace Forge.Net.Core.Templating;

using Scriban;
using Scriban.Runtime;

public static class TemplateRenderer
{
    public static string Render(string templateText, object model)
    {
        var template = Template.Parse(templateText);
        if (template.HasErrors)
        {
            throw new InvalidOperationException(
                "Template parse error: " + string.Join("; ", template.Messages.Select(m => m.Message)));
        }

        var scriptObject = new ScriptObject();
        scriptObject.Import(model, renamer: member => member.Name);
        var context = new TemplateContext { MemberRenamer = member => member.Name };
        context.PushGlobal(scriptObject);
        return template.Render(context);
    }
}
