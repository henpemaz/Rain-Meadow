using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using RWCustom;
using UnityEngine;

namespace RainMeadow;

public class SantaPayChallenge : SantaChallenge
{
    public int pearlsPaid;
    int lastOwed = -1;

    public override string ChallengeName() => T("Pay Santa Pebbles");

    public override void UpdateDescription()
    {
        description = completed
            ? T("Santa Pebbles has been paid")
            : T("Pay Santa Pebbles <paid>/<owed> pearls")
                .Replace("<paid>", pearlsPaid.ToString(CultureInfo.InvariantCulture))
                .Replace("<owed>", PearlsOwed().ToString(CultureInfo.InvariantCulture));
        base.UpdateDescription();
    }

    public override int Points() => 50;

    protected override bool ReadyToComplete => pearlsPaid >= PearlsOwed();

    protected override void SantaUpdate()
    {
        if (pebblesGraceTicks > 0) pebblesGraceTicks--;
        if (lastPaid == false && completed)
        {
            pebblesGraceTicks = PebblesGraceTicks;
            Chat(SantaDialogue.ChatChristmasBegun);
            var pebblesRoom = LocalPlayers().Select(p => p.room).FirstOrDefault(r => r.abstractRoom.name == PebblesRoom);
            if (pebblesRoom != null) Say(pebblesRoom, T(SantaDialogue.PebblesChristmasBegins));
        }
        lastPaid = completed;
        if (completed) return;

        int owed = PearlsOwed();
        if (owed != lastOwed)
        {
            lastOwed = owed;
            UpdateDescription();
        }
        if (IsHost && pearlsPaid >= owed)
        {
            CompleteChallenge();
            return;
        }

        GiveDebugPearls();
        DetectPayment();
    }

    void GiveDebugPearls()
    {
        if (!DebugStartNearPebbles || debugPearlsGiven) return;
        var players = LocalPlayers().ToList();
        if (players.Count == 0) return;
        debugPearlsGiven = true;
        foreach (var player in players)
        {
            for (int i = 0; i < DebugPearlsPerPlayer; i++)
            {
                var pearl = new DataPearl.AbstractDataPearl(game.world, AbstractPhysicalObject.AbstractObjectType.DataPearl, null, player.abstractCreature.pos, game.GetNewID(), -1, -1, null, DataPearl.AbstractDataPearl.DataPearlType.Misc);
                player.room.abstractRoom.AddEntity(pearl);
                pearl.RealizeInRoom();
            }
        }
    }

    void DetectPayment()
    {
        foreach (var player in LocalPlayers().ToList())
        {
            var room = player.room;
            if (room.abstractRoom.name != PebblesRoom) continue;
            if (!PebblesFree(PebblesIn(room))) continue;

            if (!pebblesIntroShown)
            {
                pebblesIntroShown = true;
                Say(room, SantaDialogue.PebblesIntro.Select(T).ToArray());
            }

            foreach (var pearl in room.updateList.OfType<DataPearl>().ToList())
            {
                if (pearl.slatedForDeletetion || pearl.grabbedBy.Count > 0) continue;
                var type = pearl.AbstractPearl.dataPearlType;
                if (type != DataPearl.AbstractDataPearl.DataPearlType.Misc && type != DataPearl.AbstractDataPearl.DataPearlType.Misc2) continue;
                if (!pearl.IsLocal()) continue;
                if (!paidPearls.Add(pearl.abstractPhysicalObject)) continue;

                AbsorbPearl(room, pearl);
                SantasListRPC.Report(SantasListRPC.PearlPaid, SantasListRPC.santaPearlPaid);

                int shown = IsHost ? pearlsPaid : pearlsPaid + 1;
                Say(room, T(SantaDialogue.PebblesPearlPaid)
                    .Replace("<paid>", Mathf.Min(shown, PearlsOwed()).ToString())
                    .Replace("<owed>", PearlsOwed().ToString()));
            }
        }
    }

