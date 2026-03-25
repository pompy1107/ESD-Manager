namespace ESD.Manager.Models;

public class AuditLog
{
    public int Id { get; set; }

    public string Action { get; set; } = "";
    public string Target { get; set; } = "";
    public string Result { get; set; } = "";

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
