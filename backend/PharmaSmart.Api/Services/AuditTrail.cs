using System.Text.Json;
using PharmaSmart.Api.Data;
using PharmaSmart.Api.Models;

namespace PharmaSmart.Api.Services;

public static class AuditTrail
{
    public static void Record(
        AppDbContext db,
        long? userId,
        string action,
        string entityName,
        long? entityId,
        string? ipAddress,
        object? newValues,
        object? oldValues = null)
    {
        db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            IpAddress = ipAddress,
            OldValues = oldValues is null ? null : JsonSerializer.Serialize(oldValues),
            NewValues = newValues is null ? null : JsonSerializer.Serialize(newValues)
        });
    }
}