    static void AbsorbPearl(Room room, DataPearl pearl)
    {
        Vector2 pos = pearl.firstChunk.pos;
        SpecialEvents.PlayMeadowCoinSound(room);
        for (int i = 0; i < 8; i++)
        {
            room.AddObject(new MeadowTokenCoin.MeadowCoin(pos, Custom.RNV() * Random.Range(4f, 10f), Color.yellow, false));
        }
        pearl.Destroy();
        pearl.abstractPhysicalObject.Destroy();
    }

    public override string ToString() => Pack(pearlsPaid.ToString(CultureInfo.InvariantCulture));

    protected override void ReadFields(string args)
    {
        var parts = Unpack(args, 1);
        pearlsPaid = int.Parse(parts[0], NumberStyles.Any, CultureInfo.InvariantCulture);
    }
}

public class SantaSpiritsChallenge : SantaChallenge
{
    public List<string> spirits = new();

    public override string ChallengeName() => T("Spirits of Christmas");

    public override void UpdateDescription()
    {
        description = T("Meet the spirits of Christmas <n>/<needed>")
            .Replace("<n>", Mathf.Min(spirits.Count, SpiritsNeeded).ToString(CultureInfo.InvariantCulture))
            .Replace("<needed>", SpiritsNeeded.ToString(CultureInfo.InvariantCulture));
        base.UpdateDescription();
    }

    public override int Points() => 60;

    protected override bool ReadyToComplete => ChristmasStarted && spirits.Count >= SpiritsNeeded;

    protected override void SantaUpdate()
    {
        if (lastSpirits >= 0 && spirits.Count > lastSpirits && !completed)
        {
            Chat(T(SantaDialogue.ChatSpiritMet)
                .Replace("<n>", Mathf.Min(spirits.Count, SpiritsNeeded).ToString())
                .Replace("<needed>", SpiritsNeeded.ToString()));
        }
        lastSpirits = spirits.Count;
        if (completed || !ChristmasStarted) return;

        foreach (var player in LocalPlayers())
        {
            string? ghostId = player.room.world?.worldGhost?.ghostID?.value;
            if (ghostId == null || spirits.Contains(ghostId) || reportedSpirits.Contains(ghostId)) continue;
            if (!player.room.updateList.Any(u => u is Ghost ghost && ghost.onScreenCounter > 0)) continue;
            reportedSpirits.Add(ghostId);
            string id = ghostId;
            SantasListRPC.Report(() => SantasListRPC.SpiritMet(id), SantasListRPC.santaSpiritMet, id);
        }
    }

    public override string ToString() => Pack(JoinList(spirits));

    protected override void ReadFields(string args)
    {
        var parts = Unpack(args, 1);
        spirits = SplitList(parts[0]);
    }
}

public class SantaSleighChallenge : SantaChallenge
{
    static readonly ConditionalWeakTable<Deer, RedNose> noses = new();

    public override string ChallengeName() => T("Sleigh Ride");

    public override void UpdateDescription()
    {
        description = T("Ride Rudolph in Farm Arrays for 10 seconds");
        base.UpdateDescription();
    }

    public override int Points() => 50;

    protected override bool ReadyToComplete => ChristmasStarted;

    protected override void SantaUpdate()
    {
        if (!ChristmasStarted) return;
        TrySpawnRudolph();
        AttachRudolphNoses();
        if (!completed) DetectSleigh();
    }

    void TrySpawnRudolph()
    {
        if (++rudolphTimer < 80) return;
        rudolphTimer = 0;

        var world = game.world;
        if (world == null || world.name != RudolphRegion || world.offScreenDen == null) return;
        if (!WorldSession.map.TryGetValue(world, out var worldSession) || !worldSession.isOwner) return;
        if (RudolphExists(world)) return;

        var den = world.offScreenDen;
        var rudolph = new AbstractCreature(world, StaticWorld.GetCreatureTemplate(CreatureTemplate.Type.Deer), null, new WorldCoordinate(den.index, -1, -1, 0), new EntityID(-1, RudolphSeed));
        den.AddEntity(rudolph);
        RainMeadow.Debug("Santa's List: Rudolph spawned in " + RudolphRegion);
    }

