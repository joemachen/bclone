# QA checklist: Phase 6 — the walk that closes the phase

**Decisions:** D751 (the gate, item 3), D1214 (Joe's finish plan, step 4: *his walk*), D1220 (this checklist,
`phase-6-exit-gate.md §5`). D747: **the walk's log is read for what it reached before the verdict is recorded** — only
Joe's walk closes item 3, and it is also item 5's played run and item 6's warnings seen.
**Status:** ✅ **WALKED — RUN A (D1223, 2026-12-14) AND RUN C IN PART (D1224, 2026-12-15); RUN B NOT NEEDED, EVERY LOOK CALL
APPROVED, *"run a covered what i needed. all are approved"* (D1225).** Run A: Joe's *"everything looks
good"*, a new Elderwood, Year 1 to about Year 51, no `ERROR` and no `WARN` in its two logs; his notes built at his word (D1223,
`phase-6-exit-gate.md §5`). Run C: his *"ran c. proceed."* — two of his Ashbourne saves, §10's fever and §11's roof, no `ERROR`,
no `WARN`, no ❌; **§8 (drought and fire), §9 (blight), §10's Ravenscar and §11's fountain and boat not loaded**
(`phase-6-exit-gate.md §5`). Run B not loaded; every 🎨 look call approved (D1225), paving's with his Run A note for the art lane. ⚠️ **The Ashbourne lines' autosaves are spent:** his walk rewrote all three (D1224). *(Read "▶️ RUN A WALKED (D1223, 2026-12-14); RUN C IN PART (D1224, 2026-12-15)" and "⏸️ Run B not loaded, so its 🎨 look calls
are unanswered …" until D1225; "▶️ RUN A WALKED (D1223, 2026-12-14) — … ⏸️ Runs B and C not loaded — a short Run C top-up (the fire and blight saves)
suggested." until D1224; "📝 WRITTEN (D1220, 2026-12-14) — ⏸️ NOT WALKED." until D1223.)*

---

## How to walk it

- **Start:** `.\run.bat` in PowerShell, from the main checkout once the gate slice is merged (or from your play folder
  once it is moved to the merged `main`). The game writes its own log the moment it opens. When you are done, quit
  normally; Claude reads the newest logs in `src/Kith.Game/logs/` and `logs/`.
- **Three runs.** **Run A** is a new game, played forward from the founding — as far as you like; nothing in it is lost if
  you stop early, because Runs B and C reach the late things. **Run B** is your Willowdale. **Run C** is a handful of
  saves set up so each pressure lands within a season or two.
- **Saves are named as the load list shows them**: *village — season, year · file*. ⚠️ **Your autosaves rotate:** Run B and
  the two Ashbourne lines in Run C name autosaves, so load those before playing those villages on.
- **Each line:** *do this* → *you should see this*. Tick it, or write one sentence of what you saw instead. A ❌ with a
  sentence is as useful as a ✅.
- **Your look calls** are marked 🎨 — say *keep*, or what you'd change, or *later* (a later phase, in words).
- **Fast-forward freely.** Nothing here needs watching in real time, except where a line says *watch*.

---

## Run A — a new game

### 1. The founding and water at home (Years 1–5)

- [ ] **Found a valley.** A cart, a pile, people; the first huts go up.
- [ ] **Water before the well:** families walk to the river for it; a household out of water says so on its card
  (*"No water — … has gone to the river."*).
- [ ] **Build a well.** Households near it walk there instead, on their own.
- [ ] **The first winter.** People go in to get warm and come out again; nobody freezes in a fed village with firewood.

### 2. The first stores, barley and the tavern (Years 3–12)

- [ ] **A farm can be set to barley** (its card). It grows and is harvested like wheat.
- [ ] **A brewery, then a tavern.** Barley goes in, ale comes out; the tavern is used in the evenings.
- [ ] **A market stall** goes up and families shop at it; its card says what it keeps.
- [ ] **A plain diet:** if a household eats only one kind of food for a year, a notice says so — *"…have eaten nothing but
  {food} for a year. In two more they will start to wear down…"* — and names where else food is.

### 3. People (Years 8–25)

- [ ] **The school** (after the library): children go; a graduate's card says what school gave them.
- [ ] **Contentment:** a villager's card shows how content they are and why; if someone leaves, the notice says why.
- [ ] **A cemetery and a groundskeeper**; a death is buried there, and the household card says who lies where.
- [ ] **The carter:** with a tavern standing, *"A stranger's cart is on the … road"* — he draws up at the founding site.
- [ ] **Nomads** knock and settle when you allow arrivals.
- [ ] **The herbalist's hut**, once the village passes 15 people and the first person falls ill: *"…is the first to fall
  ill here. Someone who knows the herbs could see the village through its fevers…"*.

---

## Run B — your Willowdale (*Willowdale — Spring, Year 66 · autosave-1*)

On today's build this village has a graduate who reads the year, so its warnings come a season early.

### 4. A blight, told and answered

- [ ] **Play to Fall, Year 66.** A moment: a graduate *"has heard word from down the valley: there is rust in the lowland
  wheat"* — wheat sown next spring will blacken; barley will stand.
- [ ] **Set one or two farms to barley.** Leave the rest on wheat.
- [ ] **Fall, Year 67:** the wheat fields blacken in patches; the barley farms harvest whole. Each farm's card said it ahead.

### 5. The slow things in a big village

- [ ] **Plain diet and run down** name the store and the food (here: barn 1's meat, granary 2 holding only fish).
- [ ] **Fall, Year 66 — fever's reach (new, D1222):** *"Fever comes with the winter. The herbalists have remedies enough, but 22
  of the weak here live more than three days' walk from the herbs; a hut nearer them could save them."* Click a herbalist's hut:
  its card counts the far homes too.
- [ ] **Fever in winter:** sick people lie in the infirmary; the herbalist's card counts the remedies.
- [ ] **Esc pauses at once** — no freeze, no villagers popping in; *Load…* opens its list in a blink (D805, never played).

### 6. The windows — 🎨 your look calls

- [ ] 🎨 **The town hall's window** (its tabs, the knowledge screen) — you said *"it works. i dont love the design"*
  (D1125). Keep, change (say what), or later.
- [ ] 🎨 **The Records window and the Chronicle** — a person's page, the Chronicle window, the village tree. Keep,
  change, or later.

### 7. The map — 🎨 your look calls

- [ ] 🎨 **Paving with the art.** Stake a worn path with gravel (and cobbles, once *setting cobbles* is known). Watch it laid
  in stretches; walk it. The thirteen calls made overnight (`paving.md §6`) are yours to overrule — the ones you would see:
  a road costs **2 stone a gravel tile, 5 a cobble**; **gravel walks at 7, cobbles at 6** (packed earth 8, grass 10); a
  stretch is **up to 8 tiles**, and it **waits behind every building** in the queue until you move it up; erasing a stake
  calls its whole stretch off; *Take up road* gives half the stone back.
- [ ] 🎨 **The zone seams** — where two fields or zones touch, one clean edge, no staircase. **And note 7:** while you
  paint, the brush's red covers whole tiles; was that what you saw?
- [ ] 🎨 **The herdsman's tending pose** among the sheep (it is seldom seen; watch a fold for a while).

**Optional, if you play on to Year 72:** the graduate's dry-year warning at Winter, Year 71; tavern 1 catches in Summer 72
and is put out by its well.

---

## Run C — the pressures, each on its own save

### 8. Drought and fire

- [ ] **Load *Hollowmere — Winter, Year 84 · fire-hollowmere*. Play to Spring.** At the thaw: *"The snows were thin and the
  springs are low — the old ones say this summer in Hollowmere will be dry. A field within twelve tiles of a well will ripen
  whole…"* and *"And the thatch is dry as tinder: a hearth with no well within … tiles could burn this summer."*
- [ ] **Click a farm and the smithy.** The farm card counts its tiles beyond a well's reach; the smithy's says *"No well
  within … tiles — in this dry summer a spark here would burn it down."*
- [ ] **Summer:** smithy 1 catches and burns. **Fall:** fields far from a well wither in patches.
- [ ] **Load *Hollowmere — Winter, Year 84 · fire-hollowmere-well*** (a well beside them). The same warning; the fire is
  put out, the building scorched; hardly a tile withers.

### 9. Blight

- [ ] **Load *Millbrook — Fall, Year 41 · blight-millbrook*.** At Winter's turn: *"Word has come up the valley: there is rust
  in the lowland wheat…"* — barley will stand.
- [ ] **Fall, Year 42:** wheat blackens in the field. (Set a farm to barley in spring to see the answer.)
- [ ] **Fall, Year 42, the same day — fever in a small village (new, D1222):** *"Fever comes with the winter. Here 8 are old and
  four are small; a herbalist could save some of them."* Millbrook (44 people, well fed) was not told before; one of them died of
  fever that winter.

### 10. Fever

- [ ] **Load your Ashbourne — *Ashbourne — Winter, Year 74 · autosave-1* (larch-heath). Play to Fall, Year 75.** *"Fever
  comes with the winter… The herbalists have 30 remedies for the 32…"* — the warning before the winter, the herbalist named.
- [ ] **Load *Ravenscar — Winter, Year 43 · infirmary-ravenscar*.** An outbreak with a herbalist and the infirmary: the sick
  are tended and live.

### 11. The roof fix, the gifts and the sheep

- [ ] **The sheep on the infirmary's roof (fixed, D1215):** load *Ashbourne — Spring, Year 78 · autosave-3* (larch-heath).
  Infirmary 1 shows no cloth on its roof; the household card reads *"Quinryn lies in infirmary 1, waiting for a grave."*
- [ ] **The fountain:** load *Ashbourne — Fall, Year 71 · w12-fountain-coming*. At Winter: *"The village has found its
  middle"*.
- [ ] **Sheep by boat:** load *Ashbourne — Summer, Year 71 · w11-tobin-coming*. Fall: *"A boat from Thornfield is coming up
  the river to the trading post, with sheep aboard."* Shearing at the fold, wool, the wool coat.

---

## 12. Last

- [ ] **Nothing says ERROR** — Claude checks the logs; you only need to quit normally.
- **When you're done:** tell Claude **"walked"**, with any ❌ lines and your answers to the 🎨 calls. Claude reads the logs
  for what the walk reached before writing the verdict (D747).
