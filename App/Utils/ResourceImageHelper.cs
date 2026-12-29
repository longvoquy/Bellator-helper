namespace BHelper.App.Utils;

internal static class ResourceImageHelper
{
    public static Image? Load(string fileName)
    {
        using var stream = typeof(ResourceImageHelper).Assembly.GetManifestResourceStream(fileName);
        return stream is null ? null : Image.FromStream(stream);
    }
}
