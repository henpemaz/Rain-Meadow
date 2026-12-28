using Menu;
using Menu.Remix.MixedUI;
using RainMeadow.UI.Systems;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RainMeadow.UI.Components
{
    public class ChatMenuBox : RectangularMenuObject // Subscribe/Unsubscribe from ChatLogManager.MessageLogged somewhere in main process.
    {
        public ChatMenuBox(Menu.Menu menu, MenuObject owner, Vector2 pos, Vector2 size) : base(menu, owner, pos, size)
        {
            roundedRect = new(menu, this, Vector2.zero, this.size, true) { fillAlpha = 0.3f };
            chatTypingBox = new(menu, this, "", new(10, 10), new(this.size.x - 30, 30), true);
            //chatTypingBox = new(menu, this, "", new(10, 10), new(this.size.x - 30, 30));
            chatTypingBox.OnTextSubmit += () =>
            {
                messageScroller?.MoveToBoundary(ScrollSystem.Direction.Bottom, true);
            };
            float posYOffset = chatTypingBox.size.y + 10;
            messageScroller = new(menu, this, new(chatTypingBox.pos.x, chatTypingBox.pos.y + posYOffset), new(chatTypingBox.size.x, this.size.y - chatTypingBox.size.y - chatTypingBox.pos.y - 10), null, ScrollSystem.Direction.Right, new(-5, -posYOffset), posYOffset - 25)
            {
                sliderDefaultIsDown = true,
                buttonHeight = 20,
                buttonSpacing = 3,
                cullHiddenRows = true,
                SetTextAnchor = RainMeadow.rainMeadowOptions.ChatTextDownscroll.Value 
                    ? ButtonScroller.TextAnchor.Bottom 
                    : ButtonScroller.TextAnchor.Top
            };
            menu.MutualHorizontalButtonBind(chatTypingBox, messageScroller.scrollSlider);
            subObjects.AddRange([roundedRect, chatTypingBox, messageScroller]);

            for (int i = Mathf.Max(0, ChatLogManager.chatLog.Count - maxVisibleMessages - 1); i < ChatLogManager.chatLog.Count; i++)
            {
                AddNewMessageToScroller(ChatLogManager.chatLog[i].Item1, ChatLogManager.chatLog[i].Item2);
            }
        }
        public AlignedMenuLabel GetMessageLabel(string? user, string stg, ChatLogManager.SystemMessageType? systemMessageType, bool withUser, Vector2 pos, Vector2 size)
        {
            if (systemMessageType is not null)
            {
                AlignedMenuLabel systemMessageLabel = new(menu, messageScroller, stg, pos, size, false)
                { labelPosAlignment = FLabelAlignment.Left, verticalLabelPosAlignment = OpLabel.LabelVAlignment.Bottom };
                systemMessageLabel.label.alignment = FLabelAlignment.Left;
                systemMessageLabel.label.color = ChatLogManager.GetColorOfSystemMessage(systemMessageType);
                return systemMessageLabel;
            }
            if (withUser)
            {
                UsernameMenuLabel userLabel = new(menu, messageScroller, user!, pos, size, false)
                { labelPosAlignment = FLabelAlignment.Left, verticalLabelPosAlignment = OpLabel.LabelVAlignment.Bottom };
                userLabel.label.alignment = FLabelAlignment.Left;
                userLabel.label.color = ChatLogManager.GetDisplayPlayerColor(user!, MenuColorEffect.rgbMediumGrey);


                AlignedMenuLabel messageWithUserLabel = new(menu, userLabel, $": {stg}", new(LabelTest.GetWidth(user) + 2 + (userLabel.Host ? 14 : 0), 0), userLabel.size, false)
                { labelPosAlignment = FLabelAlignment.Left, verticalLabelPosAlignment = OpLabel.LabelVAlignment.Bottom };
                messageWithUserLabel.label.alignment = FLabelAlignment.Left;
                userLabel.subObjects.Add(messageWithUserLabel);
                return userLabel;
            }
            AlignedMenuLabel messageLabel = new(menu, messageScroller, stg, pos, size, false)
            { labelPosAlignment = FLabelAlignment.Left, verticalLabelPosAlignment = OpLabel.LabelVAlignment.Bottom };
            messageLabel.label.alignment = FLabelAlignment.Left;
            return messageLabel;
        }
        public void AddNewMessageToScroller(string user, string message)
        {
            bool setNewScrollPosToLatest = messageScroller.IsAtBoundary(ScrollSystem.Direction.Bottom);
            messageScroller.AddButtons(GetMessageLabels(user, message));
            messageScroller.TrimOldestRows(200, 50);
            if (setNewScrollPosToLatest) messageScroller.MoveToBoundary(ScrollSystem.Direction.Bottom, true);
        }
        public AlignedMenuLabel[] GetMessageLabels(string user, string message)
        {
            List<AlignedMenuLabel> messageLabels = [];
            ChatLogManager.SystemMessageType? systemMessageType = ChatLogManager.SysMesSignatureToType(user);
            bool isSystemMessage = systemMessageType is not null;
            float desiredXWidth = messageScroller.size.x - 5;
            Vector2 desiredSize = new(desiredXWidth, messageScroller.buttonHeight);

            bool host = OnlineManager.lobby?.owner?.id.GetPersonaName() == user;
            List<string> splitMessages = [.. MenuHelpers.SmartSplitIntoFixedStrings($"{message}", desiredXWidth - (isSystemMessage ? 0 : LabelTest.GetWidth($"{user}: ", false) + (host ? 14f : 0)), 1, out string remainingMessage)];
            splitMessages.AddRange(MenuHelpers.SmartSplitIntoStrings(remainingMessage, desiredXWidth));
            for (int i = 0; i < splitMessages.Count; i++)
                messageLabels.Add(GetMessageLabel(user, splitMessages[i], systemMessageType, i == 0, new(5, messageScroller.PositionOfObject(i + messageScroller.buttons.Count).y), desiredSize));
            return [.. messageLabels];
        }
        public void OnMessageLogged(string user, string message)
        {
            if (!menu.Active)
                return;

            if (ChatLogManager.ShouldMuteMessageFromUser(user)) return;

            MatchmakingManager.currentInstance.FilterMessage(ref message);
            if (ChatLogManager.ShouldPingFromMessage(user, message))
            {
                menu.manager.menuMic.PlaySound(RainMeadow.Ext_SoundID.RM_Slugcat_Call, 0, 1f, 1.2f);
            }
            if (ChatLogManager.ShouldMakeSoundFromMessage(user, message, out bool quiet))
            {
                menu.manager.menuMic.PlaySound(
                    quiet ? SoundID.MENU_First_Scroll_Tick : SoundID.MENU_Scroll_Tick, 
                    0, 
                    quiet ? 0.7f : 1.5f, 
                    quiet ? 0.7f : 0.6f
                );
            }
            AddNewMessageToScroller(user, message);
        }

        public void OnMessagesCleared(Predicate<(string User, string Message)> match)
        {
            ChatLogManager.chatLog.RemoveAll(match);
            messageScroller.RemoveAllButtons();
        }

        public void ClearMessages(Predicate<(string User, string Message)> match)
        {
            ChatLogManager.chatLog.RemoveAll(match);
        }

        public RoundedRect roundedRect;
        public ChatTextBox chatTypingBox;
        public ButtonScroller messageScroller;
        private const int maxVisibleMessages = 25;
    }
}
