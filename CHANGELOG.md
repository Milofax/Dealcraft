# Changelog

Every released version, newest first, in the format of
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Versions follow
[Semantic Versioning](https://semver.org/).

Entries say what changed for a player. Where a fix came out of a real session,
the figure that gave it away is quoted, because a claim with a number behind it
can be checked and one without cannot.

## [1.6.1] — 2026-12-31

### Fixed

- **A guest reads that his own goods go.** The line under *Automated handover from
  anywhere* named the host's goods on every page. On a guest's page it now says
  *"in multiplayer your own goods go"*, because a guest's copy takes them from the
  guest. Who hands over what has not changed.
- **No dead `Complete deal` after a handover.** When Dealcraft had handed over, the
  customer still asked for the goods and the dialogue still offered
  *Complete deal*, which did nothing. Both are gone now, and with nothing else to
  talk about the customer only greets.
- **A change that was refused no longer looks made.** The control goes back to the
  value that is in force.
- **The chance shows its percent sign.** *Never offer below this chance* read `50`
  and now reads `50%`. You can type it with or without the sign.
- **The chance row lines up.** Its label starts in the same column as *Morning*
  and the other windows instead of further right.

## [1.6.0] — 2026-12-31

### Changed

- **Runs on Schedule I 0.4.9f5.** The game is translated now, and with that it
  renamed or replaced what Dealcraft 1.5.1 reads: customer names, the bonuses of
  a handover and every label of the phone app. This version needs 0.4.9f5; on
  0.4.7f12, keep 1.5.1. Customer names in the log and the handover ledger follow
  the language the game is set to; the bonus titles in the ledger stay as they
  were.
- **The schedule says whether, not only when.** *Accepted schedule* now opens
  with the same two answers as the other blocks, *Manual (game's default)* and
  *Automated accepting into the times I allow*, and the four windows sit under
  *Automated*. Off used to be four empty boxes. Switching to *Manual* keeps the
  windows you chose, so pausing scheduling no longer means unticking all four
  and remembering which were on. *Automated* with no window ticked schedules
  nothing.
- **Updating keeps what you were doing.** If any window was ticked, the schedule
  comes up *Automated* with the same windows; otherwise it comes up *Manual*. A
  fresh install is *Manual* with no window ticked. The one exception is a
  preferences file from 0.2.0 that still holds `AutoScheduleDeals`: it keeps
  that value, usually off, so its schedule comes up *Manual* until you press
  *Automated*. Going back to 1.5.1, untick the windows first: it does not know the
  switch and schedules whenever a window is ticked.

### Fixed

- **The app is called Dealcraft in every language.** The game writes its own
  translated app names back over a label whenever it is shown, so the name is now
  set as fixed text on the home screen and in the title of the app.
- **A deal is booked after the customer's answer to a counter-offer, not before
  it.** On 0.4.9f5 the reply buttons are back at once and the answer shows a
  second later, so the conversation would have read in the wrong order. Dealcraft
  now waits that second, for a counter-offer of the host and of a guest.
- **Every offer is negotiated before it is accepted.** The negotiation and the
  schedule each look every five seconds, on clocks of their own. When the schedule
  looked first, a new offer was booked at the customer's own price. It now waits
  until the negotiation has judged the offer, for up to 30 seconds.
- **The log of a released build no longer says it records every decision.** It does
  not, and said both.
- **The automatic listed price counts every customer.** It was worked out from the
  first 32 customers you had unlocked. Anybody beyond them could stop ordering at
  the new price, and nothing said so. A book of 66 is now read in full.
- **The automatic listed price no longer loses the customer it was set for.** It is
  the most one of your customers still pays, and it was rounded to the nearest
  dollar: $101.87 became $102, and that customer stopped ordering. It is now
  rounded down.
- **A negotiation that found no chance at any price now says so.** When every
  price answered 0, the log read *"no price at any quantity reached the
  confidence the search asked for"*, which reads as a threshold set too high —
  four customers who had offered a contract themselves read that way at a best
  chance of 0. It now names the zero and the highest and lowest price tried, and
  says the chance floor played no part.
- **The settings file describes three settings as they work.** `MayUseAHigherGrade`
  is on by default; the file said off. Without `HandoverFromAnywhere` a handover
  happens when you talk to the customer; the file named a distance of 4 metres.
  `AcceptanceProbabilityThreshold` leaves every offer under that chance out of the
  search, which then keeps the best of the rest; the file said it only turns the
  best offer down. What the settings do has not changed.

## [1.5.1] — 2026-10-30

### Fixed

- **An order no single package holds more than now goes out exact.** With *Cut
  portions* ticked, six units against two jars sent both jars, ten units. It now
  sends one whole jar and one unit cut out of the other, and the other four go
  back in the bag. A cut that only lacks room waits; one that can never be made
  sends the whole packages, overshooting, and the log says why. Exact delivery
  earns no Generosity bonus.
- **A cut with nowhere to put the rest now waits, as it was meant to.** The check
  before a contract is claimed never saw the cut, so a full bag, or a second cut
  straight after the first, sent whole packages instead. The deal now waits for
  the next pass.
- **The log counts the slots a cut really took.** It said "costing no slot" even
  when one was taken.
- **A handover that fails partway says what really happened.** Goods out of the
  bag when a cut failed were not put back, though the log said they were. They
  now are, and anything that no longer fits in your bag is named as lost.
- **A deal waits for the customer's last message.** The reply buttons appear with
  the first message of a request, so a deal could be scheduled while the customer
  was still asking their last question. Dealcraft now waits until they have
  finished, for a plain offer and after a counter-offer. A customer who keeps a
  deal waiting for 30 seconds still gets it.
- **A counter-offer can no longer leave a deal to expire.** Scheduling could reach
  a customer in the moment their answer to a counter-offer was on its way, when
  the game has no reply to give. The accept failed and that offer was not tried
  again, so it stood until the customer gave up on it. Dealcraft now waits for the
  answer, and a customer with no conversation, or whose answer never comes, is
  served without a reply in the conversation.

### Changed

- **Nothing is accepted or countered while the game could not take it.** Before
  it claims a deal, Dealcraft checks that the phone, the journal and the rest of
  what an accepted deal needs exist, and every automatic pass waits out a load.
  This guards against the null reference errors reported in
  `CustomerSelector.Exit` and `Quest.SetupJournalEntry`. Those reports show
  another mod in the same game and are not settled: a full `Latest.log` would
  help, and Dealcraft cannot stop an accept that does not come from it.

## [1.5.0] — 2026-10-17

### Changed

- **Runs on Schedule I 0.4.7f12.** The game's 0.4.7 update changed how a
  handover is completed, and Dealcraft 1.4.1 could no longer complete one:
  automatic handover did nothing, and the handover ledger did not start. Both
  work again. This version needs 0.4.7f12; on 0.4.6f13, keep 1.4.1.
- **A contract you open yourself is still left to you.** The handover screen
  now also opens for samples, offers and the new special customers. Dealcraft
  counts it as you taking over a contract only while it is showing one.

### Fixed

- **Nothing is handed over while your handover screen is open.** The game puts
  whatever lies in that screen into the customer being served, so an automatic
  handover to someone else while you were filling it — for a sample, an offer or
  another contract — would have given them your goods. Dealcraft now waits until
  the screen is closed.

## [1.4.1] — 2026-10-08

### Added

- **A line under Late Night: sleep skips it.** Sleep goes straight from the
  evening to 07:00, so a deal in Late Night expires while you sleep — ten of them
  were gone at once one morning. The app says so under the box, ticked or not, so
  you know before you tick it. If you sleep at night, leave Late Night off and
  late offers go to the next morning instead.

### Fixed

- **Evening deals go into tonight, not into a window you sleep through.** The
  window the clock was already in used to be skipped, so every offer taken after
  18:00 went into Late Night. Sleep through Late Night and every one of them
  expires: ten contracts were gone at once when the game woke at 7:00. A deal is
  now scheduled into the window the clock is in whenever the game still offers
  it, which is what you get choosing it by hand — accepted into Night at 18:19,
  the game's own contract runs until midnight that same night. The window the
  clock is in is taken only while two hours of it are left — the same notice the
  game itself demands before a window starts — so an offer at ten to six does
  not go into an Afternoon with ten minutes left.
- **A cut that can never happen no longer holds a deal back.** Twelve units out of
  a bag of bricks fits no single packaging, so it can never be cut; the deal used
  to wait for it until it expired. Now it goes out as a whole brick, as it would
  with cutting off. A cut that can still happen — one free slot away — still
  waits.
- **The handover footnote no longer contradicts the cut switch below it.** With
  cutting on it reads "package sizes may still overshoot where no cut fits"
  instead of "packages cannot be split".

## [1.4.0] — 2026-10-04

### Added

- **Cut portions from bigger packages.** A contract for six units used to take a
  whole brick when a brick was all you carried — twenty units for a deal worth
  six. With *Cut portions from bigger packages* ticked in the handover block, one
  package is opened and exactly the order goes across. Off by default, because it
  is the one thing in this mod the game will not let you do by hand: it only
  repackages at a packaging station.
- **The rest comes back as one stack, on the stack you already carry whenever it
  fits.** Three units off a brick come back as seventeen baggies in one place.
  A cut only happens when your baggies cannot cover the order, which is exactly
  when their stack has room for what is left of the brick — a slot holds twenty
  packages and a brick twenty units, so it always fits. Two places per product,
  bricks and baggies, and once the baggies are there small contracts are served
  straight out of them with nothing cut at all. In the session it was measured
  in, four cuts cost no slot between them.
- **Without the room, the deal waits instead of going out whole.** The first cut
  of a product you carry no baggies of yet wants one free slot. Without it the
  contract is left standing, exactly as an empty inventory leaves it, and the
  next pass takes it once there is space.
- Every cut says its figures in the log: what was opened, what went out, what
  came back, how many slots it took and how many packages a slot holds.

### Changed

- **The log says what the game was offering, not only what was chosen.** It
  names the window the clock is in and every window the game would let you pick,
  once per change. A deal that went to tomorrow morning while Late Night was
  still to come could not be explained from the old record; it turned out Late
  Night had not been ticked, and now the log shows that directly.

## [1.3.0] — 2026-09-21

### Fixed

- **The settings page sat over the app's own heading.** Its first block ran
  across the title bar and neither was readable. The page works out where to
  start by measuring the app's content, and that measurement had never once
  succeeded: it asked a handle typed as a plain transform for its rectangle in a
  way that always answers "there is none", however certainly there is one. So
  the top was never set and the page began at the very top of the app. The log
  had been saying it for three days — *no content area to measure, and the app
  is on screen* — which is only possible for this reason.

### Changed

- The log says how far below the top of the app the page begins, so the same
  problem cannot hide again.

## [1.2.1] — 2026-09-19

### Fixed

- **The settings page could sit over the app's heading.** It measured where to
  start while the app was still shut, found nothing with a size in it — nothing
  does, while it is shut — and treated that as the answer rather than as
  something to wait for. A shut app is now a wait, and the log tells the two
  cases apart: nothing to measure *while shut* and nothing to measure *while
  open* are different problems and used to produce the same line.

## [1.2.0] — 2026-09-19

### Changed

- **A released build writes no diagnostic files.** `decisions.jsonl` recorded
  every decision on every install, which is right for the machine the mod is
  worked on and wrong for a machine someone plays a game on. Whether a build
  records is now decided by how it was built rather than by a setting, so there
  is nothing to leave in the wrong position before a release. The handover
  ledger follows the same rule and keeps its file-only key, so it can still be
  switched on for a bug report.
- The line the mod writes when it loads now says which kind of build it is, so a
  bug report carries the answer without anyone having to ask.

## [1.1.3] — 2026-09-19

### Added

- **The log says what time it is in the game.** Every deal is placed by counting
  from the window the clock is in, and that window was only ever reported inside
  the sentence that named it — never the time it was read from. An argument
  about the time of day ran for an hour with no way to tell who was right.

## [1.1.2] — 2026-09-19

### Fixed

- **Deals were scheduled into the window the clock was already in.** The rule is
  that the current window is skipped, and it was being applied against the wrong
  reading: the mod asked the game to look up a *window's start time* and handed
  it the *running clock* instead. Three deals taken in the afternoon were all
  recorded as going into "the next window you allow today" — the answer the walk
  gives when it believes the clock is still in the morning. The window a time
  falls inside is now worked out from the window bounds the game reports, and
  where the two readings disagree the log says so.

## [1.1.1] — 2026-09-19

### Fixed

- **Negotiating found nothing, whatever the price.** Asking a customer for
  nothing at all was scored as a certain refusal — a customer turning down a
  gift. The search checks the two ends of its range first, and a refusal at both
  ends reads as proof there is nothing between them. There was: one customer had
  offered $260 a unit against a listed price of $250, and a counter at that
  listed price was a better deal for her than her own. It was never asked.

## [1.1.0] — 2026-09-19

### Added

- **A floor under the listed price: never below the product's suggested price.**
  Keeping every customer is the rule, and without a floor it ratchets — one
  customer who barely likes the product sets the price for everybody, and the
  next one like them sets it lower again. Below the suggested price nothing is
  bought anyway: the game's acceptance is already at its limit there, so a
  cheaper listing only hands out more units for the same money.

### Fixed

- **The negotiation's log line lost its figures in 1.0.0.** Four refusals in a
  row read *"no price at any quantity reached the confidence the search asked
  for"* and nothing else. Every price point is written down again, and a refusal
  now names what it was working from: what the customer offered, the suggested
  price, the listed price it may not go under, and what one of their orders is
  worth.

## [1.0.0] — 2026-09-19

### Changed

- **The negotiation asks the method that actually decides.** It used to search
  over a related figure, on the reasoning that the real one rolls a die and so
  cannot be searched. The roll is even, so the chance of clearing it can be
  worked out exactly — which is the chance the confidence setting was always
  meant to be a floor on.
- Two refusals the search used to walk into are now walls it never reaches: a
  total at or above three times what the customer spends on one order, and a
  unit price steep enough to fail the game's value floor.

### Removed

- The credits naming other mods' authors. Dealcraft is a rebuild of their ideas
  and ideas are not owned. It remains GPL-3.

## [0.9.0] — 2026-09-19

### Changed

- **The listed price is set where nobody goes quiet.** A customer stops ordering
  entirely — silently, with no refusal and no message — once the price climbs
  far enough above the product's suggested price, and how far depends on how
  much they like it. The price is put at the highest figure where none of them
  cross that line. Raising it further never earns more: a customer spends their
  own budget either way, so a higher price only sends less stock out for the
  same money.

## [0.8.1] — 2026-09-18

### Fixed

- **A refusal reported 0% for offers the customer would have taken half the
  time.** It now names the price the confidence floor cost you, and at what
  chance — which is the figure worth having, because it is what lowering the
  floor would buy.

## [0.8.0] — 2026-09-18

### Fixed

- **A handover holds four stacks, not four packages.** Five baggies out of one
  inventory slot cross as one stack. Counting them as five refused contracts a
  player could have completed by hand: one customer asked for five units with
  thirteen in the pocket and was told no.

## [0.7.0] — 2026-09-18

### Changed

- **The confidence setting steers the search instead of vetoing its answer.**
  It used to find the best-paying offer knowing nothing of the setting, and that
  answer sits near half confidence every time — so any floor above that refused
  everything, however good an offer sat higher up. Lowering the floor from 90%
  to 70% changed nothing at all. Now the search looks only at confidences at or
  above the setting and takes the best-paying of those.

## [0.6.0] — 2026-09-18

### Fixed

- **A reading that could not take every customer now prices nothing.** It used
  to step over the customers it could not read and carry on with the rest, which
  wrote $2 for a product listed at $160 and $7 for one at $280. The game builds
  its offers from the listed price, so customers then began asking for
  forty-five units at a few hundred dollars. A written price cannot be undone.

## [0.5.0] — 2026-09-18

### Fixed

- **Deals went through at the customer's own price with no negotiation at all.**
  Accepting ran before countering, so the offer was taken before the negotiation
  ever saw it — and because a customer with nothing on the table is not worth a
  log line, the feature that never worked was also the quietest thing in the log.
- **The window the clock is already in is no longer used.** A deal taken at
  14:25 went into that same afternoon. Where the only allowed window is the one
  the clock is in, nothing is scheduled until it ends: the game is told a time of
  day and decides the date itself, so there is no way to ask for tomorrow's.

## [0.4.0] — 2026-09-18

### Fixed

- **Every negotiation answered zero, at every price, for four sessions.** The
  offer was spelled out as unpackaged product, and no customer takes that at any
  price — including free. It is put in the smallest packaging the game allows for
  it before the question is asked.
- **Handing over refused while the goods were in the pocket.** A fresh install
  delivered only the exact grade ordered, so a stock of Heavenly against a
  contract for Standard was refused. Using a higher grade is what a fresh
  install does now, which is what the app always showed.
- The settings page could run up into the map's heading. What the app could not
  measure is now named in the log.

## [0.3.0] — 2026-09-18

### Added

- **Installing resets the settings.** Preferences are written to a file the
  first time the mod runs and read back over the defaults for ever after, so
  switches from weeks-old sessions survived every upgrade. Both install paths in
  the README say how to clear them.

### Fixed

- `Dealcraft.Core.dll` is installed to `UserLibs`, and a stale copy left in
  `Mods` is removed.

## [0.2.0] — 2026-09-17

First published release.
