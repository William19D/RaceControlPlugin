namespace RaceControlPlugin;

/// <summary>
/// Registro de una colisión entre dos conductores
/// </summary>
public class CollisionRecord
{
    public DateTime Timestamp { get; set; }
    public string Driver1Name { get; set; } = "";
    public string Driver2Name { get; set; } = "";
    public int Driver1Lap { get; set; }
    public int Driver2Lap { get; set; }
    public float Speed { get; set; }
    public string Location { get; set; } = "";
}

/// <summary>
/// Registro de una violación de track limits
/// </summary>
public class TrackLimitViolation
{
    public string DriverName { get; set; } = "";
    public int Lap { get; set; }
    public int CutsInLap { get; set; }
    public int TotalViolations { get; set; }
    public DateTime Timestamp { get; set; }
}

/// <summary>
/// Estadísticas de un conductor durante la sesión
/// </summary>
public class DriverStats
{
    public string Name { get; set; } = "";
    public ulong SteamId { get; set; }
    public int TotalTrackLimits { get; set; }
    public Dictionary<int, int> TrackLimitsPerLap { get; set; } = new();
    public int CurrentLap { get; set; } = 1;
    public int TotalCollisions { get; set; }
    public DateTime JoinTime { get; set; } = DateTime.Now;
}
