namespace EnCounter.Core;

public static class ContactLinks
{
    public static string Form(string repository, string template, string version) =>
        $"{repository}/issues/new?template={Uri.EscapeDataString(template)}&version={Uri.EscapeDataString(version)}";

    public static string Mail(string address, string subject) =>
        $"mailto:{address}?subject={Uri.EscapeDataString(subject)}";
}
