using Microsoft.EntityFrameworkCore;
using ESD.Manager.Models;

namespace ESD.Manager.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<GateDevice> GateDevices => Set<GateDevice>();

    // 🔥 NOU
    public DbSet<AccessLog> AccessLogs => Set<AccessLog>();

    // 🔥 AICI îl adaugi
    public DbSet<UnknownBadge> UnknownBadges => Set<UnknownBadge>();
}