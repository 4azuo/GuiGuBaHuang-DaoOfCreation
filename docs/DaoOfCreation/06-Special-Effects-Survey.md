# Dao of Creation - Special effects survey

**Status (2026-12-01)**: phase 1 made - slowed time, binding, gravity, gale zones, Soul Chase (lock-on), rooting, clones (moving / bound), with the author's rules (dear, own rare manuals, duration + MP/SP upkeep, effects that suit their look): see [01-Features](01-Features.md), `Helper/ForgeZones.cs`, TB-10. The rest of this page is the survey that led to it.

Found while building it (TB-10): a clone must never die (its death is its caster's: a lost battle); the binding state holds for its time (put once, put again if a hit takes it off); a cultivator is often Stoic while it casts, so only a boss resists the zones; pull / push need a move every frame (6 a second beats a walk); the price a second keeps the longest of each effect within MaxEssence (with Taoist too: unit test Specials_LongestIsMakeable): slowed time 8 s needs ~121 insight and ~83-98 Dao Essence, a clone 15 s ~145 insight and 95.

Survey of special effects that Dao Insight could offer next: slowed time in an area, units bound in an area, projectiles
that chase their target... What the mod has already, what the game lets us do (members of `Assembly-CSharp` found for
it), the ideas, how they would be built, and what must be checked in the game first. Nothing here is made: the chosen
items go to [05-Backlog](05-Backlog.md) when the work starts.

Related: [01-Features](01-Features.md) (patterns, shapes, statuses), `Helper/ForgeSim.cs`, `Helper/ForgeBattle.cs`, `Helper/ForgeStatuses.cs`.

## 1. What the mod has already

| Thing | Where | What it does |
|---|---|---|
| Homing | `ForgeStage.HomingDeg`, `ForgeSim.Turn` | a projectile turns (at most `HomingDeg`/s) to the **nearest target not hit yet in front of it** (90 degrees each side). It never turns back, it does not keep one target |
| Bounce path | `ForgePathEnum.Bounce` | from the target hit to the nearest other one, weaker each time |
| Hover release | `ForgeRhythmEnum.Hover` | the projectiles gather around the caster, then all leave |
| Field pattern | `ForgePatternEnum.Field`, `ForgeFieldEnum` | stays at the target point for `LifeMs`, acts at every `IntervalMs`: hits (steady, grow, shrink, pull) or helps (heal, might, guard) the caster's side |
| Statuses | `ForgeStatusEnum`, `ForgeStatuses` | chill (move speed - DynInt), freeze (`NotMove` + `NotUserAllSkill`), paralyze / stun (`LoseControl`), seal (`NotUserAllSkill`), knockback (`MoveUnit`), armor break, weaken, damage over time; a boss: shorter control (`BossControlFactor`), slowed instead when it refuses states (`IsControlImmune`) |
| Timed values | `ForgeBattle.AddFor(DynInt, percent, until)` (ModLib `CUnitHelper.AddPercentUntil`) | a % on any DynInt of a unit until a time |

So "a projectile that chases the nearest target" exists in a weak form (front only, no lock); "slowed time" and "bound in
an area" do not: chill and freeze exist only as a status of a hit, on one target.

## 2. What the game offers (Assembly-CSharp)

| Member | Use | Note |
|---|---|---|
| `GameTool.AddTimeScale(DataStruct<float>, TimeScaleType.SlowTime/SpeedUp)`, `DelTimeScale`, `GetMinTimeScale` | slows **the whole game** (Unity time scale) | not usable for an area: everything slows, the caster too. At most a short "bullet time" flash for the player's ultimate (look only) |
| `UnitDataBase.moveSpeed` (DynInt) | move speed | already used by chill |
| `UnitDataBase.skillCDRate`, `stepCDRate`, `ultimateCDRate` (DynInt) | how fast the cooldowns of the martial arts run | the core of "slowed time" on a unit; **sign / scale to check** (is +100 faster or slower?) |
| `UnitAnimBase.animSpeed` (float, `unit.anim`) | speed of the unit's animation | the look of slowed time; to check that setting it holds (the game may reset it) |
| `BattleMartialMgr.allBullet` (`List<BulletBase>`) | every projectile of the game's martial arts in the battle | lets a zone act on **enemy projectiles** |
| `BulletBase.speed`, `.Reflect()`, `.Destroy()`, `.skillCreateData` (its caster) | slow / turn back / remove an enemy projectile | to check that `speed` is read every frame (`MoveLine`) and is not set back |
| `MissileDataBase.speed`, `.animSpeed` (DynInt) | speed of the projectiles of a martial art | a unit's own martial arts fire slower projectiles |
| `UnitStateType`: `NotMove`, `NotUserStep`, `NotUserSkilll`, `NotUserUltimate`, `NotUserAllSkill`, `LoseControl`, `Invincible`, `GoBlind`, `Hide`, `Stoic`, `StrongStoic` | control states (`UnitCtrlBase.AddState(type, sec)`) | `NotMove` alone = bound but can still fight; `GoBlind` / `Hide`: what they do is to check |
| `UnitMoveBase.MovePosiTime`, `MoveDireTime`, `HitMoveRepel(dire, level)`, `StopMove(sec)`, `SetVelocity` | moves made by code | pull, push, dash, a wall; `HitMoveRepel` is the game's own knockback |
| `BattleMartialMgr.tauntUnits` | units that draw the attacks? | **unknown**: find who fills it before any "taunt" |
| `UnitDataBase.isAttackFriend` (DynInt) | a unit attacks its own side? | **unknown**: maybe a "confusion"; risky |
| `EffectTraceTargetCtrl.Target(transform, offset)` | an effect that follows a unit | a mark / aura on a target without our own per-frame code |

## 3. Ideas

Each idea says where it fits in the pattern / shape / status model, so it is priced, learnt from a manual
(`ForgeForms`) and saved in the stage like the rest. Names: the English text, then a Vietnamese name for the texts. Elements: only the 12 attributes of the effects (blade, spear, sword, fist, palm, finger, fire, frost, thunder, wind, earth, wood).

### A. Areas (new `ForgeFieldEnum` values of the Field pattern)

A Field stays at a point and acts at every interval; an area effect is the same field with an effect on **who stands in it
now**: put for `interval + margin`, renewed at every interval, so a unit that walks out loses it a moment later (no
enter / leave code needed).

| # | Idea | In the zone | Boss | Notes |
|---|---|---|---|---|
| A1 | **Slowed time** (Trì Thời Vực) | enemies: move speed -X %, cooldowns slower (`*CDRate`), animation slower; **enemy projectiles** slowed while inside (`allBullet` in radius: `speed` x factor, given back when they leave or the field ends) | factor x `BossControlFactor` | the projectile slowing is what makes it feel like "time": bullets crawl in the circle. Elements: frost, wind |
| A2 | **Binding** (Định Thân Trận) | an enemy that enters is bound (`NotMove`, can still cast) for N s, then cannot be bound again by it for M s | shorter; refused (`IsControlImmune`) -> slowed | the per-unit immunity keeps it from locking a unit for the whole field. Earth, wood (roots), frost |
| A3 | **Gravity well** (Hấp Lực Trường) | pulled to the centre every frame (smooth, not the step of Pull), harder near the centre; a last burst when it ends | not moved | Pull exists at every interval: this is the stronger, continuous one. Earth, thunder |
| A4 | **Gale wall** (Cương Phong Bích) | enemies pushed out to its edge; they cannot walk in | not moved | a zone the enemy cannot enter: cover for a caster who casts from range. Wind |
| A5 | **Warding barrier** (Hộ Thể Kết Giới, support) | enemy projectiles that enter are removed (or reflected: `BulletBase.Reflect`) up to N; allies inside take less | - | a support field like heal / might / guard. Earth, sword |
| A6 | **Silence** (Cấm Pháp Vực) | `NotUserSkilll` (or all skills) while inside | shorter | the seal status as an area. Thunder, finger |
| A7 | **Haste** (Gia Tốc Vực, support) | allies: move speed +, cooldowns faster, projectiles faster | - | the opposite of A1; a support field. Wind, thunder |

### B. Projectiles that chase

| # | Idea | How | Notes |
|---|---|---|---|
| B1 | **Lock-on** (Truy Hồn) | the target is chosen at the launch and kept to the end: the turn is not limited to the front, a dead target -> the next one by the same rule | an option of homing (`HomingMode`: nearest in front = today, lock); the turn rate stays the price |
| B2 | **Target priority** | lock-on picks: nearest the caster, nearest the aim, lowest HP, the one with a mark (`ForgeMarkEnum`) | the mark makes a two-stage combo: stage 1 marks, stage 2 seeks the marked |
| B3 | **Orbiting guard** (Hộ Thân Kiếm) | the projectiles circle the caster for a while (Hover that waits), each leaves for the first enemy that comes within R | a new release (`ForgeRhythmEnum.Orbit`): flying swords around the body |
| B4 | **Seeker mine** (Tiềm Phục) | the projectile stops at its range and waits (like a trap), then locks on the first enemy within R | a new path (`ForgePathEnum.Lurk`); the trap layout code has the waiting |
| B5 | **Split on hit** (Phân Quang) | at the hit, K shards leave and lock on the nearest other enemies | like Bounce, but at once (a burst); the shards are extra hits (priced as scatter) |

### C. Statuses (new `ForgeStatusEnum`, on the target hit)

| # | Idea | What | Notes |
|---|---|---|---|
| C1 | **Root** (Định Thân) | `NotMove` only: cannot walk nor step, can still cast | lighter than freeze, longer; earth, wood |
| C2 | **Time lag** (Trì Hoãn) | the A1 effect on one target (move, cooldowns, animation, its own projectiles slower: `MissileDataBase.speed`) | stronger chill; frost, wind |
| C3 | **Echo** (Tàn Ảnh) | the damage of the hit taken again after N s (a share) | damage-over-time priced; sword, finger |
| C4 | **Step lock** (Khóa Bộ) | `NotUserStep`: cannot use a step | cheap control; wind, spear |

### D. On the caster (steps, ultimates, heart arts)

| # | Idea | What | Notes |
|---|---|---|---|
| D1 | **Bullet time** | a forged ultimate may pay for a short global slow (`GameTool.AddTimeScale`, 0.3-0.5 s) for its look | only the player's casts; never for an NPC |
| D2 | **Phase step** | a forged step gives `Invincible` for its duration (short) | big price; flaw-friendly |
| D3 | **Rewind** (Hồi Tố) | a heart art (trigger: low HP) puts the caster back where it was N s ago with that HP (a ring buffer of position / HP) | strong: once a battle, ultimate grade only |

### E. More ideas (from the members found)

Pull in / push out are A3 (gravity well: pulled to the centre every frame) and A4 (gale wall: pushed to the edge, cannot
walk in); both are one mechanism (a small move every tick, measured by TB-08 "pull every tick"), the sign differs.

| # | Idea | What | Built on | Feasible |
|---|---|---|---|---|
| E1 | **Vortex** (Toàn Phong) | pulled in while turned around the centre (a spiral), hits at every interval | move every tick (pull + a sideways part) | as A3 |
| E2 | **Shockwave** (Chấn Ba) | from the caster, a ring that pushes every enemy it passes outwards | move every tick, a growing radius | as A3 |
| E3 | **Hook** (Câu Hồn) | a projectile that pulls the target hit to the caster (or the caster to it: a dash) | `UnitMoveBase.MovePosiTime` / `MoveUnit` | yes (knockback works today) |
| E4 | **Swap** (Hoán Vị) | the caster and the target hit change places | `MoveUnit` x2 | yes |
| E5 | **Tether** (Tỏa Liên) | two enemies hit are linked: pulled to each other when they go apart, part of the damage of one shared | move every tick + the hit of the mod | as A3 |
| E6 | **Bullet eater** (Thôn Pháp Vực) | enemy projectiles in the area are removed and give MP to the caster | `allBullet` + `Destroy()` + `AddMP` | TB-08 (destroy) |
| E7 | **Thorn mirror** (Phản Pháp Kính) | enemy projectiles in the area turn back on their caster | `BulletBase.Reflect()` | TB-08 (reflect) |
| E8 | **Mana drain** (Hút Linh) | enemies in the area lose MP, the caster gains a share | `data.mp`, `AddMP` | TB-08 (upkeep) |
| E9 | **Life drain** (Hấp Huyết Trận) | the hits of the area heal the caster by a share | the hit of the mod + HP | yes |
| E10 | **Stasis** (Ngưng Thời) | a unit is stopped (no move, no art) but cannot be hurt meanwhile: a time-stop bubble, a trade-off for the caster | `NotMove` + `NotUserAllSkill` + `Invincible` | TB-08 (states) |
| E11 | **Unbreakable** (Kim Cang Bất Hoại, heart art: low HP) | the caster's HP cannot fall below 1 for a short time | `UnitStateType.LockHP` / `NotDie` | yes (NotDie used by the tests) |
| E12 | **Mirage** (Ảo Ảnh) | a still double of the caster that the enemies attack (taunt) | a summon + `tauntUnits` | TB-08 (taunt) |
| E13 | **Charm** (Mê Hoặc) | an enemy attacks its own side for a while | `isAttackFriend` | TB-08 (attack friend) |
| E14 | **Veil** (Ẩn Thân, step) | the caster hidden for a while | `UnitStateType.Hide` | TB-08 (Hide) |
| E15 | **Blink field** (Thuấn Di Trận) | a field the caster can blink to with its step while it lasts | `SetPosition` / `MoveUnit` at the step | yes |

### F. Clones (Phân Thân)

A double of the caster for a while, on its side. Three ways to make one, measured by TB-09:
a human unit made from the caster's own data (`BattleUnitMgr.CreateUnitHuman<UnitCtrlHumanNPC>(worldUnitData, side)`: its
look, its martial arts, the game's AI), a monster given the caster's values (`EffectTool.CopyUnitAttr`), or only
afterimages (`UnitAnimBase.CreateGhost`, a look). The game's `MartialTool.CreateGhostUnit` is not used (its end breaks
the game's timers, see 01-Features: Summon).

| # | Idea | What | Notes |
|---|---|---|---|
| F1 | **Still clone** (Định Thân Phân Ảnh) | a double that cannot move (bound for its whole time) but casts the caster's martial arts from where it stands; the enemies may attack it (taunt) | a turret of the caster; with a taunt it is a decoy that fights back |
| F2 | **Moving clone** (Hóa Thân) | a double that moves and fights by the game's AI, with a share of the caster's HP / attack | the strongest: highest price, short time, at most 1 |
| F3 | **Mirror image** (Kính Ảnh) | 2-3 doubles that only draw the attacks (no art, little HP), break on a hit | the cheap decoy; needs the taunt to work (TB-09) |
| F4 | **Swap with the clone** (Di Hình Hoán Ảnh) | the caster's step changes place with its clone | with E4 (swap) |
| F5 | **Clone burst** (Ảnh Bạo) | at its end (or its death) the clone bursts: a hit around it | ends a still clone well |

Rules: a clone has its time (duration) and keeps costing MP (spells) or SP while it lasts (upkeep), at most one forged
clone a caster, a share of the caster's values (not its whole power), and its death never counts as the caster's.

## 4. How it would be built

- **Zones**: a small runtime like `ForgeStatuses` (`Helper/ForgeZones.cs`): the zones of the battle, `Update()` every frame
  (A1 slows the bullets, A3 pulls, A4 pushes), the per-interval effect on units through the existing field tick, cleared
  at the end of the battle. Values on units by `ForgeBattle.AddFor` with a short end renewed at every tick, so nothing
  stays when a battle ends abruptly.
- **Enemy projectiles** (A1, A5): `BattleMartialMgr.allBullet`, the bullets of the caster's side left alone
  (`bullet.skillCreateData` -> its unit -> `IsEnemy`); a slowed bullet remembered with its own speed to give it back.
  Our own forged projectiles are not game bullets: they are slowed by `ForgeSim` (its `Shot.Speed`) when they fly inside an
  enemy's A1 zone (an NPC's forged art against the player's).
- **Preview** (`ForgeSim` + `IForgeWorld`): new world calls (`Slow`, `Bind`, `Bullets`); the preview has no enemy projectiles:
  it shows the zone, the target figure moving slower / stopped.
- **Price**: each new form = points + Dao Essence + MP in `mod_configs.json` (as `Statuses` / `Points*`), learnt from an
  advanced manual (`ForgeForms`, bosses). Control areas cost more than a status (they take many units).
- **Fairness**: an NPC's forged art on the player: control shortened (a `PlayerControlFactor` like the boss one) and every
  bind / root followed by an immunity time; A1 never below a floor (e.g. 40 % speed).
- **Fusion**: conditions already exist (`ForgeConditionEnum`); a new one fits well: "target slowed / bound" -> hits harder.

### Rules decided by the author (2026-12-01)

- **Overpowered, so expensive**: every special effect (areas A, lock-on and the other chasing forms B, the new controls C,
  D) needs a large amount of insight (creation points) and of Dao Essence to make a martial art: far above a status of
  today. Numbers in `mod_configs.json`, checked by a unit test that they stay above the dearest status.
- **Own manuals, hard to find**: each one is learnt from its own manual, not sold in the cities (`ManualStock`), only left
  by strong bosses with a low chance (lower than the advanced manuals) and with a high insight / realm to study it.
- **Duration and upkeep**: an area / an effect that lasts has a duration, and keeps costing while it lasts: MP (spells,
  areas) or SP (body arts: fist, palm, blade... - to choose with the measure of TB-08: SP of the player) drained at every
  tick; out of MP / SP, it ends at once. Longer duration = more insight and a higher upkeep.
- **The controls of today too**: stun, freeze, paralyze, seal, chill, knockback are reviewed with the same rules (their
  power measured by TB-08: how far a controlled unit still moves, how many shots it still fires; their price, their
  duration, an area version of them as a special effect).

## 5. To check in the game first (a spike scenario, before any feature)

One autotest scenario (`AutoTest/Scenarios/Battle/`) that only measures, against a test opponent:

1. `skillCDRate` / `stepCDRate` / `ultimateCDRate`: +100 and -50 -> time between two casts of the opponent (which sign slows).
2. `unit.anim.animSpeed = 0.5f`: kept over the next frames? does the attack timing follow?
3. `BattleMartialMgr.allBullet` filled during the opponent's attacks; `BulletBase.speed` x 0.3 on a live bullet -> it moves slower
   (positions over frames); `Reflect()` / `Destroy()` on one.
4. `NotMove` alone: the unit stays but still casts; `NotUserStep` alone.
5. `tauntUnits`, `GoBlind`, `isAttackFriend`: put the player in `tauntUnits` / set the state / the value, log what the
   opponent aims at. Kept only if clear.
6. `GameTool.AddTimeScale(SlowTime)` 0.5 s and `DelTimeScale`: the game's timers (`TimerMgr`) and our `Time.time` code still right.

### Results: TB-08, run 20261201-161555 (`logs/autotest/20261201-161555`)

A duel with the weakest NPC (grade 1, 2 martial arts), windows of ~5.4 s. Baseline: it moves 1.1 /s and fires 5 game
projectiles. One opponent and one run: the counts are small, read them as yes / no, not as numbers.

| Member | Measured | Verdict |
|---|---|---|
| `skillCDRate` | 100 = normal; the cooldown is `cd x 100 / rate` (200 -> half, 50 -> double); +500: 32 shots instead of 5 | **works**: slowed time = a lower rate, haste = a higher one |
| `BulletBase.speed` set on a flying projectile | its measured speed did not change (8.0/s both) | **no**: a flying game projectile is not slowed this way (another way to try: move it back every frame) |
| `MissileDataBase.speed` (at the source) | values set (500 -> 150); the speeds measured mix two arts, too noisy | **not proven**: measure again art by art |
| `BulletBase.Reflect()` | turned back 180 degrees, still alive | **works** (E7, A5) |
| `BulletBase.Destroy()` | removed from `allBullet` | **works** (A5, E6) |
| `UnitAnimBase.animSpeed` / `Animator.speed` | set 0.3, read 0.86 later (the game sets it again); set every tick: no fewer shots | **look only** (to set every frame), it does not slow the actions |
| `NotMove` (4 s, once) | moved 0.29 /s, still fired 6 | **works**: bound but fights (A2, C1) |
| `NotMove` renewed every 0.5 s (0.7 s each) | moved 1.11 /s: no effect | **trap**: the end of the first one takes the state off; a zone must add it once for its time and take it off (`DelState`) when the unit leaves |
| `NotUserAllSkill` | 1 shot (already flying) | **works** (silence, A6) |
| `NotUserSkilll` | 3 shots | partly (its other arts still cast) |
| `LoseControl` | 0 shots, still moved 0.92 /s | **works** for the arts; it may still drift |
| `NotUserStep`, `GoBlind`, `Hide` | nothing seen on the AI | not shown: `GoBlind` / `Hide` dropped (E14 not before a look at the screen) |
| statuses of the mod: stun, freeze, paralyze, seal, chill | put (chill: move speed 338 -> 211); their time is capped (`MaxSec` 2 s, seal 3, chill 6), so a 5.4 s window shows little | **work as built**: their power is in their short time; the review keeps it |
| a move towards a point every tick (0.25 every 50 ms) | from 6.0 to 2.5 in 4.4 s: the AI walks against it | **works, softer than expected**: pull / push need a move every frame and a force above the walk (A3, A4, E1, E2) |
| `tauntUnits` (a decoy put in it) | aimed: decoy 1, player 0 (without taunt: 2 / 2); 3 shots only | **not proven**: measure longer |
| `isAttackFriend` | no shot at its friend, its HP untouched | **no** (E13 dropped) |
| MP / SP drained every 0.5 s (`AddMP` / `AddSP`, 2 % each) | MP 122 -> 94, SP 186 -> 174 | **works**: upkeep possible; the player's SP is full and does not come back by itself (`spRestore` 0): SP upkeep is a real price |
| `GameTool.AddTimeScale(0.3, SlowTime)` / `DelTimeScale` | time scale 0.3 (0.51 s of game in 1.70 s), back to 1 | **works**, the whole game (D1 only) |

### Results: TB-09, run 20261201-164922-s2 (`logs/autotest/20261201-164922-s2`)

Measured on every frame (`AutoTestEvent.EveryFrame`), windows of 8-13 s, another weakest NPC (2 arts: missile speed 700
and 0). Baseline: 33 shots, its projectile 7.0/s.

| Member | Measured | Verdict |
|---|---|---|
| `MissileDataBase.speed` x0.3 at the source | 700 -> 210: measured 2.1/s instead of 7.0 (6451 frames) | **works**: a slowed-time zone slows the projectiles **cast by the units in it** (A1, C2) |
| a flying projectile moved back every frame: `BulletBase.MovePosi` | its own step stays 7.4/s; the tracking broke (112 frames) | **no** |
| the same by its transform | its own step stays 7.0/s (it moves from its own position) | **no**: a projectile already flying cannot be slowed; A1 slows the casters, A5 / E6 / E7 remove or reflect |
| pull to a point every frame (6/s) | reached the point (min 0.0, end 0.2) | **works** (A3, E1) |
| push out of a circle every frame (radius 5) | kept out: min 4.5, end 5.0 | **works** (A4, E2) |
| `tauntUnits` (12 s) | aimed at the decoy 15 / player 15 without it; 24 / 13 with it; the decoy stays in the list | **works, partly**: draws more attacks, not all (F3, E12) |
| clone: `CreateUnitHuman<UnitCtrlHumanNPC>(player's data, PlayerNPC)` | made; HP / attack of the player, its art, ally of the player; moving: moved 40, 21 shots, aimed at 12 times (player 15) | **works** (F2) |
| clone bound (`NotMove` 12 s) | moved 5.5, still 21 shots, aimed at 24 times (player 15) | **works** (F1): a still clone draws more attacks than a moving one |
| clone killed | the battle and the player go on, the world player alive | **works** |
| monster + `EffectTool.CopyUnitAttr`, `UnitAnimBase.CreateGhost` | the step gave no line (not measured) | to measure again if F3 needs it |

Notes: the clone of the player has the player's full values: a forged clone must lower them (DynInt handlers, as the
summons) and end by its time. The clone made from the player's data shares its `WorldUnitData`: what the battle writes
on it (HP...) is to watch when it is built.

## 6. Proposed order

| Phase | Items | Why |
|---|---|---|
| 0 | spike scenario (section 5) | the API answers decide A1 / A5 / taunt |
| 1 | A1 slowed time, A2 binding, B1 lock-on (+ B2 priority), C1 root | the asked ones; build the zone runtime |
| 2 | A5 warding barrier, B3 orbiting guard, A3 gravity well, C4 step lock | reuse the zone runtime and the bullet access |
| 3 | B4 seeker mine, B5 split, A4 gale wall, A6 silence, A7 haste, C2, C3 | more of the same blocks |
| later | D1 bullet time, D2 phase step, D3 rewind | stronger, need their own balance |
