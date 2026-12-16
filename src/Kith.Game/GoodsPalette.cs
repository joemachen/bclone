using Kith.Sim.World;
using Godot;

namespace Kith.Game;

/// <summary>
/// What colour a good reads as — <b>one answer, used by the panel chip and the heap on the map</b>.
/// </summary>
/// <remarks>
/// <para>
/// ⭐ <b>It moved out of <c>Main</c> the day a second caller appeared</b> (2026-09-05, goods drawn
/// where they lie). A chip in the overview and a heap in the valley have to be the same colour or
/// they are two facts rather than one, and the alternative — <c>VillageMap</c> reaching into the
/// UI class for a private helper — has the dependency backwards.
/// </para>
/// <para>
/// Colours are borrowed from the map where the map has one: logs and firewood are the timber
/// colours, stone and iron the seam colours, so a chip here and a tile in the valley mean the
/// same thing. That is the only reason to colour them at all.
/// </para>
/// <para>
/// ⚠️ <b>Coloured shapes rather than icons — a placeholder, not a rule</b>: the game ships image
/// assets (D654) and a good may have a real icon when the parked art is reopened (D639). An emoji
/// glyph stays rejected, being at the mercy of whatever the default font happens to cover; a
/// <c>ColorRect</c> draws the same on every machine.
/// </para>
/// </remarks>
internal static class GoodsPalette
{
    /// <summary>The colour this good is drawn in, anywhere it is drawn.</summary>
    internal static Color ColourOf(Goods goods) => goods switch
    {
        // Produce has no tile of its own since the thickets became forest, so it keeps the
        // berry colour it had when it did.
        Goods.Produce => new Color(0.82f, 0.35f, 0.38f),
        Goods.Logs => new Color(0.45f, 0.33f, 0.20f),
        Goods.Firewood => new Color(0.88f, 0.55f, 0.24f),
        Goods.Stone => new Color(0.62f, 0.62f, 0.64f),
        Goods.Tools => new Color(0.72f, 0.76f, 0.82f),
        Goods.Iron => new Color(0.55f, 0.36f, 0.30f),

        // The three that shipped without one and read as drab white beside the food they
        // belong to. Fish takes the river's blue, meat a deeper red than the berries above
        // it, leather the tan of the hide it is.
        Goods.Fish => new Color(0.38f, 0.60f, 0.78f),
        Goods.Meat => new Color(0.66f, 0.26f, 0.28f),
        Goods.Leather => new Color(0.60f, 0.45f, 0.30f),

        // ⭐ Straw gold (D348) — and it is the colour a ripe field draws in, so the map and
        // the Overview agree about what wheat looks like.
        Goods.Wheat => new Color(0.86f, 0.72f, 0.32f),

        // ⭐ Barley (W7, `barley.md §6`): a paler, greyer straw than wheat's gold — ripe barley's silvery awns — so two
        // fields side by side read apart, and apart from hay's yellow. The colour a ripe barley field's stalks draw in
        // until the art lane's paintings land. ⭐ #cbbb7c, taken from the painted ripe barley field as wheat's is its field's
        // (D348) — Joe approved it on the art lane (A162/A163, *"All as recommended"*): 15 ΔE from the parchment, 22 from
        // wheat, where the stand-in (0.81, 0.80, 0.62) sat 9 from the parchment, nearer than any good.
        Goods.Barley => new Color(0.796f, 0.733f, 0.486f),

        // ⭐ Ale (W3) the brewer's amber — Joe's pick with the seven W3 icons (A181–A183, D845, *"Yes, merge them"*): the ale icon
        // is painted in it, and it sits 12.6 ΔE from bread, its nearest good. Not a stand-in (the note said so until A442).
        Goods.Ale => new Color("#9a5e14"),

        // ⭐ Herbs sage, the remedy plum (W6 piece 2; Joe's picks, A325).
        Goods.Herbs => new Color("#8fae6a"),
        Goods.Remedy => new Color("#7a4a6e"),

        // The food chain (D522): flour the pale cream of a sack, bread the brown of a crust — so the
        // two read apart from the wheat they came from and from each other.
        Goods.Flour => new Color(0.92f, 0.88f, 0.78f),
        Goods.Bread => new Color(0.72f, 0.48f, 0.24f),

        // A coat (D662): moss green, dyed cloth — apart from leather's tan it is sewn from, bread's brown and the
        // fish's blue. Judged by its heap's ink edge under the three-band rule, like every good (`check.py`).
        Goods.Clothing => new Color(0.40f, 0.52f, 0.34f),

        // ⭐ Wool raw grey (Joe's pick, A398, *"All as recommended"* on the art lane): cream sat 2.8 ΔE from flour. ⭐ The wool coat
        // oatmeal, the coat's own undyed cloth (`PersonPainter.WoolCloth`; Joe's pick, A403, *"All as recommended"*) — so the folded
        // coats in a store look like the coat a villager walks past in. ⚠️ It sits 1.1 ΔE from wool, knowingly: both goods have
        // painted icons, so this colour shows only on the map, where the coats are folded bundles and the wool rolled fleeces.
        Goods.Wool => new Color("#b5ab98"),
        Goods.WoolCoat => new Color("#b5aa94"),

        // ⭐ 7C's goods (`orchards-bees.md §8`) — STAND-INS until the art lane paints their icons and picks their colours: an apple's red,
        // a pear's yellow-green, a cherry's dark red; honey's amber-gold; cider a pale gold, perry a paler straw, mead a deep amber.
        Goods.Apples => new Color("#b8402e"),
        Goods.Pears => new Color("#b9b24a"),
        Goods.Cherries => new Color("#7a1f2b"),
        Goods.Honey => new Color("#d9a21f"),
        Goods.Cider => new Color("#c9a34a"),
        Goods.Perry => new Color("#d8cc8a"),
        Goods.Mead => new Color("#b0701c"),

        // ⭐ Rye (7D; painted A500, `garden-art.md §1`): the ripe field's buff straw — duller and browner than barley's silver and
        // wheat's gold, so the three read apart on the strip as in the field.
        Goods.Rye => new Color("#b4a06a"),

        // ⭐ The kitchen garden's five (7D, `fields-garden.md §8`): each its vegetable's plain colour, so a row in the stock list reads
        // apart — the icons' fills (A500, `garden-art.md §3`); the beds and the baskets draw each as it grows (`VillageMap.GardenColours`).
        Goods.Cabbage => new Color("#7da862"),
        Goods.Onions => new Color("#c89a5a"),
        Goods.Carrots => new Color("#e07a32"),
        Goods.Turnips => new Color("#d8c8d8"),
        Goods.Beans => new Color("#5e8a3a"),

        // ⭐ 7E's wild kinds (`wild-split.md §8`; A503, `wild-art.md §2`): their icons' own colours, kept — a hazelnut's brown, a dug
        // root's earthy tan; venison's deep red, boar's darker brown-red, a rabbit's grey-fawn, a mallard's olive back.
        Goods.Nuts => new Color("#8a6236"),
        Goods.Roots => new Color("#b08a5e"),
        Goods.Venison => new Color("#8e2f2a"),
        Goods.Boar => new Color("#6a3e30"),
        Goods.Rabbit => new Color("#a8968a"),
        Goods.Wildfowl => new Color("#7a7e4e"),

        // ⭐ 7F's farmyard goods (`farmyard.md §8`): pork's pink-red, chicken's pale buff, an egg's cream — the icons' own colours since A506.
        Goods.Pork => new Color("#c06a62"),
        Goods.Chicken => new Color("#d8b890"),
        Goods.Eggs => new Color("#efe6cf"),

        // ⭐ 7G's goods (`kitchen.md §8`) — STAND-INS until the art lane paints their icons: milk's white, a cheese's yellow rind, smoked
        // meat a dark mahogany, smoked fish a golden brown.
        Goods.Milk => new Color("#f2efe4"),
        Goods.Cheese => new Color("#e0b84a"),
        Goods.SmokedMeat => new Color("#7a3b26"),
        Goods.SmokedFish => new Color("#a8703a"),

        // ⭐ 7H's goods (`materials.md §8`) — STAND-INS until the art lane paints their icons: sawn pale timber, dressed grey stone, wet
        // river clay, fired brick red, roof-tile terracotta, blue-grey slate.
        Goods.Planks => new Color("#c9a26b"),
        Goods.CutStone => new Color("#a9a59b"),
        Goods.Clay => new Color("#8f6f52"),
        Goods.Bricks => new Color("#a04a32"),
        Goods.RoofTiles => new Color("#b8623c"),
        Goods.Slate => new Color("#56606b"),

        // ⭐ THE CART COLOUR, CHOSEN ONCE (D678; `handcart.md §8` asks for one) and kept in one place since Slice H drew it
        // three ways: `VillageMap.HandcartColour` — the pushed cart, the parked chip, the founders' cart and this crate.
        Goods.Handcart => VillageMap.HandcartColour,

        // ⚠️ A MOD-ADDED GOOD GETS A COLOUR RATHER THAN A CRASH, and it is deliberately drab.
        // `goods-catalog.md §9.4` asks whether a mod-added good needs a display colour and calls
        // it *"the first thing a modder will ask for"*. Until that is answered, a neutral grey is
        // the honest answer: the row is legible, and the greyness says *nobody chose this colour*
        // rather than implying somebody did.
        _ => new Color(0.70f, 0.70f, 0.70f),
    };
}
