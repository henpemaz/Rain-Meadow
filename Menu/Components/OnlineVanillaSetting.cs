using Menu;
using RainMeadow.Arena.Nightcat;
using RainMeadow.UI.Components.Configurables;

namespace RainMeadow.UI.Components;

public class VanillaSetting : OnlineSlugcatSettings<VanillaSetting>
{
    public const string MonkShieldDescription = "When activated, Monk will spawn with a dangle fruit,"
        + OnlineSettingDescription.LINEBREAK + "which can blocks incoming spears."
        + OnlineSettingDescription.LINEBREAK + "When throwing, Monk will prioritize throwing"
        + OnlineSettingDescription.LINEBREAK + "weapons over the fruit."
        + OnlineSettingDescription.LINEBREAK + "Monk will also make the dangle fruit automatically face"
        + OnlineSettingDescription.LINEBREAK + "where you're heading.";
    public override string Name => "Vanilla Settings";
    static VanillaSetting()
    {
        AddSlugcatSettingsConfigurable(new(
            "Monk Spawns With Fruit",
            SlugcatStats.Name.Yellow,
            RainMeadow.rainMeadowOptions.ArenaMonkShield,
            nameof(ArenaOnlineGameMode.arenaMonkShield),
            "Monk starts each arena round holding a dangle fruit")
        );
        AddSlugcatSettingsConfigurable(new(
            "Nightcat Abilities",
            SlugcatStats.Name.Night,
            RainMeadow.rainMeadowOptions.ArenaNightcatChanges,
            nameof(ArenaOnlineGameMode.nightcatChangesEnabled),
            "If off, play with Vanilla Nightcat")
        );
        AddSlugcatSettingsConfigurable(new(
            "Nightcat Poison Duration",
            SlugcatStats.Name.Night,
            RainMeadow.rainMeadowOptions.ArenaNightcatPoisonDuration,
            nameof(ArenaOnlineGameMode.nightcatPoisonDuration),
            "How long the poison cloud from Nightcat's knife lingers, in seconds. Default: 10s")
        );
        AddSlugcatSettingsConfigurable(new(
            "Nightcat Poison Radius %",
            SlugcatStats.Name.Night,
            RainMeadow.rainMeadowOptions.ArenaNightcatPoisonRadius,
            nameof(ArenaOnlineGameMode.nightcatPoisonRadius),
            "Size of the poison cloud from Nightcat's knife, in percentage. Default: 100%")
        );
        AddSlugcatSettingsConfigurable(new(
            "Nightcat Knife Cooldown",
            SlugcatStats.Name.Night,
            RainMeadow.rainMeadowOptions.ArenaNightcatBombCooldown,
            nameof(ArenaOnlineGameMode.nightcatBombCooldown),
            "Seconds after drawing a knife until the next one is ready. Default: 20s")
        );
        AddSlugcatSettingsConfigurable(new(
            "Nightcat Simple VFX",
            SlugcatStats.Name.Night,
            RainMeadow.rainMeadowOptions.ArenaNightcatSimpleVfx,
            typeof(ArenaClientSettings),
            nameof(ArenaClientSettings.nightcatSimpleVfx),
            "Nightcat's poison cloud uses full effects",
            true)
        );
    }
    public VanillaSetting(Menu.Menu menu, MenuObject owner) : base(menu, owner)
    {
        AddDescriptionToElement(MonkShieldDescription, GetSettingParameter(RainMeadow.rainMeadowOptions.ArenaMonkShield));
        (GetSettingParameter(RainMeadow.rainMeadowOptions.ArenaNightcatSimpleVfx) as OnlineSettingCheckBox)?
            .altDescription = "Simpler poison cloud for better FPS. Client-sided";
        if (GetSettingParameter(RainMeadow.rainMeadowOptions.ArenaNightcatPoisonDuration) is OnlineSettingIntValue duration)
        {
            duration.minValue = NightcatKnife.DurationMinSec;
            duration.maxValue = NightcatKnife.DurationMaxSec;
        }
        if (GetSettingParameter(RainMeadow.rainMeadowOptions.ArenaNightcatPoisonRadius) is OnlineSettingIntValue radius)
        {
            radius.minValue = NightcatKnife.RadiusMinPct;
            radius.maxValue = NightcatKnife.RadiusMaxPct;
        }
        if (GetSettingParameter(RainMeadow.rainMeadowOptions.ArenaNightcatBombCooldown) is OnlineSettingIntValue cooldown)
        {
            cooldown.minValue = NightcatKnife.CooldownMinSec;
            cooldown.maxValue = NightcatKnife.CooldownMaxSec;
        }
    }
}
