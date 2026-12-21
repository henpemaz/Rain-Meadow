using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Menu.Remix.MixedUI;
using RWCustom;
using UnityEngine;

namespace RainMeadow;

public class RainMeadowOptions : OptionInterface
{
    public readonly Configurable<KeyCode> FriendsListKey;
    public readonly Configurable<bool> ShowFriends;
    public readonly Configurable<bool> MinimalistSlugIcon;
    public readonly Configurable<bool> ReduceScreenDistortion;
    public readonly Configurable<bool> SlugcatCustomToggle;
    public readonly Configurable<bool> ReadyToContinueToggle;
    public readonly Configurable<bool> FriendViewClickToActivate;
    public readonly Configurable<Color> BodyColor;
    public readonly Configurable<Color> EyeColor;
    public readonly Configurable<KeyCode> SpectatorKey;
    public readonly Configurable<KeyCode> PointingKey;
    public readonly Configurable<KeyCode> ArenaToggleShowScoreKey;
    public readonly Configurable<bool> ArenaShowScore;
    public readonly Configurable<KeyCode> ChatLogKey;
    public readonly Configurable<KeyCode> ChatButtonKey;
    public readonly Configurable<bool> ChatLogOnOff, ChatPing, ChatSound;
    public readonly Configurable<int> ArenaCountDownTimer;
    public readonly Configurable<int> ArenaSaintAscendanceTimer;
    public readonly Configurable<int> ArenaWatcherCamoTimer;
    public readonly Configurable<int> ArenaNightcatPoisonDuration;
    public readonly Configurable<int> ArenaNightcatPoisonRadius;
    public readonly Configurable<int> ArenaNightcatBombCooldown;
    public readonly Configurable<bool> ArenaNightcatChanges;
    public readonly Configurable<bool> ArenaNightcatSimpleVfx;

    public readonly Configurable<bool> ProfanityFilter;

    public readonly Configurable<bool> ArenaSAINOT;
    public readonly Configurable<bool> PainCatThrows;
    public readonly Configurable<bool> PainCatEgg;
    public readonly Configurable<bool> PainCatLizard;
    public readonly Configurable<bool> WeaverWatcher;
    public readonly Configurable<bool> VoidMaster;
    public readonly Configurable<float> VoidSpawnLethalityFactor;

    public readonly Configurable<int> AmoebaDuration;
    public readonly Configurable<bool> AmoebaControl;
    public readonly Configurable<bool> FriendlyFire;


    public readonly Configurable<float> ArtificerParryDistanceMult;
    public readonly Configurable<float> ArtificerStunDistanceMult;
    public readonly Configurable<bool> ArtificerParryLeniency;
    public readonly Configurable<bool> BlockMaul;
    public readonly Configurable<bool> ArenaAllowMidJoin;
    public readonly Configurable<bool> SlugpupHellBackground;
    public readonly Configurable<bool> StoryItemSteal;
    public readonly Configurable<bool> ArenaItemSteal;
    public readonly Configurable<bool> ArenaMonkShield;
    public readonly Configurable<bool> WeaponCollisionFix;

    public readonly Configurable<bool> GourmandLethalRoll;
    public readonly Configurable<bool> GourmandLethalImpact;

    public readonly Configurable<bool> EnableBombs;
    public readonly Configurable<bool> EnableCorpseGrab;
    public readonly Configurable<bool> EnableBees;
    public readonly Configurable<bool> EnableOverseer;

    public readonly Configurable<bool> EnablePiggyBack;
    public readonly Configurable<StreamMode> StreamerMode;
    public readonly Configurable<int> ArenaWatcherRippleLevel;
    public readonly Configurable<bool> ArenaWatcherFullInvisibleInRippleSpace;

    public readonly Configurable<Color> MartyrTeamColor, OutlawsTeamColor, DragonSlayersTeamColor, ChieftainTeamColor;
    public readonly Configurable<string> MartyrTeamName;
    public readonly Configurable<string> OutlawsTeamName;
    public readonly Configurable<string> DragonSlayersTeamName;
    public readonly Configurable<string> ChieftainTeamName;
    public readonly Configurable<float> TeamColorLerp;
    public readonly Configurable<bool> ShowTeamScoreTotals;

    public readonly Configurable<float> ScrollSpeed, ChatBgOpacity, ChatInactivityOpacity;
    public readonly Configurable<bool> ShowPing, ArenaScoreAutoScroll;
    public readonly Configurable<int> ShowPingLocation, ChatInactivityTimer;

    public readonly Configurable<string> LanUserName;
    public readonly Configurable<int> UdpTimeout;
    public readonly Configurable<int> UdpHeartbeat;
    public readonly Configurable<bool> DisableMeadowPauseAnimation;
    public readonly Configurable<bool> StopMovementWhileSpectateOverlayActive;

    public readonly Configurable<bool> DevNightskySkin;
    public readonly Configurable<bool> EnableAchievementsOnline;

    public readonly Configurable<IntroRoll> PickedIntroRoll;
    private readonly Configurable<string> LobbyMusic;
    public readonly Configurable<int> MeadowCoins;

    public readonly Configurable<bool> boughtGoldenSkin;
    public readonly Configurable<bool> boughtRainbowCape;
    public readonly Configurable<bool> boughtSantaHat;
    public readonly Configurable<string> currentlyActiveCosmetic;
    public readonly Configurable<string> currentlyActiveCosmeticSkin;
    public readonly Configurable<Color> currentlyActiveCustomCosmeticColor;
    public readonly Configurable<int> ChallengeID;

    public readonly Configurable<int> CountdownSafetyCatchTimer;


    public readonly Configurable<int> ArenaSurvivalScore;
    public readonly Configurable<int> ArenaKillScore;
    public readonly Configurable<int> ArenaEmptyDeathScore;
    public readonly Configurable<int> ArenaSpearHitScore;
    public readonly Configurable<int> ArenaFoodScore;

    public readonly Configurable<int> ArenaDenScore;

    public readonly Configurable<bool> ChallengeDenEjection;

    public readonly Configurable<ArenaSetup.GameTypeSetup.DenEntryRule> ArenaDenType;
    public Configurable<RainMeadow.LogLevel> CurrentLogLevel;
    public readonly Configurable<bool> ArenaUnhandledOptimizations;
    public readonly Configurable<int> JoiningTimeout;
    public readonly Configurable<bool> JoiningExtraInfo;

    public readonly Configurable<bool> GlobalMute;

    public readonly Configurable<int> ArenaFlairActive;

    public readonly Configurable<bool> EnableMeadowCosmetics;


