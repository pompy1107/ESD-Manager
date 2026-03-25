namespace ESD.Manager.Models;

public class AccessRule
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int GateDeviceId { get; set; }
    public GateDevice GateDevice { get; set; } = null!;

    // 000 normal
    // 001 8h validity
    // 002 bypass
    public string Mode { get; set; } = "000";
}
