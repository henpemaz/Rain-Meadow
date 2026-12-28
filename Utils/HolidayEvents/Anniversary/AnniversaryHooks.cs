using System;
using System.Linq;
using Expedition;
using System.Collections.Generic;
using Menu;

namespace RainMeadow
{
    public static partial class SpecialEvents
    {
        static bool SantaHostEventMode() => OnlineManager.lobby?.isOwner == true && SantaChallenge.EventMode();

        static int SantaCampaignIndex() => ExpeditionGame.playableCharacters.IndexOf(SlugcatStats.Name.White);

        static bool SantaEnforceList()
        {
            if (!SantaHostEventMode()) return false;
            var list = ExpeditionData.challengeList;
            if (list.Select(c => c.GetType()).SequenceEqual(SantaChallenge.Order)) return false;
            list.Clear();
            foreach (var type in SantaChallenge.Order)
            {
                list.Add(((SantaChallenge)Activator.CreateInstance(type)).Generate());
            }
            return true;
        }

        static bool SantaRemoveStale()
        {
            if (SantaChallenge.EventMode()) return false;
            var list = ExpeditionData.challengeList;
            if (!list.Any(c => c is SantaChallenge)) return false;
            list.RemoveAll(c => c is SantaChallenge);
            if (list.Count == 0) ChallengeOrganizer.AssignChallenge(0, false);
            return true;
        }

        public static void ChallengeOrganizer_AssignChallenge(On.Expedition.ChallengeOrganizer.orig_AssignChallenge orig, int slot, bool hidden)
        {
            if (SantaHostEventMode())
            {
                SantaEnforceList();
                return;
            }
            orig(slot, hidden);
        }

        public static void ChallengeSelectPage_Update(On.Menu.ChallengeSelectPage.orig_Update orig, ChallengeSelectPage self)
        {
            orig(self);
            try
            {
                if (SantaEnforceList() || SantaRemoveStale())
                {
                    self.UpdateChallengeButtons();
                }

                if (!SantaChallenge.EventMode()) return;

                foreach (var button in self.challengeButtons) if (button != null) button.buttonBehav.greyedOut = true;
                foreach (var toggle in self.hiddenToggles) if (toggle != null) toggle.buttonBehav.greyedOut = true;
                if (self.minusButton != null) self.minusButton.buttonBehav.greyedOut = true;
                if (self.plusButton != null) self.plusButton.buttonBehav.greyedOut = true;
                if (self.filterButton != null) self.filterButton.buttonBehav.greyedOut = true;
                if (self.randomButton != null) self.randomButton.buttonBehav.greyedOut = true;
            }
            catch (Exception e)
            {
                RainMeadow.Error(e);
            }
        }

        public static void ChallengeSelectPage_StartGame(On.Menu.ChallengeSelectPage.orig_StartGame orig, ChallengeSelectPage self)
        {
            SantaEnforceList();
            orig(self);
        }

        public static void FilterDialog_ctor(On.Menu.FilterDialog.orig_ctor orig, FilterDialog self, ProcessManager manager, ChallengeSelectPage owner)
        {
            var types = ChallengeOrganizer.availableChallengeTypes;
            var removed = new List<(int index, Challenge challenge)>();
            if (types != null)
            {
                for (int i = types.Count - 1; i >= 0; i--)
                {
                    if (types[i] is SantaChallenge)
                    {
                        removed.Add((i, types[i]));
                        types.RemoveAt(i);
                    }
                }
            }
            try
            {
                orig(self, manager, owner);
            }
            finally
            {
                for (int i = removed.Count - 1; i >= 0; i--)
                {
                    types!.Insert(removed[i].index, removed[i].challenge);
                }
            }
        }

        public static void CharacterSelectPage_UpdateSelectedSlugcat(On.Menu.CharacterSelectPage.orig_UpdateSelectedSlugcat orig, CharacterSelectPage self, int num)
        {
            if (SantaHostEventMode())
            {
                int campaign = SantaCampaignIndex();
                if (campaign >= 0)
                {
                    num = campaign;
                    if (self.menu is ExpeditionMenu menu) menu.currentSelection = campaign;
                }
            }
            orig(self, num);
        }

        public static void CharacterSelectPage_Update(On.Menu.CharacterSelectPage.orig_Update orig, CharacterSelectPage self)
        {
            orig(self);
            if (SantaChallenge.EventMode() && ExpeditionData.slugcatPlayer == SlugcatStats.Name.White && self.slugcatDescription != null)
            {
                string christmas = self.menu.Translate("5 Pebbles Stole Christmas");
                if (SantaHasSave(self))
                {
                    if (self.slugcatDescription.text == christmas) self.slugcatDescription.text = "";
                }
                else if (self.slugcatDescription.text != christmas)
                {
                    self.slugcatDescription.text = christmas;
                    self.slugcatDescription.label.color = SantaRed;
                }
            }
            if (!SantaHostEventMode()) return;
            int campaign = SantaCampaignIndex();
            if (campaign < 0) return;
            for (int i = 0; i < self.slugcatButtons.Length; i++)
            {
                if (self.slugcatButtons[i] != null) self.slugcatButtons[i].buttonBehav.greyedOut = i != campaign;
            }
            if (ExpeditionData.slugcatPlayer != SlugcatStats.Name.White)
            {
                self.UpdateSelectedSlugcat(campaign);
            }
        }

