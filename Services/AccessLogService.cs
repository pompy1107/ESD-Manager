using Microsoft.EntityFrameworkCore;
using ESD.Manager.Data;
using ESD.Manager.Models;

namespace ESD.Manager.Services;

public class AccessLogService
{
    private readonly AppDbContext _db;

    public AccessLogService(AppDbContext db)
    {
        _db = db;
    }

    // =====================================================
    // 🔥 LOG ENTRY (REAL SCAN FROM GATE)
    // =====================================================
    public async Task LogAsync(
        string uid,
        string firstName,
        string lastName,
        string gateName)
    {
        if (string.IsNullOrWhiteSpace(uid))
            return;

        _db.AccessLogs.Add(new AccessLog
        {
            BadgeUid = uid,
            FirstName = firstName ?? "",
            LastName = lastName ?? "",
            GateName = gateName ?? "",
            Timestamp = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
    }


    // =====================================================
    // 🔥🔥🔥 SIMULATOR (FOR DEV TESTING)
    // =====================================================
    // Asta e aur pentru tine când nu vrei să mergi fizic la poartă 😄
    public async Task SimulateScanAsync(
        string uid,
        string firstName,
        string lastName,
        string gateName)
    {
        await LogAsync(uid, firstName, lastName, gateName);
    }


    // =====================================================
    // LAST SEEN (SAFE – NO EF GROUP BY BUG)
    // =====================================================
    public async Task<List<AccessLog>> GetLastSeenAsync()
    {
        var all = await _db.AccessLogs
            .OrderByDescending(x => x.Timestamp)
            .ToListAsync();

        // group in memory (safe)
        return all
            .GroupBy(x => x.BadgeUid)
            .Select(g => g.First())
            .OrderByDescending(x => x.Timestamp)
            .ToList();
    }


    // =====================================================
    // GET ALL LOGS (optional future use – history page)
    // =====================================================
    public async Task<List<AccessLog>> GetAllAsync()
    {
        return await _db.AccessLogs
            .OrderByDescending(x => x.Timestamp)
            .ToListAsync();
    }


    // =====================================================
    // CLEAR LOGS (debug only)
    // =====================================================
    public async Task ClearAsync()
    {
        _db.AccessLogs.RemoveRange(_db.AccessLogs);
        await _db.SaveChangesAsync();
    }
}
