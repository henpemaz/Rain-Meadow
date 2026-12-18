using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Expedition;

namespace RainMeadow;

// expedition is 5% logic and 95% string conversions
public abstract class SantaChallenge : Challenge
{
    public const string PebblesRoom = "SS_AI";
    public const string MoonRoom = "SL_AI";
    public const string RudolphRegion = "LF";
    public const int RudolphSeed = 25122026; // need to hardset this
    public const int SpiritsNeeded = 3;
    public const int KillsForgiven = 5;
    public const int SleighTicksNeeded = 400;
    public const int PebblesGraceTicks = 400;
    public const char ListSeparator = '|';

    public static readonly bool DebugStartNearPebbles = false;
    public const int DebugPearlsPerPlayer = 0;

    public static readonly Type[] Order =
    {
        typeof(SantaPayChallenge),
        typeof(SantaSpiritsChallenge),
        typeof(SantaSleighChallenge),
        typeof(SantaNaughtyNiceChallenge),
        typeof(SantaVerdictChallenge),
    };

    static RainWorldGame? cycleGame;
    // nobody needs to touch these 
    protected static readonly HashSet<AbstractPhysicalObject> paidPearls = new();
    protected static readonly HashSet<string> reportedSpirits = new();
    protected static readonly HashSet<AbstractCreature> reportedKills = new();
    protected static bool pebblesIntroShown;
    protected static bool debugPearlsGiven;
    protected static bool wasNearMoon;
    protected static int pebblesGraceTicks;
    protected static bool sleighReported;
    protected static bool verdictReported;
    protected static int sleighTicks;
    protected static int rudolphTimer;
    protected static bool? lastPaid;
    protected static int lastSpirits = -1;

    public static bool EventMode()
    {
        return OnlineManager.lobby != null
            && RainMeadow.isExpeditionMode(out _)
            && SpecialEvents.EventActiveInLobby<SpecialEvents.Anniversary>();
    }

    public static T? Find<T>() where T : SantaChallenge
    {
        if (OnlineManager.lobby == null || !RainMeadow.isExpeditionMode(out _)) return null;
        return ExpeditionData.challengeList.OfType<T>().FirstOrDefault();
    }

    public static bool InSantaRun => Find<SantaPayChallenge>() != null;

    public static bool ChristmasStarted => Find<SantaPayChallenge>()?.completed == true;

    public static bool HoldPebbles => InSantaRun && (!ChristmasStarted || pebblesGraceTicks > 0);

    public static bool StepsBeforeMoonDone =>
        ChristmasStarted
        && Find<SantaSpiritsChallenge>()?.completed == true
        && Find<SantaSleighChallenge>()?.completed == true;

    public static bool IsHost => OnlineManager.lobby?.isOwner == true;

    public static string SantaId(OnlinePlayer player) => player.GetUniqueID();

    public static int PearlsOwed()
    {
        if (OnlineManager.lobby == null) return 1;
        int players = OnlineManager.lobby.playerAvatars
            .Select(kv => kv.Key)
            .Where(p => p != null && !p.hasLeft)
            .Distinct()
            .Count();
        return Math.Max(1, players);
    }

    public static bool IsRudolph(AbstractCreature? creature)
    {
        return creature != null
            && creature.creatureTemplate.type == CreatureTemplate.Type.Deer
            && creature.ID.RandomSeed == RudolphSeed;
    }

    protected static void Chat(string text) => ChatLogManager.LogSystemMessage(text);

    protected static void Say(Room? room, params string[] lines)
    {
        var hud = room?.game?.cameras[0]?.hud;
        if (hud == null) return;
        var box = hud.dialogBox ?? hud.InitDialogBox();
        foreach (var line in lines) box.NewMessage(line, 10);
    }

    protected static SSOracleBehavior? PebblesIn(Room room) =>
        room.updateList.OfType<Oracle>().FirstOrDefault(o => o.ID == Oracle.OracleID.SS)?.oracleBehavior as SSOracleBehavior;

    protected static bool PebblesFree(SSOracleBehavior? pebbles) =>
        pebbles == null
        || (pebbles.conversation == null
            && (pebbles.currSubBehavior is SSOracleBehavior.ThrowOutBehavior || pebbles.currSubBehavior is SSOracleBehavior.NoSubBehavior));

    protected IEnumerable<Player> LocalPlayers()
    {
        foreach (var abstractPlayer in game.Players)
        {
            if (abstractPlayer?.realizedCreature is Player player && player.room != null && player.IsLocal()) yield return player;
        }
    }

    static void NewCycleCheck(RainWorldGame game)
    {
        if (cycleGame == game) return;
        cycleGame = game;
        paidPearls.Clear();
        reportedSpirits.Clear();
        reportedKills.Clear();
        pebblesIntroShown = false;
        debugPearlsGiven = false;
        wasNearMoon = false;
        pebblesGraceTicks = 0;
        sleighReported = false;
        verdictReported = false;
        sleighTicks = 0;
        rudolphTimer = 0;
        lastPaid = null;
        lastSpirits = -1;
    }

    public override Challenge Generate()
    {
        var challenge = (Challenge)Activator.CreateInstance(GetType());
        challenge.UpdateDescription();
        return challenge;
    }

    public override bool ValidForThisSlugcat(SlugcatStats.Name slugcat) => EventMode() && slugcat == SlugcatStats.Name.White;

    public override bool Duplicable(Challenge challenge) => false;

    public override bool CanBeHidden() => false;

    public override bool CombatRequired() => false;

    protected abstract bool ReadyToComplete { get; }

    public override void CompleteChallenge()
    {
        if (IsHost && !ReadyToComplete)
        {
            RainMeadow.Debug($"{GetType().Name}: refusing completion, not ready");
            return;
        }
        base.CompleteChallenge();
    }

    public override void Update()
    {
        base.Update();
        if (game == null || OnlineManager.lobby == null || !RainMeadow.isExpeditionMode(out _)) return;
        NewCycleCheck(game);
        SantaUpdate();
    }

    protected abstract void SantaUpdate();


    // expedition is cursed
    protected string Pack(params string[] fields)
    {
        var all = fields.Concat(new[] { completed ? "1" : "0", hidden ? "1" : "0", revealed ? "1" : "0" });
        return GetType().Name + "~" + string.Join("><", all);
    }

    protected string[] Unpack(string args, int fieldCount)
    {
        string[] parts = Regex.Split(args, "><");
        completed = parts[fieldCount] == "1";
        hidden = parts[fieldCount + 1] == "1";
        revealed = parts[fieldCount + 2] == "1";
        return parts;
    }

    public static string JoinList(List<string> list) => string.Join(ListSeparator.ToString(), list);

    public static List<string> SplitList(string? value)
    {
        if (string.IsNullOrEmpty(value)) return new List<string>();
        return value!.Split(ListSeparator).Where(s => s.Length > 0).ToList();
    }

    public override void FromString(string args)
    {
        try
        {
            ReadFields(args);
            UpdateDescription();
        }
        catch (Exception e)
        {
            ExpLog.Log($"ERROR: {GetType().Name} FromString() encountered an error: {e.Message}");
        }
    }

    protected abstract void ReadFields(string args);
}
