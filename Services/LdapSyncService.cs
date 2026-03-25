using System.DirectoryServices.AccountManagement;
using System.DirectoryServices;
using Microsoft.EntityFrameworkCore;
using ESD.Manager.Data;
using ESD.Manager.Models;

namespace ESD.Manager.Services;

public class LdapSyncService
{
    private readonly AppDbContext _db;
    private readonly ILogger<LdapSyncService> _logger;

    // 🔥 STIHL OU – DOAR userii voștri
    private const string OU_PATH =
        "OU=Users,OU=OU-Management,OU=\\+RP,DC=emea,DC=dir";

    public LdapSyncService(AppDbContext db, ILogger<LdapSyncService> logger)
    {
        _db = db;
        _logger = logger;
    }

    // =====================================================
    // 🔥 MAIN SYNC (FULL REBUILD LOGIC)
    // =====================================================

    public async Task SyncFromAdAsync()
    {
        _logger.LogInformation("========== LDAP SYNC START ==========");

        int added = 0;
        int updated = 0;
        int disabledOrDeleted = 0;

        // =========================================
        // LOAD DB USERS
        // =========================================

        var dbUsers = await _db.Users.ToListAsync();

        // 🔥 O(1) lookup
        var dbMap = dbUsers
            .Where(x => !string.IsNullOrWhiteSpace(x.EmployeeId))
            .ToDictionary(x => x.EmployeeId, x => x);

        // =========================================
        // STEP 1 → mark ALL inactive
        // (reactivăm doar ce găsim în AD)
        // =========================================

        foreach (var u in dbUsers)
            u.IsActive = false;

        // =========================================
        // STEP 2 → READ AD
        // =========================================

        using var ctx = new PrincipalContext(
            ContextType.Domain,
            "emea.dir",
            OU_PATH);

        using var searcher = new PrincipalSearcher(
            new UserPrincipal(ctx));

        foreach (var result in searcher.FindAll())
        {
            var user = result as UserPrincipal;
            if (user == null)
                continue;

            // 🔥 ignorăm conturi fără employeeId
            var empId = user.EmployeeId;
            if (string.IsNullOrWhiteSpace(empId))
                continue;

            // 🔥 disabled users → skip (rămân inactive)
            if (user.Enabled != true)
                continue;

            var first = user.GivenName ?? "";
            var last = user.Surname ?? "";

            string department = "";

            if (user.GetUnderlyingObject() is DirectoryEntry de)
                department = de.Properties["department"]?.Value?.ToString() ?? "";

            // =====================================
            // EXISTĂ deja în DB
            // =====================================

            if (dbMap.TryGetValue(empId, out var dbUser))
            {
                dbUser.FirstName = first;
                dbUser.LastName = last;
                dbUser.Department = department;
                dbUser.IsActive = true;

                updated++;
            }
            else
            {
                // =================================
                // NEW USER
                // =================================

                _db.Users.Add(new User
                {
                    FirstName = first,
                    LastName = last,
                    Department = department,
                    EmployeeId = empId,
                    BadgeUid = "",     // set manual de Facility
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                });

                added++;
            }
        }

        // =========================================
        // STEP 3 → count disabled/deleted
        // =========================================

        disabledOrDeleted = dbUsers.Count(x => !x.IsActive);

        await _db.SaveChangesAsync();

        _logger.LogInformation(
            $"LDAP sync finished → added:{added} updated:{updated} removed:{disabledOrDeleted}");

        _logger.LogInformation("========== LDAP SYNC END ==========");
    }
}
