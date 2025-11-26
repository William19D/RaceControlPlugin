using AssettoServer.Server;
using AssettoServer.Server.Configuration;
using AssettoServer.Network.Tcp;
using AssettoServer.Shared.Network.Packets.Shared;
using Microsoft.Extensions.Hosting;
using Serilog;
using System.Collections.Concurrent;

namespace RaceControlPlugin;

public class RaceControlService : BackgroundService
{
    private readonly EntryCarManager _entryCarManager;
    private readonly RaceControlConfiguration _configuration;
    private readonly ACServerConfiguration _serverConfiguration;
    
    // Estado del Safety Car
    private bool _safetyCarActive = false;
    private DateTime _lastSafetyCarMessage = DateTime.MinValue;
    
    // Estadísticas por jugador (usando SessionId como clave)
    private readonly ConcurrentDictionary<byte, DriverStats> _driverStats = new();
    
    // Log de colisiones
    private readonly List<CollisionRecord> _collisionLog = new();
    private readonly List<TrackLimitViolation> _trackLimitLog = new();
    private readonly object _logLock = new();

    public RaceControlService(
        EntryCarManager entryCarManager,
        RaceControlConfiguration configuration,
        ACServerConfiguration serverConfiguration)
    {
        _entryCarManager = entryCarManager;
        _configuration = configuration;
        _serverConfiguration = serverConfiguration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Inicializar archivo de log
        InitializeLogFile();
        
        // Suscribirse a eventos de conexión/desconexión
        _entryCarManager.ClientConnected += OnClientConnected;
        _entryCarManager.ClientDisconnected += OnClientDisconnected;

        Log.Information("[RaceControl] Plugin inicializado correctamente");
        Log.Information("[RaceControl] Comandos disponibles: /sc, /stats, /allstats, /scstatus");

        // Loop principal para repetir mensaje de Safety Car
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (_safetyCarActive && _configuration.SafetyCarRepeatIntervalSeconds > 0)
                {
                    var timeSinceLastMessage = DateTime.Now - _lastSafetyCarMessage;
                    if (timeSinceLastMessage.TotalSeconds >= _configuration.SafetyCarRepeatIntervalSeconds)
                    {
                        BroadcastSafetyCarMessage();
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "[RaceControl] Error en loop principal");
            }

            await Task.Delay(1000, stoppingToken);
        }
    }

    private void InitializeLogFile()
    {
        try
        {
            var header = $"=== Race Control Log - Sesión iniciada: {DateTime.Now:yyyy-MM-dd HH:mm:ss} ===\n";
            header += $"Servidor: {_serverConfiguration.Server.Name}\n";
            header += $"Pista: {_serverConfiguration.Server.Track}\n";
            header += "============================================\n\n";
            
            File.AppendAllText(_configuration.LogFilePath, header);
            Log.Information("[RaceControl] Archivo de log inicializado: {Path}", _configuration.LogFilePath);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[RaceControl] Error inicializando archivo de log");
        }
    }

    private void OnClientConnected(ACTcpClient client, EventArgs args)
    {
        // Suscribirse a eventos del cliente
        client.LapCompleted += OnLapCompleted;
        client.Collision += OnCollision;
        
        // Inicializar stats del conductor
        _driverStats[client.SessionId] = new DriverStats
        {
            Name = client.Name ?? "Unknown",
            SteamId = client.Guid,
            CurrentLap = 1,
            JoinTime = DateTime.Now
        };
        
        Log.Information("[RaceControl] Cliente conectado: {Name} (Steam: {SteamId})", 
            client.Name, client.Guid);
        
        // Informar estado del Safety Car al nuevo jugador
        if (_safetyCarActive)
        {
            client.SendPacket(new ChatMessage 
            { 
                SessionId = 255, 
                Message = "⚠️ ATENCIÓN: Safety Car está ACTIVO" 
            });
        }
    }

    private void OnClientDisconnected(ACTcpClient client, EventArgs args)
    {
        // Desuscribirse de eventos
        client.LapCompleted -= OnLapCompleted;
        client.Collision -= OnCollision;
        
        // Guardar stats antes de desconectar
        if (_driverStats.TryRemove(client.SessionId, out var stats))
        {
            // Guardar resumen en el log
            SaveDriverSummaryToFile(stats);
            
            Log.Information("[RaceControl] Cliente desconectado: {Name}, Track Limits totales: {Total}, Colisiones: {Collisions}", 
                stats.Name, stats.TotalTrackLimits, stats.TotalCollisions);
        }
    }

    private void OnLapCompleted(ACTcpClient sender, LapCompletedEventArgs args)
    {
        if (!_driverStats.TryGetValue(sender.SessionId, out var stats))
            return;
        
        var packet = args.Packet;
        stats.CurrentLap++;
        var lapNumber = stats.CurrentLap;
        
        // Verificar cuts (track limits)
        if (packet.Cuts > 0)
        {
            stats.TotalTrackLimits += packet.Cuts;
            
            if (!stats.TrackLimitsPerLap.ContainsKey(lapNumber))
                stats.TrackLimitsPerLap[lapNumber] = 0;
            
            stats.TrackLimitsPerLap[lapNumber] += packet.Cuts;
            
            // Registrar violación
            var violation = new TrackLimitViolation
            {
                DriverName = stats.Name,
                Lap = lapNumber,
                CutsInLap = packet.Cuts,
                TotalViolations = stats.TotalTrackLimits,
                Timestamp = DateTime.Now
            };
            
            lock (_logLock)
            {
                _trackLimitLog.Add(violation);
                SaveTrackLimitToFile(violation);
            }
            
            // Notificar al conductor
            var message = $"⚠️ Track Limits: {packet.Cuts} en vuelta {lapNumber} | Total: {stats.TotalTrackLimits}";
            sender.SendPacket(new ChatMessage { SessionId = 255, Message = message });
            
            Log.Information("[RaceControl] {Driver} - {Cuts} track limits en vuelta {Lap}, Total: {Total}",
                stats.Name, packet.Cuts, lapNumber, stats.TotalTrackLimits);
            
            // Advertencia broadcast si supera el umbral
            if (stats.TotalTrackLimits >= _configuration.TrackLimitWarningThreshold)
            {
                var warningMsg = $"⚠️ ADVERTENCIA: {stats.Name} tiene {stats.TotalTrackLimits} track limits!";
                _entryCarManager.BroadcastPacket(new ChatMessage { SessionId = 255, Message = warningMsg });
            }
        }
        
        // Informar tiempo de vuelta
        if (packet.LapTime > 0)
        {
            var lapTime = TimeSpan.FromMilliseconds(packet.LapTime);
            var timeStr = $"{lapTime.Minutes}:{lapTime.Seconds:D2}.{lapTime.Milliseconds:D3}";
            Log.Information("[RaceControl] {Driver} completó vuelta {Lap}: {Time}", 
                stats.Name, lapNumber, timeStr);
        }
    }

    private void OnCollision(ACTcpClient sender, CollisionEventArgs args)
    {
        if (!_configuration.EnableCollisionLog) return;
        
        // Verificar velocidad mínima
        float speedKph = args.Speed * 3.6f; // Convertir m/s a km/h
        if (speedKph < _configuration.MinCollisionSpeedKph) return;
        
        // Solo registrar colisiones con otros coches (no con entorno)
        if (args.TargetCar == null) return;
        
        var driver1 = sender.Name ?? "Unknown";
        var driver2 = args.TargetCar.Client?.Name ?? "AI/Unknown";
        
        // Evitar registrar la misma colisión dos veces
        // (cada coche involucrado reporta la colisión)
        if (string.Compare(driver1, driver2, StringComparison.Ordinal) > 0)
            return; // Solo procesar desde el conductor con nombre "menor" alfabéticamente
        
        int driver1Lap = 0;
        int driver2Lap = 0;
        
        if (_driverStats.TryGetValue(sender.SessionId, out var stats1))
        {
            driver1Lap = stats1.CurrentLap;
            stats1.TotalCollisions++;
        }
        
        if (args.TargetCar.Client != null && 
            _driverStats.TryGetValue(args.TargetCar.Client.SessionId, out var stats2))
        {
            driver2Lap = stats2.CurrentLap;
            stats2.TotalCollisions++;
        }
        
        var collision = new CollisionRecord
        {
            Timestamp = DateTime.Now,
            Driver1Name = driver1,
            Driver2Name = driver2,
            Driver1Lap = driver1Lap,
            Driver2Lap = driver2Lap,
            Speed = speedKph,
            Location = $"({sender.EntryCar.Status.Position.X:F0}, {sender.EntryCar.Status.Position.Y:F0}, {sender.EntryCar.Status.Position.Z:F0})"
        };
        
        lock (_logLock)
        {
            _collisionLog.Add(collision);
            SaveCollisionToFile(collision);
        }
        
        // Broadcast de la colisión
        var collisionMsg = $"💥 COLISIÓN: {driver1} (V{driver1Lap}) vs {driver2} (V{driver2Lap}) @ {speedKph:F0} km/h";
        _entryCarManager.BroadcastPacket(new ChatMessage { SessionId = 255, Message = collisionMsg });
        
        Log.Information("[RaceControl] {Message}", collisionMsg);
    }

    private void SaveCollisionToFile(CollisionRecord collision)
    {
        try
        {
            var logLine = $"[{collision.Timestamp:yyyy-MM-dd HH:mm:ss}] COLISIÓN | " +
                         $"{collision.Driver1Name} (Vuelta {collision.Driver1Lap}) vs " +
                         $"{collision.Driver2Name} (Vuelta {collision.Driver2Lap}) | " +
                         $"Velocidad: {collision.Speed:F0} km/h | " +
                         $"Posición: {collision.Location}\n";
            
            File.AppendAllText(_configuration.LogFilePath, logLine);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[RaceControl] Error guardando colisión en log");
        }
    }

    private void SaveTrackLimitToFile(TrackLimitViolation violation)
    {
        try
        {
            var logLine = $"[{violation.Timestamp:yyyy-MM-dd HH:mm:ss}] TRACK LIMIT | " +
                         $"{violation.DriverName} | Vuelta {violation.Lap} | " +
                         $"Infracciones en vuelta: {violation.CutsInLap} | " +
                         $"Total: {violation.TotalViolations}\n";
            
            File.AppendAllText(_configuration.LogFilePath, logLine);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[RaceControl] Error guardando track limit en log");
        }
    }

    private void SaveDriverSummaryToFile(DriverStats stats)
    {
        try
        {
            var duration = DateTime.Now - stats.JoinTime;
            var logLine = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] RESUMEN CONDUCTOR | " +
                         $"{stats.Name} (Steam: {stats.SteamId}) | " +
                         $"Tiempo en sesión: {duration.TotalMinutes:F0} min | " +
                         $"Track Limits: {stats.TotalTrackLimits} | " +
                         $"Colisiones: {stats.TotalCollisions}\n";
            
            File.AppendAllText(_configuration.LogFilePath, logLine);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[RaceControl] Error guardando resumen de conductor");
        }
    }

    /// <summary>
    /// Toggle del Safety Car - llamado desde el comando de chat
    /// </summary>
    public void ToggleSafetyCar(ACTcpClient? admin = null)
    {
        _safetyCarActive = !_safetyCarActive;
        
        var adminName = admin?.Name ?? "Sistema";
        
        if (_safetyCarActive)
        {
            BroadcastSafetyCarMessage();
            
            // Guardar en log
            lock (_logLock)
            {
                var logLine = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] SAFETY CAR | ACTIVADO por {adminName}\n";
                File.AppendAllText(_configuration.LogFilePath, logLine);
            }
            
            Log.Information("[RaceControl] Safety Car ACTIVADO por {Admin}", adminName);
        }
        else
        {
            _entryCarManager.BroadcastPacket(new ChatMessage 
            { 
                SessionId = 255, 
                Message = _configuration.SafetyCarEndMessage 
            });
            
            // Guardar en log
            lock (_logLock)
            {
                var logLine = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] SAFETY CAR | DESACTIVADO por {adminName}\n";
                File.AppendAllText(_configuration.LogFilePath, logLine);
            }
            
            Log.Information("[RaceControl] Safety Car DESACTIVADO por {Admin}", adminName);
        }
    }

    private void BroadcastSafetyCarMessage()
    {
        _entryCarManager.BroadcastPacket(new ChatMessage 
        { 
            SessionId = 255, 
            Message = _configuration.SafetyCarMessage 
        });
        _lastSafetyCarMessage = DateTime.Now;
    }

    /// <summary>
    /// Obtener estadísticas de un conductor específico
    /// </summary>
    public string GetDriverStats(byte sessionId)
    {
        if (_driverStats.TryGetValue(sessionId, out var stats))
        {
            var result = $"📊 Estadísticas de {stats.Name}:\n";
            result += $"• Track Limits totales: {stats.TotalTrackLimits}\n";
            result += $"• Colisiones: {stats.TotalCollisions}\n";
            result += $"• Vuelta actual: {stats.CurrentLap}\n";
            
            if (stats.TrackLimitsPerLap.Count > 0)
            {
                result += "• Por vuelta: ";
                foreach (var kvp in stats.TrackLimitsPerLap.OrderBy(x => x.Key))
                {
                    result += $"V{kvp.Key}={kvp.Value} ";
                }
            }
            
            return result;
        }
        return "❌ Conductor no encontrado";
    }

    /// <summary>
    /// Obtener estadísticas de todos los conductores
    /// </summary>
    public string GetAllStats()
    {
        if (_driverStats.IsEmpty)
            return "❌ No hay conductores conectados";
        
        var result = "📊 ESTADÍSTICAS DE LA SESIÓN:\n";
        result += "━━━━━━━━━━━━━━━━━━━━━━━━\n";
        
        foreach (var kvp in _driverStats.OrderByDescending(x => x.Value.TotalTrackLimits))
        {
            var stats = kvp.Value;
            result += $"• {stats.Name}: {stats.TotalTrackLimits} TL, {stats.TotalCollisions} COL\n";
        }
        
        result += "━━━━━━━━━━━━━━━━━━━━━━━━\n";
        result += $"Total colisiones: {_collisionLog.Count}\n";
        
        return result;
    }

    /// <summary>
    /// Obtener resumen de colisiones
    /// </summary>
    public string GetCollisionSummary()
    {
        if (_collisionLog.Count == 0)
            return "✅ No hay colisiones registradas";
        
        var result = $"💥 COLISIONES ({_collisionLog.Count} total):\n";
        
        // Mostrar las últimas 5 colisiones
        foreach (var collision in _collisionLog.TakeLast(5))
        {
            result += $"• {collision.Driver1Name} vs {collision.Driver2Name} @ {collision.Speed:F0} km/h\n";
        }
        
        return result;
    }

    public bool IsSafetyCarActive => _safetyCarActive;
    public int TotalCollisions => _collisionLog.Count;
    public int ConnectedDrivers => _driverStats.Count;
}