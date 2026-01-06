namespace SharedKernel.Domain.Constants;

/// <summary>
/// System-wide role constants
/// </summary>
public static class SystemRoles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Admin = "Admin";
    public const string User = "User";
    public const string Guest = "Guest";

    public static readonly string[] All = { SuperAdmin, Admin, User, Guest };

    public static bool IsValid(string role)
    {
        return All.Contains(role, StringComparer.OrdinalIgnoreCase);
    }
}
