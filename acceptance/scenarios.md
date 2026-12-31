# What Dealcraft must do, as an evening of play

These are written for a player, not for a programmer. No class names, no
addresses, no settings keys. If a line here cannot be checked by looking at the
screen, the phone, the MelonLoader log, or the decision record, it does not
belong in this file.

Every scenario names the switches first, then what happens, in order.

---

## 1. The best price, from the text message to the money

**My settings**

- Accepted schedule: *Automated accepting into the times I allow* — Morning ✅
  Afternoon ✅ Night ☐ Late Night ☐
- Price negotiation: *Automated handling of customer requests* — *Never offer
  below this chance*: 90%, the default
- Handover: *Automated handover when I talk to them*
- OG Kush is listed at $52. **The listed price is the floor; there is no switch
  for it and there never was a reason for one.**

**What happens**

1. 10:15 in the morning. Beth Penn texts: she wants **8 OG Kush for $640**.
2. Dealcraft works out, without contacting her, that she would still say yes to
   **$760** with a 90% chance. It sends that, once.
3. Beth accepts.
4. The deal is set for the **afternoon** — the next window I allow that the game
   is offering. Not "the one whose turn it was": there is no turn.
5. At 4:30pm I walk to her with 8 packaged OG Kush in my pockets.
6. I press E on her. The deal completes before her dialogue opens, with no
   handover screen and no Complete Deal left to press, and the right 8 leave my
   pockets.
7. **$760 lands.**

**What I must be able to see**

Nothing on the app: it holds my settings and no readings. The log says
`Beth Penn: countered with 8 …`, with the price it sent, the $640 she offered
and my listed price.

**If Beth says no**

Nothing else is sent. She is left alone for that offer. I am not asked again and
Dealcraft does not try a second price.

---

## 2. A whole jar out of the door, with my price floor holding

**My settings**

- Price negotiation: *Automated handling of customer requests* — *Never offer
  below this chance*: 90%, the default
- Handover: *Automated handover when I talk to them*, *Cut portions from bigger
  packages when a deal needs it* off (the default)
- OG Kush listed at **$52**.

**What happens**

1. Chloe Bowers texts: she wants **3 OG Kush for $120**. That is $40 each —
   below my floor.
2. Dealcraft will not answer at $40 a unit.
3. It negotiates for the three she asked for, at **$165**, $55 each, which clears
   my floor and which Chloe takes with a 90% chance. It sends that once.
4. Chloe accepts. When I talk to her I am carrying a **jar of five**, nothing
   smaller, so three units cannot leave my pockets on their own.
5. At the handover the jar goes as a jar, five units for a contract of three. The
   log says `5 units for a contract of 3: nothing smaller in your bag.`

**Why this is not "aim for five"**

There is no quantity goal at all. Dealcraft prices the quantity the customer asked
for and never raises it. The five is the jar in my pocket, and it only comes up at
the handover. The old design had a target-quantity number and the owner deleted
it:

> *"Was macht es denn überhaupt noch Sinn, auf Menge zu optimieren? Eigentlich
> schlägt doch Preisoptimieren alles."*

**If the jar were a brick**

Twenty units against an order of three.

- *Cut portions* off: the brick goes anyway, twenty for three. Packages cannot be
  split, and losing the deal is the larger loss.
- *Cut portions* on: one brick is opened and exactly three go. The rest comes back
  as one stack. With no room for that stack nothing is handed over, and the deal
  waits until I talk to her again.

## 3. The same thing, when my floor makes it impossible

**My settings** — as scenario 2, but OG Kush is listed at **$80**.

**What happens**

1. Chloe texts wanting 3 at $120.
2. There is no price at or above $80 a unit that Chloe is 90% likely to accept.
3. **Dealcraft sends nothing.** It does not counter at a price she will refuse,
   because refusing costs me the $120 that was already on the table.
4. The log says `Chloe Bowers: nothing clears your floor of 80 per unit; the
   highest the curve cleared was 56.33 per unit for 3, so lower the listed price
   to 56.33 to take it …`. The figures are this Chloe's, with the decimal sign of
   the machine's own language.

That one line is the whole point. I can see why nothing is happening in one line
of the log, and I can fix it by lowering the price. The 56.33 is the most she
reached at a chance of 50% or more; at my 90% she takes $55, so that is where the price has to
go. Lowering only the chance floor changes nothing here.

---

## 4. Handing over when I only have the bigger packaging

**My settings** — Handover: *Automated handover when I talk to them*, *Cut
portions from bigger packages when a deal needs it* off (the default).

**Case A — four baggies and a jar**

Chloe's contract asks for **4**. I am carrying four baggies and one jar of five.
Dealcraft hands over the **four baggies**. Exactly four leave my pockets.

**Case B — the same pockets, Cut portions on**

Same contract. Dealcraft still hands over the **four baggies**. Nothing is cut
while whole packages are exact.

**Case C — only the jar**

I am carrying only the jar of five.

