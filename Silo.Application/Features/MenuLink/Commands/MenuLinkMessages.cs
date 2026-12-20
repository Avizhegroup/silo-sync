using System.Xml.Linq;

namespace Silo.Application.Features;

public static class MenuLinkMessages
{
    private static readonly Lazy<XDocument> Resources = new(() => XDocument.Load(Path.Combine(AppContext.BaseDirectory, "TextResources.resx")));

    private static string Get(string key)
        => Resources.Value.Root?.Elements("data")
            .FirstOrDefault(element => (string?)element.Attribute("name") == key)?
            .Element("value")?.Value
            ?? throw new InvalidOperationException($"Missing text resource: {key}");

    internal static string Invalid => string.Format(Get(nameof(TextResources.APP_StringKeys_Validation_BadFormat)), Get(nameof(TextResources.APP_StringKeys_Field_Title)));
    internal static string Required => string.Format(Get(nameof(TextResources.APP_StringKeys_Validation_Required)), Get(nameof(TextResources.APP_StringKeys_Field_Title)));
    internal static string TooLong => string.Format(Get(nameof(TextResources.APP_StringKeys_Validation_Stringlength_Max)), Get(nameof(TextResources.APP_StringKeys_Field_Title)), 256);
    internal static string HasChildren => Get(nameof(TextResources.APP_StringKeys_Validation_HaveChild));
    internal static string NotFound => Get(nameof(TextResources.APP_StringKeys_Validation_NotFound));
    public static string Error => Get(nameof(TextResources.APP_StringKeys_Error));
}
