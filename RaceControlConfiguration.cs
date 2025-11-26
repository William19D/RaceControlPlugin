using JetBrains.Annotations;

namespace RaceControlPlugin;

[UsedImplicitly(ImplicitUseKindFlags.Assign, ImplicitUseTargetFlags.WithMembers)]
public class RaceControlConfiguration
{
    /// <summary>
    /// Mensaje que se muestra cuando se activa el Safety Car
    /// </summary>
    public string SafetyCarMessage { get; set; } = "🚨🚨🚨 SAFETY CAR DEPLOYED 🚨🚨🚨";
    
    /// <summary>
    /// Mensaje cuando se desactiva el Safety Car
    /// </summary>
    public string SafetyCarEndMessage { get; set; } = "✅ SAFETY CAR IN - GREEN FLAG ✅";
    
    /// <summary>
    /// Intervalo en segundos para repetir el mensaje de Safety Car (0 = no repetir)
    /// </summary>
    public int SafetyCarRepeatIntervalSeconds { get; set; } = 10;
    
    /// <summary>
    /// Máximo de track limits antes de broadcast de advertencia a todos
    /// </summary>
    public int TrackLimitWarningThreshold { get; set; } = 3;
    
    /// <summary>
    /// Habilitar log de colisiones a archivo
    /// </summary>
    public bool EnableCollisionLog { get; set; } = true;
    
    /// <summary>
    /// Velocidad mínima (km/h) para registrar una colisión
    /// </summary>
    public float MinCollisionSpeedKph { get; set; } = 20;
    
    /// <summary>
    /// Ruta del archivo de log de colisiones
    /// </summary>
    public string LogFilePath { get; set; } = "race_control_log.txt";
}
