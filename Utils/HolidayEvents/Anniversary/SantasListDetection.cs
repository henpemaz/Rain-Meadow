using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Expedition;
using RWCustom;
using UnityEngine;

namespace RainMeadow;

public partial class SantasListChallenge
{
    public const string PebblesRoom = "SS_AI";
    public const string MoonRoom = "SL_AI";
    public const string RudolphRegion = "LF";
    public const int RudolphSeed = 25122026;

    static readonly HashSet<AbstractPhysicalObject> paidPearls = new();
    static readonly HashSet<string> reportedSpirits = new();
    static readonly HashSet<AbstractCreature> reportedKills = new();
    static readonly ConditionalWeakTable<Deer, RedNose> noses = new();
    static RainWorldGame? cycleGame;
    static bool pebblesIntroShown;
    static bool wasInMoonRoom;
    static bool sleighReported;
    static bool verdictReported;
    static bool verdictApplied;
    static int sleighTicks;
    static int rudolphTimer;
    static bool? lastPaid;
    static int lastSpirits = -1;
    static bool? lastSleigh;
    static bool? lastAllDone;

    public static bool IsRudolph(AbstractCreature? creature)
    {
        return creature != null
            && creature.creatureTemplate.type == CreatureTemplate.Type.Deer
            && creature.ID.RandomSeed == RudolphSeed;
    }

    static string T(string text) => ChallengeTools.IGT.Translate(text);

    static void Chat(string text) => ChatLogManager.LogSystemMessage(T(text));

    static void Say(Room? room, params string[] lines)
    {
        var hud = room?.game?.cameras[0]?.hud;
        if (hud == null) return;
        var box = hud.dialogBox ?? hud.InitDialogBox();
        foreach (var line in lines) box.NewMessage(line, 10);
    }

    IEnumerable<Player> LocalPlayers()
    {
        foreach (var abstractPlayer in game.Players)
        {
            if (abstractPlayer?.realizedCreature is Player player && player.room != null && player.IsLocal()) yield return player;
        }
    }

    partial void NewCycleCheck()
    {
        if (cycleGame == game) return;
        cycleGame = game;
        paidPearls.Clear();
        reportedSpirits.Clear();
        reportedKills.Clear();
        pebblesIntroShown = false;
        wasInMoonRoom = false;
        sleighReported = false;
        verdictReported = false;
        sleighTicks = 0;
        rudolphTimer = 0;
        lastPaid = null;
        lastSpirits = -1;
        lastSleigh = null;
        lastAllDone = null;
    }

    partial void Detect()
    {
        AnnounceTransitions();
        DetectPayment();
        DetectSpirits();
        TrySpawnRudolph();
        AttachRudolphNoses();
        DetectSleigh();
        DetectMoon();
    }

    void AnnounceTransitions()
    {
        if (lastPaid == false && paid)
        {
            Chat("Pebbles has been paid. Christmas has begun!");
            var pebblesRoom = LocalPlayers().Select(p => p.room).FirstOrDefault(r => r.abstractRoom.name == PebblesRoom);
            if (pebblesRoom != null) Say(pebblesRoom, T("Fine. It is Christmas. Go and look at the snow, and leave me be."));
        }
        if (lastSpirits >= 0 && spirits.Count > lastSpirits)
        {
            Chat(T("A spirit of Christmas has been met (<n>/<needed>).")
                .Replace("<n>", Mathf.Min(spirits.Count, SpiritsNeeded).ToString())
                .Replace("<needed>", SpiritsNeeded.ToString()));
        }
        if (lastSleigh == false && sleighDone) Chat("Rudolph gave you a sleigh ride!");
        if (lastAllDone == false && AllObjectivesDone) Chat("Everything is done. Visit Moon for your verdict.");

        lastPaid = paid;
        lastSpirits = spirits.Count;
        lastSleigh = sleighDone;
        lastAllDone = AllObjectivesDone;
    }

