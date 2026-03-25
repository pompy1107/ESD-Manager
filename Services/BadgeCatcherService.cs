using Microsoft.EntityFrameworkCore;
using ESD.Manager.Data;
using ESD.Manager.Gate;
using ESD.Manager.Models;

namespace ESD.Manager.Services;

public class BadgeCatcherService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<BadgeCatcherService> _logger;

    public BadgeCatcherService(
        IServiceScopeFactory scopeFactory,
        ILogger<BadgeCatcherService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("🚀 BadgeCatcher started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOnce(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "BadgeCatcher loop error");
            }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }

    private async Task ProcessOnce(CancellationToken token)
    {
        using var scope = _scopeFactory.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var gateClient = scope.ServiceProvider.GetRequiredService<GateClient>();

        var gates = await db.GateDevices
            .Where(x => x.IsActive)
            .ToListAsync(token);

        foreach (var gate in gates)
        {
            var scans = await gateClient.GetRecentBadgeScansAsync(gate.IpAddress);

            foreach (var scan in scans)
            {
                var exists = await db.UnknownBadges
                    .AnyAsync(x => x.BadgeUid == scan.Uid, token);

                if (!exists)
                {
                    db.UnknownBadges.Add(new UnknownBadge
                    {
                        BadgeUid = scan.Uid
                    });

                    _logger.LogInformation($"🆕 New badge detected {scan.Uid}");
                }
            }
        }

        await db.SaveChangesAsync(token);
    }
}