        public static bool GhostWorldPresence_SpawnGhost(On.GhostWorldPresence.orig_SpawnGhost orig, GhostWorldPresence.GhostID ghostID, int karma, int karmaCap, int ghostPreviouslyEncountered, bool playingAsRed)
        {
            if (SantaChallenge.InSantaRun && !SantaChallenge.ChristmasStarted) return false;
            return orig(ghostID, karma, karmaCap, ghostPreviouslyEncountered, playingAsRed);
        }

        public static void SSOracleBehavior_ThrowOutBehavior_Update(On.SSOracleBehavior.ThrowOutBehavior.orig_Update orig, SSOracleBehavior.ThrowOutBehavior self)
        {
            if (SantaChallenge.HoldPebbles) return;
            orig(self);
        }

        static int SantaSpiritIndex(GhostConversation convo)
        {
            if (!SantaChallenge.InSantaRun || !SantaChallenge.ChristmasStarted) return -1;
            string? ghostId = convo.ghost?.room?.world?.worldGhost?.ghostID?.value;
            if (ghostId == null) return -1;
            var spirits = SantaChallenge.Find<SantaSpiritsChallenge>()?.spirits;
            if (spirits == null) return -1;
            int index = spirits.IndexOf(ghostId);
            if (index < 0) index = spirits.Count;
            return index < SantaDialogue.Spirits.Length ? index : -1;
        }

        public static void GhostConversation_AddEvents(On.GhostConversation.orig_AddEvents orig, GhostConversation self)
        {
            int index = SantaSpiritIndex(self);
            if (index < 0)
            {
                orig(self);
                return;
            }
            foreach (var line in SantaDialogue.Spirits[index])
            {
                self.events.Add(new Conversation.TextEvent(self, 0, line, 0));
            }
        }

        static readonly UnityEngine.Color SantaRed = new(0.78f, 0.08f, 0.1f);
        static readonly UnityEngine.Color SantaWhite = new(0.96f, 0.96f, 0.96f);

        static CharacterSelectPage? santaSavePage;
        static SlugcatStats.Name? santaSaveSlug;
        static bool santaHasSave;

        static bool SantaHasSave(CharacterSelectPage page)
        {
            var slug = ExpeditionData.slugcatPlayer;
            if (OnlineManager.lobby?.isOwner != true) return page.menu.manager.rainWorld.progression.IsThereASavedGame(slug);
            if (santaSavePage != page || santaSaveSlug != slug)
            {
                santaSavePage = page;
                santaSaveSlug = slug;
                santaHasSave = page.menu.manager.rainWorld.progression.IsThereASavedGame(slug);
            }
            return santaHasSave;
        }

        static bool SantaOracle(OracleGraphics graphics)
        {
            return OnlineManager.lobby != null && (graphics.IsPebbles || graphics.IsMoon) && EventActiveInLobby<Anniversary>();
        }

        public static UnityEngine.Color OracleGraphics_SkinColor(On.OracleGraphics.orig_SkinColor orig, OracleGraphics self)
        {
            return SantaOracle(self) ? SantaRed : orig(self);
        }

        public static void OracleGraphics_ApplyPalette(On.OracleGraphics.orig_ApplyPalette orig, OracleGraphics self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
        {
            orig(self, sLeaser, rCam, palette);
            if (!SantaOracle(self)) return;
            sLeaser.sprites[self.HeadSprite].color = SantaWhite;
            sLeaser.sprites[self.ChinSprite].color = SantaWhite;
        }

        public static UnityEngine.Color OracleGraphics_Gown_Color(On.OracleGraphics.Gown.orig_Color orig, OracleGraphics.Gown self, float f)
        {
            if (self.owner == null || !SantaOracle(self.owner)) return orig(self, f);
            return f > 0.85f ? SantaWhite : SantaRed;
        }

        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Player, SantaHat> santaHats = new();

        static bool WearsSantaHat(Player player)
        {
            return OnlineManager.lobby != null
                && GetActiveEvent<Anniversary>() != null
                && player.abstractCreature.GetOnlineCreature() is OnlineCreature critter
                && critter.TryGetData<SlugcatCustomization>(out var customization)
                && customization.santaHat;
        }

        public static void GiveSantaHatToLocalAvatars()
        {
            if (OnlineManager.lobby == null) return;
            foreach (var avatar in OnlineManager.lobby.playerAvatars.Where(kv => kv.Key == OnlineManager.mePlayer).Select(kv => kv.Value))
            {
                if (avatar.FindEntity() is OnlineCreature critter && critter.TryGetData<SlugcatCustomization>(out var customization))
                {
                    customization.santaHat = true;
                }
            }
        }

        public static void PlayerGraphics_Update(On.PlayerGraphics.orig_Update orig, PlayerGraphics self)
        {
            orig(self);
            var player = self.player;
            if (player?.room == null) return;
            bool wants = WearsSantaHat(player);
            santaHats.TryGetValue(player, out var hat);
            if (!wants)
            {
                if (hat != null)
                {
                    hat.Destroy();
                    santaHats.Remove(player);
                }
                return;
            }
            if (hat != null && !hat.slatedForDeletetion && hat.room == player.room) return;
            santaHats.Remove(player);
            hat = new SantaHat(player);
            santaHats.Add(player, hat);
            player.room.AddObject(hat);
        }

        public static void Room_Loaded(On.Room.orig_Loaded orig, Room self)
        {
            orig(self);
            try
            {
                if (self.game == null || self.abstractRoom.shelter) return;
                if (!SantaChallenge.InSantaRun) return;
                self.AddObject(new ChristmasSnow(self));
            }
            catch (Exception e)
            {
                RainMeadow.Error(e);
            }
        }
    }
}
