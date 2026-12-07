using RWCustom;
using System.Collections.Generic;
using System.Linq;
using RainMeadow.Arena.ArenaOnlineGameModes.TeamBattle;
using UnityEngine;

namespace RainMeadow
{
    public class OnlinePlayerDisplay : OnlinePlayerHudPart
    {
        public FSprite arrowSprite;
        public FSprite gradient;
        public FLabel username;
        public List<FLabel> messageLabels = new();
        public FLabel pingLabel;
        public FLabel? scoreLabel;
        public FoodPipRow? foodPips;
        public bool mapHeld;
        public PlayerIcon playerIcon;
        public OnlinePlayer player;
        public class Message
        {
            public int timer;
            public string text;

            public Message(string message, int timer = 200)
            {
                MatchmakingManager.currentInstance.FilterMessage(ref message);
                this.timer = timer;
                this.text = message;
            }
        }

        public Queue<Message> messageQueue = new();

        public Color color;
        public Color lighter_color;

        public float H;
        public float S;
        public float V;

        public int counter;
        public float alpha;
        public float lastAlpha;
        public float blink;
        public float lastBlink;
        public int onlineTimeSinceSpawn;
        public string? iconString;
        public bool flashIcons;
        public float fadeSpeed;
        public int realPing;
        public bool showPing;

        SlugcatCustomization customization;


        public OnlinePlayerDisplay(PlayerSpecificOnlineHud owner, SlugcatCustomization customization, OnlinePlayer player) : base(owner)
        {
            this.player = player;
            this.owner = owner;
            this.color = customization.SlugcatColor();
            if (RainMeadow.isArenaMode(out var a))
            {
                this.color = a.externalArenaGameMode.IconColor(a, this, owner, customization, player);
            }
            else if (RainMeadow.isStoryMode(out _)
                && OnlineManager.lobby.clientSettings.TryGetValue(player, out var cs)
                && cs.chatUsernameColor is Color chatUsernameColor)
            {
                this.color = chatUsernameColor;
            }
            Color.RGBToHSV(color, out H, out S, out V);


            // FIX THIS
            if (V < 0.8f)
            {
                this.lighter_color = Color.HSVToRGB(H, S, 0.8f);
            }
            else
            {
                this.lighter_color = color;
            }

            this.gradient = new FSprite("Futile_White", true);
            owner.hud.fContainers[0].AddChild(this.gradient);
            this.gradient.shader = owner.hud.rainWorld.Shaders["FlatLight"];
            this.gradient.color = new Color(0f, 0f, 0f);
            this.gradient.alpha = 0f;
            this.gradient.x = -1000f;

            for (int i = 0; i < 3; i++)
            {
                var label = new FLabel(Custom.GetFont(), "");
                this.messageLabels.Add(label);
                owner.hud.fContainers[0].AddChild(label);
                label.alignment = FLabelAlignment.Center;
                label.color = Color.white;
                label.alpha = 0f;
                label.x = -1000f;
            }
            if (SpecialEvents.EventActiveInLobby<SpecialEvents.AprilFools>())
            {
                SpecialEvents.LoadElement("meadowcoin");
                this.iconString = "meadowcoin";
            }
            else
            {
                if (owner.clientSettings.owner == OnlineManager.lobby.owner)
                {
                    this.iconString = "ChieftainA";
                }

                if (customization.globalMute)
                {
                    if (!Futile.atlasManager.DoesContainAtlas("arena_ui_elements"))
                    {
                        Futile.atlasManager.LoadAtlas("illustrations/arena_ui_elements");
                        this.iconString = "Meadow_Menu_MutePlayerChat00";
                    }
                }

            }

            playerIcon = new PlayerIcon(owner.hud.fContainers[0], customization, lighter_color);
            playerIcon.container.alpha = 0f;
            playerIcon.container.x = -1000f;

            this.blink = 1f;

            this.username = new FLabel(Custom.GetFont(), UsernameGenerator.StreamerModeName(customization.nickname));
            owner.hud.fContainers[0].AddChild(this.username);
            this.username.alpha = 0f;
            this.username.x = -1000f;
            this.username.color = lighter_color;

            showPing = false;
            this.realPing = System.Math.Max(1, player.ping - 16);
            this.pingLabel = new FLabel(Custom.GetFont(), $"({realPing}ms)"); //{System.Math.Max(1, player.ping - 16)})
            owner.hud.fContainers[0].AddChild(this.pingLabel);
            this.pingLabel.color = lighter_color;
            this.pingLabel.alpha = showPing ? 1 : 0;


            this.arrowSprite = new FSprite("Multiplayer_Arrow", true);
            owner.hud.fContainers[0].AddChild(this.arrowSprite);
            this.arrowSprite.alpha = 0f;
            this.arrowSprite.x = -1000f;
            this.arrowSprite.color = lighter_color;

            this.customization = customization;

            this.fadeSpeed = 20f;

            if (RainMeadow.isArenaMode(out _))
            {
                this.scoreLabel = new FLabel(Custom.GetFont(), "0");
                owner.hud.fContainers[0].AddChild(this.scoreLabel);
                this.scoreLabel.alpha = 0f;
                this.scoreLabel.x = -1000f;
                this.scoreLabel.color = Color.white;
            }

            if (RainMeadow.isStoryMode(out _) && FoodPipRow.Available)
            {
                this.foodPips = new FoodPipRow(owner.hud.fContainers[0]);
            }

        }

