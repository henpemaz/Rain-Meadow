using Menu;
using Menu.Remix;
using Menu.Remix.MixedUI;
using RainMeadow.UI.Components;
using RainMeadow.UI.Interfaces;
using RWCustom;
using System;
using System.Collections.Generic;
using UnityEngine;
using static RainMeadow.UI.Dialogs.ModerationDialog.RecentPlayerDisplayer;

namespace RainMeadow.UI.Dialogs;

public class ModerationDialog : Dialog
{
    bool isClosed, queuedToClose;
    float desiredSelectPagePosY;
    public Page selectPage;
    public FLabel title, recentLabel, blockedLabel;

    public RecentPlayerDisplayer recentsDisplay, blockedDisplay;
    public ButtonScroller.SideButton addBlocked;
    public ButtonScroller.ScrollerButton continueButton;

    public ModerationDialog(ProcessManager manager) : base(manager)
    {
        Vector2 center = UIUtils.ScreenCenter(manager);
        //darkSprite.alpha = 0.95f;
        darkSprite.alpha = 0f;

        pages.Add(selectPage = new(this, null, "Moderation", 1));
        selectPage.pos.y = 1500;
        title = new(Custom.GetDisplayFont(), Translate("Moderation"))
        {
            scale = 1.7f,
            shader = manager.rainWorld.Shaders["MenuTextCustom"],
        };
        recentLabel = new(Custom.GetFont(), Translate("Recently played with"))
        {
            scale = 1.2f,
            alignment = FLabelAlignment.Center,
        };
        blockedLabel = new(Custom.GetFont(), Translate("Blocked"))
        {
            scale = 1.2f,
            alignment = FLabelAlignment.Center,
        };

        continueButton = new(this, selectPage, Translate("Close"),
            new(center.x - 60, center.y / 2 - 100), new(120, 30))
        { signalText = "CLOSE" };
        continueButton.GetScrollObject().LocalAlpha = 0;

        recentsDisplay = new(this, selectPage, new(center.x + 180, center.y - 190), false);
        blockedDisplay = new(this, selectPage, new(center.x - 430, center.y - 190), true);

        addBlocked = blockedDisplay.AddSideButton("plus", description: Translate("Block by Steam ID"), signal: "MODERATION_MENU_ADDPLAYER");
        addBlocked.symbolSprite.scale = 0.7f;
        addBlocked.symbolSprite.anchorX = 0.5f;
        addBlocked.symbolSprite.anchorY = 0.5f;
        addBlocked.OnClick += (_) =>
        {
            manager.ShowDialog(new AddPlayerDialog(manager, this));
        };

        selectPage.Container.AddChild(title);
        selectPage.Container.AddChild(recentLabel);
        selectPage.Container.AddChild(blockedLabel);

        selectPage.SafeAddSubobjects(continueButton, recentsDisplay, blockedDisplay);
        selectPage.selectables.Add(continueButton);
    }

    public override void Update()
    {
        base.Update();
        if (selectPage.pos.y != desiredSelectPagePosY)
        {
            selectPage.pos.y = Custom.LerpAndTick(
                selectPage.pos.y,
                desiredSelectPagePosY,
                0.35f,
                0.1f
            );
            darkSprite.alpha = Mathf.Lerp(0f, 0.90f, Mathf.InverseLerp(1500, desiredSelectPagePosY, selectPage.pos.y));
            return;
        }
        else if (infoLabel != null)
        {
            infoLabel.text = Translate("Blocking a player will prevent them from joining any lobbies you host.");
            infoLabelFade = 1f;
        }
        if (Moderation.dirty)
        {
            RefreshAll();
        }
        var continueBtnScrollObj = continueButton.GetScrollObject();
        if (continueBtnScrollObj.LocalAlpha < 1)
        {
            continueBtnScrollObj.LocalAlpha += 0.05f;
            if (continueBtnScrollObj.LocalAlpha >= 1)
            {
                currentPage = 1;
                if (!manager.menuesMouseMode)
                    selectedObject = continueButton;
            }
            return;
        }
        if (queuedToClose)
        {
            manager.StopSideProcess(this);
            queuedToClose = false;
            isClosed = true;
        }
    }

    public override void GrafUpdate(float timeStacker)
    {
        base.GrafUpdate(timeStacker);
        Vector2 selectPagepos = selectPage.DrawPos(timeStacker);
        Vector2 center = UIUtils.ScreenCenter(manager);
        title.x = selectPagepos.x + manager.rainWorld.options.ScreenSize.x / 2;
        title.y = selectPagepos.y + manager.rainWorld.options.ScreenSize.y - 80;

        recentLabel.x = selectPagepos.x + center.x + 305;
        recentLabel.y = selectPagepos.y + center.y + 190;
        blockedLabel.x = selectPagepos.x + center.x - 305;
        blockedLabel.y = selectPagepos.y + center.y + 190;
    }

    public override void Singal(MenuObject sender, string message)
    {
        base.Singal(sender, message);
        if (message == "CLOSE") Close(SoundID.MENU_Remove_Level, true);
    }

    public void RefreshAll()
    {
        recentsDisplay.Refresh();
        blockedDisplay.Refresh();
    }

    public void Close(SoundID id, bool recieveSlugcat)
    {
        if (isClosed || queuedToClose)
            return;
        queuedToClose = true;
        PlaySound(id);
    }

    public class RecentPlayerDisplayer : ButtonScroller
    {
        public MenuTabWrapper tabWrapper;
        public List<RecentCard> recentCards;
        public bool isBlockList;

