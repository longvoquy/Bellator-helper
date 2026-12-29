namespace BHelper.App.Utils;

internal static class AppBranding
{
    public const string FullName = "Bellator Helper";
    public const string ShortName = "B-helper";
    public const string AppId = "BHelper";

    // True in Debug builds: the dashboard shows extra testing tools. Not a const, so Release builds have no unreachable code warnings.
#if DEBUG
    public static readonly bool IsDevBuild = true;
#else
    public static readonly bool IsDevBuild = false;
#endif
}
