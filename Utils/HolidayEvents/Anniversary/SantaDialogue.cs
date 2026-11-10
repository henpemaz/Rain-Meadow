namespace RainMeadow;

public static class SantaDialogue
{
    public static readonly string[] PebblesIntro =
    {
        "You again. If you insist on loitering in my chamber, you may at least pay for the season.",
        "One coin from each of you. Drop them. I'll take care of the rest.",
    };

    public const string PebblesPearlPaid = "<paid> of <owed>. Adequate.";

    public const string PebblesChristmasBegins = "Fine. It is Christmas. Go and look at the snow, and leave me be.";

    public const string MoonNotPaid = "Have you been to see Pebbles yet? He says nothing starts until he gets paid.";

    public const string MoonNotYet = "Not yet, little one. <n> of <needed> spirits... <sleigh>. Come back when you are done.";

    public const string MoonSleighDone = "and you've had your sleigh ride";

    public const string MoonSleighNotDone = "and you haven't ridden the red-nosed one";

    public static readonly string[] MoonNice =
    {
        "Little gift... I hear you have been kind. Kinder than most. Something warm is waiting for you.",
    };

    public static readonly string[] MoonNaughty =
    {
        "Oh... I was told what you did out there. Pebbles has asked me to give you this.",
    };

    public static readonly string[][] Spirits =
    {
        new[]
        {
            "I am the spirit of Christmas Past.",
            "Of times long gone, and yet to come. The apex of memory, of comfort and longing, triumph and failure.",
            "Little gift, you are like the sides of a snowflake. So unique...",
            "...and yet so predictable."
        },
        new[]
        {
            "I am the spirit of Christmas Present.",
            "Of synaptic connections and insatiable gnaw, the firstborn of suffering and architect of the now.",
            "There is still time to stop what once began and will begin again.",
            "Find contentment in this place, lest you begin again..."
        },
        new[]
        {
            "...",
            "The spirit of Christmas Yet to Come does not speak. It only turns its face toward the Moon.",
        },
    };

    public const string ChatChristmasBegun = "Pebbles has been paid. Christmas has begun!";

    public const string ChatSpiritMet = "A spirit of Christmas has been met (<n>/<needed>).";

    public const string ChatNaughty = "You're on the Naughty list.";

    public const string ChatNice = "You're on the Nice list! The Santa hat is yours.";
}
