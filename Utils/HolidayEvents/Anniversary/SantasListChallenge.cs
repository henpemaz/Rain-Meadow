using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Expedition;

namespace RainMeadow;

public partial class SantasListChallenge : Challenge
{
    public const int SpiritsNeeded = 3;
    public const int SleighTicksNeeded = 400;
    public const char ListSeparator = '|';

    public int pearlsPaid;
    public bool paid;
    public List<string> spirits = new();
    public bool sleighDone;
    public List<string> naughty = new();

    int lastOwed = -1;

    public bool AllObjectivesDone => paid && spirits.Count >= SpiritsNeeded && sleighDone;

    public static bool EventMode()
    {
        return OnlineManager.lobby != null
            && RainMeadow.isExpeditionMode(out _)
            && SpecialEvents.EventActiveInLobby<SpecialEvents.Anniversary>();
    }

    public static SantasListChallenge? Active()
    {
        if (OnlineManager.lobby == null || !RainMeadow.isExpeditionMode(out _)) return null;
        return ExpeditionData.challengeList.OfType<SantasListChallenge>().FirstOrDefault();
    }

    public static string SantaId(OnlinePlayer player)
    {
        return player.GetUniqueID();
    }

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

    public bool IsNaughty(OnlinePlayer player) => naughty.Contains(SantaId(player));

    public override Challenge Generate()
    {
        var challenge = new SantasListChallenge();
        challenge.UpdateDescription();
        return challenge;
    }

    public override string ChallengeName()
    {
        return ChallengeTools.IGT.Translate("Santa's List");
    }

    public override void UpdateDescription()
    {
        if (!paid)
        {
            description = ChallengeTools.IGT.Translate("Santa's List: pay Pebbles <paid>/<owed> pearls")
                .Replace("<paid>", pearlsPaid.ToString(CultureInfo.InvariantCulture))
                .Replace("<owed>", PearlsOwed().ToString(CultureInfo.InvariantCulture));
        }
        else if (!AllObjectivesDone)
        {
            description = ChallengeTools.IGT.Translate("Santa's List: spirits <spirits>/<needed>, sleigh ride <sleigh>")
                .Replace("<spirits>", Math.Min(spirits.Count, SpiritsNeeded).ToString(CultureInfo.InvariantCulture))
                .Replace("<needed>", SpiritsNeeded.ToString(CultureInfo.InvariantCulture))
                .Replace("<sleigh>", sleighDone ? ChallengeTools.IGT.Translate("done") : ChallengeTools.IGT.Translate("not yet"));
        }
        else
        {
            description = ChallengeTools.IGT.Translate("Santa's List: visit Moon for your verdict");
        }
        base.UpdateDescription();
    }

    public override bool ValidForThisSlugcat(SlugcatStats.Name slugcat)
    {
        return EventMode() && slugcat == SlugcatStats.Name.White;
    }

    public override bool Duplicable(Challenge challenge) => false;

    public override bool CanBeHidden() => false;

    public override bool CombatRequired() => false;

    public override bool RespondToCreatureKill() => true;

    public override int Points() => 250;

    public override void CompleteChallenge()
    {
        if (!AllObjectivesDone)
        {
            RainMeadow.Debug("Santa's List: refusing completion, objectives unfinished");
            return;
        }
        base.CompleteChallenge();
    }

    public override void Update()
    {
        base.Update();
        if (game == null || OnlineManager.lobby == null || !RainMeadow.isExpeditionMode(out _)) return;

        NewCycleCheck();
        if (completed)
        {
            ApplyVerdictOnce();
            return;
        }
        ResetVerdict();

        if (!paid)
        {
            int owed = PearlsOwed();
            if (OnlineManager.lobby.isOwner && pearlsPaid >= owed)
            {
                paid = true;
                UpdateDescription();
            }
            else if (owed != lastOwed)
            {
                lastOwed = owed;
                UpdateDescription();
            }
        }

        Detect();
    }

    partial void Detect();
    partial void NewCycleCheck();
    partial void ApplyVerdictOnce();
    partial void ResetVerdict();

    public override string ToString()
    {
        return string.Concat(
            "SantasListChallenge", "~",
            pearlsPaid.ToString(CultureInfo.InvariantCulture), "><",
            paid ? "1" : "0", "><",
            string.Join(ListSeparator.ToString(), spirits), "><",
            sleighDone ? "1" : "0", "><",
            string.Join(ListSeparator.ToString(), naughty), "><",
            completed ? "1" : "0", "><",
            hidden ? "1" : "0", "><",
            revealed ? "1" : "0");
    }

    public override void FromString(string args)
    {
        try
        {
            string[] parts = Regex.Split(args, "><");
            pearlsPaid = int.Parse(parts[0], NumberStyles.Any, CultureInfo.InvariantCulture);
            paid = parts[1] == "1";
            spirits = SplitList(parts[2]);
            sleighDone = parts[3] == "1";
            naughty = SplitList(parts[4]);
            completed = parts[5] == "1";
            hidden = parts[6] == "1";
            revealed = parts[7] == "1";
            UpdateDescription();
        }
        catch (Exception e)
        {
            ExpLog.Log("ERROR: SantasListChallenge FromString() encountered an error: " + e.Message);
        }
    }

    public static List<string> SplitList(string? value)
    {
        if (string.IsNullOrEmpty(value)) return new List<string>();
        return value!.Split(ListSeparator).Where(s => s.Length > 0).ToList();
    }
}
