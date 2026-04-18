namespace Infrastructure.Persistence.Interceptors;

using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

/// <summary>
/// Database command interceptor that detects suspicious SQL on organization-scoped tables.
/// Logs a critical error if a query on a scoped table is missing the OrganizationId predicate.
/// This catches potential security issues where the EF query filter might be bypassed.
/// </summary>
public sealed class OrganizationFilterAuditInterceptor : DbCommandInterceptor
{
    private readonly ILogger<OrganizationFilterAuditInterceptor> _logger;

    // Organization-scoped tables that should ALWAYS have org filtering
    private static readonly string[] ScopedTables =
    [
        "tasks.\"Tasks\"",
        "chat.\"ChatRooms\"",
        "meetings.\"Meetings\"",
        "calendar.\"CalendarEvents\"",
        "notifications.\"Notifications\"",
        "fileStorage.\"FileMetadata\""
    ];

    // Allowed patterns that bypass org check (admin/background queries)
    private static readonly string[] AllowedBypassPatterns =
    [
        "IgnoreQueryFilters",
        "OutboxMessage",
        "InboxMessage",
        "SELECT COUNT(*)",
        "DELETE FROM",
        "UPDATE"
    ];

    public OrganizationFilterAuditInterceptor(
        ILogger<OrganizationFilterAuditInterceptor> logger)
    {
        _logger = logger;
    }

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        AuditCommand(command.CommandText);
        return base.ReaderExecuting(command, eventData, result);
    }

    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result)
    {
        AuditCommand(command.CommandText);
        return base.NonQueryExecuting(command, eventData, result);
    }

    private void AuditCommand(string sql)
    {
        if (string.IsNullOrEmpty(sql))
            return;

        // Check if this is a query on a scoped table
        var isScopedTableQuery = ScopedTables.Any(t =>
            sql.Contains(t, StringComparison.OrdinalIgnoreCase));

        if (!isScopedTableQuery)
            return;

        // Check if it's an allowed bypass pattern
        var isAllowedBypass = AllowedBypassPatterns.Any(p =>
            sql.Contains(p, StringComparison.OrdinalIgnoreCase));

        if (isAllowedBypass)
            return;

        // Check if the query has OrganizationId predicate
        var hasOrgPredicate = sql.Contains("OrganizationId", StringComparison.OrdinalIgnoreCase);

        if (!hasOrgPredicate)
        {
            _logger.LogCritical(
                "SECURITY ALERT: Potential organization-scope bypass detected. " +
                "Query on scoped table without OrganizationId predicate. SQL: {Sql}",
                sql);
        }
    }
}
