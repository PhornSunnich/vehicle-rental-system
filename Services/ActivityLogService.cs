using VehicleRentalSystem.Data;
using VehicleRentalSystem.Models;

namespace VehicleRentalSystem.Services;

public class ActivityLogService
{
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ActivityLogService(AppDbContext db, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task LogAsync(
        string category,
        string action,
        string description,
        string? userEmail = null,
        string? entityName = null,
        string? entityId = null)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        var resolvedEmail = userEmail
                            ?? httpContext?.User?.Identity?.Name
                            ?? "Anonymous";

        var ip = httpContext?.Connection?.RemoteIpAddress?.ToString();

        var entry = new ActivityLog
        {
            Category = category,
            Action = action,
            Description = description,
            UserEmail = resolvedEmail,
            EntityName = entityName,
            EntityId = entityId,
            IpAddress = ip,
            CreatedAt = DateTime.UtcNow
        };

        _db.ActivityLogs.Add(entry);
        await _db.SaveChangesAsync();
    }
}