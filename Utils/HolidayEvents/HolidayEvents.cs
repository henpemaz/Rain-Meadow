using System;
using System.Linq;
using Menu;
using UnityEngine;

namespace RainMeadow
{
    public static partial class SpecialEvents
    {
        public class Event
        {
            public virtual DateTime? FirstEventDate { get; }

            public virtual int StartMonth { get; }
            public virtual int StartDay { get; }
            public virtual int EndDay { get; }

            public int DaysRemaining => EndDay - DateTime.UtcNow.Day;
            public bool IsActive =>
                DateTime.UtcNow.Month == StartMonth
                && DateTime.UtcNow.Day >= StartDay
                && DateTime.UtcNow.Day <= EndDay;

            public virtual string Name { get; } = "";

            public virtual bool NotifIsEvil { get; } = false;
            
            internal Menu.Menu menu = null!; // set on UpdateLoginMessage, removed on OnDialogAnswer
            public bool wasAcknowledged = false;

            public virtual string GenerateMessage()
            {
                string m0 = Translate("Special event:");
                string m2 = Translate("Event days remaining:");

                string translatedName = Translate(Name);
                if (FirstEventDate is not null)
                {
                    int yearsSince = DateTime.UtcNow.Year - FirstEventDate.Value.Year;
                    translatedName += $" {Translate("#<COUNT>").Replace("<COUNT>", yearsSince.ToString())}";
                }

                return $"{m0} {translatedName}!\r\n{m2} {DaysRemaining}";
            }

            public virtual string? GenerateAnswer() => null;

            public virtual bool CanShowLoginMessage()
            {
                if (NotifIsEvil is true) return true;
                if (wasAcknowledged is true && NotifIsEvil is false) return false;
                return true;
            }

            public virtual void UpdateLoginMessage(Menu.Menu _menu)
            {
                menu = _menu;
                menu.manager.ShowDialog(CreateDialogNotify(menu, GenerateMessage(), GenerateAnswer()));
            }

            // just like OnOK
            public virtual void OnDialogAnswer()
            {
                wasAcknowledged = true;
                menu = null!;
            }

            public DialogNotify CreateDialogNotify(Menu.Menu menu, string message, string? okText = null)
            {
                Vector2 size = new(478.1f, 75.200005f);
                size.y += message.Count(c => c == '\n') * 20;
                size.y = Math.Max(size.y, 115.200005f);

                DialogNotify dialog = new(message, size, menu.manager, OnDialogAnswer);
                dialog.okButton.size = new Vector2(100f, 30f);
                if (okText is not null) dialog.okButton.menuLabel.text = okText;
                dialog.pos = new Vector2(dialog.size.x * 0.5f, 0);
                return dialog;
            }

            public string Translate(string text)
            {
                if (menu is null)
                {
                    RainMeadow.Warn($"This shouldn't be possible, but text \"{text}\" didn't translate");
                    return text;
                }
                return menu.Translate(text).Replace("<LINE>", "\r\n");
            }
        }

        private static readonly Event[] AllEvents = [ AprilFoolsEvent, AnniversaryEvent ];
        public static bool IsSpecialEvent => AllEvents.Any(e => e.IsActive);
        public static bool EventsActiveInLobby => OnlineManager.lobby != null && OnlineManager.lobby.eventGags;

        public static Event? GetActiveEvent() => AllEvents.FirstOrDefault(e => e.IsActive);

        public static T? GetActiveEvent<T>() where T : Event => AllEvents.OfType<T>().FirstOrDefault(e => e.IsActive);

        public static bool EventActiveInLobby<T>() where T : Event => EventActiveInLobby<T>(out _);

        public static bool EventActiveInLobby<T>(out T activeevent) where T : Event
        {
            activeevent = null!;
            if (EventsActiveInLobby is false) return false;
            activeevent = GetActiveEvent<T>()!;
            return activeevent is not null;
        }


