using Microsoft.EntityFrameworkCore;
using ESD.Manager.Data;
using ESD.Manager.Gate;

namespace ESD.Manager.Services;

public class GateSyncService
{
    private readonly AppDbContext _db;
    private readonly GateClient _gateClient;
    private readonly ILogger<GateSyncService> _logger;

    public GateSyncService(
        AppDbContext db,
        GateClient gateClient,
        ILogger<GateSyncService> logger)
    {
        _db = db;
        _gateClient = gateClient;
        _logger = logger;
    }

    public async Task SyncAllAsync()
    {
        _logger.LogInformation("========== GATE SYNC START ==========");

        int addOrUpdateSuccess = 0;
        int deleteSuccess = 0;
        int errorCount = 0;

        try
        {
            var users = await _db.Users.ToListAsync();

            // Doar userii activi CU badge merg în gates
            var activeUsers = users
                .Where(u => u.IsActive && !string.IsNullOrWhiteSpace(u.BadgeUid))
                .ToList();

            // Doar userii inactivi CU badge se șterg din gates
            var inactiveUsers = users
                .Where(u => !u.IsActive && !string.IsNullOrWhiteSpace(u.BadgeUid))
                .ToList();

            // Doar gates active și cu IP valid
            var gates = await _db.GateDevices
                .Where(g => g.IsActive && !string.IsNullOrWhiteSpace(g.IpAddress))
                .ToListAsync();

            _logger.LogInformation(
                "Gate sync loaded: {GateCount} gates, {ActiveCount} active users with badge, {InactiveCount} inactive users with badge",
                gates.Count,
                activeUsers.Count,
                inactiveUsers.Count);

            foreach (var gate in gates)
            {
                _logger.LogInformation(
                    "Starting sync for gate {GateName} ({GateIp})",
                    gate.Name ?? "Unnamed gate",
                    gate.IpAddress);

                // ADD / UPDATE users activi
                foreach (var user in activeUsers)
                {
                    try
                    {
                        await _gateClient.AddOrUpdateUserAsync(
                            gate.IpAddress,
                            user.BadgeUid!.Trim(),
                            user.FirstName ?? "",
                            user.LastName ?? "",
                            user.EmployeeId ?? "");

                        addOrUpdateSuccess++;
                    }
                    catch (Exception ex)
                    {
                        errorCount++;

                        _logger.LogError(
                            ex,
                            "Failed ADD/UPDATE for user {EmployeeId} ({FirstName} {LastName}) with badge {BadgeUid} on gate {GateIp}",
                            user.EmployeeId,
                            user.FirstName,
                            user.LastName,
                            user.BadgeUid,
                            gate.IpAddress);
                    }
                }

                // DELETE users inactivi
                foreach (var user in inactiveUsers)
                {
                    try
                    {
                        await _gateClient.DeleteUserAsync(
                            gate.IpAddress,
                            user.BadgeUid!.Trim());

                        deleteSuccess++;
                    }
                    catch (Exception ex)
                    {
                        errorCount++;

                        _logger.LogError(
                            ex,
                            "Failed DELETE for user {EmployeeId} ({FirstName} {LastName}) with badge {BadgeUid} on gate {GateIp}",
                            user.EmployeeId,
                            user.FirstName,
                            user.LastName,
                            user.BadgeUid,
                            gate.IpAddress);
                    }
                }

                _logger.LogInformation(
                    "Finished sync for gate {GateName} ({GateIp})",
                    gate.Name ?? "Unnamed gate",
                    gate.IpAddress);
            }

            _logger.LogInformation(
                "Gate sync finished successfully: AddOrUpdate={AddOrUpdateSuccess}, Delete={DeleteSuccess}, Errors={ErrorCount}",
                addOrUpdateSuccess,
                deleteSuccess,
                errorCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Gate sync failed");
            throw;
        }
        finally
        {
            _logger.LogInformation("========== GATE SYNC END ==========");
        }
    }
}