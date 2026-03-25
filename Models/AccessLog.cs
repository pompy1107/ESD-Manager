namespace ESD.Manager.Models;

public class AccessLog
{
    public int Id { get; set; }

    public string BadgeUid { get; set; } = "";

    public string FirstName { get; set; } = "";

    public string LastName { get; set; } = "";

    public string GateName { get; set; } = "";

    // 🔥 ASTA e coloana reală din DB
    public DateTime Timestamp { get; set; }
}
