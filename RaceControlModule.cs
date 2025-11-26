using AssettoServer.Commands;
using AssettoServer.Commands.Attributes;
using Qmmands;

namespace RaceControlPlugin;

public class RaceControlModule : ACModuleBase
{
    private readonly RaceControlService _raceControlService;

    public RaceControlModule(RaceControlService raceControlService)
    {
        _raceControlService = raceControlService;
    }

    /// <summary>
    /// Comando: /sc o /safetycar - Toggle Safety Car (solo admins)
    /// </summary>
    [Command("sc", "safetycar")]
    [RequireAdmin]
    public void ToggleSafetyCar()
    {
        _raceControlService.ToggleSafetyCar(Client);
        
        var status = _raceControlService.IsSafetyCarActive ? "🚨 ACTIVADO" : "✅ DESACTIVADO";
        Reply($"Safety Car {status}");
    }

    /// <summary>
    /// Comando: /stats - Ver estadísticas propias
    /// </summary>
    [Command("stats", "mystats")]
    public void MyStats()
    {
        if (Client == null) 
        {
            Reply("❌ Error: No se pudo identificar al cliente");
            return;
        }
        
        var stats = _raceControlService.GetDriverStats(Client.SessionId);
        Reply(stats);
    }

    /// <summary>
    /// Comando: /allstats - Ver todas las estadísticas (solo admins)
    /// </summary>
    [Command("allstats", "tracklimits", "tl")]
    [RequireAdmin]
    public void AllStats()
    {
        var stats = _raceControlService.GetAllStats();
        Reply(stats);
    }

    /// <summary>
    /// Comando: /scstatus - Ver estado del Safety Car
    /// </summary>
    [Command("scstatus", "status")]
    public void SafetyCarStatus()
    {
        var status = _raceControlService.IsSafetyCarActive 
            ? "🚨 Safety Car ACTIVO - Mantener posiciones" 
            : "✅ Pista libre - Bandera verde";
        Reply(status);
    }

    /// <summary>
    /// Comando: /collisions - Ver resumen de colisiones (solo admins)
    /// </summary>
    [Command("collisions", "crashes")]
    [RequireAdmin]
    public void CollisionSummary()
    {
        var summary = _raceControlService.GetCollisionSummary();
        Reply(summary);
    }

    /// <summary>
    /// Comando: /rchelp - Ayuda del plugin Race Control
    /// </summary>
    [Command("rchelp", "racecontrol")]
    public void RaceControlHelp()
    {
        var help = "🏎️ RACE CONTROL - Comandos:\n";
        help += "━━━━━━━━━━━━━━━━━━━━━━━━\n";
        help += "• /stats - Ver tus estadísticas\n";
        help += "• /scstatus - Estado del Safety Car\n";
        help += "━━━━━━━━━━━━━━━━━━━━━━━━\n";
        help += "Comandos Admin:\n";
        help += "• /sc - Toggle Safety Car\n";
        help += "• /allstats - Ver todas las estadísticas\n";
        help += "• /collisions - Ver colisiones\n";
        Reply(help);
    }
}