    // DROWN
    public readonly Configurable<int> DrownMaxCreatureCount;
    public readonly Configurable<int> DrownPointsForSpear;
    public readonly Configurable<int> DrownPointsForExplSpear;
    public readonly Configurable<int> DrownPointsForBomb;
    public readonly Configurable<int> DrownPointsForElectricSpear;
    public readonly Configurable<int> DrownPointsForBoomerang;

    public readonly Configurable<int> DrownPointsForRespawn;
    public readonly Configurable<int> DrownPointsForDenOpen;
    public readonly Configurable<int> DrownCreatureCleanup;
    public readonly Configurable<int> DrownPointsForRock;
    public readonly Configurable<KeyCode> DrownStoreKey;


    public readonly Configurable<KeyCode> StoreItem1;
    public readonly Configurable<KeyCode> StoreItem2;
    public readonly Configurable<KeyCode> StoreItem3;
    public readonly Configurable<KeyCode> StoreItem4;
    public readonly Configurable<KeyCode> StoreItem5;
    public readonly Configurable<KeyCode> StoreItem6;
    public readonly Configurable<KeyCode> StoreItem7;
    public readonly Configurable<KeyCode> StoreItem8;

    // CHAT
    public readonly Configurable<bool> EnableChatArenaDeathNotification;
    public readonly Configurable<bool> EnableChatArenaJoinNotification;
    public readonly Configurable<bool> EnableChatStoryDeathNotification;
    public readonly Configurable<bool> EnableChatStoryJoinNotification;
    public readonly Configurable<bool> EnableChatRoundNotification;
    public readonly Configurable<bool> EnableChatSessionNotification;
    public readonly Configurable<bool> EnableChatLogErrorToggle;
    public readonly Configurable<ChatClear> ClearChatEveryRound;
    public readonly Configurable<bool> UseCustomChatUsernameColor;
    public readonly Configurable<bool> ChatTextDownscroll;
    public readonly Configurable<string> CurrentlyActiveChatUsernameColor;


    public enum IntroRoll
    {
        Meadow,
        Vanilla,
        Downpour,
        Watcher
    }
    public enum ChatClear
    {
        None,
        Death,
        System,
        All
    }



    public enum StreamMode
    {
        None,
        Me,
        Everyone
    }


    private UIelement[] OnlineMeadowSettings;
    private UIelement[] GeneralUIArrPlayerOptions;
    private UIelement[] OnlineArenaSettings;
    private UIelement[] OnlineStorySettings;
    private UIelement[] OnlineLANSettings;
    private UIelement[] OnlineChatSettings;
    // private UIelement[] OnlineAdvancedSettings;
    private UIelement[] OnlineGameplay;



