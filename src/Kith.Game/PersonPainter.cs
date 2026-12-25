using Kith.Sim.World;

namespace Kith.Game;

/// <summary>Which way a painted person is seen: toward the viewer, walking away, or from the side.</summary>
internal enum FigurePose
{
    Front,
    Back,
    Side,
}

/// <summary>What a painted person's hands are doing.</summary>
internal enum FigureHold
{
    /// <summary>At the sides, swinging if walking.</summary>
    None,

    /// <summary>The trade's tool held out.</summary>
    Tool,

    /// <summary>Both hands in front, carrying.</summary>
    Front,

    /// <summary>Arms hugged in against the cold.</summary>
    Hug,

    /// <summary>One palm raised, speaking — the manuscripts' gesture.</summary>
    Talk,

    /// <summary>
    /// ⭐ At a grave (A356, `cemetery-leftovers-art.md §4`): the hands clasped at the waist round a little posy, the head bowed — still,
    /// and turned to the stone by the map.
    /// </summary>
    Mourn,

    /// <summary>
    /// ⭐ The band waiting to be greeted (A425, `nomad-wave-art.md`; Joe's pick W1): one arm raised high over the head, the hand
    /// open, swung slowly out, upright and in — facing us. The other arm at the side.
    /// </summary>
    Wave,

    /// <summary>⭐ The minstrel playing at the tavern's door (A537): painted by hand, not here — see <c>VillageMap.MinstrelPainted.cs</c>.</summary>
    Play,
}

/// <summary>
/// Everything a painted person's picture depends on — and nothing else, so a figure is painted once for each of these
/// and kept (CLAUDE.md: nothing derivable rebuilt per frame).
/// </summary>
/// <param name="Id">The villager: their skin, hair, coif and colours fall from it, so a person keeps their look.</param>
/// <param name="Stage">Child, adult or elder.</param>
/// <param name="Trade">Their trade, or null for a labourer.</param>
/// <param name="Pose">Which way they are seen.</param>
/// <param name="Flip">Seen from the side, walking left.</param>
/// <param name="Hold">What their hands do.</param>
/// <param name="Walking">Mid-stride.</param>
/// <param name="ToolOut">The tool (or an elder's stick) in hand.</param>
/// <param name="Good">The good they carry most of, if any.</param>
/// <param name="Coat">In a coat (the cloak).</param>
/// <param name="Cart">Pushing the household's handcart.</param>
/// <param name="Cold">Going in out of the cold.</param>
/// <param name="Beat">
/// Which pose of a motion (A130, <c>villager-animation.md</c>, look B): 0 is the still picture A93 painted (a stride,
/// the palm raised, the tool held) — except a walker toward or away, whose feet, hem and hands step both ways since
/// Joe's play; walking, 1 is the other step; talking, 1 is the palm lowered; at work with a tool
/// that swings, 1 is the tool raised and 2 the stroke.
/// </param>
/// <param name="Dye">The cloak's dye, the household's (A143, <see cref="PersonPainter.CloakDyes"/>).</param>
/// <param name="Wool">The coat is a wool coat (W10; drawn as Joe's look B, A400): undyed oatmeal wool, a knitted cap in the household's dye.</param>
/// <param name="Paper">Bringing paper home from the library (A246): a few blank sheets in the hand.</param>
/// <param name="Posy">On the way to a grave or standing at it (A356): a little posy of primrose, dog-rose and daisy in the hand.</param>
/// <param name="Garden">
/// In the household's kitchen garden or on the way to it (A500, <c>garden-art.md §2</c>): the garden fork in hand whatever their trade —
/// the farmer's sowing basket and seed in spring, the fork's lift in autumn (<c>VillageMap.GardenWorkOf</c>).
/// </param>
/// <param name="Snare">
/// A hunter out to the fields or at them (A503, <c>wild-art.md §2.4</c>; 7E's <i>trapping</i>): the bow laid by for the snares — a coil
/// of them in hand on the way, crouched at the run to peg one down and draw its noose open.
/// </param>
/// <param name="Farm">
/// A herdsman at the farmyard's work (A506, <c>farmyard-art.md §2</c>; 7F): <see cref="FarmWork.Hens"/> feeding the hens — the crook laid
/// by for a basket of grain, the sower's reach and toss; <see cref="FarmWork.Slaughter"/> at the autumn's slaughter — a linen apron
/// over the gown and a basket of salt for the pork, the same reach and toss (<c>VillageMap.FarmWorkOf</c>). Nothing is killed in sight.
/// </param>
/// <param name="Pail">
/// Carrying the household's water pail (A473, <c>pail-art.md</c>; Joe's pick B, <i>"B, in the hand"</i>): the free hand closed on
/// its handle and held still, as paper is. The pail itself is the map's painting, hung from that hand (<c>VillageMap.Pail.cs</c>).
/// </param>
/// <param name="Harvest">
/// On harvest ground, or on the way to it or back (A622; Joe: <i>"villagers should only have their tools out when walking to/from/current
/// working a specific job"</i>): the axe for a tree, the pick for stone or iron, whatever their trade — a fisher sent for iron held the rod.
/// </param>
/// <param name="Skin">
/// Their skin's tone (A544, <see cref="SkinTones"/>) — a villager's is asked of the world, since a child takes after their parents;
/// −1, for a figure posed from a bare id, the tone that id has from outside.
/// </param>
internal readonly record struct FigureKey(
    int Id, LifeStage Stage, JobKind? Trade, FigurePose Pose, bool Flip, FigureHold Hold, bool Walking, bool ToolOut,
    Goods? Good, bool Coat, bool Cart, bool Cold, int Beat = 0, int Dye = 0, bool Paper = false, bool Posy = false, bool Wool = false,
    bool Pail = false, bool Garden = false, bool Snare = false, FarmWork Farm = FarmWork.None, int Skin = -1, HarvestTool Harvest = HarvestTool.None);

/// <summary>What harvest ground asks for in the hand (A622): nothing, the axe (a tree, a sapling) or the pick (stone, iron).</summary>
internal enum HarvestTool : byte
{
    None,
    Axe,
    Pick,
}

/// <summary>A herdsman's farmyard work (A506, 7F): none, feeding the hens, or salting at the autumn's slaughter.</summary>
internal enum FarmWork : byte
{
    None,
    Hens,
    Slaughter,

    /// <summary>⭐ 7G (A508, `kitchen-art.md §2.4`): milking — crouched at a cow or a goat, the crook laid by for a wooden pail at the feet.</summary>
    Milking,
}

/// <summary>A painted person: straight RGBA bytes, and where on them the feet stand.</summary>
internal sealed record PaintedFigure(int Width, int Height, byte[] Rgba, float FeetX, float FeetY);

/// <summary>
/// ⭐⭐ THE VILLAGERS PAINTED AS PEOPLE (A93, <c>specs/villager-art.md §3b</c>; Joe's pick, <i>"Yes, build E"</i>). A person
/// standing up on the top-down map, in the manner of a medieval illuminated manuscript: a long A-line gown in the trade's
/// colour pushed toward its pigment, sleeves of a second pigment on half of everyone, inked outlines and fold lines, a
/// rolled curly bob or a linen coif or a tailed hood or a red cap, pink cheeks, hose and pointed shoes, the tool in hand
/// at work, the load on the shoulder or in the arms, the coat a cloak with a pale fur collar, a soft shadow to the lower
/// right.
/// </summary>
/// <remarks>
/// <para>
/// <b>A port of the mock's painter</b> (<c>D:\Projects\brushes\villagers\illum.py</c>, outside git): the same parts in the
/// same order, in the same units — <c>h = 1</c> is the figure's height, the feet at <c>y = 0</c>, the crown at
/// <c>y = -1</c>, <c>x</c> to the right. A change to how a person looks is made there first and mocked on Joe's saves.
/// </para>
/// <para>
/// <b>Godot-free on purpose</b>: it fills polygons into a supersampled buffer of its own and hands back bytes, so the map
/// only turns them into a texture. ⚠️ <b>No sex is drawn — the sim has none</b> (<c>SimConfig</c>: <i>"villagers have
/// names and no sex"</i>); coifs, curls, gown lengths and colours fall by the id for everyone.
/// </para>
/// </remarks>
internal static partial class PersonPainter
{
    /// <summary>An adult is painted this many pixels tall; the map scales the picture to the zoom (with mipmaps).</summary>
    internal const int BakeHeight = 64;

    /// <summary>The supersample inside a figure's canvas.</summary>
    internal const int Supersample = 4;

    /// <summary>The canvas, in figure units: this wide and this tall, the feet this far in from its top left.</summary>
    internal const float CanvasW = 1.7f, CanvasH = 1.55f, FeetFromLeft = 0.85f, FeetFromTop = 1.32f;

    // ------------------------------------------------------------------ colours (sRGB bytes)
    internal readonly record struct Rgb(byte R, byte G, byte B)
    {
        internal static Rgb Hex(string hex)
        {
            int v = Convert.ToInt32(hex.TrimStart('#'), 16);
            return new Rgb((byte)(v >> 16), (byte)((v >> 8) & 0xff), (byte)(v & 0xff));
        }

        internal static Rgb F(float r, float g, float b) => new(Byte(r * 255f), Byte(g * 255f), Byte(b * 255f));

        internal Rgb Shade(float k) => new(Byte(R * k), Byte(G * k), Byte(B * k));

        internal Rgb Mix(Rgb o, float t) => new(Byte((R * (1 - t)) + (o.R * t)), Byte((G * (1 - t)) + (o.G * t)), Byte((B * (1 - t)) + (o.B * t)));

        private static byte Byte(float v) => (byte)Math.Clamp((int)MathF.Round(v), 0, 255);
    }

    internal static readonly Rgb Ink = Rgb.Hex("#2e221a");
    private static readonly Rgb Vermilion = Rgb.Hex("#c4432c");
    private static readonly Rgb Linen = Rgb.Hex("#f0ebdf");

    /// <summary>The farmyard's baskets (A506): the hens' grain, gold; the slaughter's salt, white.</summary>
    private static readonly Rgb HensGrain = Rgb.Hex("#d9b24a"), PorkSalt = Rgb.Hex("#f6f2ea");

    /// <summary>7F's goods carried (A506): the ham's fat rind, the dressed bird's pale skin, the eggs' cream and brown.</summary>
    private static readonly Rgb FlitchFat = Rgb.Hex("#e2c9a6");

    // ⭐ 7H (A511, `materials-art.md §2.6`): a plank's sawn end, wet clay's sheen, a roof tile's lit crown, a slate leaf's edge.
    private static readonly Rgb PlankEnd = Rgb.Hex("#e8c992"), ClayShine = Rgb.Hex("#c4ab92"), TileShine = Rgb.Hex("#e09a6c"), SlateLeaf = Rgb.Hex("#8a95a0");
    private static readonly Rgb PorkRind = Rgb.Hex("#f4e6d2"), EggCream = Rgb.Hex("#efe6cf"), EggBrown = Rgb.Hex("#c89a6a");
    /// <summary>
    /// ⭐ The cloak's dyes (A143, <c>specs/villager-art.md §9</c>; Joe: <i>"clothes should be available in different colors so
    /// villagers aren't all green"</i> → <i>"Yes, as recommended"</i>): seven a valley could make, muted to sit in the wash —
    /// madder, woad, weld, moss (A93's one cloak), a dull purple, walnut, undyed — in this order so that households founded one
    /// after another never share a dye (<see cref="VillageMap.CloakDyeOf"/>).
    /// </summary>
    internal static readonly Rgb[] CloakDyes = Hexes("#9a4a3c", "#4a6488", "#b8a050", "#56703f", "#6c5070", "#6e5238", "#9a948a");

    /// <summary>A dye's cloak colour; any number wraps round the seven.</summary>
    internal static Rgb CloakOf(int dye) => CloakDyes[((dye % CloakDyes.Length) + CloakDyes.Length) % CloakDyes.Length];
    internal static readonly Rgb Fur = Rgb.Hex("#ece4d0"); // internal for the groundskeeper probe's collar (A599)
    private static readonly Rgb ElderHood = Rgb.Hex("#7a5a40");
    private static readonly Rgb Shoe = Rgb.Hex("#26201c");
    private static readonly Rgb Belt = Rgb.Hex("#3e2a1e");
    private static readonly Rgb Wood = Rgb.Hex("#8a6038");
    private static readonly Rgb Iron = Rgb.Hex("#6e727a");

    /// <summary>The white of an eye (A544) — shown as far as the dot needs it to be seen against (<see cref="Darkness"/>): not at all on a pale face.</summary>
    private static readonly Rgb EyeWhite = Rgb.Hex("#f0e6d6");
    private static readonly Rgb Shiver = Rgb.Hex("#3a6ea8");
    private static readonly Rgb Basket = Rgb.Hex("#a8804a");

    // ⭐ The herbalist's (A345, `herbalist-art.md §6`): the sickle's blade, the trug's handle, the herbs, the remedy jar and its cover.
    private static readonly Rgb Blade = Rgb.Hex("#c2c8d0"), TrugHandle = Rgb.Hex("#7a5a32");
    private static readonly Rgb HerbLeaf = Rgb.Hex("#7f9a5a"), HerbFlower = Rgb.Hex("#8e7bb5"), HerbStem = Rgb.Hex("#5f7a42");
    internal static readonly Rgb RemedyJar = Rgb.Hex("#7a4a6e"), JarCover = Rgb.Hex("#e8dcc0");
    internal static readonly Rgb HerbalistHood = Rgb.Hex("#6c4a6e");

    /// <summary>The groundskeeper's yew (A354, `TradeGlyph`'s) and the posy's three flowers and its leaf (A356).</summary>
    internal static readonly Rgb GroundskeeperYew = Rgb.Hex("#3d584a");
    internal static readonly Rgb PosyPrimrose = Rgb.Hex("#e8cf5a"), PosyRose = Rgb.Hex("#e08aa2"), PosyDaisy = Rgb.Hex("#f4f0e4"), PosyLeaf = Rgb.Hex("#6f8f4a");

    /// <summary>A clod of grave earth on the spade, thrown, or tipped back (A356).</summary>
    internal static readonly Rgb Clod = Rgb.Hex("#5a4029");
    private static readonly Rgb OarBlade = Rgb.Hex("#b08a5a");

    // ⭐ The cask (A203): the yard's casks' oak and iron (`VillageMap.Yards` Timber, YardIron), so ale looks the same carried and stood.
    private static readonly Rgb Oak = Rgb.Hex("#8a6440");
    private static readonly Rgb OakEnd = Rgb.Hex("#b08a5e");
    private static readonly Rgb Hoop = Rgb.Hex("#4b4e54");

    // ⭐ Paper from the library (A246, `library-paper-art.md §4`): a little brighter than the linen, which the wash takes down.
    private static readonly Rgb Sheet = Rgb.Hex("#faf4e4");

    private static readonly Rgb[] Pigments = Hexes("#c4432c", "#33529e", "#3f8458", "#c87a86", "#c99a3c", "#e6dcc4", "#8e2e3c", "#5f7aa8");

    /// <summary>
    /// ⭐ The skin tones (A544, <c>specs/villager-art.md §3c</c>), palest to darkest, <see cref="SkinTones.Count"/> of them: even steps of
    /// lightness from 87 down to 25 of 100, rosy and golden by turns, each at least 8 ΔE from the next. They were six, three of them
    /// pale and the darkest a middling brown.
    /// </summary>
    internal static readonly Rgb[] Skins = Hexes("#f2d6b8", "#eac1a6", "#d8b086", "#cd9a79", "#b78757", "#a06e48", "#905d42", "#785130", "#684230", "#503727");
    private static readonly Rgb[] Hairs = Hexes("#d2aa5c", "#b07a3a", "#a0522d", "#c06a30", "#5a3a22", "#3a2a1c", "#2a2220", "#e0c070");

    /// <summary>The browns and the black of <see cref="Hairs"/>; the other five are blond or red.</summary>
    private static readonly Rgb[] DarkHairs = Hexes("#5a3a22", "#3a2a1c", "#2a2220");

    /// <summary>The first of the four darkest tones, on which blond and red hair are rare (A545, Joe: <i>"blond and red hair should be rare on the darkest tones"</i>).</summary>
    internal const int FairHairRareFrom = 6;

    /// <summary>How many of those the dice gave blond or red keep it: five colours of eight are, so one in ten is left.</summary>
    internal const float FairHairKept = 0.16f;

    /// <summary>
    /// ⭐ Pure (A545): a person's hair before it greys — by the id, as it always was, but on the darkest tones most of the blond and the
    /// red are dark instead, by a hash of their own. Everybody else keeps the hair they had.
    /// </summary>
    internal static Rgb HairOf(FigureKey f)
    {
        Rgb hair = Pick(f.Id, "hair", Hairs);
        return f.Skin < FairHairRareFrom || !IsFair(hair) || Hash01(f.Id, "hair-fair") < FairHairKept ? hair : Pick(f.Id, "hair-dark", DarkHairs);
    }

    /// <summary>Pure: blond or red.</summary>
    internal static bool IsFair(Rgb hair) => Array.IndexOf(DarkHairs, hair) < 0;

    private static readonly Rgb[] Greys = Hexes("#d6d0c6", "#bcb6aa", "#ece8e0");
    private static readonly Rgb[] Hoses = Hexes("#8c8c92", "#70707a", "#5e6478", "#7a6a5a", "#9a4a3a", "#4a4a52");
    private static readonly Rgb[] ChildCloth = Hexes("#3f6aa8", "#c4562c", "#4f8a5a", "#c88a3c", "#b06a7a");

    internal enum Head
    {
        Bare,
        Coif,
        CoifCap,
        Liripipe,
        Kerchief,
        RedCap,
        Straw,
        Bucket,
        Felt,
        Chaperon,
        Scholar,
        Veiled,
    }

    internal enum Tool
    {
        None,
        Fork,
        Spade,
        Axe,
        Hammer,
        Rod,
        Bow,
        Pick,
        Crook,
        Peel,
        Saw,
        Book,
        Basket,
        Stick,

        /// <summary>The brewer's mash oar: a pole taller than the head, a slotted wooden blade at its foot (A203).</summary>
        Oar,

        /// <summary>The herbalist's sickle (A345, `herbalist-art.md §6.2`): a short handle, a curved blade.</summary>
        Sickle,

        /// <summary>The groundskeeper's rake (A356): a long haft, a wooden head with iron teeth — swapped in for the spade to tend.</summary>
        Rake,
        Smoker,

        /// <summary>The herdsman's hand shears (A409, Joe's H2): a spring bow and two blades — swapped in for the crook to shear.</summary>
        Shears,

        /// <summary>The trapper's snares (A503): a coil of cord in hand; at the run, a peg driven and a noose drawn open beside it.</summary>
        Snare,

        /// <summary>⭐ The herdsman's milking pail (A508): a staved wooden pail — set down at the beast and milked into, or hung from the hand.</summary>
        MilkPail,
    }

    private enum Length
    {
        Ankle,
        Calf,
        Knee,
    }

    private readonly record struct TradeLook(Rgb Colour, Head Head, Tool Tool, Length Length, Rgb? Apron = null, Rgb? Hood = null, bool Cloth = false);

    /// <summary>
    /// The trades as the mocks drew them (<c>villager-art.md §3b</c>): <see cref="TradeGlyph.ColourOf"/>'s colour (the
    /// gown's, pushed toward its pigment), the head, the tool, the gown's length. ⚠️ The teacher's colour is held here
    /// (A90 call 4) until the systems lane gives the trade one of its own; the farmer's is lifted from the glyph's near-black
    /// so the gown has folds to show.
    /// </summary>
    /// <summary>A trade's hat and tool by name, for the probe (A497: the beekeeper's veil and smoker).</summary>
    internal static string HeadAndToolOf(JobKind trade) => $"{LookOf(trade).Head} {LookOf(trade).Tool}";

