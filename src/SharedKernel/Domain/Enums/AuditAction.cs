namespace SharedKernel.Domain.Enums;

public enum AuditAction
{
    Create = 0,
    Update = 1,
    Delete = 2,
    Login = 3,
    Logout = 4,
    Assign = 5,
    Remove = 6,
    Archive = 7,
    Restore = 8,
    StatusChange = 9,
    PasswordChange = 10,
    RoleChange = 11
}