    void DetectPayment()
    {
        if (paid) return;
        foreach (var player in LocalPlayers().ToList())
        {
            var room = player.room;
            if (room.abstractRoom.name != PebblesRoom) continue;

            if (!pebblesIntroShown)
            {
                pebblesIntroShown = true;
                Say(room,
                    T("You again. If you insist on loitering in my chamber, you may at least pay for the season."),
                    T("One pearl from each of you. Drop them. I'll take care of the rest."));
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

                int shown = OnlineManager.lobby.isOwner ? pearlsPaid : pearlsPaid + 1;
                Say(room, T("<paid> of <owed>. Adequate.")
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

    void DetectSpirits()
    {
        if (!paid || spirits.Count >= SpiritsNeeded) return;
        foreach (var player in LocalPlayers())
        {
            string? ghostId = player.room.world?.worldGhost?.ghostID?.value;
            if (ghostId == null || spirits.Contains(ghostId) || reportedSpirits.Contains(ghostId)) continue;
            if (!player.room.updateList.Any(u => u is Ghost ghost && ghost.onScreenCounter > 0)) continue;
            reportedSpirits.Add(ghostId);
            string id = ghostId;
            SantasListRPC.Report(s => SantasListRPC.SpiritMet(s, id), SantasListRPC.santaSpiritMet, id);
        }
    }

    void TrySpawnRudolph()
    {
        if (!paid) return;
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
        if (!paid || sleighDone || sleighReported) return;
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

    void DetectMoon()
    {
        Room? moonRoom = LocalPlayers()
            .Select(p => p.room)
            .FirstOrDefault(r => r.abstractRoom.name == MoonRoom && r.updateList.Any(u => u is Oracle));
        bool inMoon = moonRoom != null;

        if (inMoon && !wasInMoonRoom && !AllObjectivesDone)
        {
            if (!paid)
            {
                Say(moonRoom, T("Have you been to see Pebbles yet? He says nothing starts until he is paid."));
            }
            else
            {
                string sleighText = sleighDone
                    ? T("and you've had your sleigh ride")
                    : T("and you haven't ridden the red-nosed one");
                Say(moonRoom, T("Not yet, little one. <n> of <needed> spirits... <sleigh>. Come back when you are done.")
                    .Replace("<n>", Mathf.Min(spirits.Count, SpiritsNeeded).ToString())
                    .Replace("<needed>", SpiritsNeeded.ToString())
                    .Replace("<sleigh>", sleighText));
            }
        }

        if (inMoon && AllObjectivesDone && !verdictReported)
        {
            verdictReported = true;
            SantasListRPC.Report(SantasListRPC.Verdict, SantasListRPC.santaVerdict);
        }

        wasInMoonRoom = inMoon;
    }

    partial void ResetVerdict()
    {
        verdictApplied = false;
    }

    partial void ApplyVerdictOnce()
    {
        if (verdictApplied || OnlineManager.mePlayer == null) return;
        verdictApplied = true;

        var players = LocalPlayers().ToList();
        Room? moonRoom = players.Select(p => p.room).FirstOrDefault(r => r.abstractRoom.name == MoonRoom);

        if (IsNaughty(OnlineManager.mePlayer))
        {
            Say(moonRoom, T("Oh... I was told what you did out there. Pebbles has asked me to give you this."));
            foreach (var player in players)
            {
                player.room.AddObject(new ShockWave(player.mainBodyChunk.pos, 120f, 0.4f, 12, false));
                player.room.PlaySound(SoundID.SS_AI_Give_The_Mark_Boom, player.mainBodyChunk);
                player.Stun(200);
            }
            Chat("You're on the Naughty list.");
        }
        else
        {
            RainMeadow.rainMeadowOptions.boughtSantaHat.Value = true;
            RainMeadow.rainMeadowOptions.config.Save();
            SpecialEvents.GiveSantaHatToLocalAvatars();
            Say(moonRoom, T("Little one... I hear you have been kind. Kinder than most. Something warm is waiting for you."));
            Chat("You're on the Nice list! The Santa hat is yours.");
        }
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
        SantasListRPC.Report(s => SantasListRPC.Naughty(s, id), SantasListRPC.santaNaughty, id);
    }
}
