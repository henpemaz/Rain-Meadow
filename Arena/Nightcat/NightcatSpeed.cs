namespace RainMeadow.Arena.Nightcat
{
    public static class NightcatSpeed
    {
        public static void Apply()
        {
            On.SlugcatStats.ctor += SlugcatStats_ctor;
        }

        private static void SlugcatStats_ctor(On.SlugcatStats.orig_ctor orig, SlugcatStats self, SlugcatStats.Name slugcat, bool malnourished)
        {
            orig(self, slugcat, malnourished);
            if (slugcat != SlugcatStats.Name.Night || OnlineManager.lobby == null || !NightcatKnife.ChangesEnabled)
            {
                return;
            }
            var hunter = new SlugcatStats(SlugcatStats.Name.Red, malnourished);
            self.runspeedFac = hunter.runspeedFac;
            self.poleClimbSpeedFac = hunter.poleClimbSpeedFac;
            self.corridorClimbSpeedFac = hunter.corridorClimbSpeedFac;
        }
    }
}