    public RainMeadowOptions(global::RainMeadow.RainMeadow instance)
    {
        FriendsListKey = config.Bind("OpenMenuKey", KeyCode.J);
        ShowFriends = config.Bind("ShowFriends", false);
        MinimalistSlugIcon = config.Bind("MinimalistSlugIcon", false);
        ReduceScreenDistortion = config.Bind("ReduceScreenDistortion", false);
        SlugcatCustomToggle = config.Bind("SlugToggle", false);
        ReadyToContinueToggle = config.Bind("ContinueToggle", false);
        FriendViewClickToActivate = config.Bind("FriendViewHoldOrToggle", false);
        BodyColor = config.Bind("BodyColor", Color.white);
        EyeColor = config.Bind("EyeColor", Color.black);
        SpectatorKey = config.Bind("SpectatorKey", KeyCode.Tab);
        PointingKey = config.Bind("PointingKey", KeyCode.Mouse0);
        ArenaToggleShowScoreKey = config.Bind("ArenaToggleShowScoreKey", KeyCode.T);
        ArenaShowScore = config.Bind("ArenaShowScore", true);
        ArenaCountDownTimer = config.Bind("ArenaCountDownTimer", 5);
        ArenaScoreAutoScroll = config.Bind("ArenaScoreAutoScroll", true);

        ArenaSaintAscendanceTimer = config.Bind("ArenaSaintAscendanceTimer", 3);
        ArenaWatcherCamoTimer = config.Bind("ArenaWatcherCamoTimer", 12);
        ArenaNightcatPoisonDuration = config.Bind("ArenaNightcatPoisonDuration", 10);
        ArenaNightcatPoisonRadius = config.Bind("ArenaNightcatPoisonRadius", 100);
        ArenaNightcatBombCooldown = config.Bind("ArenaNightcatBombCooldown", 20);
        ArenaNightcatChanges = config.Bind("ArenaNightcatChanges", true);
        ArenaNightcatSimpleVfx = config.Bind("ArenaNightcatSimpleVfx", true);

        ArenaSAINOT = config.Bind("ArenaSAINOT", false);
        ArenaAllowMidJoin = config.Bind("ArenaAllowMidJoin", true);

        PainCatThrows = config.Bind("PainCatThrows", false);
        PainCatEgg = config.Bind("PainCatEgg", true);
        PainCatLizard = config.Bind("PainCatLizard", true);
        ArtificerParryDistanceMult = config.Bind("ArtificerParryDistanceMult", 0.3f);
        ArtificerStunDistanceMult = config.Bind("ArtificerStunDistanceMult", 0.5f);
        ArtificerParryLeniency = config.Bind("ArtificerParryLeniency", true);
        ArenaMonkShield = config.Bind("ArenaMonkShield", true);
        BlockMaul = config.Bind("BlockMaul", false);
        WeaverWatcher = config.Bind("WeaverWatcher", false);
        VoidMaster = config.Bind("VoidMaster", false);
        VoidSpawnLethalityFactor = config.Bind("VoidSpawnLethalityFactor", 3f);
        AmoebaDuration = config.Bind("AmoebaDuration", 7);
        AmoebaControl = config.Bind("AmoebaControl", false);
        FriendlyFire = config.Bind("FriendlyFire", false);

        GourmandLethalRoll = config.Bind("GourmandLethalRoll", true);
        GourmandLethalImpact = config.Bind("GourmandLethalImpact", true);

        ArenaWatcherRippleLevel = config.Bind("ArenaWatcherRippleLevel", 1);
        ArenaWatcherFullInvisibleInRippleSpace = config.Bind("ArenaWatcherFullInvisibleInRippleSpace", false);

        MartyrTeamColor = config.Bind("MartyrTeamColor", new Color(1, 0.49f, 0.49f));
        OutlawsTeamColor = config.Bind("OutlawsTeamColor", new Color(1, 1, 0.49f));
        DragonSlayersTeamColor = config.Bind("DragonSlayersTeamColor", new Color(0.49f, 1, 0.49f));
        ChieftainTeamColor = config.Bind("ChieftainTeamColor", new Color(0.49f, 0.49f, 1));

        MartyrTeamName = config.Bind("MartyrTeamName", "Martyrs");
        OutlawsTeamName = config.Bind("OutlawsTeamName", "Outlaws");
        DragonSlayersTeamName = config.Bind("DragonSlayersTeamName", "Dragonslayers");
        ChieftainTeamName = config.Bind("ChieftainTeamName", "Chieftains");
        TeamColorLerp = config.Bind("TeamColorLerp", 1f);
        ShowTeamScoreTotals = config.Bind("ShowTeamScoreTotals", false);


        SlugpupHellBackground = config.Bind("SlugpupHellBackground", false);

        WeaponCollisionFix = config.Bind("WeaponCollisionFix", true);
        EnableBees = config.Bind("EnableBees", true);
        EnableBombs = config.Bind("EnableBombs", true);
        EnableCorpseGrab = config.Bind("EnableCorpseGrab", true);
        EnableOverseer = config.Bind("EnableOverseer", false);

        ShowPing = config.Bind("ShowPing", false);
        ShowPingLocation = config.Bind("ShowPingLocation", 0);
        ScrollSpeed = config.Bind("ScrollSpeed", 10f);

        StoryItemSteal = config.Bind("StoryItemSteal", false);
        ArenaItemSteal = config.Bind("ArenaItemSteal", false);
        EnablePiggyBack = config.Bind("EnablePiggyBack", true);

        CountdownSafetyCatchTimer = config.Bind("CountdownSafetyCatchTimer", 300);
        JoiningTimeout = config.Bind("JoiningTimeout", 60);
        JoiningExtraInfo = config.Bind("JoiningExtraInfo", false);

        PickedIntroRoll = config.Bind("PickedIntroRoll", IntroRoll.Meadow);
        LobbyMusic = config.Bind("MeadowLobbyMusic", "default"); // Happy Two Year, Meadow

        LanUserName = config.Bind("LanUserName", "");
        UdpTimeout = config.Bind("UdpTimeout", 3000);
        UdpHeartbeat = config.Bind("UdpHeartbeat", 500);

        DisableMeadowPauseAnimation = config.Bind("DisableMeadowPauseAnimation", false);
        StopMovementWhileSpectateOverlayActive = config.Bind("StopMovementWhileSpectateOverlayActive", false);

        DevNightskySkin = config.Bind("DevNightskySkin", false);
        EnableAchievementsOnline = config.Bind("EnableAchievementsOnline", false);
        MeadowCoins = config.Bind("MeadowCoins", 0);

        boughtGoldenSkin = config.Bind("BoughtGoldenSkin", false);
        boughtRainbowCape = config.Bind("BoughtRainbowCape", false);
        boughtSantaHat = config.Bind("BoughtSantaHat", false);
        currentlyActiveCosmetic = config.Bind("CurrentlyActiveCosmetic", "none");
        currentlyActiveCosmeticSkin = config.Bind("CurrentlyActiveCosmeticSkin", "solid");
        currentlyActiveCustomCosmeticColor = config.Bind("currentlyActiveCustomCosmeticColor", Color.red);

        ArenaSurvivalScore = config.Bind("ArenaAliveScore", 1);
        ArenaKillScore = config.Bind("ArenaKillScore", 1);
        ArenaEmptyDeathScore = config.Bind("ArenaEmptyKillTagScore", 1);
        ArenaSpearHitScore = config.Bind("ArenaSpearHitScore", 1);
        ArenaFoodScore = config.Bind("ArenaFoodScore", 1);

        ArenaDenScore = config.Bind("ArenaDenScore", 0);
        ArenaDenType = config.Bind("ArenaDenType", ArenaSetup.GameTypeSetup.DenEntryRule.Standard);
        ChallengeID = config.Bind("ChallengeID", 1);
        CurrentLogLevel = config.Bind("logLevelSetting", RainMeadow.LogLevel.Info);
        ArenaUnhandledOptimizations = config.Bind("ArenaUnhandledOptimizations", false);
        ChallengeDenEjection = config.Bind("ChallengeDenEjection", true);
        GlobalMute = config.Bind("GlobalMute", false);
        ArenaFlairActive = config.Bind("ArenaFlairActive", 0);
        EnableMeadowCosmetics = config.Bind("EnableMeadowCosmetics", true);

        //DROWN
        DrownMaxCreatureCount = config.Bind("DrownMaxCreatures", 10);
        DrownPointsForSpear = config.Bind("DrownPointsForSpear", 1);
        DrownPointsForExplSpear = config.Bind("DrownPointsForExplSpear", 10);
        DrownPointsForBomb = config.Bind("DrownPointsForBomb", 10);
        DrownPointsForElectricSpear = config.Bind("PointsForElectricSpear", 12);

        DrownPointsForBoomerang = config.Bind("PointsForBoomerang", 15);

        DrownPointsForRespawn = config.Bind("DrownPointsForRespawn", 25);
        DrownPointsForDenOpen = config.Bind("DrownPointsForDenOpen", 100);
        DrownCreatureCleanup = config.Bind("DrownCreatureCleanup", 3);
        DrownPointsForRock = config.Bind("PointsForRock", 0);
        DrownStoreKey = config.Bind("DrownStoreKey", KeyCode.B);


        StoreItem1 = config.Bind("DrownStoreItem1", KeyCode.Alpha1);
        StoreItem2 = config.Bind("DrownStoreItem2", KeyCode.Alpha2);
        StoreItem3 = config.Bind("DrownStoreItem3", KeyCode.Alpha3);
        StoreItem4 = config.Bind("DrownStoreItem4", KeyCode.Alpha4);
        StoreItem5 = config.Bind("DrownStoreItem5", KeyCode.Alpha5);
        StoreItem6 = config.Bind("DrownStoreItem6", KeyCode.Alpha6);
        StoreItem7 = config.Bind("DrownStoreItem7", KeyCode.Alpha7);
        StoreItem8 = config.Bind("DrownStoreItem8", KeyCode.Alpha8);

        // Chat
        ChatLogKey = config.Bind("ChatLogKey", KeyCode.Comma);
        ChatButtonKey = config.Bind("ChatButtonKey", KeyCode.Return);
        ChatLogOnOff = config.Bind("ChatLogOnOff", true);
        ChatPing = config.Bind("ChatPing", true);
        ChatSound = config.Bind("ChatSound", false);

        ProfanityFilter = config.Bind("ProfanityFilter", true);

        ChatBgOpacity = config.Bind("ChatBgOpacity", 0.2f);
        ChatInactivityOpacity = config.Bind("ChatInactivityOpacity", 0.35f);
        ChatInactivityTimer = config.Bind("ChatInactivityTimer", 30);
        StreamerMode = config.Bind("StreamerMode", StreamMode.None);

        EnableChatStoryDeathNotification = config.Bind("EnableChatStoryDeathNotification", true);
        EnableChatStoryJoinNotification = config.Bind("EnableChatStoryJoinNotification", true);

        EnableChatArenaDeathNotification = config.Bind("EnableChatArenaDeathNotification", true);
        EnableChatArenaJoinNotification = config.Bind("EnableChatArenaJoinNotification", true);

        EnableChatLogErrorToggle = config.Bind("EnableChatLogErrorToggle", false);
        EnableChatRoundNotification = config.Bind("EnableChatRoundNotification", false);
        EnableChatSessionNotification = config.Bind("EnableChatSessionNotification", false);
        ClearChatEveryRound = config.Bind("ClearChatEveryRoundEnum", ChatClear.None);

        UseCustomChatUsernameColor = config.Bind("UseCustomChatUsernameColor", false);
        ChatTextDownscroll = config.Bind("ChatTextDownscroll", false);
        CurrentlyActiveChatUsernameColor = config.Bind("CurrentlyActiveChatUsernameColor", "FFFFFF");
    }

