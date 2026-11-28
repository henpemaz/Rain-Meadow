# Menu

The Expedition menu is preserved, so anything you put or change in ExpeditionMenu will be applied to RainMeadow OnlineExpeditionMenu too

# Challenges

## ChallengeState

you will need to inherit `ChallengeState` to implement a state for you custom challenge, like:

```cs
public class MyCoolChallengeState : ChallengeState
{
    [OnlineField]
    int score;
    [OnlineField]
    int target;

    public override Type ChallengeType => typeof(MyCoolChallenge);

    public MyCoolChallengeState() { }
    public MyCoolChallengeState(Challenge challenge) : base(challenge)
    {
        MyCoolChallenge mcc = (MyCoolChallenge)challenge;
        score = mcc.amount;        
        target = mcc.target;
    }

    public override void ReadTo(ref Challenge challenge)
    {
        base.ReadTo(ref challenge);
        MyCoolChallenge mcc = (MyCoolChallenge)challenge;
        mcc.amount = amount;
        mcc.current = taget;
    }    
}
```

then you hook `GetChallengeState` and add your challenge there on top:
```cs
new Hook(typeof(ExpeditionLobbyData.ExpeditionState).GetMethod(nameof(ExpeditionLobbyData.ExpeditionState.GetChallengeState)), GetChallengeState_Hook);
        
public ChallengeState GetChallengeState_Hook(
    Func<ExpeditionLobbyData.ExpeditionState, Challenge, ChallengeState> orig,
    ExpeditionLobbyData.ExpeditionState self,
    Challenge challenge
    )
{
    if (challenge is MyCoolChallenge) return new MyCoolChallengeState(challenge);
    return orig(self, challenge);
}
```

If there's no challenge state for an challenge, RainMeadow will try to sync it via challenge string

## Challenge rpc
any change to the challenge made by other players need to be informed to host (meadow already deal with complete)
on the most cases you can just use an rpc.

suposse we have a challenge that you need to do 10 backflips to pebbles with a pup on back:

```cs

// backFlip challenge example

public override void Update()
{
    base.Update();

    if(completed) return;

    if(OnlineManager.Lobby.isOwner)
    {
        if(isOnPebblesChamber && IsBackFlipping && hasPupOnBack)
        {
            current++;
            challenge.UpdateDescription();
        }
        if(current >= target)
        {
            CompleteChallenge();
        }
    }
    else
    {
        if(isOnPebblesChamber && IsBackFlipping && hasPupOnBack)
        {
            getChallengeID(self, out var id); // you need this to get the current challenge index on challengeList
            OnlineManager.lobby.owner.InvokeRPC(MyCoolChallengeRPC, id);
        
        }
    }
}

[RPCMethod]
public static void MyCoolChallengeRPC(int index)
{
    if (!(RWCustom.Custom.rainWorld.processManager.currentMainLoop is RainWorldGame)) return;

    MyCoolChallenge challenge = (MyCoolChallenge)ExpeditionData.challengeList[index];
    if (challenge.completed || challenge.game == null) return;

    challenge.current++;
    challenge.UpdateDescription();
    if (challenge.current >= huntChallenge.amount)
    {
        challenge.CompleteChallenge();
    }
}

```

