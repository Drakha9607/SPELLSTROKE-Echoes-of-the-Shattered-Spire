internal enum SpellEffect
{
    None, CinderBurn, SolarSlow, ApocalypseBurn, BulwarkShield, QuakeSlow,
    PierceArmor, BastionShield, GaleCritical, ShortenCooldowns, PhantomDamage, HorizonCritical
}

internal sealed class BattleSkill
{
    internal bool IsArea { get; private set; }
    internal SpellEffect Effect { get; private set; }
    internal float SpeedWeight { get; private set; } = .4f;
    internal float ReadingSeconds { get; private set; } = 3f;
    internal readonly string Name;
    internal readonly int MinDamage, MaxDamage;
    internal readonly float Seconds;
    internal readonly int CooldownTurns;
    internal readonly string[] Phrases;

    private BattleSkill(string name, int min, int max, float seconds, int cooldownTurns, params string[] phrases)
    {
        Name = name;
        MinDamage = min;
        MaxDamage = max;
        Seconds = seconds;
        CooldownTurns = cooldownTurns;
        Phrases = phrases;
    }

    internal static BattleSkill[] ForClass(PlayerClass hero) => hero switch
    {
        PlayerClass.Pyromancer => Pyromancer,
        PlayerClass.Ironclad => Ironclad,
        PlayerClass.Zephyr => Zephyr,
        _ => throw new System.ArgumentOutOfRangeException(nameof(hero))
    };

    private static readonly BattleSkill[] Pyromancer = {
        new BattleSkill("Fire Bolt", 12, 22, 4f, 0,
            "burn the target",
            "ignite the dark",
            "spark of fire",
            "scorch their flesh",
            "strike with flame"),
        new BattleSkill("Ember Spark", 20, 40, 6f, 1,
            "spark of ash ignite the dark",
            "little flame awaken and burn bright",
            "cast a glowing ember toward them",
            "from silent cinder let fire rise",
            "flicker swiftly and scorch the shadow"),
        new BattleSkill("Cinder Seal", 35, 75, 10f, 2,
            "bind their flesh with glowing embers that burn through every shadow",
            "mark this foe with searing runes of ash and endless fire",
            "etch a blazing sigil upon their chest and watch it smolder",
            "seal their fate beneath crimson sparks that refuse to die down",
            "let this burning brand cling tightly and scorch their weakened armor") { Effect = SpellEffect.CinderBurn },
        new BattleSkill("Pyroclast Surge", 70, 130, 13f, 3,
            "unleash the molten tide from deep beneath the shattered earth and sweep all foes into ash",
            "crack the ancient stone below and summon a roaring wave of magma to engulf the battlefield",
            "let liquid fire erupt through broken ground and crash upon every enemy standing in your path",
            "draw the volcanic fury from the hollow abyss and hurl a blazing torrent of searing flame",
            "awaken the sleeping furnace beneath this tower and drown the cursed vanguard in rivers of fire") { IsArea = true, SpeedWeight = .65f },
        new BattleSkill("Solar Flare", 115, 205, 17f, 4,
            "hold the light at the tip of your staff until every guard looks up then open your hand and bring noon into the hall",
            "white light spills across the steps and for a moment none of the charging guards can see where the stairs end",
            "catch the last sunbeam in the high window and turn it on the front line before their captain can give the order",
            "the first flash wipes away the shadows and the second leaves the guards reaching for a wall that is three steps away",
            "let the light build behind your palm until it slips through your fingers and everyone in the room loses their footing") { IsArea = true, Effect = SpellEffect.SolarSlow },
        new BattleSkill("Apocalypse Decree", 175, 300, 22f, 5,
            "read the sentence aloud and press your seal into the floor the furnace beneath the spire will do the rest and the condemned will carry its mark",
            "ring the bell once for the gate and twice for the hall when the third note fades the brand on the condemned will still burn through their armor",
            "the stones remember the names you wrote in ash say the last name now and watch the mark take hold where the previous ones had failed",
            "let the guards take their posts and let the captain bar the door when the decree is read the fire will find its mark even under iron",
            "the old furnace only answers a written order trace a line through the ash and speak the verdict before the embers cool beneath your boots") { Effect = SpellEffect.ApocalypseBurn, ReadingSeconds = 6f },
    };

