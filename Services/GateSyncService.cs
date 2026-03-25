using Microsoft.EntityFrameworkCore;
using ESD.Manager.Data;
using ESD.Manager.Gate;

namespace ESD.Manager.Services;

public class GateSyncService
{
    private readonly AppDbContext _db;
    private readonly GateClient _gateClient;
    private readonly ILogger<GateSyncService> _logger;

    public GateSyncService(AppDbContext db, GateClient gateClient, ILogger<GateSyncService> logger)
    {
        _db = db;
        _gateClient = gateClient;
        _logger = logger;
    }

    public async Task SyncAllAsync()
    {
        var users = await _db.Users.ToListAsync();

        var activeUsers = users.Where(u => u.IsActive).ToList();
        var inactiveUsers = users.Where(u => !u.IsActive).ToList();

        var gates = await _db.GateDevices
            .Where(g => g.IsActive)
            .ToListAsync();

        _logger.LogInformation($"SYNC start: {activeUsers.Count} active, {inactiveUsers.Count} inactive");

        foreach (var gate in gates)
        {
            // ADD / UPDATE
            foreach (var user in activeUsers)
            {
                await _gateClient.AddOrUpdateUserAsync(
                    gate.IpAddress,
                    user.BadgeUid ?? "",
                    user.FirstName ?? "",
                    user.LastName ?? "",
                    user.EmployeeId ?? "");
            }

            // DELETE
            foreach (var user in inactiveUsers)
            {
                await _gateClient.DeleteUserAsync(
                    gate.IpAddress,
                    user.BadgeUid ?? "");
            }
        }

        _logger.LogInformation("SYNC finished");
    }
}
