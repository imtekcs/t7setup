using System.Resources;

namespace T7Setup.Gui.Resources;

internal static class UiText
{
    private static readonly ResourceManager Manager =
        new("T7Setup.Gui.Resources.Strings", typeof(UiText).Assembly);

    public static string Get(string key) => Manager.GetString(key) ?? key;
}
