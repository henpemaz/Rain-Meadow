# Challenges
You can add support to your challenges using `ChallengeStates` and `RPCs`
## ChallengeState

You will need to inherit from `ChallengeState` to implement a state for your custom challenge, like:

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

> [!NOTE]
> completed and hidden are already synced by ChallengeState

then you hook `GetChallengeState` and add your challenge there on top:
```cs
// The hook:
new Hook(
    typeof(ExpeditionLobbyData.ExpeditionState).GetMethod("GetChallengeState"),GetChallengeState_Hook
    );

// The method:
public ChallengeState GetChallengeState_Hook(
    Func<ExpeditionLobbyData.ExpeditionState, Challenge, ChallengeState> orig,
    ExpeditionLobbyData.ExpeditionState self,
    Challenge challenge
    )
{
    if (challenge is MyCoolChallenge) return new MyCoolChallengeState(challenge);
    // any other custom challenge state
    return orig(self, challenge);
}
```

If there's no state for a challenge, RainMeadow will try to sync it via the challenge string

## Challenges RPC
If a non host player makes an update to a challenge, it needs to be reported to host. In most cases you can just use an RPC. If it's the lobby owner run the logic, otherwise send an rpc to the owner

```cs
public void MyCoolChallengeUpdate()
{   
    if(RainMeadow.RainMeadow.isExpeditionMode(out _)) // only run this if rain meadow is being used and it's expedition
    {
        if(OnlineManager.lobby.isOwner) // normal logic will only run for the lobby owner
        {
            if(challengeConditions)
            {
                score++;
                UpdateDescription();
            }
            if(score >= target)
            {
                score = target;
                CompleteChallenge();
            }
        }
        else // players will only report to the owner that they met the challenge's condition
        {
            if(challengeConditions)
            {
                // you can use GetExpeditionChallengeID to get the challenge's own index
                RainMeadow.RainMeadow.GetExpeditionChallengeID(this, out int id);
                OnlineManager.lobby.owner.InvokeRPC(MyCoolChallengeRPC, id);
            }
        }
    }
}
```
> [!CAUTION]
> `GetExpeditionChallengeID` will only return the correct index if called in `Update()` or `RespondToCreatureKill()`

```cs
[RPCMethod]
public static void MyCoolChallengeRPC(int index)
{
    if (!(RWCustom.Custom.rainWorld.processManager.currentMainLoop is RainWorldGame)) return;

    MyCoolChallenge challenge = (MyCoolChallenge)ExpeditionData.challengeList[index];
    if (challenge.completed || challenge.game == null) return;

    challenge.score++;
    challenge.UpdateDescription();
    if (challenge.score >= challenge.target)
    {
        challenge.score = challenge.target;
        challenge.CompleteChallenge();
    }
}

```
> [!NOTE]
> Always pass the challenge index. With that, you can retrieve it from `ExpeditionData.challengeList` on the host