    static bool RudolphExists(World world)
    {
        bool Alive(AbstractCreature creature) => IsRudolph(creature) && creature.state.alive;
        bool InRoom(AbstractRoom? room) => room != null
            && (room.creatures.Any(Alive) || room.entitiesInDens.OfType<AbstractCreature>().Any(Alive));

        if (InRoom(world.offScreenDen)) return true;
        return world.abstractRooms.Any(InRoom);
    }

    void AttachRudolphNoses()
    {
        var room = game.cameras[0]?.room;
        if (room == null) return;
        foreach (var deer in room.updateList.OfType<Deer>())
        {
            if (!IsRudolph(deer.abstractCreature)) continue;
            if (noses.TryGetValue(deer, out var nose) && !nose.slatedForDeletetion && nose.room == room) continue;
            noses.Remove(deer);
            nose = RedNose.ForDeer(deer);
            noses.Add(deer, nose);
            room.AddObject(nose);
        }
    }

    void DetectSleigh()
    {
        if (sleighReported) return;
        bool riding = false;
        foreach (var player in LocalPlayers())
        {
            foreach (var deer in player.room.updateList.OfType<Deer>())
            {
                if (IsRudolph(deer.abstractCreature) && deer.playersInAntlers.Any(pia => pia.player == player)) riding = true;
            }
        }
        sleighTicks = riding ? sleighTicks + 1 : 0;
        if (sleighTicks < SleighTicksNeeded) return;
        sleighReported = true;
        SantasListRPC.Report(SantasListRPC.SleighDone, SantasListRPC.santaSleighDone);
    }

    public override string ToString() => Pack();

    protected override void ReadFields(string args) => Unpack(args, 0);
}

public class SantaNaughtyNiceChallenge : SantaChallenge
{
    public List<string> naughty = new();

    public override string ChallengeName() => T("Naughty or Nice");

    public override void UpdateDescription()
    {
        description = T("Naughty or Nice: don't kill anything");
        base.UpdateDescription();
    }

    public override int Points() => 40;

    public override bool RespondToCreatureKill() => true;

    protected override bool ReadyToComplete => StepsBeforeMoonDone;

    public bool IsNaughty(OnlinePlayer player) => naughty.Contains(SantaId(player));

    protected override void SantaUpdate()
    {
    }

    public override void CreatureKilled(Creature crit, int playerNumber)
    {
        if (completed || crit == null || OnlineManager.lobby == null) return;
        if (crit.abstractCreature.GetOnlineCreature() is not OnlineCreature victim || !victim.isMine) return;
        if (!reportedKills.Add(crit.abstractCreature)) return;

        var killer = crit.killTag?.GetOnlineCreature();
        if (killer == null || !killer.isAvatar || killer.owner == null) return;

        string id = SantaId(killer.owner);
        RainMeadow.Debug($"Santa's List: {killer.owner} killed {crit.abstractCreature.creatureTemplate.type}, naughty");
        SantasListRPC.Report(() => SantasListRPC.Naughty(id), SantasListRPC.santaNaughty, id);
    }

    public override string ToString() => Pack(JoinList(naughty));

    protected override void ReadFields(string args)
    {
        var parts = Unpack(args, 1);
        naughty = SplitList(parts[0]);
    }
}

public class SantaVerdictChallenge : SantaChallenge
{
    const float MoonNoticeX = 1160f;

    static bool verdictApplied;
    static bool verdictSpoken;

    public override string ChallengeName() => T("Moon's Verdict");

    public override void UpdateDescription()
    {
        description = T("Visit Moon for your verdict");
        base.UpdateDescription();
    }

    public override int Points() => 50;

    protected override bool ReadyToComplete => StepsBeforeMoonDone;

    protected override void SantaUpdate()
    {
        if (!completed)
        {
            verdictApplied = false;
            verdictSpoken = false;
        }

        Oracle? moon = MoonListening();
        bool near = moon != null;

        if (completed)
        {
            ApplyVerdictOnce();
            if (moon != null && !verdictSpoken && OnlineManager.mePlayer != null)
            {
                verdictSpoken = true;
                SpeakVerdict(moon);
            }
        }
        else
        {
            DetectMoon(moon);
        }

        wasNearMoon = near;
    }

