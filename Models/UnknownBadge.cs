namespace ESD.Manager.Models;

public class UnknownBadge
{
    public int Id { get; set; }

    public string BadgeUid { get; set; } = "";

    public DateTime FirstSeen { get; set; } = DateTime.UtcNow;

    public bool Assigned { get; set; } = false;
}