    private static TradeLook LookOf(JobKind? trade) => trade switch
    {
        JobKind.Forager => new(Rgb.F(0.82f, 0.35f, 0.38f), Head.Coif, Tool.Basket, Length.Calf),
        JobKind.Forester => new(Rgb.Hex("#2f6b3a"), Head.Liripipe, Tool.Spade, Length.Knee, Hood: Rgb.Hex("#3f7a44")),
        JobKind.Woodcutter => new(Rgb.F(0.88f, 0.55f, 0.24f), Head.Bare, Tool.Axe, Length.Knee),
        JobKind.Marketer => new(Rgb.Hex("#c98f4a"), Head.Kerchief, Tool.Basket, Length.Calf),
        JobKind.Builder => new(Rgb.F(0.72f, 0.76f, 0.82f), Head.RedCap, Tool.Hammer, Length.Knee),
        JobKind.Farmer => new(Rgb.Hex("#6a5038"), Head.Straw, Tool.Fork, Length.Knee),
        JobKind.Fisher => new(Rgb.Hex("#2f5f7a"), Head.Bucket, Tool.Rod, Length.Knee),
        JobKind.Hunter => new(Rgb.Hex("#6a7a3f"), Head.Liripipe, Tool.Bow, Length.Knee, Hood: Rgb.Hex("#5a7a3a")),
        JobKind.Smith => new(Rgb.F(0.42f, 0.44f, 0.50f), Head.Bare, Tool.Hammer, Length.Knee, Apron: Rgb.Hex("#6a4a34")),
        JobKind.Quarrier => new(Rgb.F(0.66f, 0.62f, 0.54f), Head.CoifCap, Tool.Pick, Length.Knee),
        JobKind.Miner => new(Rgb.F(0.64f, 0.40f, 0.28f), Head.CoifCap, Tool.Pick, Length.Knee),
        JobKind.Miller => new(Rgb.F(0.86f, 0.82f, 0.70f), Head.Coif, Tool.None, Length.Calf, Apron: Linen),
        JobKind.Baker => new(Rgb.F(0.72f, 0.48f, 0.24f), Head.Coif, Tool.Peel, Length.Calf, Apron: Linen),
        JobKind.Herdsman => new(Rgb.Hex("#8a4b32"), Head.Felt, Tool.Crook, Length.Calf),
        JobKind.Merchant => new(Rgb.Hex("#5f6f8c"), Head.Chaperon, Tool.None, Length.Ankle),
        JobKind.Tailor => new(Rgb.F(0.40f, 0.52f, 0.34f), Head.Bare, Tool.None, Length.Ankle),
        JobKind.Carpenter => new(Rgb.F(0.78f, 0.60f, 0.38f), Head.RedCap, Tool.Saw, Length.Knee),
        JobKind.Teacher => new(Rgb.Hex("#4a5ea8"), Head.Scholar, Tool.Book, Length.Ankle),

        // ⭐ W3's two (A203, `tavern-figures-art.md`; Joe: "All as recommended"): the brewer in the smith's leather apron
        // with the mash oar — parted from the baker's white apron and coif at every zoom; the keeper to the ankle, a linen
        // cloth over one shoulder.
        JobKind.Brewer => new(Rgb.Hex("#9a5e14"), Head.Bare, Tool.Oar, Length.Calf, Apron: Rgb.Hex("#6a4a34")),
        JobKind.TavernKeeper => new(Rgb.Hex("#8a2f3e"), Head.Bare, Tool.None, Length.Ankle, Apron: Linen, Cloth: true),

        // ⭐ W6 piece 2's (A345, `herbalist-art.md §6.1`; Joe: "All as recommended"): the trade's lavender to the calf and a plum
        // hood — the forester's and the hunter's shape in a colour nobody else wears — and the sickle.
        JobKind.Herbalist => new(Rgb.Hex("#8b78a6"), Head.Liripipe, Tool.Sickle, Length.Calf, Hood: HerbalistHood),

        // ⭐ W4's keeper (A356, `cemetery-leftovers-art.md` call 6 A; Joe: "All as recommended"): the trade's yew to the calf, a dark
        // felt hat, the spade.
        JobKind.Groundskeeper => new(GroundskeeperYew, Head.Felt, Tool.Spade, Length.Calf),

        // ⭐ 7B's priest (A493, `chapel-art.md`): a robe to the ankle, bare head — painted dark and plain in `Who` (`PriestRobe`),
        // not pushed to a pigment as a trade's colour is, with a pale stole (`Stole`). The colour here is the trade's, as the glyph's.
        JobKind.Priest => new(Rgb.Hex("#3b3548"), Head.Bare, Tool.None, Length.Ankle),

        // ⭐ 7C's beekeeper (`orchards-bees.md §8`) — a STAND-IN until the art lane draws them: a pale smock against the stings, hooded.
        JobKind.Beekeeper => new(Rgb.Hex("#d8cfae"), Head.Veiled, Tool.Smoker, Length.Ankle),

        // ⭐ 7G's two (`kitchen.md §8`) — STAND-INS until the art lane draws them: the dairy hand in a coif and a linen apron, the smoker
        // in a felt hat with a stick for the fire.
        JobKind.DairyHand => new(Rgb.Hex("#c9b27a"), Head.Coif, Tool.None, Length.Calf, Apron: Linen),
        JobKind.Smoker => new(Rgb.Hex("#6b5a4c"), Head.Felt, Tool.Stick, Length.Knee),

        // ⭐ 7H's four (A511, `materials-art.md §2.6`) in their trades' colours: the sawyer in a felt hat with the long saw over his
        // shoulder; the mason in a coif and a leather apron with his mallet; the clay digger bare-headed, kilted short, with his spade;
        // the potter in a coif and a clay-stained apron, his hands free. They work indoors (A139), so this is how they walk to it.
        JobKind.Sawyer => new(Rgb.Hex("#b08a5a"), Head.Felt, Tool.Saw, Length.Knee),
        JobKind.Mason => new(Rgb.Hex("#8d8a82"), Head.Coif, Tool.Hammer, Length.Knee, Apron: Rgb.Hex("#6a4a34")),
        JobKind.ClayDigger => new(Rgb.Hex("#7d6248"), Head.Bare, Tool.Spade, Length.Knee),
        JobKind.Potter => new(Rgb.Hex("#9c5638"), Head.Coif, Tool.None, Length.Calf, Apron: Rgb.Hex("#a8875e")),
        _ => new(Rgb.Hex("#a89a80"), Head.Bare, Tool.None, Length.Knee),
    };

    /// <summary>A good's colour in a person's hands (<see cref="GoodsPalette"/>'s, as pigments).</summary>
    private static Rgb GoodColour(Goods good) => good switch
    {
        Goods.Produce => Rgb.Hex("#c8453e"),
        Goods.Logs => Rgb.Hex("#7a5a38"),
        Goods.Firewood => Rgb.Hex("#9a7448"),
        Goods.Stone => Rgb.Hex("#a8a8a6"),
        Goods.Tools => Rgb.F(0.72f, 0.76f, 0.82f),
        Goods.Iron => Rgb.Hex("#8a5a48"),
        Goods.Fish => Rgb.Hex("#8cb0c8"),
        Goods.Meat => Rgb.Hex("#a8343a"),
        Goods.Leather => Rgb.Hex("#9a7048"),
        Goods.Wheat => Rgb.Hex("#dcb84e"),
        Goods.Barley => Rgb.Hex("#cbbb7c"), // W7: the painted ripe barley's straw, Joe's on the art lane (A162/A163)
        Goods.Rye => Rgb.Hex("#b4a06a"), // 7D (A500): the painted ripe rye's buff straw, GoodsPalette's
        Goods.Cabbage => Rgb.Hex("#c8dca8"), // 7D's garden (A500): what shows in the basket — a cabbage's pale heart,
        Goods.Onions => Rgb.Hex("#c88c48"),  // the onions' gold, the carrots' orange, the turnips' white, the pods' green
        Goods.Carrots => Rgb.Hex("#e07a32"),
        Goods.Turnips => Rgb.Hex("#ebe0e6"),
        Goods.Beans => Rgb.Hex("#8fae52"),
        Goods.Nuts => Rgb.Hex("#8a6236"), // 7E's wild kinds (A503): their icons' own colours, GoodsPalette's
        Goods.Roots => Rgb.Hex("#b08a5e"),
        Goods.Venison => Rgb.Hex("#8e2f2a"),
        Goods.Boar => Rgb.Hex("#6a3e30"),
        Goods.Rabbit => Rgb.Hex("#a8968a"),
        Goods.Wildfowl => Rgb.Hex("#7a7e4e"),
        Goods.Pork => Rgb.Hex("#c06a62"), // 7F's farmyard goods (A506): the icons' own colours, GoodsPalette's
        Goods.Chicken => Rgb.Hex("#d8b890"),
        Goods.Eggs => Rgb.Hex("#efe6cf"),
        Goods.Milk => Rgb.Hex("#f2efe4"),
        Goods.Cheese => Rgb.Hex("#e0b84a"),
        Goods.SmokedMeat => Rgb.Hex("#7a3b26"),
        Goods.SmokedFish => Rgb.Hex("#a8703a"),
        Goods.Planks => Rgb.Hex("#c9a26b"), // 7H (A511): the palette's colours
        Goods.CutStone => Rgb.Hex("#d2ccbf"),
        Goods.Clay => Rgb.Hex("#8f6f52"),
        Goods.Bricks => Rgb.Hex("#a04a32"),
        Goods.RoofTiles => Rgb.Hex("#b8623c"),
        Goods.Slate => Rgb.Hex("#56606b"),
        Goods.IronTools => Rgb.F(0.50f, 0.52f, 0.58f),
        Goods.Flour => Linen,
        Goods.Bread => Rgb.Hex("#b87a3a"),
        Goods.Hay => Rgb.Hex("#ccbc6a"),
        Goods.Clothing => Rgb.Hex("#56703f"),
        Goods.Herbs => HerbLeaf,
        Goods.Remedy => RemedyJar,
        Goods.Apples => Rgb.Hex("#b8402e"),
        Goods.Pears => Rgb.Hex("#b9b24a"),
        Goods.Cherries => Rgb.Hex("#7a1f2b"),
        Goods.Honey => Rgb.Hex("#d9a21f"),
        _ => Rgb.Hex("#b4b4b4"),
    };

    /// <summary>Carried on the shoulder or the back, leaving the hands free.</summary>
    internal static bool OnTheShoulder(Goods good) => good is Goods.Logs or Goods.Firewood or Goods.Wheat or Goods.Barley or Goods.Rye or Goods.Hay
        or Goods.Flour or Goods.Meat or Goods.Venison or Goods.Boar or Goods.Rabbit or Goods.Wildfowl or Goods.Pork or Goods.Chicken
        or Goods.Tools or Goods.IronTools

        // ⭐ 7G (A508): milk on a yoke across both shoulders, the smoked goods hung from the shoulder — cheese is held in the arms.
        or Goods.Milk or Goods.SmokedMeat or Goods.SmokedFish

        // ⭐ 7H (A511): planks on the shoulder, bricks in a hod on it — cut stone, clay, roof tiles and slate are held in the arms.
        or Goods.Planks or Goods.Bricks;

    /// <summary>Whether a trade has a tool to hold out at work.</summary>
    internal static bool HasATool(JobKind? trade, LifeStage stage) =>
        stage == LifeStage.Adult && LookOf(trade).Tool != Tool.None;

    // ------------------------------------------------------------------ who: the person, from their id
    private sealed class Who
    {
        internal Rgb Skin, Hair, Hose, Gown, Sleeve;
        internal Head Head;
        internal Tool Tool;
        internal Length Length;
        internal Rgb? Apron, Hood;
        internal float K = 1f, HeadK = GrownHead, Stoop, Sway;
        internal bool CoatOn, CartOn, Cold, Elder, Cloth, Paper, Wool;

        /// <summary>The priest (A493): the dark robe, its sleeves the same cloth, the head always bare, the stole.</summary>
        internal bool Priest;

        /// <summary>A473: the water pail's handle in the free hand — only with that hand free, and not with paper in it.</summary>
        internal bool Pail;

        /// <summary>The household's dye (A143) — the cloak's colour, and the wool coat's cap when the coat itself is undyed (A400).</summary>
        internal Rgb Dyed;

        /// <summary>What the basket holds (A506): the hens' grain or the slaughter's salt; null, the sower's green seed.</summary>
        internal Rgb? Holds;

        /// <summary>A356: the posy in the hand, the head bowed at a grave, and a clod of earth on the spade.</summary>
        internal bool Posy, Bowed, Clod, ShearsOpen;

        /// <summary>Something held still in the free hand while walking — paper (A246), a posy (A356) or the pail's handle (A473).</summary>
        internal bool InHand => Paper || Posy || Pail;

        /// <summary>The rod's own short line hanging from its tip (A93); the cast's beats leave it to the map (A277).</summary>
        internal bool RodLine = true;

        /// <summary>The rod in hand; laid by while the net is thrown (A277).</summary>
        internal bool RodShown = true;

        /// <summary>The cloak's colour — the household's dye (A143).</summary>
        internal Rgb Cloak;
        internal Goods? Good;

        internal Who(FigureKey f)
        {
            int i = f.Id;
            TradeLook look = LookOf(f.Trade);
            Skin = SkinOf(f);
            Hair = HairOf(f);
            Hose = Pick(i, "hose", Hoses);
            Gown = Pigment(look.Colour);
            Sleeve = Hash01(i, "kirtle") < 0.5f ? Pick(i, "sleeve", Pigments) : Gown.Shade(0.86f);
            if (Sleeve == Gown)
            {
                Sleeve = Gown.Shade(0.86f);
            }

            Length = look.Length == Length.Knee && Hash01(i, "len") < 0.3f ? Length.Calf : look.Length;
            Head = look.Head;
            Tool = look.Tool;
            if (Head == Head.Bare)
            {
                float r = Hash01(i, "head");
                Head = r < 0.22f ? Head.Coif : r < 0.34f ? Head.RedCap : Head.Bare;
            }

            Apron = look.Apron;
            Hood = look.Hood;
            Cloth = look.Cloth;
            Sway = (Hash01(i, "sway") - 0.5f) * 0.04f;
            if (f.Stage == LifeStage.Child)
            {
                K = HeightOf(LifeStage.Child);
                HeadK = ChildsHead;
                Gown = Pick(i, "childcloth", ChildCloth);
                Sleeve = Gown.Shade(0.86f);
                Head = Head.Bare;
                Tool = Tool.None;
                Apron = null;
                Hood = null;
                Cloth = false;
                Length = Length.Knee;
            }
            else if (f.Stage == LifeStage.Elder)
            {
                Elder = true;
                K = HeightOf(LifeStage.Elder);
                Stoop = 0.05f;
                Hair = Pick(i, "grey", Greys);
                Head = Head.Liripipe;
                Hood = ElderHood;
                Tool = Tool.Stick;
                Gown = Gown.Mix(Rgb.Hex("#6a5a4e"), 0.40f);
                Sleeve = Gown.Shade(0.86f);
                Length = Length.Ankle;
            }

            // ⭐ The priest (A493, Joe's P1): one dark cloth, robe and sleeves, never pushed to a pigment (which made the trade's
            // aubergine a bright violet); the head bare whatever the hash or the years would put on it — an elder keeps the stick.
            if (f.Trade == JobKind.Priest && f.Stage != LifeStage.Child)
            {
                Priest = true;
                Gown = PriestRobe;
                Sleeve = Gown.Shade(0.86f);
                Head = Head.Bare;
                Hood = null;
            }

            // ⭐ In the kitchen garden (A500, `garden-art.md §2`): the garden fork, whatever the trade — an elder's stick laid by for it.
            if (f.Garden && f.Stage != LifeStage.Child)
            {
                Tool = Tool.Fork;
            }

            // ⭐ On harvest ground (A622): the axe or the pick, whatever the trade — an elder keeps their stick, as at every work but the rod's.
            if (f.Harvest != HarvestTool.None && f.Stage == LifeStage.Adult)
            {
                Tool = f.Harvest == HarvestTool.Axe ? Tool.Axe : Tool.Pick;
            }

            // ⭐ Trapping by the fields (A503, `wild-art.md §2.4`): the bow laid by for the snares, crouched at the run to set one.
            if (f.Snare && f.Stage != LifeStage.Child)
            {
                Tool = Tool.Snare;
                if (f.Hold == FigureHold.Tool && !f.Walking && f.Beat is SnareSet or SnarePull)
                {
                    Stoop = SnareStoop;
                }
            }

            // ⭐ The farmyard (A506, `farmyard-art.md §2`): feeding the hens, the crook laid by for a basket of grain; at the autumn's
            // slaughter, a linen apron and a basket of salt for the pork — the sower's reach and toss for both (the map's phrase).
            // ⭐ The milking (A508, `kitchen-art.md §2.4`): the crook laid by for the pail, crouched at the beast while the hands draw.
            if (f.Farm == FarmWork.Milking && f.Stage != LifeStage.Child)
            {
                Tool = Tool.MilkPail;
                if (f.Hold == FigureHold.Tool && !f.Walking && f.Beat is MilkPull or MilkStrip)
                {
                    Stoop = MilkStoop;
                }
            }
            else if (f.Farm != FarmWork.None && f.Stage != LifeStage.Child)
            {
                Tool = Tool.Basket;
                Holds = f.Farm == FarmWork.Hens ? HensGrain : PorkSalt;
                if (f.Farm == FarmWork.Slaughter)
                {
                    Apron = Linen;
                }
            }

            // An elder at the dock casts with the rod, not the stick (A277; the map keys them so only while fishing).
            if (Elder && f.Hold == FigureHold.Tool && LookOf(f.Trade).Tool == Tool.Rod)
            {
                Tool = Tool.Rod;
            }

            // The wedge's mallet in the pick's place (A282), and the maul in the axe's at the block (A292).
            if (Tool is Tool.Pick or Tool.Axe && f.Beat is MalletRaise or MalletStrike)
            {
                Tool = Tool.Hammer;
            }

            // The sower's basket in the fork's place, the herdsman's fork in the crook's (A297).
            if (Tool == Tool.Fork && f.Beat is SowReach or SowToss)
            {
                Tool = Tool.Basket;
            }

            if (Tool == Tool.Crook && f.Beat is HayLift or HayPitch)
            {
                Tool = Tool.Fork;
            }

            // ⭐ The herdsman shearing (A409, Joe's H2, `warm-clothing.md §8` item 3): the shears in the crook's place, bent over the
            // sheep at his side.
            if (Tool == Tool.Crook && f.Beat is ShearOpen or ShearSnip)
            {
                Tool = Tool.Shears;
                ShearsOpen = f.Beat == ShearOpen;
                if (f.Hold == FigureHold.Tool && !f.Walking)
                {
                    Stoop = ShearStoop;
                }
            }

            // The forester's axe for felling, in the spade's place (A296).
            if (Tool == Tool.Spade && f.Beat is FellRaise or FellStrike or FellRest)
            {
                Tool = Tool.Axe;
            }

            // ⭐ The herbalist bent into the cut (A345, §6.2 A): the forager's bend, deeper — reached down, and the cut drawn back.
            if (Tool == Tool.Sickle && f.Hold == FigureHold.Tool && !f.Walking && f.Beat is 1 or 2)
            {
                Stoop = SickleStoop;
            }

            // ⭐ The groundskeeper (A356): the rake swapped in for the spade to tend; bent into the dig, the fill and the rake's reach.
            if (Tool == Tool.Spade && f.Beat is RakeReach or RakePull)
            {
                Tool = Tool.Rake;
            }

            if (f.Hold == FigureHold.Tool && !f.Walking && DigStoop(f.Beat) is float bent and > 0f)
            {
                Stoop = bent;
            }

            Clod = Tool == Tool.Spade && f.Hold == FigureHold.Tool && ClodOnTheSpadeAt(f.Beat) is not null;

            RodLine = f.Beat < RodBack;
            RodShown = f.Beat != NetThrow;
            CoatOn = f.Coat;
            Wool = f.Coat && f.Wool;
            Dyed = CloakOf(f.Dye);

            // ⭐ W10, Joe's look B (A398, A400): a wool coat is the wool's own undyed oatmeal; the dye goes to the knitted cap.
            Cloak = Wool ? WoolCloth : Dyed;
            CartOn = f.Cart;
            Cold = f.Cold;
            Paper = f.Paper && f.Hold != FigureHold.Front; // both arms full: nothing in the hand
            Posy = f.Posy && !Paper && f.Hold is FigureHold.None or FigureHold.Mourn;
            Pail = f.Pail && !Paper && f.Hold == FigureHold.None; // as VillageMap.PailPlaceOf hangs it in the hand
            Bowed = f.Hold == FigureHold.Mourn;
            Good = f.Good;
        }
    }