- *Cut portions* off: the jar goes, and the log says
  `5 units for a contract of 4: nothing smaller in your bag.`
- *Cut portions* on: the jar is opened, four go and one comes back.

---

## 5. A request at night, when I do not deal at night

**My settings** — Accepted schedule: *Automated accepting into the times I allow*
— Morning ✅ Afternoon ✅ Night ☐ Late Night ☐

The game offers a window while its end is more than two hours away.

**What happens**

1. 11:40pm. Someone texts wanting a deal.
2. Dealcraft does **not** schedule it into the night.
3. It schedules it into **tomorrow morning**. The log says the deal is
   `scheduled into Morning.`, and the reason in the decision record is
   `Morning is the next window you allow, and it is tomorrow's`.

**Only Night allowed**

At 11:40pm the game no longer offers Night, whose end is twenty minutes away.
Nothing is scheduled yet, and the log says
`the game is offering none of the allowed windows right now (allowed: Night)` —
so I know it is waiting, not broken. After midnight the game offers the next
Night, and the deal goes into that one.

**On *Manual (game's default)***

Nothing is scheduled, whatever is ticked. The log says so once, when the game
starts: `Deal scheduling: manual`, with the windows I last allowed behind it.

**On *Automated accepting into the times I allow*, with no window ticked**

Nothing is scheduled either. Not silence — a sentence. The log says
`no deal window is allowed, so nothing is auto-scheduled; tick at least one
window to schedule into it`.

---

## 6. A price that has quietly cost me customers

**My settings** — Listed price: *Automated setting in the Price App*

**What happens**

1. I have OG Kush listed at **$52**.
2. Dealcraft writes **$41** into the game's own price app, and the log says
   `OG Kush: $52 becomes $41, which 14 of your customers still clear (… a week) …`.
3. Three of my fourteen customers go quiet at $52, so they never text me
   about it at all.
4. At $41 nobody is priced out.

This is the scenario I would never have found by playing. Over-pricing does not
produce refusals — it produces silence. On *Manual (game's default)* the price app
shows the price I set beside the game's own suggested price, and nothing in the
game names the customers it priced out.

**It used to suggest $48 and name $41 separately, as the price that still
cleared everybody.** The game's own arithmetic makes the two one number:
what a customer pays is `scalar × price × quantity` while the quantity is
`scalar × budget ÷ price`, so the price cancels out of the money entirely and
only decides whether they order at all. A higher price therefore never earns
more — it only loses customers. The suggestion is the highest price at which
nobody goes quiet.

---

## 7. Everything off

A fresh install, nothing switched on. Dealcraft sends nothing, schedules
nothing, hands over nothing and writes no price anywhere. The app is four blocks —
Listed price, Price negotiation, Accepted schedule, Handover — each answered
*Manual (game's default)*, and no window is drawn.

The app is the only thing that changed about my game.

---

## 8. My friends

**Rewritten. The old version of this scenario was false**, and it was disproved
while it sat in the file the owner was being asked to approve. It claimed a
handover Dealcraft completed would pay a guest and show on his screen. The
opposite holds: cash is local, so the payment lands wherever the handover runs, the completion popup is
welded to the same machine, and the broadcast daily summary would credit the
guest money he never received.

### 8a — Benni has not installed anything

I am the host. Benni joins.

1. Every offer that arrives is answered by **my** Dealcraft, at the price it
   worked out. Benni's deals are negotiated for him without him installing a
   thing, because the customer roster and the contract list are one shared list.
2. Deals land in the windows I allow.
3. **Benni hands over by hand**, exactly as he does today, while my handover is on
   *Automated handover when I talk to them*, the default of the two automated
   answers. Nothing takes his goods and nothing pays him money he did not earn.
   On *Automated handover from anywhere* my copy reaches his contracts first, out
   of my pockets.
4. He never sees the Dealcraft app and nothing about his game differs from
   vanilla.

### 8b — Benni installs it too

1. Everything in 8a still holds.
2. **Benni's own copy does Benni's own handovers**, out of his pockets, and the
   game pays him and shows him the popup — the same path his Done button takes.
3. Negotiating still runs on my machine only. Two installs must not answer one
   conversation twice.
4. If Benni hosts next time, his copy negotiates and mine stands down.

### 8c — What must never happen

No copy of Dealcraft writes into another player's inventory, cash or summary.
The rule in `CLAUDE.md` is not about who may install; it is that nobody fakes an
effect a player did not cause.

**This one is tested by the owner with real players.** Not claimed as passing
before that.

## What "passing" means

For 1 to 7: seen in a running game, on the screen, the phone, the MelonLoader
log, or the decision record. What is on a screen is photographed. A reason passes
when it is quoted from `Latest.log` of a running game, or shown in the matching
`decisions.jsonl` row as printed by `bin/read-ledger --decisions`; only a build
made with `-p:DealcraftDebug=true` keeps that record. A test that only passes in
code does not pass.

For 8: played with friends. Nothing else counts.