    List<ListItem> arenaFlairList = new List<ListItem>
    {
        new ListItem("0", "Default"),
        new ListItem("1", "Greedy"),
    };

    public override void Initialize()
    {
        try
        {
            OpTab opTab = new OpTab(this, Translate("General"));
            OpTab meadowTab = new OpTab(this, Translate("Meadow"));
            OpTab arenaTab = new OpTab(this, Translate("Arena"));
            OpTab storyTab = new OpTab(this, Translate("Story"));
            OpTab lanTab = new OpTab(this, Translate("LAN"));
            OpTab onlineTab = new OpTab(this, Translate("Gameplay"));
            OpTab chatTab = new OpTab(this, Translate("Chat"));

            Tabs = new OpTab[] { opTab, meadowTab, arenaTab, storyTab, lanTab, onlineTab, chatTab };


            // Gameplay Tab
            List<UIelement> meadowCheats;
            OpTextBox meadowCheatBox;
            OpSimpleButton cheatEmote;
            OpSimpleButton cheatSkin;
            OpSimpleButton cheatCharacter;
            OpSimpleButton cheatReset;
            float cheaty = 130f;
            OnlineGameplay = new UIelement[]
            {
                new OpLabel(10f, 550f, Translate("Gameplay"), bigText: true),
                new OpLabel(10f, 530f, Translate("Note: These inputs are not used in Meadow mode"), bigText: false),

                new OpLabel(10, 490f, Translate("Show usernames")),
                new OpKeyBinder(FriendsListKey, new Vector2(10f, 460f), new Vector2(150f, 30f)),

                new OpLabel(10, 430f, Translate("Pointing Key")),
                new OpKeyBinder(PointingKey, new Vector2(10f, 400f), new Vector2(150f, 30f)),

                new OpLabel(10, 370f, Translate("Key used for toggling spectator mode")),
                new OpKeyBinder(SpectatorKey, new Vector2(10f, 340f), new Vector2(150f, 30f)),

                new OpLabel(10f, 310, Translate("Player Menu Scroll Speed for Spectate, Story menu, Arena results. Default: <SCROLLSPEED>").Replace("<SCROLLSPEED>", ScrollSpeed.Value.ToString()), bigText: false),
                new OpTextBox(ScrollSpeed, new Vector2(10, 280), 160f)
                {
                    accept = OpTextBox.Accept.Float
                },

                new OpLabel(10f, 250f, Translate("Reduce visual distortions")),
                new OpCheckBox(ReduceScreenDistortion, new Vector2(10f, 225f)),

                new OpLabel(310f, 490f, Translate("Replace holding with toggling"), bigText: false),
                new OpCheckBox(FriendViewClickToActivate, new Vector2(310f, 465f)),

                new OpLabel(310, 435f, Translate("Stop Inputs While Spectating")),
                new OpCheckBox(StopMovementWhileSpectateOverlayActive, new Vector2(310f, 410)),

                new OpLabel(310, 380f, Translate("Use simpler slugcat indicator icons above usernames")),
                new OpCheckBox(MinimalistSlugIcon, 310, 355),
            };
            onlineTab.AddItems(OnlineGameplay);


            // Meadow Tab
            OnlineMeadowSettings = new UIelement[]
            {
                new OpLabel(10f, 550f, Translate("Meadow"), bigText: true),

                new OpLabel(10f, 505f, Translate("Disable Pause Menu Animation"), bigText: false),
                new OpCheckBox(DisableMeadowPauseAnimation, new Vector2(10f, 480f)),
                new OpLabel(40f, 480f, RWCustom.Custom.ReplaceLineDelimeters(Translate("If selected, disables the sway animation in the pause menu"))),

                meadowCheatBox = new OpTextBox(config.Bind("",""), new Vector2(10f, cheaty), 80f),
                new OpLabel(110f, cheaty, Translate("Input “cheats” to access cheats")),
                new OpLabel(110f, cheaty - 24f, Translate("Just make sure not to ruin the fun for yourself...")),
                new OpLabel(110f, cheaty - 48f, Translate("Emote and skin unlocks will affect the currently selected character")),

                cheatEmote = new OpSimpleButton(new Vector2(10f, cheaty - 80f), new Vector2(110f, 30f), Translate("Unlock Emote")) { greyedOut = MeadowProgression.NextUnlockableEmote() == null},
                cheatSkin = new OpSimpleButton(new Vector2(130f, cheaty - 80f), new Vector2(110f, 30f), Translate("Unlock Skin")) { greyedOut = MeadowProgression.NextUnlockableSkin() == null},
                cheatCharacter = new OpSimpleButton(new Vector2(250f, cheaty - 80f), new Vector2(110f, 30f), Translate("Unlock Character")) { greyedOut = MeadowProgression.NextUnlockableCharacter() == null},
                cheatReset = new OpSimpleButton(new Vector2(10f, cheaty - 120f), new Vector2(230f, 30f), Translate("Reset all progression")),
            };
            meadowCheats = OnlineMeadowSettings.Skip(OnlineMeadowSettings.IndexOf(meadowCheatBox) + 2).ToList();
            meadowCheats.ForEach(cheat => cheat.Hidden = true);
            meadowCheatBox.OnValueChanged += (UIconfig config, string value, string oldValue) => { if (value == "cheats") meadowCheats.ForEach(cheat => cheat.Show()); else meadowCheats.ForEach(cheat => cheat.Hide()); };
            cheatEmote.OnClick += (UIfocusable trigger) => { trigger.Menu.PlaySound(SoundID.HUD_Game_Over_Prompt); if (MeadowProgression.NextUnlockableEmote() != null) while (MeadowProgression.EmoteProgress() == null) ; (trigger as OpSimpleButton).greyedOut = MeadowProgression.NextUnlockableEmote() == null; };
            cheatSkin.OnClick += (UIfocusable trigger) => { trigger.Menu.PlaySound(SoundID.HUD_Game_Over_Prompt); if (MeadowProgression.NextUnlockableSkin() != null) while (MeadowProgression.SkinProgress() == null) ; (trigger as OpSimpleButton).greyedOut = MeadowProgression.NextUnlockableSkin() == null; };
            cheatCharacter.OnClick += (UIfocusable trigger) => { trigger.Menu.PlaySound(SoundID.HUD_Game_Over_Prompt); if (MeadowProgression.NextUnlockableCharacter() != null) while (MeadowProgression.CharacterProgress() == null) ; (trigger as OpSimpleButton).greyedOut = MeadowProgression.NextUnlockableCharacter() == null; };
            cheatReset.OnClick += (UIfocusable trigger) => { trigger.Menu.PlaySound(SoundID.HUD_Karma_Reinforce_Flicker); MeadowProgression.progressionData = null; MeadowProgression.LoadDefaultProgression(); cheatEmote.greyedOut = cheatSkin.greyedOut = cheatCharacter.greyedOut = false; };

            meadowTab.AddItems(OnlineMeadowSettings);


            // General Tab
            OpComboBox2 introroll;
            OpColorPicker cosmeticColor;
            OpRect cosmeticColorPreview;
            OpRect cosmeticColorFadePreview;
            OpComboBox2 currentlyActiveCosmeticbox;
            OpComboBox2 currentlyActiveCosmeticSkinbox;
            OpCheckBox rainbowCape;
            OpLabel rainbowCapeLabel;
            OpComboBox2 arenaFlair;


            OpComboBox2 music;
            OpLabel downpourWarning;
            OpLabel watcherWarning;

            OpSimpleButton editSyncRequiredModsButton;
            OpSimpleButton editBannedModsButton;
            OpSimpleButton editWhitelistModsButton;

            OpLabel devOptions;

            GeneralUIArrPlayerOptions = new UIelement[]
            {
                new OpLabel(10f, 550f, Translate("General"), bigText: true),
                devOptions = new OpLabel(410f, 560f, Translate("Dev options")),
                new OpCheckBox(DevNightskySkin, new Vector2(410f, 535f)),
                new OpLabel(440f, 535f, Translate("Nightsky Skin")),


                new OpLabel(10f, 490f, RWCustom.Custom.ReplaceLineDelimeters(Translate("Control which mods are permitted on clients by editing the files below.<LINE>Instructions included within. A non-empty whitelist replaces the banned list."))),
                editSyncRequiredModsButton = new OpSimpleButton(new Vector2(10f, 450f), new Vector2(150f, 30f), Translate("Edit High-Impact Mods")),
                editBannedModsButton = new OpSimpleButton(new Vector2(185f, 450f), new Vector2(150f, 30f), Translate("Edit Banned Mods")),
                editWhitelistModsButton = new OpSimpleButton(new Vector2(360f, 450f), new Vector2(150f, 30f), Translate("Edit Whitelist")),


                new OpLabel(10, 370, Translate("Introroll")),
                introroll = new OpComboBox2(PickedIntroRoll, new Vector2(10, 340f), 160f, OpResourceSelector.GetEnumNames(null, typeof(IntroRoll)).Select(li => { li.displayName = Translate(li.displayName); return li; }).ToList()) { colorEdge = Menu.MenuColorEffect.rgbWhite },
                downpourWarning = new OpLabel(introroll.pos.x + 170, 340, Translate("Downpour DLC is not activated, vanilla intro will be used instead")),
                watcherWarning = new OpLabel(introroll.pos.x + 170, 340, Translate("Watcher DLC is not activated, vanilla intro will be used instead")),

                new OpLabel(10, 250, Translate("Lobby Music")),
                music = new OpComboBox2(LobbyMusic, new Vector2(10, 220f), 160f, SongsItemList()) { colorEdge = Menu.MenuColorEffect.rgbWhite },

                new OpLabel(10f, 190f, Translate("Cosmetic")),
                new OpLabel(210f, 190f, Translate("Cosmetic Skin")),
                currentlyActiveCosmeticbox = new OpComboBox2(currentlyActiveCosmetic, new Vector2(10f, 160f), 160f, CosmeticItemList()) { colorEdge = Menu.MenuColorEffect.rgbWhite },
                currentlyActiveCosmeticSkinbox = new OpComboBox2(currentlyActiveCosmeticSkin, new Vector2(210f, 160f), 160f, CosmeticSkinItemList()) { colorEdge = Menu.MenuColorEffect.rgbWhite },
                
                new OpLabel(410f, 250f, Translate("Cosmetic Color")),
                cosmeticColorPreview = new OpRect(new Vector2(570f, 90f), new Vector2(24f, 24f), 1f),
                cosmeticColorFadePreview = new OpRect(new Vector2(570f, 120f), new Vector2(24f, 24f), 0f),
                cosmeticColor = new OpColorPicker(currentlyActiveCustomCosmeticColor, new Vector2(410f, 90f)),

                new OpLabel(10f, 50f, Translate("Log Level")),
                new OpComboBox2(
                CurrentLogLevel,
                new Vector2(10f, 20f),
                160f,
                OpResourceSelector.GetEnumNames(null, typeof(RainMeadow.LogLevel)).Select(li => { li.displayName = Translate(li.displayName); return li; }).ToList()
                )
                {
                    colorEdge = Menu.MenuColorEffect.rgbWhite
                },

                new OpLabel(210f, 50f, Translate($"Lobby Joining Timeout (seconds)")),
                new OpTextBox(JoiningTimeout, new Vector2(210, 20f), 160f)
                {
                    accept = OpTextBox.Accept.Int
                },

                new OpLabel(410, 50, Translate("Lobby Joining Extra Info")),
                new OpCheckBox(JoiningExtraInfo, new Vector2(410, 20)),
            };
            if (!MatchmakingManager.instances.Values.OfType<MatchmakingManager>().Any(x => x.IsDev(OnlineManager.mePlayer.id)))
            {
                GeneralUIArrPlayerOptions.Skip(GeneralUIArrPlayerOptions.IndexOf(devOptions)).Take(3).Do(e => e.Hidden = true);
            }
            introroll.OnValueChanged += (UIconfig config, string value, string oldValue) =>
            {
                if (value == "Downpour" && !ModManager.MSC)
                {
                    downpourWarning.Show();
                }
                else downpourWarning.Hide();
                if (value == "Watcher" && !ModManager.Watcher)
                {
                    watcherWarning.Show();
                }

                else watcherWarning.Hide();
            };
            currentlyActiveCosmeticbox.OnChanged += () =>
            {
                bool noCosmetics = currentlyActiveCosmeticbox.value == "none";
                currentlyActiveCosmeticSkinbox.bumpBehav.greyedOut = noCosmetics;
                cosmeticColor.bumpBehav.greyedOut = noCosmetics;
                cosmeticColorPreview.fillAlpha = noCosmetics ? 0 : 1;
                cosmeticColorFadePreview.fillAlpha = noCosmetics ? 0 : 1;
            };
            currentlyActiveCosmeticSkinbox.OnChanged += () =>
            {
                if (currentlyActiveCosmeticbox.value != "none"
                    && CosmeticManager.ParseCosmeticSkin(currentlyActiveCosmeticSkinbox.value.ToString()) 
                        is CosmeticManager.ICosmeticSkin skin)
                {
                    cosmeticColorPreview.fillAlpha = skin.UsesCustomColor ? 1 : 0;
                    cosmeticColorPreview.rect.container.alpha = skin.UsesCustomColor ? 1 : 0.25f;
                    cosmeticColorFadePreview.fillAlpha = skin.UsesCustomFadeColor ? 1 : 0;
                    cosmeticColorFadePreview.rect.container.alpha = skin.UsesCustomFadeColor ? 1 : 0.25f;
                }
                else
                {
                    cosmeticColorPreview.fillAlpha = 0;
                    cosmeticColorPreview.rect.container.alpha = 0f;
                    cosmeticColorFadePreview.fillAlpha = 0;
                    cosmeticColorFadePreview.rect.container.alpha = 0f;
                }
            };
            cosmeticColor.OnChange += () =>
            {
                if (currentlyActiveCosmeticbox.value != "none"
                    && CosmeticManager.ParseCosmeticSkin(currentlyActiveCosmeticSkinbox.value.ToString()) 
                        is CosmeticManager.ICosmeticSkin skin)
                {
                    if (skin.UsesCustomColor)
                    {
                        cosmeticColorPreview.colorFill = currentlyActiveCustomCosmeticColor.Value;
                        cosmeticColorPreview.fillAlpha = 1;
                        cosmeticColorPreview.rect.container.alpha = 1f;
                    }
                    else
                    {
                        cosmeticColorPreview.fillAlpha = 0;
                        cosmeticColorPreview.rect.container.alpha = 0.25f;
                    }
        
                    if (skin.UsesCustomFadeColor && skin is CosmeticManager.GradientColor gradient)
                    {
                        cosmeticColorFadePreview.colorFill = gradient.GetFadeColor(currentlyActiveCustomCosmeticColor.Value);
                        cosmeticColorFadePreview.fillAlpha = 1;
                        cosmeticColorFadePreview.rect.container.alpha = 1f;
                    }
                    else
                    {
                        cosmeticColorFadePreview.fillAlpha = 0;
                        cosmeticColorFadePreview.rect.container.alpha = 0.25f;
                    }
                }
                else
                {
                    cosmeticColorPreview.fillAlpha = 0;
                    cosmeticColorPreview.rect.container.alpha = 0f;
                    cosmeticColorFadePreview.fillAlpha = 0;
                    cosmeticColorFadePreview.rect.container.alpha = 0f;
                }
            };

            downpourWarning.Hidden = true;
            watcherWarning.Hidden = true;
            if (!ModManager.MSC && introroll.value == "Downpour")
            {
                downpourWarning.Hidden = false;
            }
            else if (!ModManager.Watcher && introroll.value == "Watcher")
            {
                watcherWarning.Hidden = false;
            }
            editSyncRequiredModsButton.OnClick += _ =>
            {
                try
                {
                    RainMeadowModManager.GetRequiredMods();
                    System.Diagnostics.Process.Start(AssetManager.ResolveFilePath(RainMeadowModManager.SyncRequiredModsFileName));
                }
                catch (Exception e)
                {
                    RainMeadow.Error(e);
                }
            };
            editBannedModsButton.OnClick += _ =>
            {
                try
                {
                    RainMeadowModManager.GetBannedMods();
                    System.Diagnostics.Process.Start(AssetManager.ResolveFilePath(RainMeadowModManager.BannedOnlineModsFileName));
                }
                catch (Exception e)
                {
                    RainMeadow.Error(e);
                }
            };
            editWhitelistModsButton.OnClick += _ =>
            {
                try
                {
                    RainMeadowModManager.GetWhitelistedMods();
                    System.Diagnostics.Process.Start(AssetManager.ResolveFilePath(RainMeadowModManager.WhitelistedModsFileName));
                }
                catch (Exception e)
                {
                    RainMeadow.Error(e);
                }
            };
            opTab.AddItems(GeneralUIArrPlayerOptions);


            // Story Tab
            OnlineStorySettings =
            [   new OpLabel(10f, 550f, Translate("Story"), bigText: true),

                new OpLabel(10f, 500, Translate("Ready to shelter/gate"), bigText: false),

                new OpCheckBox(ReadyToContinueToggle, new Vector2(10f, 470)),
                new OpLabel(40f, 470, RWCustom.Custom.ReplaceLineDelimeters(Translate("If selected, usernames and icons will allways appear onscreen for slugcats in a gate or shelter.")))
                {
                    verticalAlignment = OpLabel.LabelVAlignment.Center
                },

                new OpLabel(10f, 400, Translate("[Experimental Features]"), bigText: true),
                new OpLabel(10f, 380, Translate("WARNING: Experimental features may cause data corruption, back up your saves"), bigText: false),

                new OpLabel(10f, 350, Translate("Custom Story Slugcat:"), bigText: false),

                new OpCheckBox(SlugcatCustomToggle, new Vector2(160f, 350)),

                new OpLabel(40f, 320, RWCustom.Custom.ReplaceLineDelimeters(Translate("If selected, hosts can choose slugcat campaigns that are unstable.")))
                {
                    verticalAlignment = OpLabel.LabelVAlignment.Center
                },

                new OpCheckBox(StoryItemSteal, new Vector2(10, 260)),

                new OpLabel(40f, 260, RWCustom.Custom.ReplaceLineDelimeters(Translate("Steal items from other players in Story mode")))
                {
                    verticalAlignment = OpLabel.LabelVAlignment.Center
                },

                new OpLabel(new Vector2(40, 170), new(25, 25), Custom.ReplaceLineDelimeters(Translate("Gain achievements online")), FLabelAlignment.Left),
                new OpCheckBox(EnableAchievementsOnline, new Vector2(10, 170)),
            ];
            storyTab.AddItems(OnlineStorySettings);


            // Arena Tab
            OpLabel arenaSpoilerLabel, slugpupHellBackgroundLabel;
            OpHoldButton arenaSpoilerButton;
            OpCheckBox slugpupHellBackgroundCheckbox;

            OnlineArenaSettings =
            [
                new OpLabel(10f, 550f, Translate("Arena"), bigText: true),
                new OpLabel(10f, 520, Custom.ReplaceLineDelimeters(Translate("Match settings have been relocated to the arena lobby menu.<LINE>The remaining options just enable easter eggs."))),
                arenaSpoilerLabel = new OpLabel(10f, 480, Translate("The following option may contain spoilers for Saint's campaign."), bigText: false)
                {
                    color = new Color(0.85f, 0.35f, 0.4f)
                },
                arenaSpoilerButton = new OpHoldButton(new Vector2(10f, 445f), new Vector2(110, 30), Translate("OKIE DOKIE"))
                {
                    colorEdge = new Color(0.85f, 0.35f, 0.4f),
                },
                slugpupHellBackgroundLabel = new OpLabel(10f, 480, Translate("Slugpup: Rubicon background in select menu"), bigText: false),
                slugpupHellBackgroundCheckbox = new OpCheckBox(SlugpupHellBackground, new Vector2(10f, 455)),

                new OpLabel(10f, 400, Translate("Flair")),

                arenaFlair = new OpComboBox2(
                    ArenaFlairActive,
                    new Vector2(10f, 370),
                    160f,
                    arenaFlairList.Where(i =>
                        (i.displayName == "Default") ||
                        (i.displayName == "Greedy" && ArenaUnhandledOptimizations.Value)
                    ).ToList()
                )
                {
                    colorEdge = Menu.MenuColorEffect.rgbWhite
                },

                new OpLabel(10f, 340, Translate("Toggle Show Score")),
                new OpKeyBinder(ArenaToggleShowScoreKey, new Vector2(10f, 310f), new Vector2(150f, 30f), false),

                new OpLabel(10f, 280, Translate("Countdown Safety Time (ticks)")),
                new OpTextBox(CountdownSafetyCatchTimer, new Vector2(10f, 250), 160f)
                {
                    accept = OpTextBox.Accept.Int,
                    description = Translate("How long the countdown will wait for everyone to join. Default : 300 ticks (7.5s)")
                },

                new OpLabel(210f, 280, Translate("Arena Score Auto-Scroll")),
                new OpCheckBox(ArenaScoreAutoScroll, new Vector2(210f, 250)),
            ];
            UIelement[] arenaPotentialSpoilerSettings = [slugpupHellBackgroundLabel, slugpupHellBackgroundCheckbox];
            for (int i = 0; i < arenaPotentialSpoilerSettings.Length; i++) arenaPotentialSpoilerSettings[i].Hide();
            arenaTab.AddItems(OnlineArenaSettings);

            arenaSpoilerButton.OnPressDone += btn =>
            {
                OpTab.DestroyItems([arenaSpoilerButton, arenaSpoilerLabel]);
                for (int i = 0; i < arenaPotentialSpoilerSettings.Length; i++) arenaPotentialSpoilerSettings[i].Show();
            };
            arenaFlair.OnValueChanged += (UIconfig config, string value, string oldValue) =>
            {
                if (!int.TryParse(value, out int result))
                {
                    RainMeadow.Error("Error converting ArenaFlair to integer");
                    return;
                }
                ArenaFlairActive.Value = result;
                RainMeadow.Info($"Converted ArenaFlair to integer: {result}");
            };


            // LAN Tab
            OnlineLANSettings = new UIelement[7]
            {
                new OpLabel(10f, 550f, Translate("LAN"), bigText: true),
                new OpLabel(10f, 505, Translate("Username"), bigText: false),
                new OpTextBox(LanUserName, new Vector2(10f, 480), 160f)
                {
                    accept = OpTextBox.Accept.StringASCII
                },
                new OpLabel(10f, 455, Translate("UDP timeout (ms)"), bigText: false),
                new OpTextBox(UdpTimeout, new Vector2(10f, 420), 160f)
                {
                    accept = OpTextBox.Accept.Int
                },
                new OpLabel(10f, 395, Translate("UDP heartbeat (ms)"), bigText: false),
                new OpTextBox(UdpHeartbeat, new Vector2(10f, 370), 160f)
                {
                    accept = OpTextBox.Accept.Int
                }

            };
            lanTab.AddItems(OnlineLANSettings);

            // Chat Tab
            OpCheckBox useCustomChatColor;
            OpTextBox chatColor;
            OpRect chatColorPreview;

            OpTextBox chatBgOpacity;
            OpTextBox chatInactivityOpacity;
            OpTextBox chatInactivityTimer;

            OnlineChatSettings = [
                new OpLabel(10f, 550f, Translate("Chat"), bigText: true),

                new OpLabel(10f, 520f, Translate("Custom Chat Username Color")),
                useCustomChatColor = new OpCheckBox(UseCustomChatUsernameColor, new Vector2(10, 490)),
                chatColor = new OpTextBox(CurrentlyActiveChatUsernameColor, new Vector2(50, 490), 130f)
                {
                    greyedOut = !UseCustomChatUsernameColor.Value,
                    accept = OpTextBox.Accept.StringASCII
                },
                chatColorPreview = new OpRect(new Vector2(184, 490), new Vector2(24f, 24f), 1f),

                new OpLabel(10, 460, Translate("Streamer Mode")),
                new OpComboBox2(StreamerMode, new Vector2(10f, 430), 160f, OpResourceSelector.GetEnumNames(null, typeof(StreamMode)).Select(li => { li.displayName = Translate(li.displayName); return li; }).ToList()) { colorEdge = Menu.MenuColorEffect.rgbWhite },

                new OpLabel(210, 460, Translate("Chat Log Toggle")),
                new OpKeyBinder(ChatLogKey, new Vector2(210, 430), new Vector2(150f, 30f)),

                new OpLabel(410, 460, Translate("Chat Talk Button")),
                new OpKeyBinder(ChatButtonKey, new Vector2(410, 430), new Vector2(150f, 30f)),


                new OpLabel(10, 400, Translate("Chat Background Opacity")),
                chatBgOpacity = new OpTextBox(ChatBgOpacity, new Vector2(10, 373f), 90),

                new OpLabel(210, 400, Translate("Chat Inactivity Opacity")),
                chatInactivityOpacity = new OpTextBox(ChatInactivityOpacity, new Vector2(210, 373f), 90),

                new OpLabel(410, 400, Translate("Chat Inactivity Timer")),
                chatInactivityTimer = new OpTextBox(ChatInactivityTimer, new Vector2(410f, 373f), 90),


                new OpLabel(10, 330, Translate("Chat Log On/Off")),
                new OpCheckBox(ChatLogOnOff, new Vector2(10, 300)),

                new OpLabel(10, 270, Translate("Show Ping")),
                new OpCheckBox(ShowPing, new Vector2(10, 240)),


                new OpLabel(210, 330, Translate("Profanity Filter")),
                new OpCheckBox(ProfanityFilter, new Vector2(210, 300)),

                new OpLabel(210, 270, Translate("Global Mute")),
                new OpCheckBox(GlobalMute, new Vector2(210, 240)),


                new OpLabel(410, 330, Translate("Sound on Mention")),
                new OpCheckBox(ChatPing, new Vector2(410, 300)),

                new OpLabel(410, 270, Translate("Sound On New Message")),
                new OpCheckBox(ChatSound, new Vector2(410, 240)),


                new OpLabel(10, 200, Translate("Story") + " " + Translate("Death Notification")),
                new OpCheckBox(EnableChatStoryDeathNotification, new Vector2(10f, 170)),

                new OpLabel(10, 140, Translate("Story") + " " + Translate("Join Notification")),
                new OpCheckBox(EnableChatStoryJoinNotification, new Vector2(10, 110)),


                new OpLabel(210, 200, Translate("Arena") + " " + Translate("Death Notification")),
                new OpCheckBox(EnableChatArenaDeathNotification, new Vector2(210f, 170)),

                new OpLabel(210, 140, Translate("Arena") + " " + Translate("Join Notification")),
                new OpCheckBox(EnableChatArenaJoinNotification, new Vector2(210, 110)),


                new OpLabel(410, 200, Translate("Arena") + " " + Translate("Round Notification")),
                new OpCheckBox(EnableChatRoundNotification, new Vector2(410, 170)),

                new OpLabel(410, 140, Translate("Arena") + " " + Translate("Session Notification")),
                new OpCheckBox(EnableChatSessionNotification, new Vector2(410, 110)),


                new OpLabel(10, 70, Translate("Enable Chat Logging Toggle")),
                new OpCheckBox(EnableChatLogErrorToggle, new Vector2(10, 40)){ description = Translate("Enable chat logging toggle (enabled by SHIFT + [CHAT KEY]) to display incoming errors in the chat.") },

                new OpLabel(210, 70, Translate("Text Downscroll")),
                new OpCheckBox(ChatTextDownscroll, new Vector2(210, 40)),

                new OpLabel(410, 70, Translate("Clear On New Session")),
                new OpComboBox2(
                    ClearChatEveryRound,
                    new Vector2(410, 40),
                    160f,
                    OpResourceSelector.GetEnumNames(null, typeof(ChatClear)).Select(li => { li.displayName = Translate(li.displayName); return li; }).ToList()
                )
                {
                    colorEdge = Menu.MenuColorEffect.rgbWhite
                },
            ];
            useCustomChatColor.OnValueUpdate += (UIconfig config, string value, string oldValue) =>
            {
                chatColor.greyedOut = !bool.Parse(value);
            };
            chatColor.OnValueChanged += (UIconfig config, string value, string oldValue) =>
            {
                if (value.Length > 6)
                {
                    chatColor.value = value.Remove(6, value.Length - 6);
                }
                else if (value.Length < 6 && value.Length > 0)
                {
                    chatColor.value = oldValue;
                }
                if (value != "" && value.Any(c => !"0123456789abcdefABCDEF".Contains(c)))
                {
                    chatColor.value = oldValue;
                }
                CurrentlyActiveChatUsernameColor.Value = chatColor.value;
                chatColorPreview.colorFill = Utils.SafeHexToColor(chatColor.value);
            };
            chatColor.OnValueUpdate += (UIconfig config, string value, string oldValue) =>
            {
                if (value.Length == 6 && !value.Any(c => !"0123456789abcdefABCDEF".Contains(c)))
                {
                    chatColorPreview.colorFill = Utils.SafeHexToColor(value);
                }
                else
                {
                    chatColorPreview.colorFill = Utils.SafeHexToColor(CurrentlyActiveChatUsernameColor.Value);
                }
            };
            chatTab.AddItems(OnlineChatSettings);
        }

        catch (Exception ex)
        {
            RainMeadow.Error("Error opening RainMeadow Options Menu" + ex);
        }
    }

