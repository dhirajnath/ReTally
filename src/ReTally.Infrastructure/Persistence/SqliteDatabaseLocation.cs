namespace ReTally.Infrastructure.Persistence;

/// <summary>
/// Resolves where the company database lives. <c>%LOCALAPPDATA%\ReTally\retally.db</c>
/// by default; the <c>RETALLY_DB_PATH</c> environment variable overrides it for
/// development, testing and portable installs.
/// </summary>
public static class SqliteDatabaseLocation
{
    public const string PathOverrideVariable = "RETALLY_DB_PATH";

    public static string ResolveDefault()
    {
        var overridePath = Environment.GetEnvironmentVariable(PathOverrideVariable);
        if (!string.IsNullOrWhiteSpace(overridePath))
        {
            return Path.GetFullPath(overridePath);
        }

        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ReTally");

        return Path.Combine(folder, "retally.db");
    }
}