    private static readonly BattleSkill[] Ironclad = {
        new BattleSkill("Iron Strike", 14, 24, 4f, 0,
            "strike with steel",
            "break their guard",
            "heavy iron blow",
            "crush the foe",
            "smash through armor"),
        new BattleSkill("Shield Slam", 25, 45, 5.5f, 1,
            "strike hard with iron resolve",
            "drive the heavy shield forward",
            "bash their guard into dust",
            "crash steel against their ribs",
            "hold firm and slam ahead"),
        new BattleSkill("Iron Bulwark", 30, 60, 9.5f, 2,
            "raise the unbreakable wall of steel against every coming storm",
            "lock your stance behind tempered iron and endure their fury",
            "brace the fortress shield tightly so no blade gets through",
            "harden your armor like mountain stone and withstand the blow",
            "stand resolute behind solid steel and turn every strike aside") { Effect = SpellEffect.BulwarkShield },
        new BattleSkill("Quake Stomp", 65, 120, 13f, 3,
            "crush the trembling ground beneath heavy boots until the shockwave breaks their balance and stance",
            "drive iron heels into ancient stone and send a violent tremor rattling through their bones",
            "shatter the cracked floor with thunderous weight so every advancing enemy stumbles and slows down",
            "let the weight of forged steel slam downward and shake the hall with deafening force",
            "stomp with unyielding might upon the tower floor until rising shockwaves halt their swift momentum") { IsArea = true, Effect = SpellEffect.QuakeSlow },
        new BattleSkill("Titan Cleave", 105, 185, 17f, 4,
            "channel the relentless weight of mountain iron into one decisive downward cleave that splits stone shields and shatters hardened armor cleanly",
            "lift the colossal blade high above your shoulders and bring down a crushing strike that tears straight through every heavy defense",
            "pour the raw strength of ancient giants into this sweeping arc of steel until thick plates crack and break like glass",
            "swing the forged greatsword with thunderous momentum to cleave right past raised guards and carve deep into the toughest armored hide",
            "focus every ounce of iron discipline into a single devastating blow that ignores brittle wards and splits solid stone in half") { IsArea = true, Effect = SpellEffect.PierceArmor },
        new BattleSkill("Bastion of Eternity", 155, 265, 21f, 5,
            "stand firm as the last fortress of the fallen realm while steel and thunder unite to crush every enemy and shield the bearer from all incoming ruin",
            "summon the unyielding spirit of the ancient citadel to wrap your body in impenetrable armor before unleashing a colossal shockwave that flattens every foe before the gate",
            "though the tower crumbles and darkness gathers my iron wall shall never yield let this mighty counterblow shatter their ranks while eternal steel guards my beating heart",
            "anchor your heavy boots into the broken earth and raise the immortal rampart high as forged light absorbs every strike and answers back with earthshaking titan force",
            "by the vow of the unbroken vanguard i become an immovable bastion of iron turning back the tide of doom and crushing all challengers beneath my shield") { Effect = SpellEffect.BastionShield, ReadingSeconds = 6f },
    };

    private static readonly BattleSkill[] Zephyr = {
        new BattleSkill("Wind Slash", 11, 21, 4f, 0,
            "cut the air",
            "swift wind blade",
            "slice like breeze",
            "flash of gale",
            "strike like wind"),
        new BattleSkill("Swift Jab", 18, 38, 5.5f, 1,
            "strike faster than the wind",
            "dart forward and pierce swiftly",
            "blink once and strike true",
            "a sudden flash of steel",
            "move silently and thrust ahead"),
        new BattleSkill("Gale Slice", 42, 85, 10.5f, 2,
            "carve the silent air with razor gusts before your foe can blink",
            "sweep your gleaming blade through whistling wind to open a sharp wound",
            "ride the sudden draft forward and deliver a clean slicing gale strike",
            "let fierce currents guide your steel straight toward their unguarded vital spot",
            "whip the sharp breeze into a crescent arc that cuts with precision") { Effect = SpellEffect.GaleCritical },
        new BattleSkill("Zephyr Vortex", 75, 140, 14f, 3,
            "summon a spiraling cyclone of emerald blades that twists the battlefield and hastens your next swift assault",
            "spin the howling wind into a tight funnel of air that tears through foes and accelerates rhythm",
            "call forth a whirling tempest around your steel so rising currents pull them in and quicken motion",
            "weave rushing gales into a fierce tornado that slices every shadow and sharpens your next deadly strike",
            "unleash a roaring spiral of cutting wind that disrupts their guard and keeps your fierce momentum flowing") { IsArea = true, Effect = SpellEffect.ShortenCooldowns },
        new BattleSkill("Phantom Tempest", 120, 215, 18f, 4,
            "step beyond the edge of mortal sight and unleash a relentless storm of twin wind blades that strike twice before the echo fades",
            "vanish into the rushing breeze like a fleeting ghost and carve through their defenses with rapid afterimages that land one extra fatal cut",
            "blur across the shattered floor faster than mortal eyes can follow while dancing currents mirror your steel for a devastating second phantom hit",
            "become the unseen hurricane inside this dark hall sweeping past every guard to deliver twin crescent slashes before they even hear the wind",
            "dash through the empty air as shadows trail behind your feet and let the howling squall double the fury of your sharpest blade") { IsArea = true, Effect = SpellEffect.PhantomDamage },
        new BattleSkill("Sever the Horizon", 185, 320, 23f, 5,
            "gather every breath of the howling sky into a single blinding flash of steel that tears cleanly across the distant horizon and leaves even the mightiest guardian cut in two",
            "ride the peak of the raging tempest at impossible speed until time itself seems completely frozen then draw your gleaming edge in one sweeping line that splits sky and earth",
            "silence the entire spire with the eerie calm before the storm then erupt into an unstoppable streak of emerald lightning that cleaves straight through the far edge of the world",
            "bind the fury of a thousand rushing gales onto your razor blade and surge forward like a falling star to slice cleanly across the dark skyline without leaving any trace",
            "let every gust across the shattered peaks answer your swift call as you vanish in a flash of wind and carve one final endless cut straight through fate and shadow") { Effect = SpellEffect.HorizonCritical, ReadingSeconds = 6f },
    };
}