    public override void Update()
    {
    }

    private const string DefaultLobbyMusic = "Fretting"; // Happy Two Year, Meadow
    public bool GetLobbyMusic(out string result)
    {
        if (LobbyMusic.Value == "default")
        {
            result = DefaultLobbyMusic;
            return true;
        }
        if (LobbyMusic.Value == "none")
        {
            result = null;
            return false;
        }
        if (GetSongNames().Contains(LobbyMusic.Value))
        {
            result = LobbyMusic.Value;
            return true;
        }
        result = null;
        return false;
    }

    private static List<ListItem> SongsItemList()
    {
        int i = -1;
        return
        [
            new ListItem
            {
                displayName = Translate("Default"),
                name = "default",
                value = i++
            },
            new ListItem
            {
                displayName = Translate("None"),
                name = "none",
                value = i++
            },
            .. GetSongNames().Select(songName => new ListItem
            {
                displayName = songName,
                name = songName,
                value = i++
            }),
        ];
    }

    private List<ListItem> CosmeticItemList()
    {
        var items = new List<ListItem>
        {
            new ListItem
            {
                displayName = Translate("None"),
                name = "none",
                value = 0
            }
        };

        if (OnlineManager.mePlayer != null)
        {
            foreach (var cosmetic in CosmeticManager.AvailableCosmetics(OnlineManager.mePlayer.id))
            {
                items.Add(new ListItem
                {
                    displayName = Translate(cosmetic),
                    name = cosmetic,
                    value = items.Count
                });
            }
        }

        return items;
    }

