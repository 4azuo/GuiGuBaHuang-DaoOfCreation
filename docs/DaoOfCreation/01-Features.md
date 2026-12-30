# Dao of Creation - Features

One row per event or feature (`3844723387/ModProject/ModCode/ModMain/Mod/`), its details in the sections below. Add a row
(and a section when it does not fit in one line) with every new feature.

| Event / feature (CacheId) | Scope | What | Saved data | Settings | Tests |
|---|---|---|---|---|---|
| `UITitleScreenEvent` (`DOC_UITitleScreenEvent`) | Global, title screen | Version button "Dao of Creation &lt;version&gt;" (opens the cache folder of the mod); warning popup when ModLib &lt; `MODLIB_REQUIRED_VERSION`; once per game start, the description of the Workshop page in a window | - | - | TT-01 |
| `SkillForgeEvent` (`DOC_SkillForgeEvent`) + `ForgeBattle` + `ForgedSkill` (ModSkill `DOC_ForgedSkill`) | Save, player window + battle + yearly | [Dao Insight](#dao-insight) (create a martial art from a comprehended effect), [the forged arts in battle](#in-battle), [Arts Fusion](#arts-fusion), [Dao Essence, NPCs](#dao-essence-npcs) | `Books` (soleID -> name, stages, kind, grade, level, creator, fused, source), `Essence` (unit -> Dao Essence), `Unlocked` (effects), `Insight`, `FusionUnlocked`, `StarterGiven`, `NpcCreated` | `mod_configs.json` `SkillForge` | TG-02, TG-03, TG-04, TG-05, TB-03, TB-07, TB-12, TB-13 |
| `ModMain` options + `Helper/DocApi` | Global | [Options of the player, DocApi, with Taoist](#options-docapi) | options.json | `doc_options.json`, `mod_configs.json` | TG-03, TB-05 |
| `ForgeHitEvent` (`DOC_ForgeHitEvent`, order 8000: after Taoist's BattleModifyEvent) | Save, battle | **Cap of a cast**: the forged hits (and the ticks of their statuses) on a cultivator are cut, after every mod, to the share of its max HP the cast may take (`ForgeBattle.HitCapped`, `ForgeFormula.HitCap`) | - | `HitCap*` | TB-06 |
| Shapes (`Enum/ForgeShapeEnums`, `ForgeSim`, `ForgeStatuses`) | Dao Insight pages 2-3, battle | [Paths, releases, scatter, layouts, fuses, arrays, marks, reactions](#shapes) | in the stages of the books | `Scatter*`, `PointsPath*`, `PointsRhythm`, `PointsField*`, `Fuse*`, `Mark*`, `Reaction*` | TG-02, TG-04, TB-04 |
| Manuals (`Helper/ForgeForms`, `SkillForgeEvent.Manuals`) | Save, player | [The forms are learnt from manuals; copies of the NPCs' arts sold](#manuals) | `Forms`, `FormsReady`, `NpcArtsBought` | `UnlockAllForms`, `ManualBossChance`, `ManualInsight*`, `ManualRealm*`, `ManualPrice` (options of the player), `ManualStock`, `NpcArtStock`, `NpcArtPricePerGrade`, `NpcArtPriceQuality` | TG-08, TB-04 |
| Special effects (`Helper/ForgeZones`, `ForgeSim`, `ForgeStatuses`; [06-Special-Effects-Survey](06-Special-Effects-Survey.md)) | Dao Insight pages 2-3, battle | [Zones, Soul Chase, rooting, clone](#special-effects) | - | `Specials`, `ManualSpecial*`, `ManualInsightSpecial`, `ManualRealmSpecial`, `ZonePlayerFactor`, `Statuses.Root` | TB-08, TB-09 (probes), TB-10 |
| Battle panel (`Helper/BattlePanel`) | Battle | [The player's arts at the right edge, their state and why](#battle-panel) | - | `BattlePanel` (option of the player) | TB-03, TB-12 |
| Tooltip of a forged art (`Helper/BookTooltip`) | Map, windows of the game | [Beside the game's window of a forged art: its effect played, what it does](#tooltip-of-a-forged-art) | - | `BookTooltip` (option of the player) | TG-02 |
| Status icons (`Helper/StatusIcons`) | Battle | [The statuses of the mod as icons: player, bosses, other units](#status-icons) | - | `StatusIcons` (option of the player) | TB-07, TB-14 |
| "?" buttons (`ForgeUIHelper.AddHelp`, ModLib `UIHelper.AddHelpButton`) | Dao Insight, Arts Fusion windows | Explanations of the pages and of the numbers that are hard to read (texts `doc_help_<subject>`, title `doc_help_<subject>_t`) | - | - | TG-02, TG-05 |
| Balance numbers (`Helper/DocStats`, ModLib `BalanceStatsHelper`) | Global, battle + creation | [Numbers of the play for the balance, on the player's computer](#balance-numbers) | balance-stats.json | `BalanceStats` (option of the player) | - |
| Achievements (`Helper/DocAchievements`, ModLib 2.4.0 `AchievementHelper`) | Global (kept for every game) + save | 15 milestones of Dao Insight, Arts Fusion and the manuals (arts created 1/5/15/40, effects comprehended 10/40/100, fusions 1/10, forms 5/all, an art of quality 5/6, an art created at realm 6/10), levels 1-6; each gives the player one stat of the mod while achieved and on in the save: `doc:Quality` (+1.5 quality score a level), `doc:Comprehend` (+3 % chance to comprehend a level), `doc:Essence` (+5 % Dao Essence a year a level). Shown on the page "Dao of Creation" of ModLib's achievements window (on the new save screen; "All on" / "All off" there with ModLib 2.4.3); with Taoist they cost its S&M points like every achievement; none in an autotest (the achievements of the machine changed the numbers the scenarios check) | ModLib global cache | `achievement_localText.json` | unit tests `DocAchievementsTests` |
| `AutoTestEvent` (`DOC_AutoTestEvent`) | Global + save, only during an autotest run | In-game test runner of `GuiGuBaHuang-ModLib/scripts/game/run-autotest.ps1` | - | request.json of the run | all auto scenarios |

## Dao Insight

Look of the windows (Dao Insight, Arts Fusion, Art library, manuals): `Helper/ForgeLook` on the colours of ModLib `PanelKit`
- the picture of ModLib `WindowTheme.Cultivation` in place of the parchment, the pages in a rail left of the window
(ModLib `UISideRail`), cards under the columns, flat list rows (the chosen one gold), section titles with a line, striped rows, labels left aligned, the insight as a bar under the preview.

**Dao Insight** (Ngộ Pháp): button of the martial art tab of the player window, right of Unlearn. 4 pages:

1. **Effect**: the comprehended effects filtered by the kind of martial art they suit (`ForgeFormula.SuitableTypes`: attack,
   spell, step, ultimate, heart art = passive), list down to the bottom, preview on an arena background (`Helper/EffectPreview`:
   own camera -> RenderTexture, framed, `ModImg/skillforge_arena.jpg`: plain stone ground; a note under it when parts of the effect are played only by a battle - following the target, called by the battle - and stay still here: `EffectPreview.BattleOnlyNote`), description with text icons (`Helper/ForgeUIHelper`).
2. **Kind + pattern**: Projectile / Strike / Rain / Aura; Stance, Summon, Trap (laid around the target, bursts when an enemy
   comes near) and Field (stays at the target point, hits at every interval) for a spell, ultimate or heart art. One row per
   number of the pattern (label, slider, value; size and duration for a step):
   - the size of an effect that hits: larger = a wider area, softer hits (the power spread over it), more MP; smaller = a
     narrow area, harder hits; creation points either way;
   - the angle of the effect, -180..180 degrees, only its look: an effect drawn sideways (a flying sword lying flat) turned
     to point where it flies (`ForgeStage.AngleDeg`);
   - the monster of a Summon (`ModConf/skillforge_summons.json`, `Helper/SummonCatalogHelper`, at most 3) and how it
     fights: it moves, or stays, each at a random spot within its radius around the caster (move speed 0); a monster that
     stands still in the game (`MoveSpeed` 0 in `skillforge_summons.json`: a turret, a plant - its AI never moves it) always
     stays, marked in the list;
   - the trigger of a heart art (`ForgeTriggerEnum`: battle start, periodic, when hit, on a kill, low HP, low MP, after a
     martial art, after a step, every N hits; chance %, trigger cooldown, value).
3. **Trade-offs**:
   - a status of the element of the effect (`ForgeStatusEnum`, `ForgeFormula.StatusesFor`: burn, poison, bleed, chill,
     freeze, paralyze, stun, armor break, weaken, knockback, seal, root, blind; chance, duration; a damage status: time
     between two ticks, flat damage and % of attack added to each tick); it costs creation points, Dao Essence, damage and,
     for the controls, MP; hit again it is renewed, or - option **Stacking** of chill, armor break, weaken and the damage
     statuses, dearer: `StatusStack*` - a stack more, each weaker; a plain status and stacks of the same kind on a target are
     two parts with their own end, the stronger counts whatever came first (`ForgeFormula.MixedStrength`);
   - power options of an attack that hits (`ForgeBoosts`: MP spent, blood sacrifice, longer casting, longer cooldown,
     desperation; paid at every cast);
   - flaws (`ForgeFlawEnum`: backlash, unstable, drained, wild aim, bound, rooted, self hurt, exposed, short reach, sluggish,
     slow start, mana burn): insight given back, cheaper, better quality, each by how much it hurts the art
     (`ForgeFormula.FlawRelevance`: a wild aim on an area around the caster, a short reach on a stance / summon, backlash
     healed back by its own stance... give nothing: greyed out, their box disabled, given up when the draft changes; the
     insight a flaw gives back is shown after its box), the 2 dearest in full, the others `FlawExtraShare`;
     every row shows the insight it needs / gives back.
4. **Create**: three columns - the preview with name / description under it, an overview (realm, quality odds, insight
   used / left, Dao Essence), in battle (damage of a cast and how it is made, the estimate on a target of the player's realm
   - the hit value x the share a target loses, measured in the player's battles: `SkillForgeEvent.Landed`, else
   `DefaultLandedRatio` - hits, reach, cooldown, MP in % and in MP, status, each flaw and what it does) - and a band with the
   icons and a notice (why it cannot be made). A heart art has no icon (the game shows its book): its **element** is that of
   its effect (`Helper/HeartBases.ElementOfEffect`: its first element with a basis, `ForgeFormula.BASIS_OF`; light, dark,
   none: any basis), its base one of that element (`ForgeFormula` bases of `BattleAbilityBase` by `basType`, NPCs too): the
   basis it asks to be learnt (`martialInfo.basType` / `basRequire` of a book of the base, `UnitActionPropMartialStudy.IsBasRequire`)
   is the one its effect already needs; the label shows it, what it needs and what the player has (red: short). The
   name and description typed are those of the book (ModLib 2.4.17: `ChangeAct` of the inputs; before, the default name
   stayed); while the player types, the keys of the game do nothing (ModLib `UIInputFocusGuard`). The icon is the base martial
   art: its skill icon of the atlas CommonSkillIcon. An attack: only the bases of the basis its effect asks
   (`SkillForgeEvent.SuitedBases`, `basType` of BattleSkillAttack: the kind the game shows and asks to learn the art); an
   effect without a basis, a step: those whose tags (`ModConf/skillforge_icontags.json`, from
   `GuiGuBaHuang-ModLib/docs/GameAssets/SkillIcons/tags.json`) share an element of the effect; random when none is chosen.
   The cast (`Helper/ForgeSim`, played again and again) goes from the player to a target NPC (their battle models, `BattleModelTool`)
   with hit numbers, hit power, quality odds, Dao Essence. The basis of the element of the effect is needed (by its size).
   Create = a book of the player's realm, quality drawn from insight + luck + realm, prefixes of that quality
   (`RewardTool.RandomPrefixLevel` -> `PropsData.NewMartial`), named (`MartialInfoData.name` patched).

- **Creation points**: every option has its points (`ForgeFormula.Points`), the insight left unused raises the quality
  (`QualityPerLeftoverPoint`), a martial art may need at most the creator's insight (talent; also for Arts Fusion and NPCs);
  shown at the top of pages 2-4.
- **Create** (page 4): the book in the bag, its draft kept under its name (replaced when made again; `LastSavedDraft`), the
  window closed, then the message (the book, the draft or why it could not be kept: the drafts full).
- **Drafts** (most `MaxDrafts`): "Save draft" on page 4, listed / loaded / deleted on page 1 (the cast of the selected draft
  played in the arena; its info in sections: the art - kind, effect, trigger and element of a heart art -, its stage with
  its numbers at the player's realm, damage, MP, its flaws, the cost - insight, Dao Essence, manuals missing - and whether
  it can be made now or why not), shared between players as a code
  ("Copy code" / "Paste code" of page 1: `ForgeDraft.ToCode` - `DOC1:` + base64 of its gzipped JSON -,
  `SkillForgeEvent.ImportDraft`: unknown kind / effect refused, renamed when the player has a draft of that name; its effect,
  forms and insight are checked when it is written); a structure of an NPC's forged art that hits the player may be noted as
  a draft (`SeeTechnique`).
- **Art library** (the Fouru website), from the drafts of page 1 (`SkillForgeEvent.Library.cs`; header
  `X-Fouru-Mod: tol/dao-of-creation@<version>`, the permissions of the website for that client):
  - "Upload" (under "Copy code") sends the selected draft (`Helper/ArtUpload.cs`: POST `/api/integrate/tol/v1/arts` with
    its DOC1 code, name and description, permission `arts:upload`); the answer told: the page of the art, already uploaded
    (its page), the same design uploaded by another player (409 `taken`: its page, none when that art is hidden; name,
    description and icon do not count), no slot left (the slots of the account), a design the game cannot make, and the errors below.
  - "Art library" (under "Paste code") opens the **Art Library window** (`SkillForgeEvent.Browse.cs`, `Helper/ArtLibrary.cs`;
    Dao Insight is closed under it, "Back" opens it again on its drafts with the draft learnt last selected):
    - three lists: **All arts**, **My arts** (`author=<the account>`: with the hidden ones) and **Liked** (`liked=1`: the
      arts the player liked); search by the name of the art or of its effect, filters kind / element / pattern / status /
      realm, order newest / most liked / most learnt / most points; pages of 24 (GET `/api/integrate/tol/v1/arts?...`,
      "<" / ">" while the website says there is more);
    - the number of arts of each filter value after its name ("Fire (3)": each filter counted with the others, not its
      own) and the total under the list (GET `/tol/v1/arts/facets` with the search, once the list and its first art are
      answered; asked again after a new search, a deletion or a new design; no numbers when it fails);
    - the selected art: its effect plays, its design is described as a draft is (kind, effect, stages, flaws, points
      against the player's limit, a locked effect), with its author, realm, likes, times learnt, upload date, hidden, no
      longer valid under today's rules (GET `/tol/v1/arts/{id}`: the code read there is not counted as a copy);
    - **Learn as draft**: the art's code asked (the Download below) and made a draft, forged later as any draft, with its
      price (no martial art is given);
    - **Like / Unlike** another player's art (POST / DELETE `/tol/v1/arts/{id}/like`, permission `arts:like`);
    - the player's own art: **Name**, **Description** and **Save** (PATCH `/tol/v1/arts/{id}`), **Hide / Show** (PATCH
      `hidden`), **Delete** after a question (DELETE; the page asked again), **Update design** (in the place of Like) after a
      question: the draft selected in Dao Insight when the library was opened becomes its design (PATCH `/tol/v1/arts/{id}`
      with its code only; the website checks it as an upload and keeps the id, name, description, likes and copies; the
      art answered is shown in its place, with the date of its design). Refused: not a DOC1, against the rules of the game,
      another of the player's arts has it (its page), an art of another player has it (`taken`); a website older than the call: "cannot do this yet";
    - one call at a time (the buttons wait), its failure told in the window or in a message (not found, signed out, no
      permission, banned or muted, one's own art, refused change or design, too many calls, maintenance, mod too old, no
      answer).
  - "Open copied link" (Art Library window) makes a draft of an art of the library: the player copies the address of its page
    (`/tol/arts/view?id=N`) or its number, then presses it (`Helper/ArtDownload.cs`: GET
    `/api/integrate/tol/v1/arts/{id}/code`, permission `arts:code`; free, the website counts the copy). The code goes
    through `ImportDraft` as a pasted one (unknown kind / effect refused, renamed when the player has a draft of that
    name); the new draft is listed and selected, the player told its name and author. Errors: not the address of an art
    (what to copy), not found (deleted, hidden, wrong number), no download left (if the website limits them one day).
  - The account is ModLib's website account "fouru" (`Helper/FouruWebsite.cs`, declared as Myriad Races declares it: one
    link shared by the mods). It is linked only when the player presses Upload or Art library (`WebAccount.RequireLink`, next
    page `/tol/arts`): straight in the browser, no window of the game describing the website, no "linked" notice; once
    linked the action goes on. The calls run on a thread (ModLib `PostJson` / `GetJson`), their answers are told on the main
    thread in a message; also told: signed out, no permission, banned, mod too old, too many calls, no answer, a failed link,
    the player's sync off (account page of ModLib).
  - The website: https://fpage.site (`FouruWebsite.API_BASE` = `https://fpage.site/api/integrate`, the same in Myriad
    Races: the first declaration of "fouru" is the one every mod gets; the variable `FOURU_API_BASE` points to a
    development server instead). The buttons are shown only while the account has an address (`IsOpen`). No donation link or support window in the game (ModLib
    2.4.8). TG-10.
- **Effects**: only the 12 attributes of the game (blade, spear, sword, fist, palm, finger, fire, frost, thunder, wind,
  earth, wood: ModLib `scripts/classify-effect-elements.py`); effects that are a unit of a skill are never offered
  (`BannedEffects`; one found when shown: taken out, its unit part removed - ModLib `BattleEffectHelper.RemoveUnitParts` -,
  reported); effects shown by a martial art may be comprehended (`BattleEffectMgr.Create` postfix; chance by the
  realm/quality of that martial art vs the player's realm; screen-wide effects never: `EffectCatalogHelper.IsForgeable`).
  The preview plays the timed parts (`DelayActiveSubobject`) and random directions (`EffectRandomDireCtrl`) of an effect
  (ModLib `EffectStage`); the parts moved by the battle's code (`EffectTraceTargetCtrl`, `EffectActivedCallCtrl`) stay where
  the prefab puts them.

## In battle

`SkillForgePatches`, `ForgeBattle`:

- **Casts**: a forged attack replaces the shot of the game (`SkillAttack.Create` prefix -> `ForgeBattle`, damage
  `MartialTool.HitDanagePow` (`ForgeBattle.HitDataOf` -> ModLib `HitHelper.NewHit`: weapon type / element of the effect, the
  martial art of the game it replaces as `skillBase`: Taoist adds its basis and mastery), own cooldown per unit: the game's is
  skipped with its shot). A projectile hits a body it touches: the body of a unit from its feet up to its head
  (`ForgeSim.BODY_HEIGHT`, `BODY_HALF_WIDTH` each side), the projectile as large as it shows (a quarter of the smaller side of
  its effect in the catalog x its size), along its whole way of a frame (a fast one does not jump over a body; the preview
  uses the same body around the point of its figure). A forged step keeps its move and plays its effect (`ForgedSkill`).
  Flaws played by `ForgeBattle`; uses give comprehension points.
- **Stance** (semi-active: cast from an active slot): heals and raises attack / defense for a while (`ForgeBattle.AddFor`:
  one DynInt add handler a value, its timed parts in `TimedParts`). Cast again while it lasts (option of page 2,
  `StanceStack`): **renewed** (default; one part an art and stage) or **stacking** (each cast one more part, no limit; dearer:
  `StanceStack*`). A bonus is a percent of the value without the timed buffs of the mod (`ForgeBattle.WithoutBuffs`), never of
  a buffed one; a might / guard field renews its own at each tick. Longer than `StanceFreeSec` it is dearer a second (TB-15). It may give a **resistance** (`ResistPercent`: chance to
  shrug off each status, knockback, pull, binding of a forged art; slowed time, gravity and gale that much weaker:
  `ForgeStatuses.Ward` / `Resists`).
- **Summon**: monsters of the game fighting for the caster (`BattleUnitMgr.CreateUnitMonst` on the caster's side, level =
  realm x `SummonLevelPerGrade`, HP / attack / defense brought to exactly a share of the caster's (raised or lowered: `ForgeBattle.AddForTo`), ended by `ForgeBattle` after their
  time; insight, Dao Essence and MP per monster by its tier - x (1 + `SummonTierCost` x log2 of its HP rank in the list),
  shown in the list -, MP `SummonMpPercent`, at most `SummonMaxAlive` alive per caster; not `MartialTool.CreateGhostUnit`:
  the effect ending a ghost throws in the game's TimerMgr and stops every timer).
- **Statuses** on the targets hit (`Helper/ForgeStatuses`: damage ticks, DynInt handlers, states of the game
  `UnitCtrlBase.AddState`; kept by target: the searches of a unit read only its own statuses).
  - knockback, pull, gravity and gale never move a boss, a unit protected from control (Stoic too: standing firm while it
    casts) or a body above `PushMaxBodySize`, and move a body larger than `PushRefBodySize` less (x `PushRefBodySize` / its
    body: `ForgeBattle.PushFactor`);
  - **blind** darkens the player's screen but a circle around them (`Helper/BlindOverlay`), turns the aim of a blinded unit's
    forged casts - the player's too - and with it the point a strike / rain / field lands on (as the flaw Wild; the game's
    own arts are not turned);
  - **seal** seals what its stage chooses (`ForgeStage.SealKind`, `ForgeSealEnum`: every art - `NotUserAllSkill` -, one slot
    - martial art, spirit art, movement, ultimate: its `NotUser*` state of the game -, one of the four at random at each hit,
    the heart arts only, the treasures - magic weapon, pills, items); a narrower seal is cheaper and may last longer
    (`SealKinds`); a forged art of a sealed slot is refused (`ForgeStatuses.Blocks`), a heart art also while its unit is
    frozen, stunned or paralyzed by a forged art or sealed by the game (`NotUserAllSkill`; the game's `LoseControl` is not
    read: the game puts it on the player for its own needs).
- **Heart arts**: a forged heart art in a Mind slot (stats of its base and prefixes) casts its stages by itself when its
  trigger happens (`Helper/ForgePassives`, aimed at the nearest enemy); a battle start heart art kept from firing by the
  opening of the battle fires as soon as the arts may be used, a heart art of the player follows the player's unit of the
  battle; a hit of a heart art (and the ticks / reactions of its statuses) never fires a heart art
  (`ForgeBattle.CurrentSource` / `CurrentBook`).
- **Refused casts**: a cast of the player that is refused (sealed, MP / HP short, Bound, Desperation, SlowStart, a book
  dearer than all the MP - an old book whose price went up: nothing paid) is told by a tip, once in 3 s for an art and a
  reason (`ForgeBattle.Tell`).
- **Load**: at most `MaxHitsPerFrame` game hits a frame (casts, status ticks: the others wait for the next frames, in their
  order, all made within about `HitCatchUpFrames` frames), the unit list read once a frame, a zone looks for the enemies in it every 0.1 s and pulls / pushes them every
  frame; the time the mod takes in a battle is measured by ModLib `ProfileHelper` (on only in tests: TB-13).

### Tooltip of a forged art

`Helper/BookTooltip`, option `BookTooltip`: while the game shows a martial art made with Dao Insight (`UIMartialInfo`: an art
learnt; `UIMartialPropInfo`: a book), a dark panel in the look of ModLib `UISidePanel` (a title with its kind, gold sections
with a rule, rows "label   value"; a child of the window, closed with it): its name and description, its effect played in
a small arena (`EffectPreview`, the stages as they are cast, again and again), then the art (realm, quality, damage of a
cast when a stage hits, MP, cooldown, the trigger and element / basis of a heart art), its stages with their numbers and
statuses, its flaws. Placed where it covers no window of the game: the graphics of the window of the art and of every
window over it (the hints of its effects, its mastery: a higher `sortingOrder`; not the full-screen, see-through or tiny
ones; the window counted by the part seen, not the see-through margin of its background) are obstacles, the places
beside each are tried at scale 1 then down to `MIN_SCALE`: beside the window of the art (a space of `NEAR`), its top level with it, when
that covers nothing, else the nearest without overlap. The description of the game's window ("Skill Info", `UIMartialInfoTool.GetDesc`, patched:
`SkillForgePatches.MartialDescPatch`) is that of the forged art (its description, stages, trigger, flaws: no icon of the
mod), not the attack of its base, that it never casts.

### Battle panel

`Helper/BattlePanel`, option `BattlePanel`: at the right edge below the arrows of the game, the player's arts from active to
passive, the game icon at the edge, name and state on its left (ready, cooldown, sealed, out of control, MP short...:
`ForgeBattle.Check`, nothing paid); the mouse over one shows a dark tip with the icons of the game - kind, realm, quality,
training, damage of a cast, its stages with their numbers and statuses, flaws, MP, cooldown, trigger - and why; its title
folds it.
The panel, the status icons drawn on their own canvas (over the heads, tip) and the blind overlay are overlay canvases,
drawn over every window of the game: they are not drawn while a window of the game is open over the battle (Eye of
Providence, a message box, a story, BattleEnd: `ForgeUIHelper.GameWindowOverBattle`; the UIs open when the battle began and
its own screens do not count), their work going on.

### Status icons

`Helper/StatusIcons`, option `StatusIcons`: each status of a forged art on a unit (`ForgeStatuses.ShownOn`) and the
resistance of a stance (`ForgeStatuses.WardOn`) is a cell drawn like the game's status icons (`UIIconEffectItem`): a round
dark icon, its text icon (`ForgeUIHelper.StatusIcon`) on a disc of its colour (`StatusIcons.ColorOf`: two statuses sharing
an icon are told apart), a green ring emptying with the time left, its stacks under it.

- **The player**: at the height of the game's row (`uiInfo.goEffectRoot`, above the HP bar), above the MP bar from its left
  end; its grid (cell size, spacing) copied from the game's row.
- **A boss**: under each boss bar (`uiInfo.goBossRoot`: an item a boss), at the height of the game's row there
  (`BossEffectRoot`, on the left), from the right end of the bar; each bar matched to its boss by the HP it writes
  (`TextBOSSHP`), its icons as large as the game's there (the game draws them smaller: `StatusIcons.Measure`; TB-14).
- **The other units**: a small row under the bar over their head (`UnitCtrlBase.posiTop`), at most 12 (the nearest to the
  player first).
- The mouse over a cell of the player or the boss names it, with its seconds left (seal: its kind; resistance: its %). Read
  every 0.15 s; the tip and the rows over the heads: a canvas of its own (under the battle panel).

## Arts Fusion

**Arts Fusion** (Hợp Pháp): opened by comprehension points + realm, then a story (drama). Two learnt forged martial arts of
a kind (a book disappears when it is learnt), trained to their highest level (quality + realm + 1), become one with both
stages, learnt at once.

- Window in 3 steps: first art, second art of the kind, fuse - laid out as page 4: the stages with the icon of their source,
  their damage x hits and reach, a condition for each later stage (previous stage hit - not after a stage that never hits -,
  target below half HP, target with a status, read on the enemies within reach of where the stage acts: `ConditionReach`; a
  status its own art makes sure of gives half the bonus: `ConditionSelf*`): it hits harder, skipped when the condition fails;
  the icon (base art) chosen among those that suit the effects of the stages (an attack: of their basis), name / description.
- A fusion: realm and quality the mean of the two (a chance of +1), power options the higher of each, flaws of both, MP of
  both + `FusionMpPercent`, cooldown the longest x `FusionCooldownMul`, Dao Essence by the fused art x `FusionEssenceFactor`
  (at least `FusionCost`), at most `MaxStages` stages, the insight of the player at most; game icons
  (`UIIconTool.CreateMartialSkillIcon`, scale 0.45), the fused cast first.

## Dao Essence, NPCs

- **Dao Essence** (most 100, StartEssence 50) paid per book (kind + complexity) / fusion, back by insight, spent some or not: the player every year, an NPC a twelfth of its year on each growth turn (ModLib `GrowTurnHelper`: every month alone; with Taoist one group of NPCs a month, a turn every S&M `GrowUpSpeed` months, so the NPCs grow slower as in Taoist).
- **NPCs** (know every effect) sometimes create, learn and equip a martial art (on their growth turns, `NpcYearlyChance` / 12 a turn). Copies made by the game (learn,
  teach) keep their book.

## Options, DocApi

- **Options of the player** (`ModConf/doc_options.json`, ModLib `ModOptionsHelper`): damage, insight, Dao Essence (and the
  drafts), manuals, summons, damage over time, the battle panel and the status icons, the balance numbers; values in `options.json` of the global cache folder of the mod
  (only the values changed; a settings window - Taoist S&M Configs - shows them as a page), applied at the load of the mod
  and every world load (needs the ModLib that has ModOptionsHelper: left out with an older one).
- **DocApi**: what other mods ask by reflection (`MOD_rLvJjS.Helper.DocApi`, plain types, `VERSION`):
  - 1: `IsReady`, `NpcForge` (an NPC creates and learns an art), `GiveCopy` (a copy given / taught), `BookName`, `IsForged`,
    `ArtsOf`, `GetEssence`, `AddEssence` (Taoist storylines);
  - 2: `StatusNames`, `SetStatusResist` / `GetStatusResist` (a lasting resistance of a unit to a status of the forged arts or
    to all of them, not saved: set again at each load; drawn after a stance's resistance: `ForgeStatuses.SetUnitResist`; the
    races of Myriad Races);
  - 3: the resistances **by source** (`SetStatusResist(source, ...)`, `RegisterStatusResistProvider(source, (unit, status) ->
    %)`, `GetStatusResist(source, ...)`: the sources do not overwrite each other, `1 - Π(1 - r)` at most `StatusResistCap`;
    the 2-argument form is the source "default") and `Inflict(caster, target, status, seconds, hitDamage)` (a status put
    outside a forged art: constitutions, special monsters);
  - 4: `IsSummoning` (true only while a forged art makes its summon, the game's `CreateUnitMonst`: Taoist then applies no
    growth / trait / shield to that monster, its numbers being the shares of its caster's);
  - 5: `BookCode` (the DOC1 code of the design of a forged art, none for a fused one: Myriad Races sends it with the
    character, the website links the art to the library).
- **With Taoist** (`ForgeFormula.TaoistLoaded`): extra hits, projectiles and faster ticks cost x `TaoistExtraHitMul` (noted on
  page 2).

## Shapes

- Projectiles: **path** (straight, wave, pincer, boomerang - two hits -, bounce), **release** (all at once, one by one,
  gather then loose), homing, piercing; **scatter** (damage given up: the extra projectiles / strikes / traps cheaper, up to 15).
- Traps: **layout** (ring, line, along the way, around the caster); **fuse** of traps and fields (later, harder).
- **Arrays** (fields: steady, growing, closing in, pulling; healing, attack up, defense up for the caster and its allies).
- **Marks** (put by a stage, burst by another); **reactions** of two statuses (frost + paralysis, burn + poison, burn +
  knockback).

## Manuals

The forms (kinds, patterns, paths, releases, arrays, homing...) are learnt from **manuals** (items 384472301..,
`manual_itemProps.json`):

- basic ones sold in the cities (button in the book shop, and the market of a city; `ManualStock` a year), any of them left
  by bosses the player kills (mostly advanced, known ones too); studied (insight and realm needed) from the item window
  (Study) or the Manuals button of Dao Insight, that opens the window of the manuals (`SkillForgeEvent.ManualsWindow.cs`,
  Dao Insight closed, opened again by Back; the look of the information windows of Taoist: ModLib `PanelKit`, a rail of
  pages): a page each group (basic, advanced, special) with where its manuals come from, a card each form, the known
  first: what it opens in Dao Insight (`FormUnlocks`: kind, patterns, paths, rhythms, layouts, fields, marks, statuses,
  numbers), the insight and realm its study needs beside the player's (`ManualNeeds`), the bosses / cities that have it
  (`ManualWhere`), whether one is in the bag; the manuals of the bag the player can study are studied when it opens;
- the same shop sells a copy of martial arts created by NPCs (`NpcArtStock` a year, `ForgeFormula.NpcArtStock`: of NPCs
  alive, not copies nor fusions, at most a realm above the player, none the player has; price `NpcArtPricePerGrade` x realm x
  quality: `NpcArtPrice`; once a year each: `NpcArtsBought`; the copy keeps the art: `DocApi.GiveCopy`);
- known to everybody: attack, spell, step, projectile, strike. NPCs know all; a save of before keeps the forms of its arts.

## Mastery books

How far the numbers of Dao Insight go (`Helper/ForgeMastery.cs`, `Mod/SkillForgeEvent.Mastery.cs`; items 384472331..360 after
those of the forms): without books each series has a low limit, each book studied raises it, **in order** (level 2 needs level
1); the last level is the limit of Dao Insight itself. It keeps the strongest designs for later in the game.

| Series | Without books, then by level | Tier of level 1 |
|--------|------------------------------|-----------------|
| `Attack`, `Defense` (stance) | 10, 20, 30, 40, 50 % | 1 |
| `Resist` (stance) | 15, 30, 45, 60 % | 1 |
| `Heal` (stance) | 10, 20, 30 % | 1 |
| `Duration` (stance) | 6, 10, 15, 20 s | 1 |
| `Stack` (stance cast again) | renewed only, may stack | 3 |
| `Cooldown` (trigger of a heart art, not at the start of a battle) | at least 10, 6, 3, 1 s | 2 |
| `Count` (projectiles, rain, traps) | 5, 7, 9, 15 | 1 |
| `Hits` (strike, aura) | 3, 5, 8 | 1 |
| `Status` (chance) | 30, 50, 75, 100 % | 1 |
| `Boosts` (power options, share of the most of each) | 34, 67, 100 % | 2 |

- Each level is a tier harder than the one before: insight / realm 60 / 2, 80 / 3, 100 / 5, 120 / 7 (`MasteryTiers`).
- The cities sell tiers 1-2 (next level of `MasteryStock` series a year); a boss leaves the next level of a series, of its
  realm or below (`MasteryBossChance`, besides the manuals).
- Studied from the item window or by the Manuals button (those of the bag, in order); last page of the window of the manuals.
- The sliders of the window stop at the limit ("(max)"); a design above it (draft, code, art library) is refused with the
  book it needs (`MasteryError` in `CannotForge`). Arts already made keep working, a fusion keeps the numbers of its two arts,
  NPCs have no limit; a save of before keeps the levels its arts need; `UnlockAllForms`: no limit.

## Special effects

Effects of their own rare manuals (`ForgeForms.SPECIAL`: never sold, ManualSpecialChance of the manuals of a boss of
ManualSpecialMinGrade or above, hardest to study: realm 5, slowed time - time and space - realm 8; a boss leaves only manuals
of its realm band: not above its realm, not more than 2 realms below it - realm 7: special ones only, 8-10: slowed time
only), each much dearer than a status (points and Dao Essence + a price a second of its duration), lasting at most its
MaxSec and paying an **upkeep** every second (% of the max MP, SP for the weapon arts; when it cannot be paid it ends / is
not made), offered only with an effect whose look suits it (`ForgeFormula.SpecialFits`: usages, elements, tags of the
catalog; a misfit is marked on page 2 and refused: `doc_special_err_misfit`).

- **Zones** (Field values): slowed time (enemies in it: moves, cooldown rates - skill, step, ultimate - and the projectiles
  they cast slower, `AddWhile` handlers once a unit a battle), binding (an enemy coming in cannot move for Value s, then not
  again for Sec s; protected by the game: slowed), gravity (pulled to the centre every frame), gale (pushed out to the edge
  every frame); weaker on a boss (BossControlFactor) and on the player (ZonePlayerFactor); a zone hits as a steady field.
- **Soul Chase** (ForgeStage.Seek, a projectile that homes): locked on the nearest / the weakest / a marked target at its
  launch, any direction, the next one by the same rule when it dies.
- **Rooting** (status of earth / wood): NotMove + NotUserStep, the arts still usable.
- **Clone** (pattern of a spell, ultimate or heart art): a double of the caster made from its own data
  (`BattleUnitMgr.CreateUnitHuman<UnitCtrlHumanNPC>`: its look and arts, the game AI), Value % of its HP / attack / defense,
  moving or bound where it appears, one a caster, gone after its time or when its upkeep cannot be paid; it **never dies**:
  made from its caster's world data, its death would be its caster's (the player's clone dying = a lost battle, found by
  TB-10), so it holds NotDie and is taken out of the battle (RemoveUnit + Destroy) at its end or when its HP is spent
  (breaks); the battle's records of the player (playerUnit / playerUnitData) are kept.

## Balance numbers

Numbers of the play for the balance, kept only on the player's computer (`balance-stats.json` of the global cache folder:
the title screen button opens the folder; a new version of the mod starts a new file):
`hit/<kind>/<cultivator|monster|boss|npc-on-player>/d<realm difference>` = % of the max HP a forged hit took (the player's
casts, an NPC's forged art on the player), `capped/<kind>` = % of a hit kept by the cap, `battle/length` (s) and
`battle/casts` (battles with forged casts of the player), `create/<kind>/<player|npc>` = quality, `create-points/<kind>` = % of
the insight used; nothing with an older ModLib (before 2.3.03).
