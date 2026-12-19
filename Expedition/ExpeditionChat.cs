using Menu;
using Menu.Remix.MixedUI;

using RainMeadow.UI.Components;

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RainMeadow
{
    public partial class ExpeditionOnlineMenu : ExpeditionMenu
    {
        private int currentLogIndex = 0;
        private bool isChatToggled = false;

        public NullLobbyError nullLobbyError;
        private ButtonScroller.TextAnchor textAnchor;

        internal void ResetChatInput()
        {
            if (chatMenuBox is not null)
            {
                chatMenuBox.chatTypingBox.DelayedUnload(.1f);
                ChatLogManager.MessageLogged -= chatMenuBox.OnMessageLogged;
                ChatLogManager.MessagesCleared -= chatMenuBox.OnMessagesCleared;
            }
            pages[_currentPage].ClearMenuObject(ref this.chatMenuBox);

            if (this.isChatToggled && this.chatMenuBox is null)
            {
                this.chatMenuBox = new ChatMenuBox(this, pages[currentPage], new Vector2(this.chatTextBoxPos.x + 24, 0), GetChatSize());
                ChatLogManager.MessageLogged += chatMenuBox.OnMessageLogged;
                ChatLogManager.MessagesCleared += chatMenuBox.OnMessagesCleared;

                pages[currentPage].subObjects.Add(this.chatMenuBox);
            }
        }

        // wack
        private Vector2 GetChatSize()
        {
            float freeWidth = 315 - (chatTextBoxPos.x + 24) - 8;
            return freeWidth >= 200 ? new Vector2(Mathf.Min(320, freeWidth), 300) : new Vector2(320, 220);
        }

        public void ToggleChat(bool toggled)
        {
            this.isChatToggled = toggled;
            this.ResetChatInput();
        }
    }
}
