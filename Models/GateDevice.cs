namespace ESD.Manager.Models;

public class GateDevice
{
    public int Id { get; set; }

    public string Name { get; set; } = "";     // ex: Battery Line Gate 1
    public string IpAddress { get; set; } = "";

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
