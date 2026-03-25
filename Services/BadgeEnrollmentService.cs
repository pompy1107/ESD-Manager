using Microsoft.EntityFrameworkCore;
using ESD.Manager.Data;
using ESD.Manager.Gate;
using ESD.Manager.Models;

namespace ESD.Manager.Services;

public class BadgeEnrollmentService
{
    private readonly GateClient _gate;
    private readonly AppDbContext _db;
    private readonly ILogger<BadgeEnrollmentService> _logger;

    public BadgeEnrollmentService(
        GateClient gate,
        AppDbContext db,
        ILogger<BadgeEnrollmentService> logger)
    {
        _gate = gate;
        _db = db;
        _logger = logger;
    }

    // ======================================================
    // WAIT FOR NEXT BADGE SCAN
    // ======================================================

    public async Task<string?> WaitForNextScanAsync(string gateIp)
    {
        _logger.LogInformation("Waiting for badge scan...");

        var start = DateTime.UtcNow;

        while (DateTime.UtcNow - start < TimeSpan.FromSeconds(20))
        {
            var scans = await _gate.GetRecentBadgeScansAsync(gateIp);

            if (scans.Any())
            {
                var Uid = scans.First().Uid;

                _logger.LogInformation($"Captured badge: {Uid}");

                return Uid;
            }

            await Task.Delay(1000);
        }

        return null;
    }

    // ======================================================
    // SAVE TO USER
    // ======================================================

    public async Task AssignBadgeAsync(int userId, string uid)
    {
        var user = await _db.Users.FirstAsync(x => x.Id == userId);

        user.BadgeUid = uid;

        await _db.SaveChangesAsync();
    }
}
