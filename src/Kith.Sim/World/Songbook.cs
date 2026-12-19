namespace Kith.Sim.World;

/// <summary>
/// The built-in copy of <c>trade_names</c> and <c>song_verses</c> (D1324) — the tests' village and the fallback; the shipped rows are
/// <c>data/sim.config.json</c>'s, and <c>ShippedRowsTests</c> keeps the two one.
/// </summary>
internal static class Songbook
{
    public static readonly TradeNameRow[] Names =
    {
        new() { Name = "Baker", Jobs = new[] { JobKind.Baker }, Work = "bake the bread" },
        new() { Name = "Brewer", Jobs = new[] { JobKind.Brewer }, Work = "brew the ale" },
        new() { Name = "Carpenter", Jobs = new[] { JobKind.Carpenter }, Work = "work the wood" },
        new() { Name = "Forester", Jobs = new[] { JobKind.Forester }, Work = "tend the trees" },
        new() { Name = "Mason", Jobs = new[] { JobKind.Mason, JobKind.Quarrier }, Work = "cut the stone" },
        new() { Name = "Miller", Jobs = new[] { JobKind.Miller }, Work = "mind the mill" },
        new() { Name = "Potter", Jobs = new[] { JobKind.Potter }, Work = "fire the pots" },
        new() { Name = "Sawyer", Jobs = new[] { JobKind.Sawyer }, Work = "saw the planks" },
        new() { Name = "Smith", Jobs = new[] { JobKind.Smith }, Work = "work the forge" },
        new() { Name = "Wright", Jobs = new[] { JobKind.Carpenter }, Work = "work the wood", OldWord = "A wright is the old word for whoever makes things of wood." },
        new() { Name = "Wainwright", Jobs = new[] { JobKind.Carpenter }, Work = "work the wood", OldWord = "A wainwright was whoever built the wagons, and that is a carpenter." },
        new() { Name = "Weaver", Jobs = new[] { JobKind.Tailor }, Work = "make the cloth", OldWord = "A weaver made the cloth, and here that is the tailor." },
        new() { Name = "Draper", Jobs = new[] { JobKind.Tailor }, Work = "make the cloth", OldWord = "A draper dealt in cloth, and here that is the tailor." },
        new() { Name = "Hayward", Jobs = new[] { JobKind.Herdsman }, Work = "mind the herd", OldWord = "A hayward is the old word for whoever minds the herd." },
        new() { Name = "Thatcher", Jobs = new[] { JobKind.Builder }, Work = "raise the roofs", OldWord = "A thatcher put the roofs on, and here that is the builder." },
        new() { Name = "Fletcher", Jobs = new[] { JobKind.Hunter }, Work = "bring the game", OldWord = "A fletcher made the arrows, and arrows are for hunting." },
        new() { Name = "Wood", Jobs = new[] { JobKind.Woodcutter, JobKind.Forester }, Work = "split the wood", OldWord = "The first Wood was whoever worked in one." },
        new() { Name = "Field", Jobs = new[] { JobKind.Farmer }, Work = "work the field", OldWord = "The first Field was whoever worked in one." },
        new() { Name = "Rivers", Jobs = new[] { JobKind.Fisher }, Work = "fish the water", OldWord = "The first Rivers was whoever got a living from one." },
    };