    private List<ListItem> CosmeticSkinItemList()
    {
        var items = new List<ListItem>();

        if (OnlineManager.mePlayer != null)
        {
            foreach (var skin in CosmeticManager.AvailableCosmeticSkins(OnlineManager.mePlayer.id))
            {
                items.Add(new ListItem
                {
                    displayName = Translate(skin),
                    name = skin,
                    value = items.Count
                });
            }
        }

        if (!items.Any())
        {
            items.Add(new ListItem
            {
                displayName = Translate("solid"),
                name = "solid",
                value = 0
            });
        }

        return items;
    }

    private static List<string> GetSongNames()
    {
        string[] rawDirData = AssetManager.ListDirectory("Music/Songs");
        List<string> allOggFiles = new List<string>();

        for (int j = 0; j < rawDirData.Length; j++)
        {
            string fileName = rawDirData[j];

            if (fileName.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
            {
                string[] nameParts = fileName.Split(Path.DirectorySeparatorChar);
                string cleanFileNameWithExtension = nameParts[nameParts.Length - 1];

                int extensionIndex = cleanFileNameWithExtension.LastIndexOf('.');

                string cleanFileName = cleanFileNameWithExtension.Substring(0, extensionIndex);
                allOggFiles.Add(cleanFileName);
            }
        }
        return allOggFiles;
    }
}