    Oracle? MoonListening()
    {
        foreach (var player in LocalPlayers())
        {
            if (player.room.abstractRoom.name != MoonRoom || player.mainBodyChunk.pos.x < MoonNoticeX) continue;
            var moon = player.room.updateList.OfType<Oracle>().FirstOrDefault(o => o.ID == Oracle.OracleID.SL);
            if (moon == null) continue;
            if (moon.oracleBehavior is SLOracleBehaviorHasMark hasMark && (!hasMark.hasNoticedPlayer || hasMark.sayHelloDelay > 0)) continue;
            return moon;
        }
        return null;
    }

    void DetectMoon(Oracle? moon)
    {
        if (moon == null) return;
        bool ready = StepsBeforeMoonDone;

        if (!wasNearMoon && !ready)
        {
            if (!ChristmasStarted)
            {
                MoonSay(moon, T(SantaDialogue.MoonNotPaid));
            }
            else
            {
                int met = Mathf.Min(Find<SantaSpiritsChallenge>()?.spirits.Count ?? 0, SpiritsNeeded);
                string sleighText = Find<SantaSleighChallenge>()?.completed == true
                    ? T(SantaDialogue.MoonSleighDone)
                    : T(SantaDialogue.MoonSleighNotDone);
                MoonSay(moon, T(SantaDialogue.MoonNotYet)
                    .Replace("<n>", met.ToString())
                    .Replace("<needed>", SpiritsNeeded.ToString())
                    .Replace("<sleigh>", sleighText));
            }
        }

        if (ready && !verdictReported)
        {
            verdictReported = true;
            SantasListRPC.Report(SantasListRPC.Verdict, SantasListRPC.santaVerdict);
        }
    }

    static bool LocalIsNaughty() =>
        OnlineManager.mePlayer != null && Find<SantaNaughtyNiceChallenge>()?.IsNaughty(OnlineManager.mePlayer) == true;

    void ApplyVerdictOnce()
    {
        if (verdictApplied || OnlineManager.mePlayer == null) return;
        verdictApplied = true;

        if (LocalIsNaughty())
        {
            Chat(SantaDialogue.ChatNaughty);
            return;
        }
        RainMeadow.rainMeadowOptions.boughtSantaHat.Value = true;
        RainMeadow.rainMeadowOptions.config.Save();
        SpecialEvents.GiveSantaHatToLocalAvatars();
        Chat(SantaDialogue.ChatNice);
    }

    void SpeakVerdict(Oracle moon)
    {
        if (!LocalIsNaughty())
        {
            MoonSay(moon, SantaDialogue.MoonNice.Select(T).ToArray());
            return;
        }
        MoonSay(moon, SantaDialogue.MoonNaughty.Select(T).ToArray());
        foreach (var player in LocalPlayers().Where(p => p.room == moon.room).ToList())
        {
            player.room.AddObject(new ShockWave(player.mainBodyChunk.pos, 120f, 0.4f, 12, false));
            player.room.PlaySound(SoundID.SS_AI_Give_The_Mark_Boom, player.mainBodyChunk);
            player.Stun(200);
        }
    }

    static void MoonSay(Oracle moon, params string[] lines)
    {
        if (lines.Length == 0) return;
        var hud = moon.room?.game?.cameras[0]?.hud;
        if (hud == null) return;
        if (moon.oracleBehavior is SLOracleBehaviorHasMark hasMark && hasMark.currentConversation != null)
        {
            hasMark.currentConversation.Destroy();
            hasMark.currentConversation = null;
        }
        var box = hud.dialogBox ?? hud.InitDialogBox();
        box.Interrupt(lines[0], 10);
        foreach (var line in lines.Skip(1)) box.NewMessage(line, 10);
    }

    public override string ToString() => Pack();

    protected override void ReadFields(string args) => Unpack(args, 0);
}
