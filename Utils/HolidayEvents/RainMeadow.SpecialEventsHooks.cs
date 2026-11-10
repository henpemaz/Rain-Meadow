namespace RainMeadow
{
    public partial class RainMeadow
    {
        public void SpecialEventsHooks()
        {
            On.Expedition.ChallengeOrganizer.AssignChallenge += SpecialEvents.ChallengeOrganizer_AssignChallenge;
            On.Menu.ChallengeSelectPage.Update += SpecialEvents.ChallengeSelectPage_Update;
            On.Menu.ChallengeSelectPage.StartGame += SpecialEvents.ChallengeSelectPage_StartGame;
            On.Menu.FilterDialog.ctor += SpecialEvents.FilterDialog_ctor;
            On.Menu.CharacterSelectPage.UpdateSelectedSlugcat += SpecialEvents.CharacterSelectPage_UpdateSelectedSlugcat;
            On.Menu.CharacterSelectPage.Update += SpecialEvents.CharacterSelectPage_Update;

            On.Expedition.ExpeditionGame.ExpeditionRandomStarts += SpecialEvents.ExpeditionGame_ExpeditionRandomStarts;
            On.GhostWorldPresence.SpawnGhost += SpecialEvents.GhostWorldPresence_SpawnGhost;
            On.GhostConversation.AddEvents += SpecialEvents.GhostConversation_AddEvents;
            On.Room.Loaded += SpecialEvents.Room_Loaded;

            On.OracleGraphics.SkinColor += SpecialEvents.OracleGraphics_SkinColor;
            On.OracleGraphics.ApplyPalette += SpecialEvents.OracleGraphics_ApplyPalette;
            On.OracleGraphics.Gown.Color += SpecialEvents.OracleGraphics_Gown_Color;

            On.PlayerGraphics.Update += SpecialEvents.PlayerGraphics_Update;
        }
    }
}
