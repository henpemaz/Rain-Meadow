using System;
using Expedition;

namespace RainMeadow;

public class SantasListChallengeState : ChallengeState
{
    [OnlineField]
    int pearlsPaid;
    [OnlineField]
    bool paid;
    [OnlineField(nullable = true)]
    string? spirits;
    [OnlineField]
    bool sleighDone;
    [OnlineField(nullable = true)]
    string? naughty;

    public override Type ChallengeType => typeof(SantasListChallenge);

    public SantasListChallengeState() { }
    public SantasListChallengeState(Challenge challenge) : base(challenge)
    {
        var santa = (SantasListChallenge)challenge;
        pearlsPaid = santa.pearlsPaid;
        paid = santa.paid;
        spirits = string.Join(SantasListChallenge.ListSeparator.ToString(), santa.spirits);
        sleighDone = santa.sleighDone;
        naughty = string.Join(SantasListChallenge.ListSeparator.ToString(), santa.naughty);
    }

    public override void ReadTo(ref Challenge challenge)
    {
        base.ReadTo(ref challenge);
        var santa = (SantasListChallenge)challenge;
        santa.pearlsPaid = pearlsPaid;
        santa.paid = paid;
        santa.spirits = SantasListChallenge.SplitList(spirits);
        santa.sleighDone = sleighDone;
        santa.naughty = SantasListChallenge.SplitList(naughty);
        santa.UpdateDescription();
    }

    public override string ToString()
    {
        return $"{{{base.ToString()} - pearls: {pearlsPaid}, paid: {paid}, spirits: {spirits}, sleigh: {sleighDone}, naughty: {naughty}}}";
    }
}