        public override void Update()
        {
            base.Update();
            this.realPing = System.Math.Max(1, player.ping - 16);
            onlineTimeSinceSpawn++;

            this.flashIcons = (RainMeadow.rainMeadowOptions.ShowFriends.Value || RainMeadow.rainMeadowOptions.ReadyToContinueToggle.Value) && (owner.PlayerInGate || owner.PlayerInShelter);

            bool show = RainMeadow.rainMeadowOptions.ShowFriends.Value || (owner.clientSettings.isMine && onlineTimeSinceSpawn < 120);
            mapHeld = RainMeadow.isStoryMode(out var storyMode) && storyMode.individualFood && !player.isMe && owner.hud.showKarmaFoodRain;
            if (mapHeld) show = true;
            int myRippleLayer = owner.abstractPlayer?.world?.game?.ActiveRippleLayer ?? 0;
            if (RainMeadow.isArenaMode(out var a) && (owner.RealizedPlayer?.isCamo == true || myRippleLayer == 1))
            {
                // Check if we are teammates (Only true if it's Team Battle AND we are on the same team)
                bool isTeammate = TeamBattleMode.IsTeamBattleMode(out _) && ArenaHelpers.CheckSameTeam(OnlineManager.mePlayer, player);
                // Check the ripple layer of the other player
                int otherRippleLayer = owner.abstractPlayer?.rippleLayer ?? 0;

                // Hide if it's NOT me AND it's NOT a teammate AND you're NOT both in the ripple space
                if (!player.isMe && !isTeammate && (myRippleLayer != 1 || otherRippleLayer != 1))
                {
                    show = false;
                    this.alpha = 0f;
                }
            }

            if (show || this.alpha > 0 || flashIcons)
            {
                this.lastAlpha = this.alpha;
                this.blink = 1f;
                this.alpha = Custom.LerpAndTick(this.alpha, owner.needed && show ? 1 : 0, 0.08f, 0.033333335f);

                if (RainMeadow.rainMeadowOptions.ShowPing.Value && !player.isMe)//
                {
                    this.pingLabel.alpha = Custom.LerpAndTick(this.alpha, owner.needed && show ? 1 : 0, 0.08f, 0.033333335f);
                }

                if (owner.PlayerConsideredDead) this.alpha = Mathf.Min(this.alpha, 0.5f);

                if (onlineTimeSinceSpawn < 135 && owner.clientSettings.isMine)
                {
                    playerIcon.DrawSlugIcon(false);
                }
                else if (RainMeadow.isArenaMode(out var arena))
                {
                    string arenaIcon = arena.externalArenaGameMode.AddIcon(arena, this, owner, customization, player);
                    if (arenaIcon != "") playerIcon.DrawSingleElement(arenaIcon);
                    else playerIcon.DrawSlugIcon(owner.PlayerConsideredDead);
                    playerIcon.icon.color = arena.externalArenaGameMode.IconColor(arena, this, owner, customization, player);
                }
                else if (owner.PlayerInAncientShelter) playerIcon.DrawSingleElement("ShortcutAShelter");
                else if (owner.PlayerInShelter) playerIcon.DrawSingleElement("ShortcutShelter");
                else if (owner.PlayerInGate) playerIcon.DrawSingleElement("ShortcutGate");
                else if (iconString is null) playerIcon.DrawSlugIcon(owner.PlayerConsideredDead);
                else playerIcon.DrawSingleElement(iconString);

                if (flashIcons) this.alpha = Mathf.Lerp(lighter_color.a, 0f, (Mathf.Cos(owner.owner.hudCounter / fadeSpeed) + 1f) / 2f);
                else if (RainMeadow.rainMeadowOptions.ShowFriends.Value) this.alpha = lighter_color.a;

                this.counter++;
            }

            if (!show) this.lastAlpha = this.alpha;

            for (int i = 0; i < messageQueue.Count;)
            {
                messageQueue.ElementAt(i).timer--;
                if (messageQueue.ElementAt(i).timer <= 0)
                {
                    messageQueue.Dequeue();
                    // this is a queue so if we dequeue it shifts the entire list
                }
                else i++;
            }
        }