    public static readonly SongVerseRow[] Verses =
    {
        new()
        {
            Kind = SongKind.NameFits,
            Title = "A Name That Fits",
            Lines = new[]
            {
                "I've met Bakers never baked a loaf, and Millers with no mill,",
                "And Masons by the dozen who have never laid a stone,",
                "But {name} here did {work}, so I walked the valley till",
                "I had seen it with my own two eyes: a name that fits its own.",
            },
        },
        new()
        {
            Kind = SongKind.NameFits,
            Title = "The Signpost",
            Lines = new[]
            {
                "They asked the first one what they did, and wrote it for a name,",
                "And the name went down the years alone, and the work went out of mind.",
                "Then {name} came to {work}, and I'm glad I came:",
                "It was never just a name at all. It was a signpost left behind.",
            },
        },
        new()
        {
            Kind = SongKind.Founders,
            Title = "The Cart",
            Lines = new[]
            {
                "{count} came up the valley with a cart and little more,",
                "{names}, and a winter at the door.",
                "The last of them was {last}, {years} years from the day.",
                "There's {now} by the firesides now, because they chose to stay.",
            },
        },
        new()
        {
            Kind = SongKind.Founders,
            Title = "Say Them Slow",
            Lines = new[]
            {
                "Before there was a {village} there was grass, and there was rain,",
                "And {count} folk with a cart who looked, and did not look again.",
                "{names}. Say them slow,",
                "And {last} was the last of them, and the last of them to go.",
            },
        },
        new()
        {
            Kind = SongKind.FirstMaster,
            Title = "The Whole Of It",
            Lines = new[]
            {
                "Nobody in {village} knew the whole of {craft} then.",
                "They knew a piece, and lost a piece, and picked it up again,",
                "Till {name} went on at it, with nobody to show,",
                "And in Year {year} knew all of it there ever was to know.",
            },
        },
        new()
        {
            Kind = SongKind.FirstMaster,
            Title = "Nobody Taught Them",
            Lines = new[]
            {
                "Ask who taught {name} {craft}, and you'll find that no one did:",
                "The first to have the whole of it, with nothing of it hid.",
                "It came a little at a time, the way that good things do,",
                "And Year {year} was the year that {first} knew it through and through.",
            },
        },
        new()
        {
            Kind = SongKind.WorkedOut,
            Title = "The Notion",
            Lines = new[]
            {
                "{name} had a notion, and the notion would not go,",
                "Not at table, not at bedtime, not with work to do and snow.",
                "Then came {thing}, in Year {year}, and once it came it stayed,",
                "And everyone in {village} is the better for it made.",
            },
        },
        new()
        {
            Kind = SongKind.WorkedOut,
            Title = "No Stone For It",
            Lines = new[]
            {
                "You will not find a stone for it, nor see it on a door,",
                "But {thing} was a thing that nobody had known before.",
                "{name} thought it out, Year {year}, and never made a fuss,",
                "And what was then in one head is in half the heads of us.",
            },
        },
        new()
        {
            Kind = SongKind.LongYears,
            Title = "In The Hands",
            Lines = new[]
            {
                "{years} years of {craft}: you can see it in the hands,",
                "In the way that {name} gets up, and the way that {first} stands.",
                "If you added up the mornings they would reach from here to there",
                "And back again by evening, with a morning left to spare.",
            },
        },
        new()
        {
            Kind = SongKind.LongYears,
            Title = "Like A Bone",
            Lines = new[]
            {
                "When {name} was beginning there were some who said, we'll see.",
                "That is {years} years of {craft} now. They've seen it. So have we.",
                "Some folk have a trade the way that others have a hat,",
                "But {first} has it like a bone, and you can't take off that.",
            },
        },
        new()
        {
            Kind = SongKind.Cradles,
            Title = "Two Cradles",
            Lines = new[]
            {
                "In the {season} of Year {born} there were two new cradles rocking,",
                "{first} in the one of them, {other} in another.",
                "Come Year {year} the two of them were at one door, and knocking,",
                "And neither can remember when they did not know the other.",
            },
        },
        new()
        {
            Kind = SongKind.Cradles,
            Title = "The Same Page",
            Lines = new[]
            {
                "Two names went in the book together, with the ink still wet,",
                "{first} and {other}, born one {season}, and they had not met.",
                "Year {year} they are in the book together once again,",
                "On one line, and by their own choice, and in a better pen.",
            },
        },
        new()
        {
            Kind = SongKind.Letter,
            Title = "The Answer",
            Lines = new[]
            {
                "{Family} wrote a letter once and sent it down the way,",
                "And letters go astray, you know, and most of them, they say.",
                "But {name} came, Year {year}: it had reached them after all,",
                "And there's an answer you can talk to, better than a scrawl.",
            },
        },
        new()
        {
            Kind = SongKind.Letter,
            Title = "Signed And Sealed",
            Lines = new[]
            {
                "There's some come by the river and there's some come by the hill,",
                "And some were born in {village} and are living in it still,",
                "But {name} came by letter, in Year {year}, signed and sealed:",
                "{Family} did the writing, and the answer crossed the field.",
            },
        },
        new()
        {
            Kind = SongKind.Eldest,
            Title = "Count The Winters",
            Lines = new[]
            {
                "Count the winters, {first}. No, the ones that you have seen.",
                "{age} of them, the white ones, and the green ones in between.",
                "There's nobody in {village} has as many put away.",
                "Give {first} the good chair. There's another on the way.",
            },
        },
        new()
        {
            Kind = SongKind.Eldest,
            Title = "Ask The Eldest",
            Lines = new[]
            {
                "{name} is {age}, and will tell you so for free,",
                "The oldest soul in {village}, and the one you ought to see.",
                "Whatever you have thought of, they have thought it long ago,",
                "And tried it in a winter, and can tell you how 'twould go.",
            },
        },
        new()
        {
            Kind = SongKind.ThreeOfThem,
            Title = "From Each Other",
            Lines = new[]
            {
                "It went from {elder} to {parent}, as a cup is handed round,",
                "And {first} has the cup now, and there's not a drop on the ground.",
                "Three of one family at {craft}, one behind another:",
                "You cannot buy a thing like that. You get it from each other.",
            },
        },
        new()
        {
            Kind = SongKind.ThreeOfThem,
            Title = "Better Than A Will",
            Lines = new[]
            {
                "Some leave a house, some leave a field, and some a silver spoon.",
                "{elder} had the {craft}, and {parent} knew the tune,",
                "And {first} has the words of it. That's three, and counting still.",
                "They'll tell you that it's only work. It's better than a will.",
            },
        },
        new()
        {
            Kind = SongKind.WentTogether,
            Title = "The Door",
            Lines = new[]
            {
                "{first} and {other} shared a door for {years} years and more,",
                "And when the one went out of it the other held the door",
                "A little while, and looked about, and saw the house was right,",
                "And followed on behind, as folk do, coming home at night.",
            },
        },
        new()
        {
            Kind = SongKind.WentTogether,
            Title = "On The Latch",
            Lines = new[]
            {
                "{years} years and {first} and {other} were a match,",
                "And went within {days}, and left the door upon the latch.",
                "I will not make it sad for you. It isn't, if you're fair:",
                "It's a long road, and the one had gone ahead to wait there.",
            },
        },
        new()
        {
            Kind = SongKind.MidwinterFire,
            Title = "Nothing Was Black",
            Lines = new[]
            {
                "{Nights} nights at the bottom of the year, when the dark is at its height,",
                "They stand about in {village} and give one another light.",
                "It was {name} put the first flame in, Year {year}, and stood back,",
                "And the snow went gold, and the sky went up, and nothing at all was black.",
            },
        },
        new()
        {
            Kind = SongKind.MidwinterFire,
            Title = "Outside Of It",
            Lines = new[]
            {
                "There was wood stacked by a dark house that nobody came to burn,",
                "And they carried it out of doors, and everybody took a turn.",
                "{name} put the light to it, the oldest that was there,",
                "And the dark stood round the outside of it and didn't seem to care.",
            },
        },
        new()
        {
            Kind = SongKind.FullHouse,
            Title = "Pairs Of Boots",
            Lines = new[]
            {
                "{first} and {other} have {count}. Go and count them round the green:",
                "That one, and that one, and the rest that stand between.",
                "There's {count} pairs of boots about that wouldn't be at all",
                "If {other} had been out the day that {first} came to call.",
            },
        },
        new()
        {
            Kind = SongKind.FullHouse,
            Title = "Weigh That Out",
            Lines = new[]
            {
                "Some folk put a wall up, and some folk dig a ditch,",
                "And some have silver in a box and tell you that they're rich.",
                "{first} and {other} have {count} children. Weigh that out,",
                "And tell me what the silver and the wall were all about.",
            },
        },
    };
}
