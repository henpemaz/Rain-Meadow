using System;
using System.Linq;
using Expedition;
using Menu;

namespace RainMeadow
{
    public static partial class SpecialEvents
    {
        static bool SantaHostEventMode() => OnlineManager.lobby?.isOwner == true && SantasListChallenge.EventMode();

        static int SantaCampaignIndex() => ExpeditionGame.playableCharacters.IndexOf(SlugcatStats.Name.White);

        static bool SantaEnforceList()
        {
            if (!SantaHostEventMode()) return false;
            var list = ExpeditionData.challengeList;
            if (list.Count == 1 && list[0] is SantasListChallenge) return false;
            list.Clear();
            list.Add(new SantasListChallenge().Generate());
            return true;
        }

        static bool SantaRemoveStale()
        {
            if (SantasListChallenge.EventMode()) return false;
            var list = ExpeditionData.challengeList;
            if (!list.Any(c => c is SantasListChallenge)) return false;
            list.RemoveAll(c => c is SantasListChallenge);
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

                if (!SantasListChallenge.EventMode()) return;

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
            int index = types?.FindIndex(c => c is SantasListChallenge) ?? -1;
            Challenge? removed = null;
            if (index >= 0)
            {
                removed = types![index];
                types.RemoveAt(index);
            }
            try
            {
                orig(self, manager, owner);
            }
            finally
            {
                if (removed != null) types!.Insert(index, removed);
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
            if (SantasListChallenge.Active() is { paid: false }) return false;
            return orig(ghostID, karma, karmaCap, ghostPreviouslyEncountered, playingAsRed);
        }

        static readonly UnityEngine.Color SantaRed = new(0.78f, 0.08f, 0.1f);
        static readonly UnityEngine.Color SantaWhite = new(0.96f, 0.96f, 0.96f);

        static bool SantaPebbles(OracleGraphics graphics)
        {
            return OnlineManager.lobby != null && graphics.IsPebbles && EventActiveInLobby<Anniversary>();
        }

        public static UnityEngine.Color OracleGraphics_SkinColor(On.OracleGraphics.orig_SkinColor orig, OracleGraphics self)
        {
            return SantaPebbles(self) ? SantaRed : orig(self);
        }

        public static void OracleGraphics_ApplyPalette(On.OracleGraphics.orig_ApplyPalette orig, OracleGraphics self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
        {
            orig(self, sLeaser, rCam, palette);
            if (!SantaPebbles(self)) return;
            sLeaser.sprites[self.HeadSprite].color = SantaWhite;
            sLeaser.sprites[self.ChinSprite].color = SantaWhite;
        }

        public static UnityEngine.Color OracleGraphics_Gown_Color(On.OracleGraphics.Gown.orig_Color orig, OracleGraphics.Gown self, float f)
        {
            if (self.owner == null || !SantaPebbles(self.owner)) return orig(self, f);
            return f > 0.85f ? SantaWhite : SantaRed;
        }

        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Player, SantaHat> santaHats = new();

        static bool WearsSantaHat(Player player)
        {
            return OnlineManager.lobby != null
                && EventActiveInLobby<Anniversary>()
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
                if (SantasListChallenge.Active() == null) return;
                self.AddObject(new ChristmasSnow(self));
            }
            catch (Exception e)
            {
                RainMeadow.Error(e);
            }
        }
    }
}
