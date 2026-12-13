# Spec: the greeting bubble over Tobin and a waiting band

> **Now (A465, 2026-12-12): the bubble drawn over the leaves (§4) — ⭐ merged into `main` at his word (A466, *"Merge"*, `b36a45f5`).**
>
> **Status: ✅ B1, JOE'S PICK, AND MERGED INTO `main` AT HIS WORD (A456, 2026-12-12, *"b1, turn looks right, merge art"*); B2 AND B3 KEPT BEHIND ONE
> SWITCH (A453).** *(Read "⏸️ JOE'S PICK OF THE THREE AND THE MERGE AT HIS WORD" until A456.)*

## 0. His words, and what this is

Joe's Willowdale note 6, relayed by the coordinator: *"a bubble above their heads that the player clicks, like a sick villager's"* —
for Tobin waiting at his stand and a band waiting at the camp, both of which wait to be greeted (D1101, `caravan.md`). Until now each
had a small chevron bobbing over the head (over every head of the band), hard to find at play distance. He asked to *"power through"*
and review in the morning, so the three looks below are all built; one is drawn, the others a one-line switch.

## 1. What is built (`VillageMap.Greeting.cs`, view-only)

- **One bubble, a fixed size on screen** (`GreetingBubblePixels`, 34 px — the same at every zoom, as the sick villager's face over a
  house is), bobbing gently on the people's clock: over Tobin while `CarterWaiting`, over the band while `BandWaiting` — one bubble
  over the middle of the row as drawn, above its highest head (`TheBandsBubble` reads the figures `PlaceTheBand` placed, not the road's
  end).
- **A click on it greets** as a click on the figures does (`CarterAt`, `BandMemberAt` ask `OnTheBubble`, a reach of 0.7 of its size).
- **The chevrons go** while they wait: the band's walking-in chevrons stay; Tobin's waiting chevron is replaced.
- Drawn over the people (both the painted and the dot paths call `DrawTheGreetingBubbles`, one per frame).

## 2. The three looks (`GreetingBubbleLook`) — `D:\Projects\brushes\willowdale-notes\bubble_looks.png`

Filmed windowed on a copy of his `w11-tobin-coming` (Tobin waiting; a band posed waiting at the camp by a scratch hook, never
committed), each at zoom 24 and 48:

| | Look | What it is |
|---|---|---|
| **B1** ⭐ built default | **Speech bubble** | parchment bubble, ink edge, its tail to the head, the trade's icon inside (the post's scales for Tobin, the band's figures for a band) |
| **B2** | **Red token** | a round red token with a pin, a paper disc and the same icon — the sick villager's mark's family |
| **B3** | **Lettered** | a wider speech bubble saying *"Hail!"* in Metamorphous |

To change the look: `VillageMap.Greeting.cs`, `GreetingBubbleLook = GreetingLook.Token` (or `Lettered`). Once he picks, the other two
can go.

## 3. The probe

- `carter:` — no bubble while he drives; waiting, a bubble at least half its size above his head, and a click on its top greets him.
- `nomads:` — no bubble on the road; waiting, one bubble at least half its size above the row, over its middle (within its size), and a
  click on its top greets them.
- ⚠️ The probe's world is at tick 0, where a band posed waiting stands at the road's edge (its walk cannot have begun); the bubble is
  measured against the figures as drawn, so the check holds wherever they stand.
- Red-checked 6 of 6 (A453).

## 4. Over the leaves (A465, 2026-12-12; ⭐ merged into `main` at his word, A466)

Joe, answering `caravan-art.md §10`: *"bubbles should show above tree crowns because they are a UI element"*. The bubble was drawn in the
people's pass, so under the painted canopy (A36) — half hidden over Tobin at a stand in the woods, or over a band camped there. Now
`DrawTheMarksOverTheLeaves` (`VillageMap.MarksOverTheLeaves.cs`) draws it, after the sick faces as before, **after the canopy** when the
canopy is drawn (`MarksAfterTheCanopy`) and in the people's pass, as it always was, when it is not. Tobin and the band stay under the
leaves. The click test reads the bubble's position, not the picture: unchanged. Probe `marks over the leaves:` holds the rule (red-checked
1 of 2 — the call itself scores zero, as no probe draws a frame). Seen: `D:\Projects\brushes\crowns-gravel\bubble_over_leaves.png`.
