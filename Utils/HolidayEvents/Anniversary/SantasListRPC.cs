using System;
using Expedition;

namespace RainMeadow;

public static class SantasListRPC
{
    static SantasListChallenge? HostChallenge()
    {
        if (!(RWCustom.Custom.rainWorld.processManager.currentMainLoop is RainWorldGame)) return null;
        if (OnlineManager.lobby == null || !OnlineManager.lobby.isOwner) return null;
        var santa = SantasListChallenge.Active();
        if (santa == null || santa.completed) return null;
        return santa;
    }

    public static void Report(Action<SantasListChallenge> hostAction, Delegate rpc, params object[] args)
    {
        if (OnlineManager.lobby == null) return;
        if (OnlineManager.lobby.isOwner)
        {
            var santa = HostChallenge();
            if (santa == null) return;
            hostAction(santa);
            santa.UpdateDescription();
        }
        else
        {
            OnlineManager.lobby.owner.InvokeRPC(rpc, args);
        }
    }

    public static void PearlPaid(SantasListChallenge santa)
    {
        if (santa.paid) return;
        santa.pearlsPaid++;
        if (santa.pearlsPaid >= SantasListChallenge.PearlsOwed()) santa.paid = true;
    }

    public static void SpiritMet(SantasListChallenge santa, string ghostId)
    {
        if (!santa.paid || string.IsNullOrEmpty(ghostId) || santa.spirits.Contains(ghostId)) return;
        santa.spirits.Add(ghostId);
    }

    public static void SleighDone(SantasListChallenge santa)
    {
        if (!santa.paid) return;
        santa.sleighDone = true;
    }

    public static void Naughty(SantasListChallenge santa, string playerId)
    {
        if (string.IsNullOrEmpty(playerId) || santa.naughty.Contains(playerId)) return;
        santa.naughty.Add(playerId);
    }

    public static void Verdict(SantasListChallenge santa)
    {
        if (!santa.AllObjectivesDone || santa.completed) return;
        santa.CompleteChallenge();
    }

    [RPCMethod]
    public static void santaPearlPaid()
    {
        if (HostChallenge() is SantasListChallenge santa) { PearlPaid(santa); santa.UpdateDescription(); }
    }

    [RPCMethod]
    public static void santaSpiritMet(string ghostId)
    {
        if (HostChallenge() is SantasListChallenge santa) { SpiritMet(santa, ghostId); santa.UpdateDescription(); }
    }

    [RPCMethod]
    public static void santaSleighDone()
    {
        if (HostChallenge() is SantasListChallenge santa) { SleighDone(santa); santa.UpdateDescription(); }
    }

    [RPCMethod]
    public static void santaNaughty(string playerId)
    {
        if (HostChallenge() is SantasListChallenge santa) { Naughty(santa, playerId); santa.UpdateDescription(); }
    }

    [RPCMethod]
    public static void santaVerdict()
    {
        if (HostChallenge() is SantasListChallenge santa) Verdict(santa);
    }
}
