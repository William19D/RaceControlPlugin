using AssettoServer.Server.Plugin;
using Autofac;

namespace RaceControlPlugin;

public class RaceControlPlugin : AssettoServerModule<RaceControlConfiguration>
{
    protected override void Load(ContainerBuilder builder)
    {
        // Registrar el servicio principal
        builder.RegisterType<RaceControlService>().AsSelf().SingleInstance();
    }
}
