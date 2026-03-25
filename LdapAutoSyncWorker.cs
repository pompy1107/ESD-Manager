using ESD.Manager.Data;
using Microsoft.EntityFrameworkCore;

namespace ESD.Manager.Services;

public class LdapAutoSyncWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<LdapAutoSyncWorker> _logger;
    private readonly IConfiguration _configuration;

    public LdapAutoSyncWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<LdapAutoSyncWorker> logger,
        IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        bool enabled = _configuration.GetValue<bool>("AutoSync:Enabled");
        int intervalMinutes = _configuration.GetValue<int?>("AutoSync:IntervalMinutes") ?? 10;

        if (!enabled)
        {
            _logger.LogInformation("LdapAutoSyncWorker is disabled from configuration.");
            return;
        }

        _logger.LogInformation(
            "LdapAutoSyncWorker started. Interval={IntervalMinutes} minute(s).",
            intervalMinutes);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();

                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var ldapSyncService = scope.ServiceProvider.GetRequiredService<LdapSyncService>();
                var gateSyncService = scope.ServiceProvider.GetRequiredService<GateSyncService>();

                bool autoGateSync = _configuration.GetValue<bool>("AutoSync:RunGateSyncAfterLdap");

                _logger.LogInformation("AUTO SYNC cycle started.");

                // opțional: verificare rapidă DB connection
                if (!await db.Database.CanConnectAsync(stoppingToken))
                {
                    _logger.LogWarning("AUTO SYNC skipped: database not reachable.");
                }
                else
                {
                    await ldapSyncService.SyncFromAdAsync();

                    if (autoGateSync)
                    {
                        await gateSyncService.SyncAllAsync();
                    }
                }

                _logger.LogInformation("AUTO SYNC cycle finished.");
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AUTO SYNC cycle failed.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromMinutes(intervalMinutes), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("LdapAutoSyncWorker stopped.");
    }
}