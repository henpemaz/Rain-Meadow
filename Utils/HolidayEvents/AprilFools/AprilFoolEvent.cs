using System;
using System.Collections.Generic;

namespace RainMeadow
{
    public static partial class SpecialEvents
    {
        public static AprilFools AprilFoolsEvent = new();
        public class AprilFools : Event
        {
        
            public override int StartMonth => 4;
            public override int StartDay => 1;
            public override int EndDay => 7;

            public override string Name => "April Fool's!";

            public override bool NotifIsEvil => true;

            public class AprilVariant
            {
                public Func<Event, string> Message { get; set; } = e => "Message";
                public Func<Event, string> Answer { get; set; } = e => "OK";
                public bool ManualTranslate { get; set; } = false;
                public AprilVariant[]? Variants { get; set; } = [];
                public Func<Event, bool>? Check { get; set; }
                public Action? OnAccept { get; set; }

                public AprilVariant GetNested(Event root)
                {
                    if (Variants is not null)
                    {
                        foreach (var variant in Variants)
                        {
                            var next = variant.GetNested(root);
                            if (next?.Check is not null && next.Check(root)) return next.GetNested(root);
                        }
                    }
                    return this;
                }
            }

            private static List<AprilVariant> aprilMessages =
            [
                new() // 0
                {
                    Variants = [
                        new()
                        {
                            Check = e => RainMeadow.rainMeadowOptions.MeadowCoins.Value > 0,
                            Message = e => e.Translate("Game Over! Try again?"),
                            Answer = e => $"{e.Translate("Coins remaining:")} {e.Translate("¤<COUNT>")
                                .Replace("<COUNT>", (RainMeadow.rainMeadowOptions.MeadowCoins.Value - 1).ToString())}",
                            ManualTranslate = true
                        }
                    ],
                    Message = e => e.Translate("You need more Meadow Coins to play this game"),
                    Answer = e => e.Translate("Take ¤<COUNT> Meadow Coins").Replace("<COUNT>", "10"),
                    ManualTranslate = true,
                    OnAccept = () => GainedMeadowCoin(10)
                },
                new() // 1
                {
                    Message = e => "What's the secret password?",
                    Answer = e => "wawa"
                },
                new() // 2
                {
                    Message = e => "I heard they were removing capes",
                    Answer = e => "Good."
                },
                new() // 3
                {
                    Message = e => "That crash was probably your fault",
                    Answer = e => "It was."
                },
                new() // 4
                {
                    Message = e => "Rain Meadow definitely failed to start",
                    Answer = e => "Please work"
                },
                new() // 5
                {
                    Message = e => "Rain Meadow servers will go offline soon for maintenance"
                },
                new() // 6
                {
                    Message = e => "Would you like to erase all save progress?",
                    Answer = e => "Yep"
                },
                new() // 7
                {
                    Message = e => "Resist the greed"
                },
                new() // 8
                {
                    Message = e => "Let the greed consume you"
                }
            ];

            private AprilVariant? chosenVariant;
            
            public override string GenerateMessage()
            {
                string message = wasAcknowledged ? "\r\n" + base.GenerateMessage() : "";
                if (chosenVariant?.Message is null) return message;
                string variantMessage = chosenVariant.Message(this);
                if (chosenVariant.ManualTranslate is not true) variantMessage = Translate(variantMessage);
                message += "\r\n" + variantMessage;
                return message.Substring(2);
            }

            public override string? GenerateAnswer()
            {
                if (chosenVariant?.Answer is null) return null;
                var answer = chosenVariant.Answer(this);
                if (chosenVariant.ManualTranslate is not true) answer = Translate(answer);
                return answer;
            }
            
            public override bool CanShowLoginMessage()
            {
                if (RainMeadow.rainMeadowOptions.MeadowCoins.Value <= 0) return true;
                if (base.CanShowLoginMessage() is false) return false;
                return UnityEngine.Random.Range(0f, 1f) <= 0.545; // time dependent seed.
            }

            public override void UpdateLoginMessage(Menu.Menu menu)
            {
                chosenVariant = PickVariant();
                base.UpdateLoginMessage(menu);
            }

            // 
            public override void OnDialogAnswer()
            {
                if (chosenVariant?.OnAccept is not null) chosenVariant.OnAccept();
                chosenVariant = null;
                base.OnDialogAnswer();
            }
            
            private AprilVariant PickVariant()
            {
                int result = new Random().Next(aprilMessages.Count);
                if (result == 0) TakeAwayMeadowCoin(1);
                else if (RainMeadow.rainMeadowOptions.MeadowCoins.Value <= 0) result = 0;
                return aprilMessages[result].GetNested(this);
            }

            // it's never used?
            public static void SpawnSnails(Room room, ShortcutHandler.ShortCutVessel shortCutVessel)
            {
                AbstractCreature bringTheSnails = new AbstractCreature(
                    room.world,
                    StaticWorld.GetCreatureTemplate(CreatureTemplate.Type.Snail),
                    null,
                    room.GetWorldCoordinate(shortCutVessel.pos),
                    shortCutVessel.room.world.game.GetNewID()
                );
                room.abstractRoom.AddEntity(bringTheSnails);
                bringTheSnails.Realize();
                bringTheSnails.realizedCreature.PlaceInRoom(room);

                room.world.GetResource()?.ApoEnteringWorld(bringTheSnails);
                room.abstractRoom.GetResource()?.ApoEnteringRoom(bringTheSnails, bringTheSnails.pos);
            }

            public static void UpdateSlotsButton(ButtonScroller.ScrollerButton continueButton)
            {
                bool isPoor = RainMeadow.rainMeadowOptions.MeadowCoins.Value <= 0;
                continueButton.buttonBehav.greyedOut = isPoor;
                
                continueButton.menuLabel.text = isPoor
                    ? continueButton.menu.Translate("YOU ARE POOR")
                    : continueButton.menu.Translate("COINS:") + " " + continueButton.menu.Translate("¤<COUNT>")
                        .Replace("<COUNT>", RainMeadow.rainMeadowOptions.MeadowCoins.Value.ToString());
            }
        }
    }
}
