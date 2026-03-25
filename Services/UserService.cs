using ESD.Manager.Data;
using ESD.Manager.Models;
using Microsoft.EntityFrameworkCore;

namespace ESD.Manager.Services;

public class UserService
{
    private readonly AppDbContext _db;

    public UserService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Returnează toți utilizatorii ordonați alfabetic (după LastName).
    /// </summary>
    public async Task<List<User>> GetAll()
    {
        return await _db.Users
            .OrderBy(u => u.LastName)
            .ThenBy(u => u.FirstName)
            .ToListAsync();
    }

    /// <summary>
    /// Returnează un utilizator după Id (sau null dacă nu există).
    /// </summary>
    public Task<User?> GetById(int id)
        => _db.Users.FirstOrDefaultAsync(u => u.Id == id);

    /// <summary>
    /// Adaugă un utilizator nou.
    /// </summary>
    public async Task Add(User user)
    {
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
    }

    /// <summary>
    /// Actualizează datele unui utilizator existent.
    /// </summary>
    public async Task Update(User user)
    {
        // Căutăm entitatea existentă în context
        var existing = await _db.Users.FindAsync(user.Id);
        if (existing is null)
        {
            // Nu aruncăm excepție aici pentru simplitate;
            // dacă preferi, poți arunca new KeyNotFoundException($"User {user.Id} not found");
            return;
        }

        // Actualizăm câmpurile permise
        existing.FirstName = user.FirstName;
        existing.LastName = user.LastName;
        existing.Department = user.Department;
        existing.BadgeUid = user.BadgeUid;

        // Marcăm entitatea ca modificată (nu e strict necesar dacă folosești Find + setare proprietăți)
        _db.Entry(existing).State = EntityState.Modified;

        await _db.SaveChangesAsync();
    }

    /// <summary>
    /// Șterge un utilizator după Id (noop dacă nu există).
    /// </summary>
    public async Task Delete(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return;

        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
    }
}