        public static void LoadElement(string elementName)
        {
            if (Futile.atlasManager.GetAtlasWithName(elementName) != null)
            {
                return;
            }
            string text = AssetManager.ResolveFilePath(
                "Illustrations"
                    + System.IO.Path.DirectorySeparatorChar.ToString()
                    + elementName
                    + ".png"
            );
            Texture2D texture2D = new Texture2D(1, 1, TextureFormat.ARGB32, false);
            AssetManager.SafeWWWLoadTexture(ref texture2D, "file:///" + text, false, true);
            Futile.atlasManager.LoadAtlasFromTexture(elementName, texture2D, false);
        }

        /// <summary>
        /// Override DataPearls with Meadow Coins!
        /// </summary>
        public static void DataPearl_InitiateSprites(
            On.DataPearl.orig_InitiateSprites orig,
            DataPearl self,
            RoomCamera.SpriteLeaser sLeaser,
            RoomCamera rCam
        )
        {
            if (self != null && self.AbstractPearl != null && self.AbstractPearl.dataPearlType != DataPearl.AbstractDataPearl.DataPearlType.Misc && self.AbstractPearl.dataPearlType != DataPearl.AbstractDataPearl.DataPearlType.Misc2)
            {
                orig(self, sLeaser, rCam);
                return;
            }

            LoadElement("meadowcoin");
            sLeaser.sprites = new FSprite[3];
            sLeaser.sprites[0] = new FSprite("meadowcoin");
            sLeaser.sprites[0].color = Color.yellow;
            sLeaser.sprites[0].scale = 0.05f;
            sLeaser.sprites[1] = new FSprite("tinyStar");
            sLeaser.sprites[2] = new FSprite("Futile_White");
            sLeaser.sprites[2].shader = rCam.game.rainWorld.Shaders["FlatLightBehindTerrain"];
            self.AddToContainer(sLeaser, rCam, null);
        }

        public static void GainedMeadowCoin(int coinsEarned)
        {
            RainMeadow.Info($"You've gained {coinsEarned} Meadow Coins!");
            RainMeadow.rainMeadowOptions.MeadowCoins.Value += coinsEarned;
            RainMeadow.rainMeadowOptions.config.Save();
        }

        public static bool CanSpendMeadowCoin(int coinsSpent)
        {
            return RainMeadow.rainMeadowOptions.MeadowCoins.Value >= coinsSpent;
        }

        public static bool SpendMeadowCoin(int coinsSpent)
        {
            if (CanSpendMeadowCoin(coinsSpent))
            {
                TakeAwayMeadowCoin(coinsSpent);
                return true;
            }
            else RainMeadow.Info($"You're out of Meadow Coins to spend {coinsSpent} of them!");

            return false;
        }

        public static void TakeAwayMeadowCoin(int coinsTaken)
        {
            RainMeadow.Info($"You've lost {coinsTaken} Meadow Coins!");
            RainMeadow.rainMeadowOptions.MeadowCoins.Value -= coinsTaken;
            RainMeadow.rainMeadowOptions.config.Save();
        }

        public static void PlayMeadowCoinSound(Menu.Menu menu)
        {
            menu.PlaySound(SoundID.HUD_Food_Meter_Fill_Plop_A, pan: 0f, vol: 2.0f, pitch: 2.0f);
            menu.PlaySound(SoundID.SS_AI_Marble_Hit_Floor, pan: 0f, vol: 2.0f, pitch: 1.5f);
        }

        public static void PlayMeadowCoinSound(Room room)
        {
            room.PlaySound(SoundID.HUD_Food_Meter_Fill_Plop_A, pan: 0f, vol: 2.0f, pitch: 2.0f);
            room.PlaySound(SoundID.SS_AI_Marble_Hit_Floor, pan: 0f, vol: 2.0f, pitch: 1.5f);
        }

        public static void PlayMeadowCoinSound(Room room, MeadowCollectToken token)
        {
            room.PlaySound(SoundID.HUD_Food_Meter_Fill_Plop_A, pos: token.pos, vol: 2.0f, pitch: 2.0f);
            room.PlaySound(SoundID.SS_AI_Marble_Hit_Floor, pos: token.pos, vol: 2.0f, pitch: 1.5f);
        }
    }
}