    // ------------------------------------------------------------------ the canvas
    private sealed class Canvas
    {
        internal readonly int W, H;
        internal readonly float S;
        internal readonly uint[] Px; // 0xAABBGGRR, opaque or empty
        internal readonly float InkW;
        internal readonly bool Detail, Face;
        internal bool Flip;

        /// <summary>While set, every point is turned this many degrees (clockwise on screen) about a point first — a tool swung (A130).</summary>
        internal (float Cx, float Cy, float Cos, float Sin)? Turn;

        internal Canvas(float pxH)
        {
            S = pxH * Supersample;
            W = (int)(CanvasW * S) + 2;
            H = (int)(CanvasH * S) + 2;
            Px = new uint[W * H];
            InkW = MathF.Max(1f, MathF.Round(Supersample * Math.Clamp(pxH / 70f, 0.3f, 0.75f)));
            Detail = pxH >= 24f;
            Face = pxH >= 30f;
        }

        private (float X, float Y) P(float x, float y)
        {
            if (Turn is (float cx, float cy, float cos, float sin))
            {
                float dx = x - cx, dy = y - cy;
                x = cx + (dx * cos) - (dy * sin);
                y = cy + (dx * sin) + (dy * cos);
            }

            return ((FeetFromLeft + (Flip ? -x : x)) * S, (FeetFromTop + y) * S);
        }

        internal void TurnAbout((float X, float Y) about, float degrees)
        {
            float a = degrees * MathF.PI / 180f;
            Turn = (about.X, about.Y, MathF.Cos(a), MathF.Sin(a));
        }

        /// <summary>Fills a polygon given in figure units, even-odd, sampling at pixel centres.</summary>
        internal void Fill(ReadOnlySpan<(float X, float Y)> pts, Rgb c)
        {
            int n = pts.Length;
            if (n < 3)
            {
                return;
            }

            Span<float> xs = n <= 64 ? stackalloc float[n] : new float[n];
            Span<float> ys = n <= 64 ? stackalloc float[n] : new float[n];
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int k = 0; k < n; k++)
            {
                (xs[k], ys[k]) = P(pts[k].X, pts[k].Y);
                minY = MathF.Min(minY, ys[k]);
                maxY = MathF.Max(maxY, ys[k]);
            }

            uint colour = 0xff000000u | ((uint)c.B << 16) | ((uint)c.G << 8) | c.R;
            int y0 = Math.Max(0, (int)MathF.Floor(minY));
            int y1 = Math.Min(H - 1, (int)MathF.Ceiling(maxY));
            Span<float> cross = n <= 64 ? stackalloc float[n] : new float[n];
            for (int y = y0; y <= y1; y++)
            {
                float sy = y + 0.5f;
                int m = 0;
                for (int k = 0, j = n - 1; k < n; j = k++)
                {
                    float ya = ys[j], yb = ys[k];
                    if ((ya <= sy && yb > sy) || (yb <= sy && ya > sy))
                    {
                        cross[m++] = xs[j] + ((sy - ya) / (yb - ya) * (xs[k] - xs[j]));
                    }
                }

                if (m < 2)
                {
                    continue;
                }

                cross[..m].Sort();
                for (int a = 0; a + 1 < m; a += 2)
                {
                    int xa = Math.Max(0, (int)MathF.Ceiling(cross[a] - 0.5f));
                    int xb = Math.Min(W - 1, (int)MathF.Floor(cross[a + 1] - 0.5f));
                    int row = y * W;
                    for (int x = xa; x <= xb; x++)
                    {
                        Px[row + x] = colour;
                    }
                }
            }
        }

        /// <summary>A filled shape with its ink round the edge — every shape in a manuscript is outlined.</summary>
        internal void Poly(ReadOnlySpan<(float X, float Y)> pts, Rgb c, bool ink = true)
        {
            Fill(pts, c);
            if (!ink)
            {
                return;
            }

            // the pen round the edge: a quad along each side and one round joint at each corner
            float w = InkW / S;
            for (int k = 0; k < pts.Length; k++)
            {
                Quad(pts[k], pts[(k + 1) % pts.Length], w, Ink);
                Dot(pts[k].X, pts[k].Y, w / 2f, Ink);
            }
        }

        internal void Ell(float x, float y, float rx, float ry, Rgb c, int n = 32, bool ink = true)
        {
            Span<(float, float)> pts = stackalloc (float, float)[n];
            for (int k = 0; k < n; k++)
            {
                float t = MathF.Tau * k / n;
                pts[k] = (x + (rx * MathF.Cos(t)), y + (ry * MathF.Sin(t)));
            }

            Poly(pts, c, ink);
        }

        /// <summary>A straight piece of pen, as a quad and round ends; the width in figure units.</summary>
        internal void Segment((float X, float Y) a, (float X, float Y) b, float w, Rgb c)
        {
            Quad(a, b, w, c);
            Dot(a.X, a.Y, w / 2f, c);
            Dot(b.X, b.Y, w / 2f, c);
        }

        /// <summary>A straight band of width <paramref name="w"/> from a to b, square-ended.</summary>
        private void Quad((float X, float Y) a, (float X, float Y) b, float w, Rgb c)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            float len = MathF.Sqrt((dx * dx) + (dy * dy));
            if (len < 1e-6f)
            {
                return;
            }

