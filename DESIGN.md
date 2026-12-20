# دليفري مصر — Egyptian Delivery Life — Design Document
Original game inspired by the delivery-life genre (reference: Ojol Life by Maleo).
No copied assets, names, UI, or text. Egyptian shaabi setting, Arabic-first.

## Research: reference game
- Ojol Life: Food Delivery Game (Maleo, com.maleo.ojollife): Indonesian moto-taxi/
  delivery life sim. ~4.1/5, 5M+ installs (AppBrain est. 6.4M), ~146MB, free+ads, offline.
- Core: arrive with old motorbike + basic phone, build a life order by order.
- Jobs: passenger rides (rating), food delivery (hot/on-time), parcel courier.
- Story quests + daily missions; bike + character customization; house upgrade/furniture;
  open city: alleys, neighbourhoods, main roads, traffic, pedestrians; fuel/food/stamina costs.
- Loved: relaxing "one more ride" loop, recognisable local city, life-sim breadth, offline.

## Flaws to AVOID (from reviews — dominant complaints)
1. Grind economy: pay too low vs bike/house/food/fuel prices; starter bike slow + far
   missions + short timers = orders cancel at the doorstep. -> Our fix: generous pay
   (35 EGP min + 28/km + urgency + tips), timers from distance with big buffer, soft-fail
   (half pay, never cancel at goal), net profit shown BEFORE accepting, decline = no penalty.
2. Stamina/fuel/damage/phone drain too fast, refills far. -> Slow drain, cheap fuel,
   refills everywhere (phase 2: petrol stations, street-food carts), cheap repairs.
3. Ads as progression crutch / interstitials mid-game. -> No forced ads; optional bonus only.
4. Punitive towing when stuck (35k), drain traps, dismount bug. -> Free unstuck/reset,
   forgiving collisions, alleys sized for allowed vehicles.
5. Bugs: invisible traffic, impossible mall pickups, level-cap reset, broken speedometer.
   -> Test gates each phase; simple robust systems first.
6. Controls: bad joystick turning, camera button under thumb, abrupt decel, weak tutorial.
   -> Multiple schemes (buttons/joystick/tilt), coasting physics, clear first-hour objectives.
7. Polish: dark nights, silent city, locked roads, no enterable shops/interactions.
   -> Readable night lighting + street lamps, ambient city audio, enterable shops (phase 3),
   sit/eat/tea interactions.

## Our game
You are a delivery rider in a Cairo shaabi district. Start: old Chinese motorbike,
basic phone, rented room. Earn, upgrade bike/house/clothes, unlock districts & job types,
meet neighbourhood characters, story chapters in Egyptian dialect.

### Job types (all)
Food (koshary, ful/taameya, pizza, juice), Passenger (microbus-style rides, rating),
Parcel, Grocery (supermarket), Pharmacy (urgent), Documents, Flowers, Furniture-help,
plus phase 2+: gas-cylinder delivery, water, wedding/party catering runs, VIP, night shift bonus.
Rush hours (lunch 12-15, dinner 19-23) = 1.6x demand/pay. Rating 3.5-5 stars affects offers.

### City (original, Egyptian)
Grid + alleys district: 5-8 floor buildings, balconies, AC units, roof water tanks,
ground shops with Arabic signage (koshary, cafe/ahwa, pharmacy, supermarket, mobile shop,
bakery, juice), microbuses, tuk-tuks, taxis, trucks, street lamps, crates, laundry lines
(phase 2 art), mosque, metro station, market street, corniche edge (later districts:
old Cairo, new city, industrial zone).

### Systems (phase 1 scaffolded in code)
- Motorbike physics: throttle/reverse/brake, speed-sensitive steering, lean, lateral grip,
  wheel spin, handlebar, fuel drain, collision damage, 5 bike tiers.
- Player: ride + on-foot, mount/dismount (F), third-person camera, run.
- City generator: deterministic procedural blocks/roads/dashes/shops/props.
- Traffic AI: lane following, obstacle braking, intersection turns, microbus/tuk-tuk/car/truck.
- Pedestrian AI: sidewalk wander, idle, flee fast bikes.
- Jobs: offers via phone UI, pickup->dropoff, timer, pay/tip/XP/rating, 8 job types.
- Economy anti-grind + Save (JSON) + Day cycle (12-min day, rush hours) + HUD/minimap/phone.

### Progression
Bike tiers (old -> scooter -> sport), house (room -> flat -> villa), outfits/helmets,
phone upgrades (better offers), district unlocks, story chapters, daily missions, events
(Ramadan nights, match day, wedding season) — endgame loop beyond story.

### Art direction
Stylized low-poly, saturated warm colours, soft shadows, readable silhouettes, Arabic signage,
day golden / night blue+warm lamps. Blender models phase 2+ (bike, rider, vehicles, shops),
procedural city as base. Target: Android mid phones, 60fps, <200MB.

### Tech
Unity 6000.3 LTS, URP, Input System, TextMeshPro (Arabic shaping check phase 2),
Android IL2CPP build later. GitHub repo once gh auth is available (browser login != gh CLI).

## Phases
1. Systems greybox (this phase): city/bike/traffic/peds/jobs/economy/UI/save/day.
2. Blender art pass: bike+rider+vehicles+shops, Arabic signs, animations, audio.
3. Enterable shops/home/garage, customization, story quests, daily missions.
4. Districts, events, polish, Android build, store page.

## Research addendum (systems + art, 2026-12-20)
- Reference loop: go online (phone app) -> order detail (pickup/dropoff/distance/pay)
  -> accept/decline -> minimap+GPS marker -> pickup -> dropoff before countdown
  -> money+XP+tip+stars -> spend on fuel/food/phone/bike/clothes/house -> level unlocks.
- Resources in reference: fuel (SPBU), energy/stamina (eat/sleep), phone battery
  (charging points; dead phone = unpaid), bike condition %. No verified health system.
- Customization: male/female, 8+ body types, 6+ hairstyles, skin, helmet/jacket/shirt/
  pants/gloves/shoes; bike paint/upgrades (speed/accel/brake/handling/fuel/durability),
  wheelie/endo/drift tricks.
- House: paint, furniture, TV, fridge/WC/bed, garden, 2 floors, edit mode.
- Story + daily missions + daily order target bonus + achievements (38) + level gating
  (online unlock ~level 3 in later versions); day-night + first-person camera added Jan 2026.
- Art: stylized low-poly cartoon, saturated, readable silhouettes (red helmet/jacket hero),
  Indonesian daily city (low houses, mosque, warung/kios, alleys, palms), HUD: task+distance,
  money/level, minimap top-right, km/h, fuel, condition %, clock, buttons.
- Egyptian translation: fictional app «وصّلها», orange/navy hero, sandy/tan/brick facades,
  balconies/AC/dishes/laundry, koshary/ahwa/bakery/pharmacy signage (fictional names),
  microbus/tuk-tuk/taxi, market street, metro/microbus stop, corniche later; RTL Arabic UI;
  night = navy + warm lamps + neon, never black; right-hand traffic.
- Performance target: 120-180MB, stable 30fps min / 60 target mid Android, district cell
  streaming, LOD + distance culling + occlusion, pooled traffic/peds, dynamic resolution,
  capped shadows, texture atlases for signage. Implemented: PerformanceManager + Pool.
- Monetization lesson: sinks make earnings meaningful but excessive drain/prices = grind
  complaint. Ours: generous margins, optional rewarded bonus only, no forced ads.
