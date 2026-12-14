using System;

namespace RainMeadow;

public static class SantasListRPC
{
    static bool HostInGame()
    {
        return OnlineManager.lobby != null
            && OnlineManager.lobby.isOwner
            && RainMeadow.isExpeditionMode(out _)
            && RWCustom.Custom.rainWorld.processManager.currentMainLoop is RainWorldGame
            && RWCustom.Custom.rainWorld.processManager.upcomingProcess is null;
    }

    public static void Report(Action hostAction, Delegate rpc, params object[] args)
    {
        if (OnlineManager.lobby == null) return;
        if (OnlineManager.lobby.isOwner)
        {
            if (HostInGame()) hostAction();
        }
        else
        {
            OnlineManager.lobby.owner.InvokeRPC(rpc, args);
        }
    }

    // the pearl of fine price
    public static void PearlPaid()
    {
        var pay = SantaChallenge.Find<SantaPayChallenge>();
        if (pay == null || pay.completed) return;
        pay.pearlsPaid++;
        pay.UpdateDescription();
        if (pay.pearlsPaid >= SantaChallenge.PearlsOwed()) pay.CompleteChallenge();
    }

    public static void SpiritMet(string ghostId)
    {
        var spirits = SantaChallenge.Find<SantaSpiritsChallenge>();
        if (spirits == null || spirits.completed || !SantaChallenge.ChristmasStarted) return;
        if (string.IsNullOrEmpty(ghostId) || spirits.spirits.Contains(ghostId)) return;
        spirits.spirits.Add(ghostId);
        spirits.UpdateDescription();
        if (spirits.spirits.Count >= SantaChallenge.SpiritsNeeded) spirits.CompleteChallenge();
    }

    public static void SleighDone()
    {
        var sleigh = SantaChallenge.Find<SantaSleighChallenge>();
        if (sleigh == null || sleigh.completed || !SantaChallenge.ChristmasStarted) return;
        sleigh.CompleteChallenge();
    }

    public static void Naughty(string playerId)
    {
        var naughtyNice = SantaChallenge.Find<SantaNaughtyNiceChallenge>();
        if (naughtyNice == null || naughtyNice.completed) return;
        if (string.IsNullOrEmpty(playerId) || naughtyNice.naughty.Contains(playerId)) return;
        naughtyNice.naughty.Add(playerId);
    }

    public static void Verdict()
    {
        if (!SantaChallenge.StepsBeforeMoonDone) return;
        var naughtyNice = SantaChallenge.Find<SantaNaughtyNiceChallenge>();
        var verdict = SantaChallenge.Find<SantaVerdictChallenge>();
        if (naughtyNice != null && !naughtyNice.completed) naughtyNice.CompleteChallenge();
        if (verdict != null && !verdict.completed) verdict.CompleteChallenge();
    }

    [RPCMethod]
    public static void santaPearlPaid()
    {
        if (HostInGame()) PearlPaid();
    }

    [RPCMethod]
    public static void santaSpiritMet(string ghostId)
    {
        if (HostInGame()) SpiritMet(ghostId);
    }

    [RPCMethod]
    public static void santaSleighDone()
    {
        if (HostInGame()) SleighDone();
    }

    [RPCMethod]
    public static void santaNaughty(string playerId)
    {
        if (HostInGame()) Naughty(playerId);
    }

    [RPCMethod]
    public static void santaVerdict()
    {
        if (HostInGame()) Verdict();
    }
}