        public override void Draw(float timeStacker)
        {
            if (OnlineManager.lobby == null) return;
            (Vector2 pos, Vector2 dir)? drawPos = owner.GetTargetDrawPos(timeStacker);
            if (!drawPos.HasValue)
            {
                alpha = 0f;
                lastAlpha = 0f;
                drawPos = (new Vector2(-1000f, -1000f), Vector2.zero);
            }
            var pos = drawPos.Value.pos + new Vector2(0.01f, 0.01f);
            float num = Mathf.Pow(Mathf.Max(0f, Mathf.Lerp(this.lastAlpha, this.alpha, timeStacker)), 0.7f);
            this.pingLabel.text = $"({realPing}ms)";

            this.arrowSprite.x = pos.x;
            this.arrowSprite.y = pos.y;
            this.arrowSprite.rotation = RWCustom.Custom.VecToDeg(drawPos.Value.dir * -1);

            this.gradient.x = pos.x;
            this.gradient.y = pos.y + 10f;
            this.gradient.scale = Mathf.Lerp(80f, 110f, num) / 16f;
            this.gradient.alpha = 0.17f * Mathf.Pow(num, 2f);



            pos.y += 20f;
            this.username.x = pos.x;
            this.username.y = pos.y;

            if (this.realPing <= 100)
            {
                pingLabel.color = Color.green;
            }


            if (this.realPing > 100)
            {
                pingLabel.color = Color.yellow;
            }

            if (this.realPing > 200)
            {
                pingLabel.color = Color.red;
            }

            if (messageQueue.Count > 0)
            {
                this.username.text = UsernameGenerator.StreamerModeName(customization.nickname) + ": ";

                while (messageQueue.Count > messageLabels.Count) messageQueue.Dequeue();
                bool first = true;
                for (int i = messageQueue.Count - 1; i >= 0; i--)
                {
                    var messageData = messageQueue.ElementAt(i);
                    messageLabels[i].text = messageData.text;
                    messageLabels[i].alpha = Mathf.Min(messageData.timer / 10f, 1f);
                    if (first)
                    {
                        first = false;
                        this.username.x = pos.x - (messageLabels[i]._textRect.width / 2);
                        this.messageLabels[i].x = pos.x + (username._textRect.width / 2);
                        this.pingLabel.x = this.messageLabels[i].x + (this.messageLabels[i]._textRect.width / 2) + 20f; // Position after the first message
                        if (RainMeadow.rainMeadowOptions.ShowPingLocation.Value == 0)
                        {
                            this.pingLabel.y = username.y;
                        }
                    }
                    else
                    {
                        this.messageLabels[i].x = pos.x;
                    }
                    messageLabels[i].y = pos.y;
                    pos.y += 20;
                }
            }
            else
            {
                this.username.text = OnlineManager.lobby.clientSettings.TryGetValue(player, out var cs) && cs.isInteracting ? SetTypingUsername() : UsernameGenerator.StreamerModeName(customization.nickname);

                if (RainMeadow.rainMeadowOptions.ShowPingLocation.Value == 0)
                {
                    this.pingLabel.x = pos.x + (this.username._textRect.width / 2) + 20f; // Position after the username
                    this.pingLabel.y = username.y;
                }
                pos.y += 20;
            }

            if (RainMeadow.rainMeadowOptions.ShowPingLocation.Value == 1)
            {
                this.pingLabel.y = this.gradient.y - 25f;
                this.pingLabel.x = pos.x;
            }

            if (RainMeadow.rainMeadowOptions.ShowPingLocation.Value == 2)
            {
                this.pingLabel.alpha = 0;
            }
            for (int i = messageQueue.Count; i < messageLabels.Count; i++)
            {
                messageLabels[i].alpha = 0f;
                messageLabels[i].text = "";
            }

            playerIcon.Pos = pos;

            if (RainMeadow.isArenaMode(out var arena) && this.scoreLabel != null)
            {
                if (arena.ShowScore)
                {
                    this.scoreLabel.alpha = num;
                    this.scoreLabel.SetPosition(pos.x + 20f, pos.y);

                    if (arena.ArenaSession != null && owner?.RealizedPlayer != null
                        && ArenaHelpers.FindOnlinePlayerNumber(arena, player) != -1
                        && arena.TotalScoreByOPlayer.TryGetValue(player, out int totScore))
                    {
                        int score = arena.ArenaSession.ScoreOfPlayer(owner.RealizedPlayer, true);
                        bool showAdded = arena.externalArenaGameMode?.ShowAddedScoreBetweenRoundsInOnlinePlayerUI == true;
                        this.scoreLabel.text = showAdded
                            ? (arena.ArenaSession.sessionEnded ? totScore : totScore + score).ToString()
                            : score.ToString();
                    }
                }
                else
                {
                    this.scoreLabel.alpha = 0f;
                    this.scoreLabel.SetPosition(-1000f, -1000f);
                }
            }

            if (this.foodPips != null)
            {
                if (mapHeld && owner.clientSettings.TryGetData<StoryClientSettingsData>(out var foodData))
                {
                    var pipState = owner.abstractPlayer?.state as PlayerState;
                    int food = pipState?.foodInStomach ?? 0;
                    int quarters = pipState?.quarterFoodPoints ?? 0;
                    var meter = SlugcatStats.SlugcatFoodMeter(customization.playingAs);
                    int maxFood = meter.x;
                    int need = foodData.malnourished ? meter.x : meter.y;
                    Color pipColor = food >= need ? Color.white : (!foodData.malnourished && food >= 1 ? Color.yellow : new Color(1f, 0.25f, 0.25f));
                    this.foodPips.Set(maxFood, need, food, quarters, pipColor);
                    this.foodPips.Draw(this.username.x - this.username._textRect.width / 2f - 8f, this.username.y, num);
                }
                else
                {
                    this.foodPips.Draw(-1000f, -1000f, 0f);
                }
            }

            this.arrowSprite.alpha = num;
            playerIcon.Alpha = num;
            if (this.messageQueue.Count > 0 && (flashIcons || RainMeadow.rainMeadowOptions.ShowFriends.Value))
            {
                this.username.alpha = lighter_color.a;
            }
            else
            {
                foreach (var label in messageLabels) label.alpha = num;
                this.username.alpha = num;
            }

            if (this.counter % 6 < 2 && this.lastBlink > 0f)
            {
                if (((Vector3)(Vector4)color).magnitude > 1.56f)
                {
                    color = Color.Lerp(color, new Color(0.9f, 0.9f, 0.9f), Mathf.InverseLerp(0f, 0.5f, Mathf.Lerp(this.lastBlink, this.blink, timeStacker)));
                }
                else
                {
                    color = Color.Lerp(color, new Color(1f, 1f, 1f), Mathf.InverseLerp(0f, 0.5f, Mathf.Lerp(this.lastBlink, this.blink, timeStacker)));
                }
            }
        }

        public string SetTypingUsername()
        {

            int numDots = (onlineTimeSinceSpawn / 20) % 4;

            string[] dotPatterns = { "", ".", "..", "..." };

            return this.username.text = dotPatterns[numDots];

        }

        public override void ClearSprites()
        {
            base.ClearSprites();
            this.gradient.RemoveFromContainer();
            this.arrowSprite.RemoveFromContainer();
            this.username.RemoveFromContainer();
            pingLabel.RemoveFromContainer();
            foreach (var label in this.messageLabels) label.RemoveFromContainer();
            this.playerIcon.RemoveFromContainer();
            if (this.scoreLabel != null)
            {
                this.scoreLabel.RemoveFromContainer();
            }
            if (this.foodPips != null)
            {
                this.foodPips.Remove();
            }
        }
    }
}