            float h = w / 2f;
            float nx = -dy / len * h, ny = dx / len * h;
            Span<(float, float)> q = stackalloc (float, float)[4];
            q[0] = (a.X + nx, a.Y + ny);
            q[1] = (b.X + nx, b.Y + ny);
            q[2] = (b.X - nx, b.Y - ny);
            q[3] = (a.X - nx, a.Y - ny);
            Fill(q, c);
        }

        private void Dot(float x, float y, float r, Rgb c)
        {
            if (r * S < 0.75f)
            {
                return;
            }

            Span<(float, float)> pts = stackalloc (float, float)[10];
            for (int k = 0; k < 10; k++)
            {
                float t = MathF.Tau * k / 10;
                pts[k] = (x + (r * MathF.Cos(t)), y + (r * MathF.Sin(t)));
            }

            Fill(pts, c);
        }

        /// <summary>A pen line through points, inked round unless told not to; round joints.</summary>
        internal void Line(ReadOnlySpan<(float X, float Y)> pts, Rgb c, float w, bool ink = true)
        {
            if (ink)
            {
                float wi = w + (2f * InkW / S);
                for (int k = 0; k + 1 < pts.Length; k++)
                {
                    Segment(pts[k], pts[k + 1], wi, Ink);
                }
            }

            for (int k = 0; k + 1 < pts.Length; k++)
            {
                Segment(pts[k], pts[k + 1], w, c);
            }
        }

        internal void Limb((float, float) a, (float, float) b, float w, Rgb c, bool ink = true) => Line(new[] { a, b }, c, w, ink);

        /// <summary>A bare pen stroke — fold lines, strings: no ink round it, no round ends.</summary>
        internal void Stroke((float X, float Y) a, (float X, float Y) b, Rgb c, float w)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            float len = MathF.Sqrt((dx * dx) + (dy * dy));
            if (len < 1e-6f)
            {
                return;
            }

            Quad(a, b, MathF.Max(w, 0.9f / S), c);
        }

        internal void Arc(float cx, float cy, float r, float a0, float a1, Rgb c, float w, bool ink = true, int n = 16)
        {
            var pts = new (float, float)[n + 1];
            for (int k = 0; k <= n; k++)
            {
                float a = (a0 + ((a1 - a0) * k / n)) * MathF.PI / 180f;
                pts[k] = (cx + (r * MathF.Cos(a)), cy + (r * MathF.Sin(a)));
            }

            Line(pts, c, w, ink);
        }
    }

    // ------------------------------------------------------------------ the parts (illum.py, in order)
    private static readonly Dictionary<Length, float> Hem = new() { [Length.Ankle] = -0.05f, [Length.Calf] = -0.15f, [Length.Knee] = -0.29f };

    /// <summary>
    /// ⭐ The garden's lift in the arms (A500, `garden-art.md §2`): a basket heaped with it — two cabbages, golden onions, carrots
    /// with their tops out over the rim, white turnips purple at the crown, a heap of pods.
    /// </summary>
    private static void CarriedVegetables(Canvas c, Goods g, float x0, Rgb col)
    {
        c.Ell(x0, -0.52f, 0.13f, 0.075f, Basket);
        switch (g)
        {
            case Goods.Cabbage:
                foreach (float s in new[] { -0.048f, 0.048f })
                {
                    c.Ell(x0 + s, -0.575f, 0.056f, 0.05f, Rgb.Hex("#5f8a68"));
                    c.Ell(x0 + s + 0.004f, -0.578f, 0.03f, 0.026f, col, n: 16, ink: false);
                }

                break;
            case Goods.Onions:
            case Goods.Turnips:
                foreach ((float fx, float fy) in new[] { (-0.07f, -0.565f), (0f, -0.575f), (0.07f, -0.565f), (-0.035f, -0.605f), (0.035f, -0.605f) })
                {
                    c.Ell(x0 + fx, fy, 0.032f, 0.03f, col);
                    if (g == Goods.Turnips)
                    {
                        c.Ell(x0 + fx, fy - 0.012f, 0.026f, 0.012f, Rgb.Hex("#9a5a8a"), n: 12, ink: false);
                    }
                }

                break;
            case Goods.Carrots:
                foreach (float s in new[] { -0.05f, 0f, 0.05f })
                {
                    c.Stroke((x0 + s - 0.02f, -0.59f), (x0 + s - 0.07f, -0.68f), Rgb.Hex("#5f9e44"), 0.02f);
                }

                foreach ((float fx, float fy) in new[] { (-0.05f, -0.565f), (0.02f, -0.57f), (0.06f, -0.585f), (-0.01f, -0.60f) })
                {
                    c.Poly(new[] { (x0 + fx - 0.045f, fy - 0.014f), (x0 + fx + 0.05f, fy), (x0 + fx - 0.045f, fy + 0.016f) }, col);
                }

                break;
            default:
                foreach ((float fx, float fy, float t) in new[] { (-0.07f, -0.565f, 0.4f), (-0.02f, -0.58f, -0.3f), (0.04f, -0.57f, 0.5f), (0.08f, -0.56f, -0.2f), (0f, -0.605f, 0.1f) })
                {
                    float dx = 0.045f * MathF.Sin(t), dy = 0.045f * MathF.Cos(t);
                    c.Poly(new[] { (x0 + fx - dx, fy - dy), (x0 + fx + 0.012f, fy), (x0 + fx + dx, fy + dy), (x0 + fx - 0.012f, fy) }, col);
                }

                break;
        }
    }

    private static void Legs(Canvas c, Who w, FigurePose pose, bool walking, int beat)
    {
        const float hip = -0.42f, lw = 0.068f;
        if (pose == FigurePose.Side)
        {
            if (walking && beat == 1)
            {
                // the passing step (A130): the far leg straight under, the near knee lifted, its foot off the ground
                c.Limb((0f, hip), (0f, -0.03f), lw, w.Hose.Shade(0.85f));
                c.Poly(new[] { (-0.05f, -0.05f), (0.01f, -0.05f), (0.09f, -0.01f), (-0.05f, 0f) }, Shoe);
                c.Limb((0f, hip), (0.07f, -0.22f), lw, w.Hose);
                c.Limb((0.07f, -0.22f), (0.02f, -0.10f), lw, w.Hose);
                c.Poly(new[] { (-0.01f, -0.12f), (0.05f, -0.12f), (0.13f, -0.08f), (-0.01f, -0.07f) }, Shoe);
            }
            else if (walking)
            {
                c.Limb((0f, hip), (0.12f, -0.03f), lw, w.Hose.Shade(0.85f));
                c.Limb((0f, hip), (-0.10f, -0.03f), lw, w.Hose);
                c.Poly(new[] { (0.09f, -0.05f), (0.15f, -0.05f), (0.23f, -0.01f), (0.09f, 0f) }, Shoe);
                c.Poly(new[] { (-0.13f, -0.05f), (-0.07f, -0.05f), (0.01f, -0.01f), (-0.13f, 0f) }, Shoe);
            }
            else
            {
                c.Limb((0f, hip), (0f, -0.03f), lw, w.Hose);
                c.Poly(new[] { (-0.04f, -0.05f), (0.03f, -0.05f), (0.11f, -0.01f), (-0.04f, 0f) }, Shoe);
            }

            return;
        }

        // Toward or away: one foot lifted mid-step, the left (beat 0) or the right (beat 1). ⚠️ A93's lift was 0.03 and
        // the other step changed 19 screen pixels at the closest zoom (6 in a long gown, 4 for an elder) against 50–107 from
        // the side — Joe saw *"their legs look stationary"* (A130) — so the step is higher and a long gown's shoes alternate.
        if (w.Length == Length.Ankle)
        {
            float l = walking && beat == 0 ? 0.04f : 0f, r = walking && beat == 1 ? 0.04f : 0f;
            c.Ell(-0.055f, -0.015f - l, 0.05f, 0.026f, Shoe);
            c.Ell(0.055f, -0.015f - r, 0.05f, 0.026f, Shoe);
            return;
        }

        const float spread = 0.06f;
        float lift = walking && beat == 0 ? 0.05f : 0f, rift = walking && beat == 1 ? 0.05f : 0f;
        c.Limb((-0.05f, hip), (-spread, -0.04f - lift), lw, w.Hose);
        c.Limb((0.05f, hip), (spread, -0.04f - rift), lw, w.Hose.Shade(0.9f));
        c.Poly(new[] { (-spread - 0.045f, -0.05f - lift), (-spread + 0.04f, -0.05f - lift), (-spread + 0.02f, -lift), (-spread - 0.06f, -0.005f - lift) }, Shoe);
        c.Poly(new[] { (spread - 0.04f, -0.05f - rift), (spread + 0.045f, -0.05f - rift), (spread + 0.06f, -0.005f - rift), (spread - 0.02f, -rift) }, Shoe);
    }

    private static float Gown(Canvas c, Who w, FigurePose pose, float hemSwing = 0f)
    {
        float hem = Hem[w.Length];
        bool side = pose == FigurePose.Side;
        float top = GownTop(w.Stoop);
        float lean = w.Stoop + w.Sway;
        float sh = side ? 0.10f : 0.15f;
        float flare = (w.Length switch { Length.Ankle => 0.22f, Length.Calf => 0.20f, _ => 0.17f }) * (side ? 0.72f : 1f);
        float hs = (-w.Sway * 0.6f) + hemSwing;
        c.Poly(new[] { (-sh + lean, top), (sh + lean, top), (0.12f + (lean * 0.5f), -0.52f), (flare + hs, hem), (-flare + hs, hem), (-0.12f + (lean * 0.5f), -0.52f) }, w.Gown);
        if (w.Apron is Rgb apron && pose != FigurePose.Back)
        {
            c.Poly(new[] { (-0.085f, -0.63f), (0.085f, -0.63f), (0.12f + hs, hem + 0.02f), (-0.12f + hs, hem + 0.02f) }, apron);
        }

        if (c.Detail)
        {
            Rgb dark = w.Gown.Shade(0.68f);
            Rgb light = w.Gown.Mix(new Rgb(250, 244, 228), 0.45f);
            int n = w.Length != Length.Knee ? 3 : 2;
            for (int k = 0; k < n; k++)
            {
                float t = (k + 1f) / (n + 1f);
                c.Stroke((-0.08f + (0.16f * t), -0.47f), ((-flare * 0.8f) + (flare * 1.6f * t) + hs, hem + 0.015f), dark, 0.011f);
            }

            c.Stroke((-0.09f, -0.47f), ((-flare * 0.78f) + hs, hem + 0.02f), light, 0.012f);
        }

        float bl = lean * 0.5f;
        c.Poly(new[] { (-0.12f + bl, -0.525f), (0.12f + bl, -0.525f), (0.12f + bl, -0.49f), (-0.12f + bl, -0.49f) }, Belt);
        if (pose == FigurePose.Front)
        {
            c.Ell(lean, top + 0.012f, 0.045f, 0.025f, Linen);
        }

        return top;
    }

    /// <summary>⭐ The wool coat's cloth (W10, A400 — Joe's look B): undyed oatmeal, apart from the leather cloak's dye at 2 out and at night.</summary>
    private static readonly Rgb WoolCloth = Rgb.Hex("#b5aa94");

    /// <summary>The wool coat's collar: a rolled band of its own cloth, no fur (A400); the leather cloak keeps its pale fur.</summary>
    private static Rgb CollarOf(Who w) => w.Wool ? w.Cloak.Shade(0.9f) : Fur;

    /// <summary>
    /// ⭐ The wool coat's knitted cap in the household's dye (W10, A400 — Joe's look B): over the crown, a rolled brim — so a family
    /// in wool still wears its colour (A143), and a grown villager in wool reads apart from leather at his play zooms.
    /// </summary>
    private static void WoolCap(Canvas c, Who w, FigurePose pose, float top)
    {
        if (!w.Wool)
        {
            return;
        }

        float hk = w.HeadK;
        float hy = top - (0.105f * hk) + (w.Bowed ? BowDrop : 0f);
        float hx = HeadForward(w.Stoop, w.Elder) + (w.Sway * 1.4f) + (pose == FigurePose.Side ? 0.02f : 0f);
        float rx = 0.074f * hk, ry = 0.088f * hk;
        c.Ell(hx, hy - (ry * 0.62f), rx * 1.12f, ry * 0.6f, w.Dyed);
        c.Poly(new[] { (hx - (rx * 1.15f), hy - (ry * 0.55f)), (hx + (rx * 1.15f), hy - (ry * 0.55f)), (hx + (rx * 1.15f), hy - (ry * 0.30f)), (hx - (rx * 1.15f), hy - (ry * 0.30f)) }, w.Dyed.Shade(0.78f));
    }

    private static void CoatBack(Canvas c, Who w, FigurePose pose)
    {
        if (!w.CoatOn)
        {
            return;
        }

        if (pose == FigurePose.Side)
        {
            c.Poly(new[] { (-0.02f, -0.76f), (0.06f, -0.76f), (0.02f, -0.26f), (-0.22f, -0.22f), (-0.17f, -0.58f) }, w.Cloak.Shade(0.85f));
        }
        else
        {
            c.Poly(new[] { (-0.18f, -0.76f), (0.18f, -0.76f), (0.25f, -0.22f), (-0.25f, -0.22f) }, pose == FigurePose.Front ? w.Cloak.Shade(0.85f) : w.Cloak);
        }
    }

    private static void CoatFront(Canvas c, Who w, FigurePose pose, float top)
    {
        if (!w.CoatOn)
        {
            return;
        }

        Rgb collar = CollarOf(w);
        if (pose == FigurePose.Front)
        {
            c.Poly(new[] { (-0.19f, top - 0.01f), (-0.04f, top - 0.01f), (-0.08f, -0.23f), (-0.25f, -0.23f) }, w.Cloak);
            c.Poly(new[] { (0.04f, top - 0.01f), (0.19f, top - 0.01f), (0.25f, -0.23f), (0.08f, -0.23f) }, w.Cloak);
            c.Poly(new[] { (-0.18f, top - 0.04f), (0.18f, top - 0.04f), (0.14f, top + 0.07f), (-0.14f, top + 0.07f) }, collar);
        }
        else if (pose == FigurePose.Back)
        {
            c.Poly(new[] { (-0.19f, top - 0.01f), (0.19f, top - 0.01f), (0.25f, -0.22f), (-0.25f, -0.22f) }, w.Cloak);
            c.Poly(new[] { (-0.17f, top - 0.04f), (0.17f, top - 0.04f), (0.15f, top + 0.04f), (-0.15f, top + 0.04f) }, collar);
        }
        else
        {
            c.Poly(new[] { (-0.13f, top - 0.01f), (0.08f, top - 0.01f), (0.04f, -0.27f), (-0.22f, -0.23f) }, w.Cloak);
            c.Poly(new[] { (-0.13f, top - 0.04f), (0.09f, top - 0.04f), (0.07f, top + 0.05f), (-0.12f, top + 0.05f) }, collar);
        }

        if (c.Detail)
        {
            Rgb dark = w.Cloak.Shade(0.65f);
            if (pose == FigurePose.Front)
            {
                c.Stroke((-0.17f, top + 0.1f), (-0.20f, -0.25f), dark, 0.010f);
                c.Stroke((0.17f, top + 0.1f), (0.20f, -0.25f), dark, 0.010f);
            }
            else
            {
                c.Stroke((-0.08f, top + 0.1f), (-0.12f, -0.25f), dark, 0.010f);
                c.Stroke((0.08f, top + 0.1f), (0.12f, -0.25f), dark, 0.010f);
            }
        }
    }

    /// <summary>The skin this figure is painted in.</summary>
    internal static Rgb SkinOf(FigureKey f) => Skins[f.Skin >= 0 ? f.Skin % Skins.Length : SkinTones.FromOutside(f.Id)];

    /// <summary>
    /// A cheek's flush on this skin (A544) — its own colour reddened, darker than a pale face and brighter than a dark one. It was one
    /// pink for everybody (<c>#d8706a</c>, which the palest still have), and on a deep brown that is paint, not blood.
    /// </summary>
    internal static Rgb CheekOn(Rgb skin)
    {
        float dark = Darkness(skin);
        float Of(float pale, float deep) => pale + ((deep - pale) * dark);
        var flush = new Rgb((byte)Math.Clamp(skin.R * Of(0.91f, 1.62f), 0f, 255f), (byte)Math.Clamp(skin.G * Of(0.56f, 0.96f), 0f, 255f), (byte)Math.Clamp(skin.B * Of(0.62f, 0.94f), 0f, 255f));
        return flush.Mix(skin, 0.45f * dark);
    }

    /// <summary>How dark a skin is, 0 for the palest to 1 for the darkest — what the flush and the whites of the eyes go by.</summary>
    internal static float Darkness(Rgb skin) => Math.Clamp((200f - ((0.299f * skin.R) + (0.587f * skin.G) + (0.114f * skin.B))) / 145f, 0f, 1f);

    private static void Eyes(Canvas c, Rgb skin, FigurePose pose, float fx, float hy, float rx, float ry, float spread, float cheekOut)
    {
        if (!c.Face)
        {
            return;
        }

        float white = Math.Clamp((Darkness(skin) - 0.6f) / 0.4f, 0f, 1f) * 0.95f;
        ReadOnlySpan<float> eyes = pose == FigurePose.Side ? stackalloc float[] { 0.42f } : stackalloc float[] { -spread, spread };
        foreach (float e in eyes)
        {
            if (white > 0f)
            {
                c.Ell(fx + (rx * e), hy + (ry * 0.08f), rx * 0.13f, ry * 0.12f, skin.Mix(EyeWhite, white), 10, false);
            }

            c.Ell(fx + (rx * e), hy + (ry * 0.08f), rx * 0.1f, ry * 0.08f, Ink, 8, false);
            c.Ell(fx + (rx * (e + (e > 0 ? cheekOut : -cheekOut))), hy + (ry * 0.43f), rx * 0.15f, ry * 0.1f, CheekOn(skin), 10, false);
        }
    }

    /// <summary>How large a head is drawn, grown and a child's (A544; 1 and 1.28 until then): a face is how a person's skin is seen at all, and it was a few pixels.</summary>
    private const float GrownHead = 1.12f, ChildsHead = 1.36f;

    /// <summary>A face (A544): the skin, and the light from the upper left on the brow — the same light on every tone, which is what lifts a dark face off dark hair.</summary>
    private static void Face(Canvas c, Rgb skin, float x, float y, float rx, float ry)
    {
        c.Ell(x, y, rx, ry, skin);
        if (c.Detail)
        {
            c.Ell(x - (rx * 0.2f), y - (ry * 0.2f), rx * 0.62f, ry * 0.58f, skin.Mix(Brow, 0.16f), ink: false);
        }
    }

    private static readonly Rgb Brow = Rgb.Hex("#f2d2aa");

    private static void HeadOf(Canvas c, Who w, FigurePose pose, float top)
    {
        float hk = w.HeadK;
        float hy = top - (0.105f * hk) + (w.Bowed ? BowDrop : 0f);
        float hx = HeadForward(w.Stoop, w.Elder) + (w.Sway * 1.4f) + (pose == FigurePose.Side ? 0.02f : 0f);
        float rx = 0.074f * hk, ry = 0.088f * hk;
        if (NeckShown(w.CoatOn))
        {
            c.Limb((hx * 0.6f, top + 0.02f), (hx, hy + (ry * 0.6f)), 0.045f * hk, w.Skin.Shade(0.9f));
        }

        bool covered = w.Head is Head.Coif or Head.CoifCap or Head.Liripipe;
        if (!covered)
        {
            if (pose != FigurePose.Side)
            {
                c.Ell(hx, hy - (ry * 0.12f), rx * 1.18f, ry, w.Hair);
                c.Ell(hx - (rx * 0.95f), hy + (ry * 0.45f), rx * 0.36f, ry * 0.32f, w.Hair);
                c.Ell(hx + (rx * 0.95f), hy + (ry * 0.45f), rx * 0.36f, ry * 0.32f, w.Hair);
            }
            else
            {
                c.Ell(hx - (rx * 0.25f), hy - (ry * 0.12f), rx * 1.05f, ry, w.Hair);
                c.Ell(hx - (rx * 0.75f), hy + (ry * 0.48f), rx * 0.36f, ry * 0.32f, w.Hair);
            }
        }

        if (pose == FigurePose.Back)
        {
            if (!covered)
            {
                c.Ell(hx, hy + (ry * 0.05f), rx * 1.05f, ry * 0.95f, w.Hair);
                for (int s = -1; s <= 1; s++)
                {
                    c.Ell(hx + (s * rx * 0.7f), hy + (ry * 0.62f), rx * 0.34f, ry * 0.3f, w.Hair);
                }
            }
        }
        else
        {
            float fx = hx + (pose == FigurePose.Side ? rx * 0.25f : 0f);
            if (w.Bowed && !covered)
            {
                // ⭐ Bowed (A356): the crown toward us, the face only a sliver of chin and brow under it.
                c.Ell(fx, hy + (ry * 0.08f), rx * (pose == FigurePose.Side ? 0.78f : 0.86f), ry * 0.86f, w.Hair);
                c.Ell(fx + (pose == FigurePose.Side ? rx * 0.25f : 0f), hy + (ry * 0.42f), rx * (pose == FigurePose.Side ? 0.6f : 0.72f), ry * 0.5f, w.Skin);
                Hat(c, w, pose, hx, hy, rx, ry, top);
                return;
            }

            Face(c, w.Skin, fx, hy + (ry * 0.08f), rx * (pose == FigurePose.Side ? 0.78f : 0.86f), ry * 0.86f);
            if (!covered)
            {
                c.Poly(new[]
                {
                    (fx - (rx * 0.82f), hy - (ry * 0.2f)), (fx - (rx * 0.4f), hy - (ry * 0.75f)), (fx + (rx * 0.4f), hy - (ry * 0.75f)),
                    (fx + (rx * 0.82f), hy - (ry * 0.2f)), (fx + (rx * 0.5f), hy - (ry * 0.32f)), (fx, hy - (ry * 0.42f)), (fx - (rx * 0.5f), hy - (ry * 0.32f)),
                }, w.Hair, ink: false);
            }

            Eyes(c, w.Skin, pose, fx, hy, rx, ry, 0.32f, 0.1f);
        }

        Hat(c, w, pose, hx, hy, rx, ry, top);
    }

    private static void Hat(Canvas c, Who w, FigurePose pose, float hx, float hy, float rx, float ry, float top)
    {
        float fx = hx + (pose == FigurePose.Side ? rx * 0.25f : 0f);
        switch (w.Head)
        {
            case Head.Bare:
                return;
            case Head.Coif:
            case Head.CoifCap:
                // White linen over the crown and the ears, tied under the chin: the face in its frame.
                if (pose == FigurePose.Back)
                {
                    c.Ell(hx, hy - (ry * 0.05f), rx * 1.12f, ry * 1.08f, Linen);
                    return;
                }

                c.Ell(hx, hy - (ry * 0.05f), rx * 1.15f, ry * 1.12f, Linen);
                Face(c, w.Skin, fx, hy + (ry * 0.14f), rx * (pose == FigurePose.Side ? 0.74f : 0.82f), ry * 0.8f);
                c.Stroke((fx - (rx * 0.6f), hy + (ry * 0.75f)), (fx + (rx * 0.6f), hy + (ry * 0.75f)), Linen, 0.02f);
                Eyes(c, w.Skin, pose, fx, hy + (ry * 0.04f), rx, ry, 0.28f, 0.08f);
                if (w.Head == Head.CoifCap)
                {
                    c.Ell(hx, hy - (ry * 0.75f), rx * 0.95f, ry * 0.42f, Rgb.Hex("#7a5234"));
                }

                return;
            case Head.Liripipe:
            {
                Rgb hc = w.Hood ?? ElderHood;
                c.Poly(new[] { (hx - (rx * 0.2f), hy - (ry * 0.9f)), (hx - (rx * 1.8f), hy - (ry * 0.2f)), (hx - (rx * 2.0f), top + 0.20f), (hx - (rx * 1.5f), top + 0.22f), (hx - (rx * 1.2f), hy) }, hc.Shade(0.85f));
                c.Poly(new[] { (hx - (rx * 2.1f), top + 0.09f), (hx + (rx * 2.1f), top + 0.09f), (hx + (rx * 1.4f), hy), (hx - (rx * 1.4f), hy) }, hc.Shade(0.95f));
                c.Ell(hx, hy - (ry * 0.08f), rx * 1.3f, ry * 1.25f, hc);
                if (pose != FigurePose.Back)
                {
                    Face(c, w.Skin, fx, hy + (ry * 0.12f), rx * (pose == FigurePose.Side ? 0.74f : 0.86f), ry * 0.86f);
                    if (w.Elder)
                    {
                        c.Poly(new[] { (fx - (rx * 0.55f), hy - (ry * 0.25f)), (fx + (rx * 0.55f), hy - (ry * 0.25f)), (fx + (rx * 0.3f), hy - (ry * 0.5f)), (fx - (rx * 0.3f), hy - (ry * 0.5f)) }, w.Hair, ink: false);
                    }

                    Eyes(c, w.Skin, pose, fx, hy + (ry * 0.04f), rx, ry, 0.28f, 0.08f);
                }

                return;
            }

            case Head.Straw:
            {
                Rgb col = Rgb.Hex("#dcbc62");
                c.Ell(hx, hy - (ry * 0.55f), rx * 2.15f, ry * 0.42f, col);
                c.Ell(hx, hy - (ry * 0.98f), rx, ry * 0.62f, col.Shade(0.93f));
                c.Poly(new[] { (hx - rx, hy - (ry * 0.78f)), (hx + rx, hy - (ry * 0.78f)), (hx + rx, hy - (ry * 0.58f)), (hx - rx, hy - (ry * 0.58f)) }, Vermilion);
                return;
            }

            case Head.Bucket:
            case Head.Felt:
            {
                Rgb col = w.Head == Head.Bucket ? Rgb.Hex("#8d979c") : Rgb.Hex("#4a3a2e");
                float brim = w.Head == Head.Bucket ? 1.65f : 1.8f;
                c.Ell(hx, hy - (ry * 0.62f), rx * brim, ry * 0.33f, col);
                c.Poly(new[] { (hx - (rx * 0.95f), hy - (ry * 0.62f)), (hx + (rx * 0.95f), hy - (ry * 0.62f)), (hx + (rx * 0.7f), hy - (ry * 1.45f)), (hx - (rx * 0.7f), hy - (ry * 1.45f)) }, col.Shade(1.08f));
                return;
            }

            case Head.Kerchief:
            {
                Rgb col = Rgb.Hex("#a8402e");
                c.Ell(hx, hy - (ry * 0.45f), rx * 1.18f, ry * 0.72f, col);
                c.Poly(new[] { (hx - (rx * 0.6f), hy - (ry * 0.3f)), (hx - (rx * 1.5f), hy + (ry * 0.6f)), (hx - (rx * 0.9f), hy + (ry * 0.5f)) }, col);
                return;
            }

            case Head.RedCap:
                c.Ell(hx, hy - (ry * 0.58f), rx * 1.1f, ry * 0.66f, Vermilion);
                c.Poly(new[] { (hx - (rx * 1.12f), hy - (ry * 0.55f)), (hx + (rx * 1.12f), hy - (ry * 0.55f)), (hx + (rx * 1.12f), hy - (ry * 0.36f)), (hx - (rx * 1.12f), hy - (ry * 0.36f)) }, Vermilion.Shade(0.82f));
                return;
            case Head.Chaperon:
            {
                Rgb col = Rgb.Hex("#8e2e3c");
                c.Poly(new[] { (hx + (rx * 0.6f), hy - (ry * 0.7f)), (hx + (rx * 1.6f), hy + (ry * 0.4f)), (hx + (rx * 1.5f), top + 0.12f), (hx + (rx * 1.1f), top + 0.10f), (hx + (rx * 0.9f), hy) }, col.Shade(0.85f));
                c.Ell(hx, hy - (ry * 0.72f), rx * 1.3f, ry * 0.5f, col);
                c.Ell(hx + (rx * 0.2f), hy - (ry * 1.05f), rx * 0.8f, ry * 0.42f, col.Shade(1.1f));
                return;
            }

            case Head.Veiled:
            {
                Rgb veil = Rgb.Hex("#e8e2cf"), straw = Rgb.Hex("#e0c97e");
                c.Poly(new[] { (hx - (rx * 1.25f), hy - (ry * 0.5f)), (hx + (rx * 1.25f), hy - (ry * 0.5f)), (hx + (rx * 1.75f), top + 0.07f), (hx - (rx * 1.75f), top + 0.07f) }, veil);
                if (pose != FigurePose.Back)
                {
                    c.Ell(fx, hy + (ry * 0.12f), rx * (pose == FigurePose.Side ? 0.6f : 0.68f), ry * 0.7f, w.Skin.Mix(veil, 0.6f), ink: false);
                }

                if (c.Detail)
                {
                    foreach (float s in new[] { -0.9f, -0.45f, 0f, 0.45f, 0.9f })
                    {
                        c.Stroke((hx + (s * rx * 1.25f), hy - (ry * 0.45f)), (hx + (s * rx * 1.7f), top + 0.06f), veil.Shade(0.86f), 0.007f);
                    }
                }

                c.Ell(hx, hy - (ry * 0.55f), rx * 2.05f, ry * 0.40f, straw);
                c.Ell(hx, hy - (ry * 0.95f), rx * 0.9f, ry * 0.55f, straw.Shade(0.92f));
                return;
            }

            case Head.Scholar:
                c.Ell(hx, hy - (ry * 0.58f), rx * 1.08f, ry * 0.62f, Rgb.Hex("#262630"));
                if (pose != FigurePose.Back)
                {
                    c.Poly(new[] { (hx - (rx * 1.9f), top + 0.08f), (hx + (rx * 1.9f), top + 0.08f), (hx + (rx * 1.1f), top - 0.02f), (hx - (rx * 1.1f), top - 0.02f) }, Vermilion);
                }

                return;
        }
    }

    /// <summary>
    /// ⭐ Pure (A348): the shoulder an arm hangs from — <paramref name="side"/> −1 the left, 1 the right, 0 seen from the side — at
    /// the gown's top, leaned with it by the stoop and the sway.
    /// </summary>
    internal static (float X, float Y) Shoulder(float side, float top, float lean) => ((side * 0.15f) + lean, top + 0.03f);

    /// <summary>Pure: the gown's top for a stoop (<see cref="Gown"/>'s).</summary>
    internal static float GownTop(float stoop) => -0.75f + (stoop * 0.3f);

    /// <summary>
    /// ⭐ Pure (A348): how far forward the head sits for a stoop — the elder's poked forward of the shoulders (A93), a worker bent
    /// into the work keeps it over them, a little forward (A345's herbalist at 1.6 had the hood overhanging the gown).
    /// </summary>
    internal static float HeadForward(float stoop, bool elder) => stoop * (elder ? 1.6f : 1.2f);

    /// <summary>
    /// ⭐ Pure (A599, Joe's play-test at <c>e825cea6</c>: <i>"seeing some animations where villager's heads are misaligned"</i>): is the neck
    /// drawn? Not under a coat. The head is laid after the coat's collar, so its neck — reaching down to the gown's top — was painted over
    /// the fur: a pink chin under the collar, facing us and from behind, on every coated figure the parts kit does not cover (at work,
    /// standing, mourning). The kit's coated walker never showed it, so a coated villager's head seemed to drop as they stopped. The face
    /// meets the collar's top on its own.
    /// </summary>
    internal static bool NeckShown(bool coat) => !coat;

    /// <summary>Pure: where an adult's working hand is in a beat of their trade's tool (<see cref="Paint"/>'s, facing us).</summary>
    internal static (float X, float Y) WorkHand(JobKind? trade, int beat) =>
        WorkPose(ToolOf(trade, LifeStage.Adult), beat) is (float dx, float dy, _) ? (0.21f + dx, -0.46f + dy) : (0.21f, -0.46f);

    private static (float X, float Y) Arms(Canvas c, Who w, FigurePose pose, float top, FigureHold hold, bool walking, int beat,
        (float X, float Y) workHand)
    {
        const float aw = 0.058f;
        Rgb sl = w.Sleeve;

        // ⭐ The shoulders where the gown's top is (A348): a stoop or a sway leans it by this, and until A348 the arms stayed
        // upright — the herbalist's cut drew the left arm as a pole beside the body.
        float lean = w.Stoop + w.Sway;

        // ⭐ At a grave (A356): the hands clasped at the waist, in front — from the side the near arm forward to them.
        if (hold == FigureHold.Mourn)
        {
            if (pose == FigurePose.Side)
            {
                c.Limb(Shoulder(0f, top, lean), MournHandsSide, aw, sl);
                c.Ell(MournHandsSide.X, MournHandsSide.Y, 0.034f, 0.034f, w.Skin);
                return MournHandsSide;
            }

            for (int s = -1; s <= 1; s += 2)
            {
                c.Limb(Shoulder(s, top, lean), (s * 0.12f, -0.52f), aw, sl);
                c.Limb((s * 0.12f, -0.52f), (s * 0.025f, MournHands.Y), aw, sl);
            }

            if (pose == FigurePose.Front)
            {
                c.Ell(MournHands.X, MournHands.Y, 0.045f, 0.034f, w.Skin);
            }

            return MournHands;
        }

        if (pose == FigurePose.Side)
        {
            if (hold is FigureHold.Front or FigureHold.Hug)
            {
                c.Limb(Shoulder(0f, top, lean), (0.13f, -0.50f), aw, sl);
                c.Ell(0.14f, -0.50f, 0.032f, 0.032f, w.Skin);
                return (0.14f, -0.50f);
            }

            // the free arm swings forward on a stride (beat 0) and hangs on the passing step (beat 1)
            // — held still with paper in it (A246).
            float swing = w.InHand ? PaperSide : walking && beat == 0 ? 0.09f : 0f;
            c.Limb(Shoulder(0f, top, lean), (swing, -0.45f), aw, sl);
            c.Ell(swing, -0.45f, 0.032f, 0.032f, w.Skin);
            return (swing, -0.45f);
        }

        switch (hold)
        {
            case FigureHold.Front:
                for (int s = -1; s <= 1; s += 2)
                {
                    c.Limb(Shoulder(s, top, lean), (s * 0.16f, -0.55f), aw, sl);
                    c.Limb((s * 0.16f, -0.55f), (s * 0.08f, -0.53f), aw, sl);
                    if (pose == FigurePose.Front)
                    {
                        c.Ell(s * 0.07f, -0.53f, 0.03f, 0.03f, w.Skin);
                    }
                }

                return (0.07f, -0.53f);
            case FigureHold.Hug:
                for (int s = -1; s <= 1; s += 2)
                {
                    c.Limb(Shoulder(s, top, lean), (s * 0.17f, -0.58f), aw, sl);
                    c.Limb((s * 0.17f, -0.58f), (-s * 0.06f, -0.62f), aw, sl);
                }

                return (0f, -0.6f);
            case FigureHold.Wave when pose == FigurePose.Front:
            {
                // ⭐ A425: the left arm at the side; the right raised high, the elbow out at the shoulder, the open hand over the head
                // and swung — out (beat 0), upright (1), in (2).
                c.Limb(Shoulder(-1f, top, lean), (-0.185f, -0.45f), aw, sl);
                c.Ell(-0.185f, -0.45f, 0.032f, 0.032f, w.Skin);
                (float X, float Y) palm = WaveHand(beat);
                c.Limb(Shoulder(1f, top, lean), WaveElbow, aw, sl);
                c.Limb(WaveElbow, (palm.X, palm.Y + 0.035f), aw, sl);
                c.Ell(palm.X, palm.Y, 0.038f, 0.05f, w.Skin);
                return palm;
            }
            case FigureHold.Talk when pose == FigurePose.Front:
            {
                // the palm raised (beat 0, A93's) or lowered to the chest (beat 1): speaking, then a pause
                float k = beat == 1 ? 1f : 0f;
                (float X, float Y) elbow = (0.22f - (0.02f * k), -0.60f + (0.06f * k));
                (float X, float Y) palm = (0.20f - (0.07f * k), -0.75f + (0.15f * k));
                c.Limb(Shoulder(-1f, top, lean), (-0.185f, -0.45f), aw, sl);
                c.Ell(-0.185f, -0.45f, 0.032f, 0.032f, w.Skin);
                c.Limb(Shoulder(1f, top, lean), elbow, aw, sl);
                c.Limb(elbow, (palm.X, palm.Y + 0.03f), aw, sl);
                c.Ell(palm.X, palm.Y, 0.034f, 0.045f - (0.01f * k), w.Skin);
                return palm;
            }
        }

        // Walking toward or away, the hand opposite the stepping foot comes up a little (A130, after play) — not the hand
        // with the paper in it (A246): the left of the picture from the front, so the right from behind.
        float rightUp = walking && hold == FigureHold.None && beat == 0 && !(w.InHand && pose == FigurePose.Back) ? 0.045f : 0f;
        float leftUp = walking && hold == FigureHold.None && beat == 1 && !(w.InHand && pose == FigurePose.Front) ? 0.045f : 0f;
        (float, float) right = hold == FigureHold.Tool ? workHand : (0.185f - (rightUp * 0.4f), -0.45f - rightUp);
        (float, float) left = (-0.185f + (leftUp * 0.4f), -0.45f - leftUp);
        c.Limb(Shoulder(-1f, top, lean), left, aw, sl);
        c.Limb(Shoulder(1f, top, lean), right, aw, sl);
        if (pose == FigurePose.Front)
        {
            c.Ell(left.Item1, left.Item2, 0.032f, 0.032f, w.Skin);
            c.Ell(right.Item1, right.Item2, 0.032f, 0.032f, w.Skin);
        }

        return right;
    }

    private static void ToolBehind(Canvas c, Who w, FigurePose pose, (float X, float Y) hand)
    {
        if (w.Tool == Tool.None || pose == FigurePose.Back)
        {
            return;
        }

        (float x, _) = hand;
        const float tw = 0.026f;
        switch (w.Tool)
        {
            case Tool.Fork:
                c.Limb((x + 0.01f, -0.02f), (x + 0.01f, -1.02f), tw, Wood);
                foreach (float o in new[] { -0.045f, 0f, 0.045f })
                {
                    c.Limb((x + 0.01f + o, -1.02f), (x + 0.01f + o, -1.16f), 0.014f, Iron);
                }

                c.Limb((x - 0.035f, -1.02f), (x + 0.055f, -1.02f), 0.016f, Iron);
                break;
            case Tool.Spade:
                c.Limb((x + 0.01f, -0.86f), (x + 0.01f, -0.14f), tw, Wood);
                c.Limb((x - 0.025f, -0.86f), (x + 0.045f, -0.86f), 0.022f, Wood);
                c.Poly(new[] { (x - 0.04f, -0.15f), (x + 0.06f, -0.15f), (x + 0.05f, 0f), (x - 0.03f, 0f) }, Iron);
                if (w.Clod)
                {
                    c.Ell(x + 0.06f, -0.07f, 0.06f, 0.075f, Clod);
                }

                break;
            case Tool.Rake:
                c.Limb((x - 0.02f, -0.86f), (x + 0.16f, -0.03f), tw, Wood);
                c.Limb((x + 0.03f, -0.03f), (x + 0.29f, -0.03f), 0.026f, Wood);
                foreach (float o in new[] { 0.05f, 0.11f, 0.17f, 0.23f, 0.28f })
                {
                    c.Stroke((x + o, -0.03f), (x + o - 0.01f, 0.01f), Iron, 0.014f);
                }

                break;
            case Tool.Crook:
                c.Limb((x + 0.01f, -0.02f), (x + 0.01f, -0.98f), tw, Wood);
                c.Arc(x + 0.07f, -0.98f, 0.06f, 180f, 360f, Wood, tw);
                break;
            case Tool.Stick:
                c.Limb((x + 0.03f, -0.02f), (x, -0.62f), 0.028f, Wood);
                break;
            case Tool.Oar:
                c.Limb((x + 0.01f, -1.10f), (x + 0.01f, -0.24f), tw, Wood);
                c.Poly(new[] { (x - 0.035f, -0.27f), (x + 0.055f, -0.27f), (x + 0.05f, -0.02f), (x - 0.03f, -0.02f) }, OarBlade);
                if (c.Detail)
                {
                    c.Stroke((x - 0.002f, -0.22f), (x - 0.002f, -0.07f), OarBlade.Shade(0.5f), 0.011f);
                    c.Stroke((x + 0.024f, -0.22f), (x + 0.024f, -0.07f), OarBlade.Shade(0.5f), 0.011f);
                }

                break;
            case Tool.Peel:
                c.Limb((x, -0.15f), (x + 0.08f, -0.95f), tw * 0.9f, Wood);
                c.Ell(x + 0.09f, -1.02f, 0.07f, 0.09f, Rgb.Hex("#b08a5a"));
                break;
            case Tool.Bow:
            {
                c.Arc(x - 0.12f, -0.55f, 0.42f, -62f, 62f, Wood, 0.026f);
                float a = -62f * MathF.PI / 180f, b = 62f * MathF.PI / 180f;
                c.Stroke((x - 0.12f + (0.42f * MathF.Cos(a)), -0.55f + (0.42f * MathF.Sin(a))), (x - 0.12f + (0.42f * MathF.Cos(b)), -0.55f + (0.42f * MathF.Sin(b))), Linen, 0.008f);
                break;
            }
        }
    }

    private static void ToolFront(Canvas c, Who w, FigurePose pose, (float X, float Y) hand)
    {
        if (w.Tool == Tool.None || pose == FigurePose.Back)
        {
            return;
        }

        (float x, float y) = hand;
        const float tw = 0.026f;
        switch (w.Tool)
        {
            case Tool.Axe:
                c.Limb((x, y + 0.04f), (x + 0.10f, -0.98f), tw, Wood);
                c.Poly(new[] { (x + 0.09f, -0.97f), (x + 0.20f, -1.03f), (x + 0.22f, -0.88f), (x + 0.10f, -0.89f) }, Iron);
                break;
            case Tool.Hammer:
                c.Limb((x, y + 0.02f), (x + 0.07f, -0.74f), tw, Wood);
                c.Poly(new[] { (x, -0.80f), (x + 0.15f, -0.77f), (x + 0.14f, -0.70f), (x - 0.01f, -0.73f) }, Iron);
                break;
            case Tool.Pick:
                c.Limb((x, y + 0.04f), (x + 0.10f, -0.95f), tw, Wood);
                c.Line(new[] { (x - 0.04f, -0.86f), (x + 0.10f, -0.98f), (x + 0.26f, -0.90f) }, Iron, 0.028f);
                break;
            case Tool.Rod:
                if (!w.RodShown)
                {
                    break;
                }

                c.Limb((x, y + 0.03f), (x + 0.42f, -1.18f), 0.016f, Wood);
                if (w.RodLine)
                {
                    c.Stroke((x + 0.42f, -1.18f), (x + 0.45f, -0.55f), Linen, 0.006f);
                }

                break;
            case Tool.Saw:
                c.Poly(new[] { (x - 0.01f, y + 0.02f), (x + 0.04f, y - 0.01f), (x + 0.11f, -0.12f), (x + 0.03f, -0.10f) }, Rgb.Hex("#a8aeb6"));
                c.Limb((x - 0.02f, y + 0.03f), (x + 0.04f, y - 0.02f), 0.032f, Wood);
                break;
            case Tool.Book:
                c.Poly(new[] { (-0.04f, -0.66f), (0.13f, -0.68f), (0.14f, -0.53f), (-0.03f, -0.51f) }, Rgb.Hex("#8e2e2a"));
                c.Poly(new[] { (-0.02f, -0.65f), (0.12f, -0.67f), (0.125f, -0.64f), (-0.015f, -0.62f) }, Linen, ink: false);
                break;
            case Tool.Shears:
            {
                // the spring bow in the fist, the two blades out toward the fleece — apart, or closed on the snip
                float gape = w.ShearsOpen ? 0.045f : 0.006f;
                c.Arc(x - 0.012f, y, 0.026f, 90f, 270f, Iron, 0.014f);
                c.Stroke((x, y - 0.012f), (x + 0.14f, y + 0.03f - gape), Blade, 0.022f);
                c.Stroke((x, y + 0.012f), (x + 0.14f, y + 0.03f + gape), Blade, 0.022f);
                break;
            }
            case Tool.Smoker:
            {
                // the smoker: a tin can with a spout, the little bellows at the fist, a grey breath from the spout
                Rgb tin = Rgb.Hex("#8f8a80"), leather = Rgb.Hex("#7a5434"), smoke = Rgb.Hex("#c9c6bd");
                c.Poly(new[] { (x - 0.03f, y + 0.02f), (x + 0.03f, y + 0.02f), (x + 0.03f, y - 0.07f), (x - 0.03f, y - 0.07f) }, leather);
                c.Poly(new[] { (x + 0.03f, y + 0.03f), (x + 0.11f, y + 0.03f), (x + 0.11f, y - 0.10f), (x + 0.03f, y - 0.10f) }, tin);
                c.Poly(new[] { (x + 0.05f, y - 0.10f), (x + 0.09f, y - 0.10f), (x + 0.10f, y - 0.15f), (x + 0.07f, y - 0.17f) }, tin.Shade(0.85f));
                if (c.Detail)
                {
                    c.Ell(x + 0.11f, y - 0.22f, 0.035f, 0.025f, smoke, ink: false);
                    c.Ell(x + 0.15f, y - 0.28f, 0.045f, 0.03f, smoke.Mix(Linen, 0.4f), ink: false);
                }

                break;
            }

            case Tool.Snare:
            {
                Rgb cord = Rgb.Hex("#c8a870");
                if (y > -0.30f)
                {
                    // at the run: the peg driven in beside the hand, the noose drawn open on the ground before it
                    c.Limb((x + 0.07f, 0.012f), (x + 0.078f, -0.075f), 0.018f, Wood);
                    c.Stroke((x, y), (x + 0.076f, -0.07f), cord, 0.008f);
                    c.Arc(x + 0.15f, -0.012f, 0.05f, 0f, 360f, cord, 0.009f, n: 20);
                    c.Stroke((x + 0.078f, -0.06f), (x + 0.10f, -0.015f), cord, 0.008f);
                }
                else
                {
                    // on the way: the snares coiled in the hand
                    c.Arc(x + 0.02f, y + 0.07f, 0.045f, 0f, 360f, cord, 0.010f, n: 18);
                    c.Arc(x + 0.03f, y + 0.08f, 0.035f, 0f, 360f, cord.Shade(0.85f), 0.009f, n: 16);
                }

                break;
            }

            case Tool.MilkPail:
            {
                if (y > -0.30f)
                {
                    // at the beast: the pail set down before the knees, the milk in it, a thin white stream from the drawing hand
                    // (A509, seen in the window: drawn half as big again, under the hands, the milk a full white top — at 0.11 wide it
                    // read as a cup by the foot.)
                    float px = x + 0.06f;
                    c.Poly(new[] { (px - 0.08f, -0.16f), (px + 0.08f, -0.16f), (px + 0.065f, 0f), (px - 0.065f, 0f) }, PailWood);
                    c.Stroke((px - 0.076f, -0.105f), (px + 0.076f, -0.105f), Iron, 0.012f);
                    c.Stroke((px - 0.07f, -0.035f), (px + 0.07f, -0.035f), Iron, 0.012f);
                    c.Ell(px, -0.16f, 0.077f, 0.028f, MilkInThePail);
                    if (c.Detail)
                    {
                        c.Stroke((x + 0.01f, y + 0.03f), (px - 0.01f, -0.165f), MilkInThePail, 0.010f);
                    }
                }
                else
                {
                    // on the way: the empty pail hung from the hand by its bail
                    c.Arc(x + 0.01f, y + 0.07f, 0.045f, 180f, 360f, Iron, 0.009f, n: 12);
                    c.Poly(new[] { (x - 0.04f, y + 0.07f), (x + 0.06f, y + 0.07f), (x + 0.05f, y + 0.16f), (x - 0.03f, y + 0.16f) }, PailWood);
                }

                break;
            }

            case Tool.Sickle:
                c.Limb((x, y + 0.03f), (x + 0.015f, y - 0.09f), 0.03f, Wood);
                c.Arc(x + 0.085f, y - 0.10f, 0.07f, 180f, 330f, Blade, 0.024f);
                break;
            case Tool.Basket:
                c.Ell(x + 0.02f, y + 0.04f, 0.085f, 0.06f, Basket);
                c.Ell(x + 0.02f, y, 0.07f, 0.03f, w.Holds ?? Rgb.Hex("#5a9a3a"));
                c.Arc(x + 0.02f, y + 0.02f, 0.07f, 180f, 360f, Rgb.Hex("#7a5a32"), 0.012f);
                break;
        }
    }

    private static void LoadBehind(Canvas c, Who w, FigurePose pose)
    {
        if (w.Good is not (Goods.Firewood or Goods.Hay or Goods.Wheat or Goods.Barley or Goods.Rye))
        {
            return;
        }

        Rgb col = GoodColour(w.Good.Value);
        if (pose == FigurePose.Side)
        {
            c.Poly(new[] { (-0.22f, -0.92f), (-0.04f, -0.94f), (-0.02f, -0.50f), (-0.20f, -0.48f) }, col);
            foreach (float o in new[] { -0.18f, -0.12f, -0.06f })
            {
                c.Stroke((o, -0.92f), (o + 0.01f, -0.52f), col.Shade(0.7f), 0.010f);
            }

            return;
        }

        c.Poly(new[] { (-0.15f, -1.02f), (0.15f, -1.02f), (0.13f, -0.56f), (-0.13f, -0.56f) }, col);
        foreach (float o in new[] { -0.10f, -0.03f, 0.04f, 0.11f })
        {
            c.Stroke((o, -1.0f), (o * 0.9f, -0.6f), col.Shade(0.7f), 0.010f);
        }

        c.Limb((-0.15f, -0.70f), (0.15f, -0.70f), 0.018f, Vermilion);
    }

    private static void LoadFront(Canvas c, Who w, FigurePose pose, float top)
    {
        if (w.Good is not Goods g || g is Goods.Firewood or Goods.Hay or Goods.Wheat or Goods.Barley or Goods.Rye)
        {
            return;
        }

        Rgb col = GoodColour(g);
        Rgb end = Rgb.Hex("#d8b480");

        // ⭐ Planks on the shoulder (A511, `materials-art.md §2.6`): two long sawn boards, flat and pale — square ends, never a log's round one.
        if (g == Goods.Planks)
        {
            float y = top - 0.035f;
            float reach = pose == FigurePose.Side ? 0.40f : 0.42f;
            foreach (float dy in new[] { 0f, -0.04f })
            {
                c.Poly(new[] { (-reach, y + dy - 0.017f), (reach, y + dy - 0.022f), (reach, y + dy + 0.017f), (-reach, y + dy + 0.022f) }, col);
            }

            if (pose != FigurePose.Back)
            {
                c.Poly(new[] { (reach - 0.02f, y - 0.06f), (reach + 0.005f, y - 0.06f), (reach + 0.005f, y + 0.02f), (reach - 0.02f, y + 0.02f) }, PlankEnd, ink: false);
            }

            return;
        }

        if (g == Goods.Logs)
        {
            float y = top - 0.03f;
            if (pose == FigurePose.Side)
            {
                foreach (float dy in new[] { 0f, -0.055f })
                {
                    c.Limb((-0.30f, y + dy), (0.30f, y + dy), 0.065f, col);
                    c.Ell(0.30f, y + dy, 0.032f, 0.032f, end);
                }
            }
            else
            {
                foreach (float dx in new[] { -0.04f, 0.04f })
                {
                    c.Limb((-0.34f + dx, y - 0.02f), (0.34f + dx, y), 0.065f, col);
                }

                if (pose == FigurePose.Front)
                {
                    c.Ell(0.38f, y, 0.032f, 0.032f, end);
                }
            }

            return;
        }

        switch (g)
        {
            case Goods.Flour:
                c.Ell(0.10f, top - 0.06f, 0.13f, 0.09f, col);
                c.Ell(0f, top - 0.10f, 0.025f, 0.03f, Vermilion);
                return;
            case Goods.Meat:
            case Goods.Boar: // ⭐ 7E (A503): boar's joint is meat's, in its darker meat, the bristled rind along its top
                c.Ell(0.19f, top, 0.085f, 0.06f, col);
                if (g == Goods.Boar)
                {
                    c.Arc(0.19f, top + 0.01f, 0.075f, 200f, 330f, Rgb.Hex("#3e2e24"), 0.018f);
                }

                c.Limb((0.19f, top - 0.02f), (0.11f, top - 0.07f), 0.022f, Linen);
                return;
            case Goods.Venison:
                // ⭐ A leg of venison over the shoulder (A503): the haunch, the tawny lower leg down the back, the dark hoof.
                c.Ell(0.19f, top, 0.09f, 0.065f, col);
                c.Limb((0.14f, top - 0.03f), (0.03f, top - 0.13f), 0.026f, Rgb.Hex("#a8743c"));
                c.Ell(0.02f, top - 0.145f, 0.02f, 0.016f, Rgb.Hex("#2e2620"));
                return;
            case Goods.Rabbit:
            case Goods.Wildfowl:
                // ⭐ A brace hung from the shoulder (A503): two rabbits by the hind legs, ears down; or two fowl by the neck, the drake's
                // green head at the knot.
                foreach ((float hx, float hy) in new[] { (0.16f, 0.10f), (0.24f, 0.12f) })
                {
                    c.Stroke((0.19f, top - 0.01f), (hx, top + hy - 0.07f), Rgb.Hex("#c8a870"), 0.008f);
                    c.Ell(hx, top + hy, g == Goods.Rabbit ? 0.033f : 0.04f, g == Goods.Rabbit ? 0.065f : 0.06f, col);
                    if (g == Goods.Rabbit)
                    {
                        c.Limb((hx - 0.01f, top + hy + 0.06f), (hx - 0.016f, top + hy + 0.11f), 0.012f, col.Shade(0.9f));
                        c.Limb((hx + 0.01f, top + hy + 0.06f), (hx + 0.016f, top + hy + 0.11f), 0.012f, col.Shade(0.9f));
                    }
                    else
                    {
                        c.Ell(hx, top + hy - 0.07f, 0.02f, 0.018f, Rgb.Hex("#3f6b3a"));
                    }
                }

                return;
            case Goods.Pork:
                // ⭐ A ham over the shoulder (A506): the pink leg, its pale fat rind thick along the top, the hock tied with twine.
                c.Ell(0.19f, top, 0.095f, 0.066f, col);
                c.Arc(0.19f, top + 0.014f, 0.082f, 185f, 355f, PorkRind, 0.042f);
                c.Limb((0.13f, top - 0.03f), (0.07f, top - 0.10f), 0.03f, col.Shade(0.92f));
                c.Ell(0.085f, top - 0.08f, 0.02f, 0.012f, Rgb.Hex("#c8a870"));
                return;
            case Goods.Chicken:
                // ⭐ A brace of dressed birds hung from the shoulder by the legs (A506): plucked and pale, the legs up to the knot.
                foreach ((float hx, float hy) in new[] { (0.15f, 0.10f), (0.25f, 0.115f) })
                {
                    c.Limb((0.20f, top - 0.01f), (hx, top + hy - 0.06f), 0.012f, col.Shade(0.82f));
                    c.Ell(hx, top + hy, 0.045f, 0.055f, col);
                    c.Ell(hx - 0.012f, top + hy + 0.012f, 0.018f, 0.022f, col.Shade(0.9f));
                }

                return;
            // ⭐ 7G (A508, `kitchen-art.md §2.5`): milk on the milkmaid's yoke — the bar across both shoulders, a pail of milk hung from
            // each end by its cord (never the household's water pail in one hand, A473's, which this would be mistaken for).
            case Goods.Milk:
            {
                float reach = pose == FigurePose.Side ? 0.08f : 0.30f;
                c.Limb((-reach, top - 0.01f), (reach, top - 0.01f), 0.026f, Wood);
                foreach (float s in pose == FigurePose.Side ? new[] { 1f } : new[] { -1f, 1f })
                {
                    float px = s * reach;
                    c.Stroke((px, top), (px - (s * 0.01f), top + 0.17f), Rgb.Hex("#c8a870"), 0.008f);
                    c.Poly(new[] { (px - 0.06f, top + 0.17f), (px + 0.06f, top + 0.17f), (px + 0.05f, top + 0.30f), (px - 0.05f, top + 0.30f) }, PailWood);
                    c.Stroke((px - 0.056f, top + 0.215f), (px + 0.056f, top + 0.215f), Iron, 0.010f);
                    c.Ell(px, top + 0.17f, 0.058f, 0.018f, MilkInThePail);
                }

                return;
            }

            // ⭐ A flitch of smoked bacon hung down from the shoulder by a cord (A508): a flat dark slab, its pale band of fat along one edge.
            case Goods.SmokedMeat:
                c.Stroke((0.17f, top - 0.02f), (0.22f, top + 0.04f), Rgb.Hex("#c8a870"), 0.009f);
                c.Poly(new[] { (0.14f, top + 0.03f), (0.30f, top + 0.05f), (0.28f, top + 0.27f), (0.12f, top + 0.25f) }, col);
                c.Poly(new[] { (0.14f, top + 0.03f), (0.18f, top + 0.035f), (0.16f, top + 0.255f), (0.12f, top + 0.25f) }, FlitchFat, ink: false);
                return;

            // ⭐ Smoked fish (A508): a string of split kippers hung along a withy over the shoulder, golden-brown, their backs dark.
            case Goods.SmokedFish:
                c.Limb((0.04f, top - 0.01f), (0.36f, top - 0.07f), 0.016f, Wood);
                foreach (float kx in new[] { 0.11f, 0.18f, 0.25f, 0.32f })
                {
                    float ky = top - 0.01f - ((kx - 0.04f) * 0.19f);
                    c.Ell(kx, ky + 0.075f, 0.024f, 0.072f, col);
                    c.Stroke((kx, ky + 0.02f), (kx, ky + 0.13f), col.Shade(0.6f), 0.008f);
                }

                return;
            // ⭐ Bricks in a hod (A511): the bricklayer's open trough on the shoulder, red bricks stacked in it, its pole down in the hand.
            case Goods.Bricks:
                c.Limb((0.17f, top + 0.02f), (0.12f, top + 0.34f), 0.022f, Wood);
                c.Poly(new[] { (0.02f, top - 0.04f), (0.32f, top - 0.10f), (0.33f, top + 0.0f), (0.05f, top + 0.05f) }, Wood);
                foreach ((float bx, float by) in new[] { (0.09f, top - 0.05f), (0.17f, top - 0.07f), (0.25f, top - 0.09f), (0.13f, top - 0.11f), (0.21f, top - 0.13f) })
                {
                    c.Poly(new[] { (bx - 0.035f, by - 0.02f), (bx + 0.035f, by - 0.027f), (bx + 0.035f, by + 0.013f), (bx - 0.035f, by + 0.02f) }, col);
                }

                return;
            case Goods.Tools:
            case Goods.IronTools:
                c.Limb((-0.05f, top + 0.05f), (0.25f, top - 0.20f), 0.026f, Wood);
                c.Limb((0f, top + 0.05f), (0.28f, top - 0.12f), 0.026f, Wood);
                c.Ell(0.26f, top - 0.20f, 0.05f, 0.03f, col);
                c.Ell(0.29f, top - 0.12f, 0.05f, 0.03f, col);
                return;
        }

        if (pose == FigurePose.Back)
        {
            return; // held in front: hidden by the body walking away
        }

        float x0 = pose == FigurePose.Side ? 0.07f : 0f;
        switch (g)
        {
            case Goods.Produce:
            case Goods.Bread:
                c.Ell(x0, -0.52f, 0.13f, 0.075f, Basket);
                c.Ell(x0, -0.575f, 0.11f, 0.04f, col);
                break;
            case Goods.Apples:
            case Goods.Pears:
            case Goods.Cherries:
            {
                // fruit heaped in a basket, the handle over it
                c.Ell(x0, -0.52f, 0.13f, 0.075f, Basket);
                float r = g == Goods.Cherries ? 0.022f : 0.034f;
                foreach ((float fx2, float fy2) in new[] { (-0.07f, -0.565f), (0f, -0.575f), (0.07f, -0.565f), (-0.035f, -0.60f), (0.035f, -0.60f) })
                {
                    c.Ell(x0 + fx2, fy2, r, r * (g == Goods.Pears ? 1.25f : 1f), col);
                }

                c.Arc(x0, -0.56f, 0.11f, 200f, 340f, Basket.Shade(0.8f), 0.016f);
                break;
            }

            // ⭐ 7F (A506): the day's eggs in a basket, cream and brown, on a lining of straw.
            case Goods.Eggs:
                c.Ell(x0, -0.52f, 0.13f, 0.075f, Basket);
                c.Ell(x0, -0.555f, 0.115f, 0.035f, Rgb.Hex("#d9bf68"));
                foreach ((float ex, float ey, bool brown) in new[] { (-0.07f, -0.575f, false), (-0.02f, -0.585f, true), (0.035f, -0.58f, false), (0.08f, -0.57f, true), (0.005f, -0.62f, false), (-0.045f, -0.615f, false) })
                {
                    c.Ell(x0 + ex, ey, 0.024f, 0.031f, brown ? EggBrown : EggCream);
                }

                c.Arc(x0, -0.56f, 0.11f, 200f, 340f, Basket.Shade(0.8f), 0.016f);
                break;

            // ⭐ 7E's autumn (A503): nuts heaped brown in the basket; dug roots, pale and long, out over its rim.
            case Goods.Nuts:
                c.Ell(x0, -0.52f, 0.13f, 0.075f, Basket);
                foreach ((float nx, float ny) in new[] { (-0.075f, -0.56f), (-0.025f, -0.575f), (0.025f, -0.57f), (0.075f, -0.56f), (-0.05f, -0.60f), (0f, -0.61f), (0.05f, -0.60f) })
                {
                    c.Ell(x0 + nx, ny, 0.025f, 0.022f, col);
                }

                break;
            case Goods.Roots:
                c.Ell(x0, -0.52f, 0.13f, 0.075f, Basket);
                foreach ((float rx, float lean) in new[] { (-0.06f, -0.04f), (0f, 0.01f), (0.06f, 0.05f) })
                {
                    c.Limb((x0 + rx, -0.54f), (x0 + rx + lean, -0.66f), 0.026f, col);
                }

                c.Ell(x0, -0.555f, 0.11f, 0.035f, col.Shade(0.8f));
                break;

            // ⭐ 7D's garden (A500, `garden-art.md §2`): the lift heaped in a basket, each vegetable its own shape.
            case Goods.Cabbage:
            case Goods.Onions:
            case Goods.Carrots:
            case Goods.Turnips:
            case Goods.Beans:
                CarriedVegetables(c, g, x0, col);
                break;

            case Goods.Honey:
            {
                // honey in a glazed crock, a cloth tied over its mouth
                Rgb crock = Rgb.Hex("#8a5a2e"), cloth = Rgb.Hex("#e8dcc0");
                float jx = pose == FigurePose.Side ? 0.15f : 0f;
                c.Poly(new[] { (jx - 0.055f, -0.63f), (jx + 0.055f, -0.63f), (jx + 0.085f, -0.56f), (jx + 0.075f, -0.47f), (jx + 0.05f, -0.44f), (jx - 0.05f, -0.44f), (jx - 0.075f, -0.47f), (jx - 0.085f, -0.56f) }, crock);
                c.Ell(jx, -0.635f, 0.065f, 0.024f, cloth);
                c.Stroke((jx - 0.06f, -0.615f), (jx + 0.06f, -0.615f), Rgb.Hex("#b8402e"), 0.012f);
                foreach (float s in pose == FigurePose.Side ? new[] { 0.045f } : new[] { -0.075f, 0.075f })
                {
                    c.Ell(jx + s, -0.53f, 0.028f, 0.028f, w.Skin);
                }

                break;
            }

            // ⭐ A wheel of cheese in both arms (A508): yellow, its rind darker round the edge, the hands at its sides.
            case Goods.Cheese:
            {
                float cx = pose == FigurePose.Side ? 0.14f : 0f;
                c.Ell(cx, -0.53f, 0.12f, 0.075f, col.Shade(0.86f));
                c.Ell(cx, -0.555f, 0.115f, 0.05f, col);
                if (c.Detail)
                {
                    c.Ell(cx - 0.03f, -0.565f, 0.012f, 0.008f, col.Shade(0.8f), ink: false);
                    c.Ell(cx + 0.04f, -0.55f, 0.009f, 0.006f, col.Shade(0.8f), ink: false);
                }

                foreach (float s in pose == FigurePose.Side ? new[] { 0.06f } : new[] { -0.12f, 0.12f })
                {
                    c.Ell(cx + s, -0.53f, 0.028f, 0.028f, w.Skin);
                }

                break;
            }

            case Goods.Stone:
            case Goods.Iron:
                c.Poly(new[] { (x0 - 0.10f, -0.62f), (x0 + 0.10f, -0.62f), (x0 + 0.10f, -0.45f), (x0 - 0.10f, -0.45f) }, col);
                break;

            // ⭐ 7H (A511, `materials-art.md §2.6`): a dressed block in both arms — squared, pale, its top face lighter, a tooled line across
            // its face — never raw stone's grey lump.
            case Goods.CutStone:
                c.Poly(new[] { (x0 - 0.10f, -0.58f), (x0 + 0.10f, -0.58f), (x0 + 0.10f, -0.44f), (x0 - 0.10f, -0.44f) }, col.Shade(0.88f));
                c.Poly(new[] { (x0 - 0.10f, -0.58f), (x0 - 0.06f, -0.64f), (x0 + 0.13f, -0.64f), (x0 + 0.10f, -0.58f) }, col);
                if (c.Detail)
                {
                    foreach (float tx in new[] { -0.05f, 0f, 0.05f })
                    {
                        c.Stroke((x0 + tx, -0.565f), (x0 + tx + 0.01f, -0.455f), col.Shade(0.7f), 0.007f);
                    }
                }

                foreach (float s in pose == FigurePose.Side ? new[] { 0.06f } : new[] { -0.105f, 0.105f })
                {
                    c.Ell(x0 + s, -0.51f, 0.028f, 0.028f, w.Skin);
                }

                break;

            // ⭐ A wet lump of clay hugged in both arms (A511): a rounded heap, dark, a spade's flat cut on its face and the wet's sheen on top.
            case Goods.Clay:
                c.Ell(x0, -0.52f, 0.12f, 0.085f, col);
                c.Poly(new[] { (x0 + 0.03f, -0.58f), (x0 + 0.11f, -0.55f), (x0 + 0.10f, -0.47f), (x0 + 0.03f, -0.46f) }, col.Shade(0.8f), ink: false);
                c.Ell(x0 - 0.04f, -0.575f, 0.04f, 0.014f, ClayShine, ink: false);
                foreach (float s in pose == FigurePose.Side ? new[] { 0.06f } : new[] { -0.12f, 0.12f })
                {
                    c.Ell(x0 + s, -0.51f, 0.028f, 0.028f, w.Skin);
                }

                break;

            // ⭐ Roof tiles in both arms (A511): a stack of curved tiles seen end on — three arches nested, terracotta, each lit along its crown.
            case Goods.RoofTiles:
                foreach (float dy in new[] { 0f, -0.045f, -0.09f })
                {
                    c.Arc(x0, -0.46f + dy, 0.085f, 180f, 360f, col, 0.032f);
                    c.Arc(x0, -0.47f + dy, 0.085f, 230f, 310f, TileShine, 0.010f, ink: false);
                }

                foreach (float s in pose == FigurePose.Side ? new[] { 0.06f } : new[] { -0.11f, 0.11f })
                {
                    c.Ell(x0 + s, -0.49f, 0.028f, 0.028f, w.Skin);
                }

                break;

            // ⭐ Slates in both arms (A511): a bundle of thin blue-grey leaves edge on, their edges catching the light, tied round with cord.
            case Goods.Slate:
                c.Poly(new[] { (x0 - 0.11f, -0.60f), (x0 + 0.11f, -0.61f), (x0 + 0.11f, -0.45f), (x0 - 0.11f, -0.44f) }, col);
                for (int i = 1; i < 6; i++)
                {
                    float y = -0.60f + (i * 0.027f);
                    c.Stroke((x0 - 0.105f, y), (x0 + 0.105f, y - 0.004f), SlateLeaf, 0.008f);
                }

                c.Stroke((x0 + 0.02f, -0.61f), (x0 + 0.02f, -0.44f), Rgb.Hex("#c8a870"), 0.012f);
                foreach (float s in pose == FigurePose.Side ? new[] { 0.06f } : new[] { -0.115f, 0.115f })
                {
                    c.Ell(x0 + s, -0.52f, 0.028f, 0.028f, w.Skin);
                }

                break;
            case Goods.Fish:
                c.Ell(x0 + 0.13f, -0.33f, 0.026f, 0.10f, col);
                c.Ell(x0 + 0.21f, -0.33f, 0.026f, 0.10f, col);
                break;
            // ⭐ Ale is a cask held upright in both arms (A203, `tavern-figures-art.md §3.3`): bellied oak, two hoops, the lid, the hands on its belly.
            case Goods.Ale:
            case Goods.Cider: // 7C: every drink is a cask in the arms — a STAND-IN until the art lane says otherwise
            case Goods.Perry:
            case Goods.Mead:
            {
                c.Poly(new[] { (x0 - 0.085f, -0.67f), (x0 + 0.085f, -0.67f), (x0 + 0.108f, -0.535f), (x0 + 0.085f, -0.40f), (x0 - 0.085f, -0.40f), (x0 - 0.108f, -0.535f) }, Oak);
                c.Ell(x0, -0.67f, 0.085f, 0.024f, OakEnd);
                if (c.Detail)
                {
                    foreach (float sx in new[] { -0.05f, 0f, 0.05f })
                    {
                        c.Stroke((x0 + sx, -0.645f), (x0 + (sx * 1.1f), -0.415f), Oak.Shade(0.72f), 0.008f);
                    }
                }

                foreach (float hy in new[] { -0.615f, -0.455f })
                {
                    c.Stroke((x0 - 0.098f, hy), (x0 + 0.098f, hy), Hoop, 0.020f);
                }

                foreach (float s in pose == FigurePose.Side ? new[] { 1f } : new[] { -1f, 1f })
                {
                    c.Ell(x0 + (s * 0.105f), -0.53f, 0.03f, 0.03f, w.Skin);
                }

                break;
            }

            // ⭐ A remedy (A345, `herbalist-art.md §6.3`): the plum jar of `goods/remedy` in both hands, its cream cover on — the
            // herbalist to the sick, a housemate bringing one home.
            case Goods.Remedy:
            {
                float jx = pose == FigurePose.Side ? 0.15f : 0f;
                c.Poly(new[] { (jx - 0.05f, -0.62f), (jx + 0.05f, -0.62f), (jx + 0.075f, -0.57f), (jx + 0.075f, -0.50f), (jx + 0.05f, -0.46f), (jx - 0.05f, -0.46f), (jx - 0.075f, -0.50f), (jx - 0.075f, -0.57f) }, RemedyJar);
                c.Ell(jx, -0.625f, 0.06f, 0.022f, JarCover);
                foreach (float s in pose == FigurePose.Side ? new[] { 0.04f } : new[] { -0.065f, 0.065f })
                {
                    c.Ell(jx + s, -0.53f, 0.028f, 0.028f, w.Skin);
                }

                break;
            }

            // Herbs (A345): a bunch held in both arms, the leaves and a flower over the stems' tie — the herbs icon's bunch.
            case Goods.Herbs:
                c.Limb((x0, -0.55f), (x0 + 0.01f, -0.45f), 0.035f, HerbStem);
                foreach ((float sx, float sy, Rgb leaf) in new[] { (-0.06f, -0.58f, HerbLeaf), (0.06f, -0.58f, HerbLeaf), (0f, -0.61f, HerbLeaf.Shade(0.9f)), (-0.03f, -0.555f, HerbLeaf), (0.03f, -0.555f, HerbLeaf.Shade(0.9f)), (0.015f, -0.64f, HerbFlower), (-0.045f, -0.62f, HerbFlower) })
                {
                    c.Ell(x0 + sx, sy, 0.036f, 0.026f, leaf);
                }

                c.Ell(x0 + 0.004f, -0.51f, 0.03f, 0.016f, TrugHandle);
                break;
            case Goods.Clothing:
            case Goods.Leather:
                for (int k = 0; k < 3; k++)
                {
                    float dy = -0.035f * k;
                    c.Poly(new[] { (x0 - 0.11f, -0.50f + dy), (x0 + 0.11f, -0.50f + dy), (x0 + 0.11f, -0.465f + dy), (x0 - 0.11f, -0.465f + dy) }, col.Shade(1f - (0.07f * k)));
                }

                break;
            default:
                c.Ell(x0, -0.55f, 0.10f, 0.08f, col);
                break;
        }
    }

    /// <summary>
    /// ⭐ The herbalist's trug on the free arm (A345, `herbalist-art.md §6.2`), whenever the sickle is out — going to the herbs and
    /// at them: a shallow basket, a few leaves and a flower over its rim, the handle arched over. Hidden from behind.
    /// </summary>
    private static void Trug(Canvas c, FigurePose pose)
    {
        if (pose == FigurePose.Back)
        {
            return;
        }

        float tx = pose == FigurePose.Side ? -0.04f : -0.2f;
        foreach ((float sx, float sy, Rgb col) in new[] { (-0.05f, -0.50f, HerbLeaf), (0f, -0.52f, HerbFlower), (0.04f, -0.50f, HerbLeaf), (-0.02f, -0.49f, HerbLeaf) })
        {
            c.Ell(tx + sx, sy, 0.03f, 0.022f, col);
        }

        c.Poly(new[] { (tx - 0.12f, -0.48f), (tx + 0.10f, -0.48f), (tx + 0.08f, -0.41f), (tx - 0.10f, -0.41f) }, Basket);
        c.Arc(tx - 0.01f, -0.48f, 0.09f, 180f, 360f, TrugHandle, 0.014f);
    }

    /// <summary>The priest's robe (A493): a dark aubergine, kept dark — the figure's own, not <see cref="Pigment"/>'s.</summary>
    internal static readonly Rgb PriestRobe = Rgb.Hex("#4b4060");

    /// <summary>The priest's stole: a pale linen.</summary>
    internal static readonly Rgb StoleCloth = Rgb.Hex("#efe6cf");

    /// <summary>
    /// The priest's stole (A493): a pale band round the neck, its two ends down the front to the knee, a darker fringe at each;
    /// from behind, the band across the shoulders; from the side, one end.
    /// </summary>
    private static void Stole(Canvas c, Who w, FigurePose pose, float top)
    {
        if (!w.Priest)
        {
            return;
        }

        float lean = w.Stoop + w.Sway;
        switch (pose)
        {
            case FigurePose.Front:
                c.Poly(new[] { (-0.075f + lean, top - 0.005f), (-0.035f + lean, top - 0.005f), (-0.03f, -0.22f), (-0.075f, -0.22f) }, StoleCloth);
                c.Poly(new[] { (0.035f + lean, top - 0.005f), (0.075f + lean, top - 0.005f), (0.075f, -0.22f), (0.03f, -0.22f) }, StoleCloth);
                c.Poly(new[] { (-0.08f, -0.24f), (-0.025f, -0.24f), (-0.025f, -0.215f), (-0.08f, -0.215f) }, StoleCloth.Shade(0.85f));
                c.Poly(new[] { (0.025f, -0.24f), (0.08f, -0.24f), (0.08f, -0.215f), (0.025f, -0.215f) }, StoleCloth.Shade(0.85f));
                break;
            case FigurePose.Back:
                c.Poly(new[] { (-0.09f + lean, top - 0.005f), (0.09f + lean, top - 0.005f), (0.08f + lean, top - 0.045f), (-0.08f + lean, top - 0.045f) }, StoleCloth);
                break;
            default:
                c.Poly(new[] { (0.02f + lean, top - 0.005f), (0.065f + lean, top - 0.005f), (0.06f, -0.22f), (0.02f, -0.22f) }, StoleCloth);
                break;
        }
    }

    /// <summary>The keeper's linen cloth over one shoulder.</summary>
    private static void ShoulderCloth(Canvas c, Who w, FigurePose pose, float top)
    {
        if (!w.Cloth)
        {
            return;
        }

        switch (pose)
        {
            case FigurePose.Front:
                c.Poly(new[] { (-0.155f, top - 0.01f), (-0.075f, top - 0.01f), (-0.085f, -0.55f), (-0.15f, -0.565f) }, Linen);
                break;
            case FigurePose.Back:
                c.Poly(new[] { (0.155f, top - 0.01f), (0.075f, top - 0.01f), (0.085f, -0.58f), (0.15f, -0.595f) }, Linen);
                break;
            default:
                c.Poly(new[] { (-0.07f, top - 0.015f), (0.02f, top - 0.015f), (-0.01f, -0.57f), (-0.075f, -0.58f) }, Linen);
                break;
        }
    }

    /// <summary>How far forward the hand with the paper is held, seen from the side.</summary>
    internal const float PaperSide = 0.05f;

    /// <summary>
    /// ⭐ Paper from the library (A246, <c>library-paper-art.md §4</c>; Joe's pick of three): two blank sheets, a little fanned,
    /// in the hand at their side — drawn last, so a cloak never covers it; the same hand from behind, and clear of an elder's
    /// stick. Hugging in against the cold they are clutched to the chest under the arm.
    /// </summary>
    private static void PaperInHand(Canvas c, Who w, FigurePose pose, FigureHold hold)
    {
        if (!w.Paper)
        {
            return;
        }

        if (hold == FigureHold.Hug)
        {
            if (pose == FigurePose.Back)
            {
                return; // held in front: hidden by the body walking away
            }

            SheetOf(c, pose == FigurePose.Side ? 0.10f : -0.02f, -0.64f, 0.15f, 0.19f, -10f, Sheet);
            if (pose == FigurePose.Side)
            {
                c.Ell(0.10f, -0.56f, 0.032f, 0.032f, w.Skin);
                return;
            }

            c.Limb((-0.15f, -0.57f), (0.06f, -0.60f), 0.058f, w.Sleeve);
            c.Ell(0.07f, -0.60f, 0.03f, 0.03f, w.Skin);
            return;
        }

        bool side = pose == FigurePose.Side;
        float m = pose == FigurePose.Back ? -1f : 1f;
        (float x, float y) = side ? (PaperSide, -0.45f) : (-0.185f * m, -0.45f);
        float o = side ? 0.025f : -0.035f * m;
        SheetOf(c, x + o - (0.02f * m), y + 0.055f, 0.155f, 0.20f, 16f * m, Sheet.Shade(0.86f));
        SheetOf(c, x + o + (0.01f * m), y + 0.06f, 0.155f, 0.20f, -8f * m, Sheet);
        c.Ell(x + (side ? -0.01f : 0.02f * m), y - 0.015f, 0.034f, 0.034f, w.Skin);
    }

    /// <summary>
    /// ⭐ The posy (A356, `cemetery-leftovers-art.md` call 10 B): a primrose, a dog-rose and a daisy on a green stem — in the clasped
    /// hands at a grave, in the free hand on the way there. Hidden from behind.
    /// </summary>
    private static void PosyInHand(Canvas c, Who w, FigurePose pose, FigureHold hold, (float X, float Y) hand)
    {
        if (!w.Posy || pose == FigurePose.Back)
        {
            return;
        }

        (float px, float py) = hold == FigureHold.Mourn ? hand : pose == FigurePose.Side ? (PaperSide, -0.45f) : (-0.185f, -0.45f);
        c.Stroke((px, py), (px + 0.01f, py + 0.10f), PosyLeaf, 0.012f);
        c.Ell(px - 0.03f, py - 0.035f, 0.026f, 0.024f, PosyPrimrose);
        c.Ell(px + 0.025f, py - 0.045f, 0.026f, 0.024f, PosyRose);
        c.Ell(px, py - 0.07f, 0.026f, 0.024f, PosyDaisy);
        c.Ell(px + 0.04f, py - 0.005f, 0.02f, 0.014f, PosyLeaf, ink: false);
    }

    /// <summary>
    /// ⭐ The grave's earth (A356): clods off the spade to the right onto the heap at the toss; tipped into the grave before them at the fill.
    /// </summary>
    private static void EarthInTheAir(Canvas c, Who w, FigureKey f)
    {
        if (w.Tool != Tool.Spade || f.Hold != FigureHold.Tool || f.Walking)
        {
            return;
        }

        foreach ((float x, float y, float r) in EarthOf(f.Beat))
        {
            c.Ell(x, y, r, r * 0.9f, Clod);
        }
    }

    /// <summary>One sheet of paper about its middle, turned some degrees clockwise on screen.</summary>
    private static void SheetOf(Canvas c, float cx, float cy, float wide, float tall, float degrees, Rgb col)
    {
        float a = degrees * MathF.PI / 180f, co = MathF.Cos(a), si = MathF.Sin(a);
        (float, float) At(float x, float y) => (cx + (x * co) - (y * si), cy + (x * si) + (y * co));
        c.Poly(new[] { At(-wide / 2f, -tall / 2f), At(wide / 2f, -tall / 2f), At(wide / 2f, tall / 2f), At(-wide / 2f, tall / 2f) }, col);
    }

    private static void Cart(Canvas c, Who w, FigurePose pose)
    {
        if (!w.CartOn)
        {
            return;
        }

        Rgb bed = Rgb.Hex("#8a6238");
        if (pose == FigurePose.Side)
        {
            c.Poly(new[] { (-0.72f, -0.48f), (-0.28f, -0.48f), (-0.30f, -0.28f), (-0.70f, -0.28f) }, bed);
            c.Limb((-0.28f, -0.42f), (0.12f, -0.47f), 0.02f, Wood);
            c.Ell(-0.50f, -0.14f, 0.13f, 0.13f, Rgb.Hex("#5a4028"));
            c.Ell(-0.50f, -0.14f, 0.05f, 0.05f, Rgb.Hex("#a8885a"));
        }
        else
        {
            c.Poly(new[] { (-0.26f, -0.80f), (0.26f, -0.80f), (0.26f, -0.52f), (-0.26f, -0.52f) }, bed);
            c.Poly(new[] { (-0.26f, -0.80f), (0.26f, -0.80f), (0.22f, -0.86f), (-0.22f, -0.86f) }, bed.Shade(1.15f));
        }
    }

    private static void ShiverMarks(Canvas c, Who w, FigurePose pose, float top)
    {
        if (!w.Cold)
        {
            return;
        }

        float hy = top - (0.10f * w.HeadK);
        for (int s = -1; s <= 1; s += 2)
        {
            if (pose == FigurePose.Side && s < 0)
            {
                continue;
            }

            c.Arc(s * 0.12f, hy, 0.09f, s > 0 ? -40f : 140f, s > 0 ? 40f : 220f, Shiver, 0.016f, ink: false);
            c.Arc(s * 0.12f, hy, 0.15f, s > 0 ? -35f : 145f, s > 0 ? 35f : 215f, Shiver, 0.016f, ink: false);
        }
    }

    // ------------------------------------------------------------------ the work's two poses (A130, villager-animation.md §1)
    /// <summary>
    /// How a tool that swings is held in its two working poses: the hand moved from where A93 holds it (0.21, -0.46) and
    /// the tool turned about the hand, degrees clockwise on screen. Beat 1 is the tool raised, beat 2 the stroke —
    /// <c>anim.py</c>'s <c>WORK</c> frames 1 and 2, as mocked on Joe's Hollowmere.
    /// </summary>
    private static (float Dx, float Dy, float Degrees)? WorkPose(Tool tool, int beat) => (tool, beat) switch
    {
        (Tool.Axe or Tool.Pick, 1) => (-0.04f, -0.30f, 28f),
        (Tool.Axe or Tool.Pick, 2) => (-0.13f, 0.10f, -150f),
        (Tool.Hammer, 1) => (-0.02f, -0.24f, 22f),
        (Tool.Hammer, 2) => (-0.09f, 0.03f, -105f),
        (Tool.Fork, 1) => (0f, -0.12f, 14f),
        (Tool.Fork, 2) => (0f, 0.05f, -22f),
        (Tool.Spade, DigDrive) => (0.02f, 0.10f, 0f),
        (Tool.Spade, DigLift) => (-0.02f, -0.04f, -42f),
        (Tool.Spade, DigToss) => (0.02f, -0.16f, -82f),
        (Tool.Spade, FillTip) => (-0.02f, 0.04f, 22f),
        (Tool.Rake, RakeReach) => (0.03f, 0.04f, -16f),
        (Tool.Rake, RakePull) => (-0.05f, -0.02f, 10f),
        (Tool.Spade, 1) => (0f, -0.10f, -18f),
        (Tool.Spade, 2) => (0f, 0.07f, 0f),
        (Tool.Rod, 1) => (0f, -0.02f, 3f),
        (Tool.Rod, 2) => (0f, 0.02f, -7f),

        // ⭐ The cast (A277, `fishing-animation.md §3`, Joe: "B, as recommended"): fish.py's poses, to the number. Turned
        // toward the water (+), drawn mirrored when the water is to the left; the line is the map's from here on.
        (Tool.Rod, RodBack) => (-0.03f, -0.05f, -62f),
        (Tool.Rod, RodForward) => (0.04f, 0f, 38f),
        (Tool.Rod, RodWait) => (0f, 0f, 14f),
        (Tool.Rod, RodDip) => (0f, 0.015f, 20f),
        (Tool.Rod, RodStrike) => (-0.02f, -0.05f, -34f),
        (Tool.Rod, RodBent) => (-0.02f, -0.05f, -18f),
        (Tool.Rod, RodHaul) => (-0.01f, -0.03f, -14f),
        (Tool.Rod, NetThrow) => (0f, -0.04f, 0f),

        // ⭐ At a face (A282, `varied-work.md §3`, Joe: "B, as recommended"): the wedge driven with a mallet — the hammer's own two
        // poses, the body stooped by the map — and a breather, the pick lowered and the weight back.
        (Tool.Hammer, MalletRaise) => (-0.02f, -0.24f, 22f),
        (Tool.Hammer, MalletStrike) => (-0.09f, 0.03f, -105f),
        (Tool.Pick or Tool.Axe, Breather) => (0.02f, 0.06f, -12f),

        // ⭐ The forester felling (A296): the axe in the spade's place, the axe's own two poses and its breather.
        (Tool.Axe, FellRaise) => (-0.04f, -0.30f, 28f),
        (Tool.Axe, FellStrike) => (-0.13f, 0.10f, -150f),
        (Tool.Axe, FellRest) => (0.02f, 0.06f, -12f),

        // ⭐ The other outdoor trades (A297): the sower's seed basket in the farmer's fork's place — reached into, then the toss up
        // and out; the herdsman's fork in the crook's place for hay — the fork's own two poses.
        (Tool.Basket, SowReach) => (-0.02f, 0.06f, 0f),
        (Tool.Basket, SowToss) => (0.05f, -0.12f, 0f),
        (Tool.Fork, HayLift) => (0f, -0.12f, 14f),
        (Tool.Fork, HayPitch) => (0f, 0.05f, -22f),
        // ⭐ The shears (A409): reached down to the fleece at his side and opened, then the snip drawn along it.
        (Tool.Shears, ShearOpen) => (0.03f, 0.17f, 0f),
        (Tool.Shears, ShearSnip) => (0.07f, 0.19f, 0f),
        // ⭐ The herbalist's cut (A345, §6.2 A): reached forward and down to the stems, then the cut drawn back — the hand within an
        // arm's length of the leaned shoulder (A348: A345's hand dropped to the knee and stretched the arm to twice its length).
        (Tool.Sickle, 1) => (0.10f, 0.06f, 60f),
        (Tool.Sickle, 2) => (-0.02f, 0.04f, -25f),
        (Tool.Basket, 1) => (-0.02f, 0.06f, 0f),
        (Tool.Basket, 2) => (-0.05f, 0.16f, 0f),
        (Tool.Saw, 1) => (0.05f, -0.02f, 0f),
        (Tool.Saw, 2) => (-0.04f, 0.02f, 0f),
        (Tool.Peel, 1) => (0.03f, -0.04f, 10f),
        (Tool.Peel, 2) => (0.06f, 0f, -12f),
        // ⭐ The trapper (A503): reached down to the run, the peg pressed in — then the noose drawn open, the hand a little back.
        (Tool.Snare, SnareSet) => (0.08f, 0.36f, 0f),
        (Tool.Snare, SnarePull) => (0.03f, 0.30f, 0f),
        // ⭐ The milking (A508): reached down to the udder by the pail, the hand drawing down — and up again for the next.
        (Tool.MilkPail, MilkPull) => (0.07f, 0.32f, 0f),
        (Tool.MilkPail, MilkStrip) => (0.07f, 0.37f, 0f),
        (Tool.Bow, 1) => (-0.03f, -0.18f, -60f),
        (Tool.Bow, 2) => (-0.03f, -0.20f, -80f),
        _ => null,
    };

    /// <summary>The cast's beats past the dip's two (A277): the rod back, forward, waiting, dipping, struck, bent by a big fish,
    /// hauling, and the net thrown (the rod laid by). From <see cref="RodBack"/> on the rod's own hanging line is not painted:
    /// the map draws the line out to the float.</summary>
    internal const int RodBack = 3, RodForward = 4, RodWait = 5, RodDip = 6, RodStrike = 7, RodBent = 8, RodHaul = 9, NetThrow = 10;

    /// <summary>At a face (A282): the mallet raised and struck (the pick swapped for the mallet), and the breather.</summary>
    internal const int MalletRaise = 11, MalletStrike = 12, Breather = 13;

    /// <summary>The forester felling (A296): the axe raised and struck, and its breather — the spade swapped for the axe.</summary>
    internal const int FellRaise = 14, FellStrike = 15, FellRest = 16;

    /// <summary>The sower (A297): the seed basket reached into and the toss — the basket swapped in for the fork.</summary>
    internal const int SowReach = 17, SowToss = 18;

    /// <summary>The herdsman at hay (A297): the fork lifted and pitched — the fork swapped in for the crook.</summary>
    internal const int HayLift = 19, HayPitch = 20;

    /// <summary>
    /// ⭐ The groundskeeper (A356, `cemetery-leftovers-art.md` calls 8–9): the dig — the spade driven in, a clod lifted, tossed onto
    /// the heap — then the fill, the heap scooped (the lift's picture) and tipped back; and the rake reached out and drawn in.
    /// </summary>
    internal const int DigDrive = 21, DigLift = 22, DigToss = 23, FillTip = 24, RakeReach = 25, RakePull = 26;

    /// <summary>The herdsman shearing (A409): the shears opened at the fleece, and the snip.</summary>
    internal const int ShearOpen = 27, ShearSnip = 28;

    /// <summary>How far the herdsman bends over the sheep (A409): deeper than the herbalist's cut — a sheep's back is lower than herbs' stems.</summary>
    internal const float ShearStoop = 0.13f;

    /// <summary>The trapper at a run (A503): the peg pressed in, and the noose drawn open.</summary>
    internal const int SnareSet = 29, SnarePull = 30;

    /// <summary>How far the trapper crouches to the run (A503): deeper than the shearer — a snare is set at the ground.</summary>
    internal const float SnareStoop = 0.15f;

    /// <summary>The herdsman milking (A508): the hand up at the udder, and drawn down.</summary>
    internal const int MilkPull = 31, MilkStrip = 32;

    /// <summary>How far the milker crouches to the udder (A508): deeper than the trapper at the run — the udder is at the knee (0.15 read as standing in the window, A509).</summary>
    internal const float MilkStoop = 0.22f;

    /// <summary>The milking pail's staves, and the milk in it — the probe counts the milk as light pixels.</summary>
    private static readonly Rgb PailWood = Rgb.Hex("#9a7448"), MilkInThePail = Rgb.Hex("#f8f6ef");

    /// <summary>The highest beat any person is painted in.</summary>
    internal const int MostBeats = MilkStrip;

    /// <summary>Pure (A356): how far the groundskeeper bends into a beat of the dig, the fill or the rake; 0 for any other beat.</summary>
    internal static float DigStoop(int beat) => beat switch
    {
        DigDrive => 0.07f,
        DigLift => 0.06f,
        DigToss => 0.02f,
        FillTip => 0.08f,
        RakeReach => 0.07f,
        RakePull => 0.03f,
        _ => 0f,
    };

    private static readonly (float X, float Y, float R)[] TossedEarth = { (0.50f, -0.62f, 0.045f), (0.58f, -0.52f, 0.03f), (0.44f, -0.70f, 0.022f) };
    private static readonly (float X, float Y, float R)[] TippedEarth = { (0.08f, 0.07f, 0.04f), (0.0f, 0.12f, 0.03f), (0.15f, 0.11f, 0.024f) };

    /// <summary>
    /// ⭐ Pure (A356): the clods in the air in a beat, in figure units from the feet (facing us) — off the spade to the right onto the
    /// heap at the toss, down into the grave before their feet at the tip; none otherwise.
    /// </summary>
    internal static (float X, float Y, float R)[] EarthOf(int beat) => beat switch
    {
        DigToss => TossedEarth,
        FillTip => TippedEarth,
        _ => Array.Empty<(float, float, float)>(),
    };

    /// <summary>
    /// ⭐ Pure (A356): where the clod on the spade's blade is in a beat — the lift (and the fill's scoop, the same picture) — turned with
    /// the spade about the hand as <see cref="WorkPose"/> holds it; null for a beat with no earth on the blade.
    /// </summary>
    internal static (float X, float Y)? ClodOnTheSpadeAt(int beat)
    {
        if (beat != DigLift || WorkPose(Tool.Spade, beat) is not (float dx, float dy, float degrees))
        {
            return null;
        }

        (float hx, float hy) = (0.21f + dx, -0.46f + dy);
        float a = degrees * MathF.PI / 180f, ox = 0.06f, oy = -0.07f - hy;
        return (hx + (ox * MathF.Cos(a)) - (oy * MathF.Sin(a)), hy + (ox * MathF.Sin(a)) + (oy * MathF.Cos(a)));
    }

    /// <summary>Where the clasped hands are at a grave (A356), facing us and from the side.</summary>
    internal static readonly (float X, float Y) MournHands = (0f, -0.47f), MournHandsSide = (0.08f, -0.47f);

    /// <summary>The waving arm's elbow (A425): out from the shoulder, a little above it.</summary>
    internal static readonly (float X, float Y) WaveElbow = (0.28f, -0.80f);

    /// <summary>
    /// Pure (A425): where the waving hand is in a beat — out (0), upright over the head (1), in (2). Above the head in each: the
    /// top of an adult's head is about −0.95.
    /// </summary>
    internal static (float X, float Y) WaveHand(int beat) => beat switch
    {
        0 => (0.33f, -1.03f),
        2 => (0.17f, -1.05f),
        _ => (0.25f, -1.09f),
    };

    /// <summary>How far a bowed head drops (A356).</summary>
    internal const float BowDrop = 0.03f;

    /// <summary>
    /// Pure (A356): how tall a person of this stage is painted, in an adult's height (the painter's own scale) — the map stands
    /// a mourner's feet beside a grave by it.
    /// </summary>
    internal static float HeightOf(LifeStage stage) => stage switch
    {
        LifeStage.Child => 0.62f,
        LifeStage.Elder => 0.94f,
        _ => 1f,
    };

    /// <summary>How far the herbalist's body leans into the cut (A345): the elder's stoop twice over, the forager's bend deeper.</summary>
    internal const float SickleStoop = 0.10f;

    /// <summary>
    /// ⭐ Pure: where the rod's tip is in a beat, in figure units from the feet (x to the right, unmirrored; up negative) — the
    /// hand where <see cref="WorkPose"/> puts it and the tip <see cref="ToolFront"/> paints, turned about the hand the same way.
    /// An adult's: the map scales it by the person's height.
    /// </summary>
    internal static (float X, float Y) RodTip(int beat)
    {
        (float dx, float dy, float degrees) = WorkPose(Tool.Rod, beat) ?? (0f, 0f, 0f);
        float hx = 0.21f + dx, hy = -0.46f + dy;
        float vx = 0.42f, vy = -1.18f - hy;
        float a = degrees * MathF.PI / 180f;
        return (hx + (vx * MathF.Cos(a)) - (vy * MathF.Sin(a)), hy + (vx * MathF.Sin(a)) + (vy * MathF.Cos(a)));
    }

    /// <summary>The trade's tool as a person of this age holds it: none for a child, the stick for an elder.</summary>
    private static Tool ToolOf(JobKind? trade, LifeStage stage) =>
        stage == LifeStage.Child ? Tool.None : stage == LifeStage.Elder ? Tool.Stick : LookOf(trade).Tool;

    /// <summary>⭐ Pure (A622): the trade whose tool this figure swings — on harvest ground the woodcutter's axe or the quarrier's pick, else their own.</summary>
    internal static JobKind? ToolTradeOf(FigureKey f) => f.Harvest switch
    {
        HarvestTool.Axe => JobKind.Woodcutter,
        HarvestTool.Pick => JobKind.Quarrier,
        _ => f.Trade,
    };

    /// <summary>
    /// Seconds a swing of this person's tool takes at the game's 1× (§1): the axe and the pick 1.6, the hammer 1.2, the saw
    /// 0.96, the rod's dip 4.8, the rest 2.4; 0 when their tool has no working poses (the crook, the book, a child, an
    /// elder's stick, a trade with no tool).
    /// </summary>
    internal static float SwingSeconds(JobKind? trade, LifeStage stage) => ToolOf(trade, stage) switch
    {
        Tool.Axe or Tool.Pick => 1.6f,
        Tool.Hammer => 1.2f,
        Tool.Saw => 0.96f,
        Tool.Rod => 4.8f,
        Tool.Fork or Tool.Spade or Tool.Basket or Tool.Peel or Tool.Bow or Tool.Sickle => 2.4f,
        _ => 0f,
    };

    /// <summary>How far the body bends into the stroke, as a share of its height (picking, digging, pitching).</summary>
    internal static float StoopOf(JobKind? trade, LifeStage stage) => ToolOf(trade, stage) switch
    {
        Tool.Basket or Tool.Sickle => 0.06f,
        Tool.Spade => 0.03f,
        Tool.Fork => 0.02f,
        _ => 0f,
    };

    /// <summary>
    /// What a person's figure is painted in: skin, hair, gown, sleeves, apron and hood (null for none), what is on the head, what is in
    /// the hand, the priest's stole and the cloth over a shoulder.
    /// </summary>
    internal readonly record struct Dress(Rgb Skin, Rgb Hair, Rgb Gown, Rgb Sleeve, Rgb? Apron, Rgb? Hood, Head Head, Tool Tool, bool Stoled, bool Cloth);

    /// <summary>⭐ Pure (A493, A548): what the figure of this key is painted in — the portrait is dressed by it (<see cref="PortraitPainter"/>), so the two cannot disagree.</summary>
    internal static Dress DressOf(FigureKey f)
    {
        var w = new Who(f);
        return new Dress(w.Skin, w.Hair, w.Gown, w.Sleeve, w.Apron, w.Hood, w.Head, w.Tool, w.Priest, w.Cloth);
    }

    // ------------------------------------------------------------------ one person
    /// <summary>Paints one person <see cref="BakeHeight"/> pixels tall (an adult; a child and an elder less).</summary>
    internal static PaintedFigure Paint(FigureKey f)
    {
        var w = new Who(f);
        float hk = BakeHeight * w.K;
        var c = new Canvas(hk) { Flip = f.Flip };
        FigurePose pose = f.Pose;

        // At work facing us with a tool that swings, beats 1 and 2 move the hand and turn the tool about it (A130).
        (float Dx, float Dy, float Degrees)? swung = f.Hold == FigureHold.Tool && !f.Walking && pose == FigurePose.Front
            ? WorkPose(w.Tool, f.Beat) : null;
        (float X, float Y) workHand = swung is (float dx, float dy, _) ? (0.21f + dx, -0.46f + dy) : (0.21f, -0.46f);

        if (pose != FigurePose.Side)
        {
            Cart(c, w, pose);
        }

        CoatBack(c, w, pose);
        LoadBehind(c, w, pose);
        if (f.ToolOut)
        {
            if (swung is (_, _, float turned))
            {
                c.TurnAbout(workHand, turned);
            }

            ToolBehind(c, w, pose, swung is not null ? workHand : pose != FigurePose.Side ? (w.Elder ? (0.185f, -0.45f) : (0.21f, -0.46f)) : (0.09f, -0.45f));
            c.Turn = null;
        }

        Legs(c, w, pose, f.Walking, f.Beat);
        // Walking toward or away, the hem swings toward the stepping leg (A130, after play: the legs alone barely moved there).
        float hemSwing = f.Walking && pose != FigurePose.Side ? (f.Beat == 0 ? -0.03f : 0.03f) : 0f;
        float top = Gown(c, w, pose, hemSwing);
        (float, float) hand = Arms(c, w, pose, top, f.Hold, f.Walking, f.Beat, workHand);
        CoatFront(c, w, pose, top);
        ShoulderCloth(c, w, pose, top);
        Stole(c, w, pose, top);
        bool logsUnderHead = w.Good == Goods.Logs && pose != FigurePose.Side;
        if (logsUnderHead)
        {
            LoadFront(c, w, pose, top);
        }

        HeadOf(c, w, pose, top);
        WoolCap(c, w, pose, top);
        if (f.ToolOut)
        {
            if (swung is (_, _, float turned))
            {
                c.TurnAbout(hand, turned);
            }

            ToolFront(c, w, pose, hand);
            c.Turn = null;
        }

        if (!logsUnderHead)
        {
            LoadFront(c, w, pose, top);
        }

        PaperInHand(c, w, pose, f.Hold);
        PosyInHand(c, w, pose, f.Hold, hand);
        EarthInTheAir(c, w, f);
        if (f.ToolOut && w.Tool == Tool.Sickle)
        {
            Trug(c, pose);
        }

        if (pose == FigurePose.Side)
        {
            Cart(c, w, pose);
        }

        ShiverMarks(c, w, pose, top);
        return Finish(c, hk, shadowOnly: false);
    }

    /// <summary>
    /// ⭐ The shadow on the ground, painted once on its own (A130): an adult's, on an adult's canvas, so it lies at the feet
    /// of any person's picture drawn the same way and scales with them. It is drawn under a person and not moved with them,
    /// so a step's rise and a lean read against the ground. Until A130 it was part of every person's painting.
    /// </summary>
    internal static PaintedFigure PaintShadow() => Finish(new Canvas(BakeHeight), BakeHeight, shadowOnly: true);

    /// <summary>
    /// The light from the upper left as a soft darkening to the right, the ink outline round the whole silhouette; or,
    /// alone, the shadow on the ground to the lower right; then the supersample averaged down.
    /// </summary>
    private static PaintedFigure Finish(Canvas c, float hk, bool shadowOnly)
    {
        int W = c.W, H = c.H;
        int r = Math.Max(1, (int)MathF.Round(Supersample * 0.5f));

        // the silhouette grown by r: a max filter, rows then columns
        var mask = new byte[W * H];
        for (int k = 0; k < mask.Length; k++)
        {
            mask[k] = (byte)((c.Px[k] >> 24) != 0 ? 1 : 0);
        }

        var rows = new byte[W * H];
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                byte m = 0;
                for (int d = Math.Max(0, x - r); d <= Math.Min(W - 1, x + r) && m == 0; d++)
                {
                    m = mask[(y * W) + d];
                }

                rows[(y * W) + x] = m;
            }
        }

        var grown = new byte[W * H];
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                byte m = 0;
                for (int d = Math.Max(0, y - r); d <= Math.Min(H - 1, y + r) && m == 0; d++)
                {
                    m = rows[(d * W) + x];
                }

                grown[(y * W) + x] = m;
            }
        }

        // the shadow: an ellipse at the feet, to the lower right, softened
        float S = c.S;
        float sx = (FeetFromLeft + 0.10f) * S, sy = (FeetFromTop + 0.02f) * S;
        float srx = 0.22f * S, sry = 0.065f * S;
        var shadow = new float[shadowOnly ? W * H : 0];
        if (shadowOnly)
        {
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f - sx) / srx, dy = (y + 0.5f - sy) / sry;
                    if ((dx * dx) + (dy * dy) <= 1f)
                    {
                        shadow[(y * W) + x] = 105f / 255f;
                    }
                }
            }

            BoxBlur(shadow, W, H, Math.Max(1, (int)(0.035f * S)));
            BoxBlur(shadow, W, H, Math.Max(1, (int)(0.035f * S)));
        }

        // compose at the supersample, then average each Supersample² block, premultiplied
        int ow = (W + Supersample - 1) / Supersample, oh = (H + Supersample - 1) / Supersample;
        var acc = new float[ow * oh * 4];
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                int k = (y * W) + x;
                float rr, gg, bb, aa;
                uint px = c.Px[k];
                if ((px >> 24) != 0)
                {
                    // the light: darker toward the right, up to 16% ink
                    float dark = 0.16f * x / W;
                    rr = Lerp(px & 0xff, Ink.R, dark);
                    gg = Lerp((px >> 8) & 0xff, Ink.G, dark);
                    bb = Lerp((px >> 16) & 0xff, Ink.B, dark);
                    aa = 1f;
                }
                else if (grown[k] != 0)
                {
                    rr = Ink.R;
                    gg = Ink.G;
                    bb = Ink.B;
                    aa = 0.92f;
                }
                else
                {
                    rr = Ink.R;
                    gg = Ink.G;
                    bb = Ink.B;
                    aa = shadowOnly ? shadow[k] : 0f;
                }

                int o = (((y / Supersample) * ow) + (x / Supersample)) * 4;
                acc[o] += rr * aa;
                acc[o + 1] += gg * aa;
                acc[o + 2] += bb * aa;
                acc[o + 3] += aa;
            }
        }

        var rgba = new byte[ow * oh * 4];
        const float n = Supersample * Supersample;
        for (int o = 0; o < ow * oh; o++)
        {
            float a = acc[(o * 4) + 3];
            if (a <= 0f)
            {
                continue;
            }

            rgba[o * 4] = (byte)Math.Clamp((int)MathF.Round(acc[o * 4] / a), 0, 255);
            rgba[(o * 4) + 1] = (byte)Math.Clamp((int)MathF.Round(acc[(o * 4) + 1] / a), 0, 255);
            rgba[(o * 4) + 2] = (byte)Math.Clamp((int)MathF.Round(acc[(o * 4) + 2] / a), 0, 255);
            rgba[(o * 4) + 3] = (byte)Math.Clamp((int)MathF.Round(a / n * 255f), 0, 255);
        }

        return new PaintedFigure(ow, oh, rgba, FeetFromLeft * hk, FeetFromTop * hk);
    }

    private static float Lerp(float a, float b, float t) => a + ((b - a) * t);

    private static void BoxBlur(float[] v, int w, int h, int r)
    {
        var tmp = new float[v.Length];
        for (int y = 0; y < h; y++)
        {
            float sum = 0f;
            for (int x = -r; x <= r; x++)
            {
                sum += v[(y * w) + Math.Clamp(x, 0, w - 1)];
            }

            for (int x = 0; x < w; x++)
            {
                tmp[(y * w) + x] = sum / ((2 * r) + 1);
                sum += v[(y * w) + Math.Min(w - 1, x + r + 1)] - v[(y * w) + Math.Max(0, x - r)];
            }
        }

        for (int x = 0; x < w; x++)
        {
            float sum = 0f;
            for (int y = -r; y <= r; y++)
            {
                sum += tmp[(Math.Clamp(y, 0, h - 1) * w) + x];
            }

            for (int y = 0; y < h; y++)
            {
                v[(y * w) + x] = sum / ((2 * r) + 1);
                sum += tmp[(Math.Min(h - 1, y + r + 1) * w) + x] - tmp[(Math.Max(0, y - r) * w) + x];
            }
        }
    }

    // ------------------------------------------------------------------ the person's own look, from their id
    /// <summary>A stable 0..1 from an id and a salt — FNV-1a, never <c>string.GetHashCode</c>, which changes every run.</summary>
    internal static float Hash01(int id, string salt)
    {
        uint h = 2166136261u;
        foreach (char ch in $"{id}:{salt}")
        {
            h = (h ^ ch) * 16777619u;
        }

        return (h & 0xFFFF) / 65535f;
    }

    private static Rgb Pick(int id, string salt, Rgb[] from) => from[(int)(Hash01(id, salt) * from.Length) % from.Length];

    private static Rgb[] Hexes(params string[] hexes) => Array.ConvertAll(hexes, Rgb.Hex);

    /// <summary>The trade's colour as a manuscript pigment: more saturated, a touch lighter, never muddy.</summary>
    internal static Rgb Pigment(Rgb c)
    {
        float r = c.R / 255f, g = c.G / 255f, b = c.B / 255f;
        float max = MathF.Max(r, MathF.Max(g, b)), min = MathF.Min(r, MathF.Min(g, b));
        float v = max, d = max - min;
        float s = max <= 0f ? 0f : d / max;
        float hue = 0f;
        if (d > 0f)
        {
            hue = max == r ? ((g - b) / d) + (g < b ? 6f : 0f) : max == g ? ((b - r) / d) + 2f : ((r - g) / d) + 4f;
            hue /= 6f;
        }

        s = MathF.Min(0.82f, (s * 1.35f) + 0.06f);
        v = MathF.Min(0.92f, MathF.Max(0.50f, v * 1.08f));
        float hh = hue * 6f;
        int i = (int)MathF.Floor(hh) % 6;
        float f = hh - MathF.Floor(hh);
        float p = v * (1 - s), q = v * (1 - (s * f)), t = v * (1 - (s * (1 - f)));
        (float R, float G, float B) o = i switch
        {
            0 => (v, t, p),
            1 => (q, v, p),
            2 => (p, v, t),
            3 => (p, q, v),
            4 => (t, p, v),
            _ => (v, p, q),
        };
        return Rgb.F(o.R, o.G, o.B);
    }
}
