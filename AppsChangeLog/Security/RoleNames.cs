namespace AppsChangeLog.Security;

public static class RoleNames
{
    public const string Administrator = "Administrator";
    public const string User = "User";
    public const string ApplicationEditors = Administrator + "," + User;
}
