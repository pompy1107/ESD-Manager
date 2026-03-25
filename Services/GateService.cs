using ESD.Manager.Data;
using ESD.Manager.Models;
using Microsoft.EntityFrameworkCore;

namespace ESD.Manager.Services;

public class GateService
{
    private readonly AppDbContext _db;

    public GateService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<GateDevice>> GetAllAsync()
        => await _db.GateDevices.ToListAsync();

    public async Task<List<GateDevice>> GetActiveAsync()
        => await _db.GateDevices.Where(x => x.IsActive).ToListAsync();

    public async Task AddAsync(GateDevice gate)
    {
        _db.GateDevices.Add(gate);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var g = await _db.GateDevices.FindAsync(id);
        if (g == null) return;

        _db.GateDevices.Remove(g);
        await _db.SaveChangesAsync();
    }
}
