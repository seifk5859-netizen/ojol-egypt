# Economy audit — phase221 HUGE LEAP 27

Monte-Carlo simulation of 6 hours of play, 30 seeds per style, replicating
offer generation (type weights, road distance, urgency, rush, surge,
weather, event, regulars, multi-stop), completion (tip, early, streak,
chain, daily-first, late cut, care factor), XP/levels, story + quest +
level rewards, fuel/food/repair/fines, and buying every bike/house tier
as soon as affordable (100 EGP reserve).

Styles: casual = random offer, 5.0 m/s average, late/careless;
typical = best-net offer 70% of the time, 6.5 m/s; optimal = best
net-per-minute offer, 8.5 m/s. A game day is 12 real minutes, so daily
quests/event rewards repeat ~5x per real hour — that was the big leak.

## Before (phase220 numbers)

| style | jobs/6h | final/job | quest+event/6h | story/6h | all tiers bought | money left |
|---|---|---|---|---|---|---|
| casual | 149 | 101 | 21,813 | 21,175 | job 39 (~93 min) | 47,298 |
| typical | 170 | 248 | 24,735 | 26,675 | job 30 (~64 min) | 84,812 |
| optimal | 275 | 314 | 33,513 | 26,675 | job 33 (~37 min) | 140,622 |

Offer mean pay 135 EGP off-peak, 214 iftar rush, max 1,660 (stacked
urgency +60% × dinner 1.5 × VIP 2.1 × surge 2.15 × event-on-everything).
Money was meaningless after the first hour; customization was pocket change.

## After (phase221 numbers)

| style | jobs/6h | final/job | quest+event/6h | story/6h | all tiers bought | money left |
|---|---|---|---|---|---|---|
| casual | 149 | 58 | 3,691 | 6,063 | job 150 (~359 min) | 3,273 |
| typical | 168 | 127 | 6,266 | 7,450 | job 94 (~201 min) | 16,886 |
| optimal | 298 | 145 | 9,355 | 7,450 | job 97 (~113 min) | 43,690 |

Offer mean pay 86 EGP off-peak, 113 iftar rush, 104 night level 5,
p90 125–160, max ~340. Estimated net on the phone (pay − fuel −
8 EGP food/repair reserve) stayed positive on every simulated offer
(min +41), and completion pay has a hard floor of fuel + reserve +
30 EGP, so even a late, careless delivery always makes money.

## What changed

- Base fare 36→32, per-km 46→42, urgency bonus +60%→+30%, rush
  1.50/1.35/1.25→1.35/1.25/1.15, type multipliers compressed
  (VIP 2.1→1.8, catering 1.8→1.55), surge 1.4–2.15→1.25–1.65,
  total multiplier stack capped at 2.2.
- Event premium only on event-relevant job types (was every offer).
- Tip/early/streak/chain/daily-first bonuses trimmed (~half).
- Daily quest rewards 180–250→50–90, weekly 750–900→250–300 with
  targets raised (40 jobs / 4,500 EGP / 35 km), event mini-game
  180/220→50/60. Quest story milestones are guide rewards now
  (25–400); StoryDialogue chapters pay the milestone cash once.
- Level-up reward 75+50·level→40+25·level. XP curve unchanged:
  level 2 in ~3–4 jobs, level 3 (VIP/long-haul) ~7–9, level 5 ~20–27.
- Bike tiers 600/1400/2600/4500→1000/2400/4500/7500, house
  800/1600/2400→1200/3000/5500 (total sink 13,300→25,100 EGP).
  Paints 180–450→250–650, outfits 200–320→300–500 (~2–5 jobs each).
- Costs up a little, still never traps: fuel 1→1.5 EGP/unit
  (~10.5 EGP/km, full tank 150), food 40→50, full repair cap
  45→75 (workshop half), fine 30→40, tea/coffee/medicine 15/20/40.
  Fuel+food+repair+fines ≈ 8–12% of gross in simulation.

Honest limits: simulation, not real-phone play; job duration and
offer choice are modelled, chain acceptance is generous, and
achievements (~2,800 EGP one-time) are excluded from the tables.
