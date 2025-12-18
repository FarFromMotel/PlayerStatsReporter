using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Timers;

namespace WelcomePlugin;

[MinimumApiVersion(80)]
public class WelcomePlugin : BasePlugin
{
    public override string ModuleName => "2kWarm Welcome";
    public override string ModuleVersion => "1.1.3";
    public override string ModuleAuthor => "panasyuk + ChatGPT";
    public override string ModuleDescription => "Welcome (delayed, private) + hide joined team";
    private const string ZWSP = "\u200B"; 
    // Цвет-коды чата

    public override void Load(bool hotReload)
    {
        RegisterEventHandler<EventPlayerConnectFull>(OnPlayerConnectFull);

        // PRE обязательно
        RegisterEventHandler<EventPlayerTeam>(OnPlayerTeam, HookMode.Pre);
    }

    private HookResult OnPlayerConnectFull(EventPlayerConnectFull @event, GameEventInfo info)
    {
        var player = @event.Userid;
        if (player == null || !player.IsValid || player.IsBot || player.IsHLTV)
            return HookResult.Continue;

        AddTimer(1.5f, () =>
        {
            if (player == null || !player.IsValid || player.IsBot || player.IsHLTV)
                return;

            SendWelcome(player);
        }, TimerFlags.STOP_ON_MAPCHANGE);

        return HookResult.Continue;
    }

    private HookResult OnPlayerTeam(EventPlayerTeam @event, GameEventInfo info)
    {
        var player = @event.Userid;
        if (player == null || !player.IsValid || player.IsBot || player.IsHLTV)
            return HookResult.Continue;

        // Убираем "присоединился к..." вообще
        info.DontBroadcast = true;

        // В CS/Source у player_team есть флаг silent — делаем событие "тихим"
        @event.Silent = true;

        return HookResult.Changed;
    }

}