        public RecentPlayerDisplayer(Menu.Menu menu, MenuObject owner, Vector2 pos, bool isBlockList)
            : base(
            menu,
            owner,
            pos,
            6,
            250,
            (20, 20),
            sliderPosOffset: new(0, 10),
            sliderSizeAxisOffset: -40,
            startEndWithSpacing: true
        )
        {
            recentCards = new List<RecentCard>();

            greyOutWhenNoScroll = true;
            tabWrapper = new MenuTabWrapper(menu, this);
            AddScrollUpDownButtons(100, 34);
            CreateSideButtonLines();
            this.SafeAddSubobjects(tabWrapper);
            this.isBlockList = isBlockList;

            Refresh();
        }

        public void Refresh()
        {
            RemoveAllButtons();
            recentCards.Clear();
            var recents = isBlockList ? Moderation.blocked : Moderation.recents;
            foreach(var recent in recents)
            {
                recentCards.Add(new(menu, this, recent, isBlockList));
            }
            AddButtons(recentCards.ToArray());
        }

        public class RecentCard : ButtonScroller.ScrollerButton, IOwnMenuScrollObject {
            public PositionedSlugIcon slugIcon;
            public RecentPlayer recent;
            public bool isBlockList;
            public ModerationDialog parentDialog => (ModerationDialog)menu;

            public MenuLabel nameLabel, idLabel;

            public RecentCard(Menu.Menu menu, MenuObject owner, RecentPlayer recent, bool isBlockList = false)
                :
                base(
                    menu,
                    owner,
                    "",
                    Vector2.zero,
                    new Vector2(250, 40),
                    description: menu.Translate($"Click to " + (isBlockList ? "unblock" : "block") + " <PLAYER>")
                    .Replace("<LOBBY>", recent.name))
            {
                this.isBlockList = isBlockList;
                OnClick += (btn) =>
                {
                    if (isBlockList)
                    {
                        Moderation.Unblock(recent);
                    }
                    else
                    {
                        if (Moderation.IsBlocked(recent)) return;
                        Moderation.Block(recent);
                    }
                };

                slugIcon = new(menu, this, new(5, 7), recent.customization.slugcatClass, 
                    [recent.customization.Primary(), recent.customization.Secondary(), recent.customization.Special()], Moderation.IsBlocked(recent));

                nameLabel = new(menu, this, recent.name, new(35 - size.x / 2, 7), size, false);
                nameLabel.label.alignment = FLabelAlignment.Left;

                idLabel = new(menu, this, recent.id.ToString(), new(35 - size.x / 2, -5), size, false);
                idLabel.label.alignment = FLabelAlignment.Left;
                idLabel.label.color = new(0.7f, 0.7f, 0.7f);

                this.SafeAddSubobjects(slugIcon, nameLabel, idLabel);
            }

            public override void RemoveSprites()
            {
                slugIcon.ClearSprites();
                base.RemoveSprites();
            }
        }
    }

    public class AddPlayerDialog : Dialog
    {
        public MenuTabWrapper tabWrapper;
        public event Action<string, string>? OnConfirm;
        private readonly OpTextBox nameBox;
        private readonly OpTextBox idBox;

        private ModerationDialog owner;

        public AddPlayerDialog(ProcessManager manager, ModerationDialog owner) : base(manager)
        {
            this.owner = owner;
            size = new(250f, 300f);
            Vector2 center = UIUtils.ScreenCenter(manager);

            DialogBox dialogBox = new(
                this,
                dialogPage,
                Translate("Block a player"),
                center - (size / 2f),
                size,
                false
            );

            tabWrapper = new MenuTabWrapper(this, dialogPage);

            nameBox = new(new Configurable<string>(""), center - new Vector2(80f, 15f), 160f)
            {
                accept = OpTextBox.Accept.StringASCII,
                allowSpace = true,
            };
            nameBox.label.text = "Name";
            idBox = new(new Configurable<string>(""), center - new Vector2(80f, 65f), 160f)
            {
                accept = OpTextBox.Accept.Int,
                allowSpace = true,
            };
            idBox.label.text = "Steam ID";

            OnConfirm += (name, idString) =>
            {
                if (!ulong.TryParse(idString, out var id)) return;
                if (name.Length == 0)
                {
                    name = "Unknown User";
                }
                var recent = new RecentPlayer(name, id);

                Moderation.Block(recent);
                manager.menuMic?.PlaySound(SoundID.HUD_Game_Over_Prompt);
                owner.RefreshAll();
            };

            SimplerButton continueButton = new(
                this,
                dialogPage,
                Translate("CONFIRM"),
                center - new Vector2(55, 140),
                new Vector2(110f, 30f)
            );
            continueButton.OnClick += (btn) => Enter();

            SimplerSymbolButton cancelButton = new(
                this,
                dialogPage,
                "Menu_Symbol_Clear_All",
                "",
                center + (size / 2) - new Vector2(40f, 40f)
            );
            cancelButton.OnClick += (btn) => manager.StopSideProcess(this);

            new UIelementWrapper(tabWrapper, nameBox);
            new UIelementWrapper(tabWrapper, idBox);
            dialogPage.subObjects.AddRange([dialogBox, tabWrapper, continueButton, cancelButton]);
        }
        private void Enter()
        {
            manager.StopSideProcess(this);
            OnConfirm?.Invoke(nameBox.value, idBox.value);
        }
    }
}
