# Last Call: design (v2, open world in Unity)

*Working title. Written 2026-12-18 for the Ultimate AI Game Hackathon (Starfield Labs). Repo: https://github.com/tayle059/Last-Call*

**Calls marked *(Claude's call)* were made by Claude and are open to change.** Everything else was decided by the owner in conversation.

## 1. Intent and the why

**Goal: win the one grand prize** at the Ultimate AI Game Hackathon (about 230 teams, 737 builders). A second target is the side prize, Best Project Built with ElevenLabs. Simply submitting a game doesn't count as success.

The brief: "build your ultimate AI game, inspired by GTA VI." Judges score four things:

| Score | What judges look for | How Last Call aims at it |
|---|---|---|
| Gameplay | "One more run at 2 a.m." | A small, packed open world where every street has people, places and trouble worth coming back to |
| Use of AI | In the pipeline **and** in the game | People who remember, gossip and talk back by voice; a narrator; a city press that reports what you did. Game rules stay in the game's own systems. |
| Technical execution | Smooth, stable, no game-breaking bugs | Performance budgets, automated playthroughs, a protected polish period |
| Architecture and code | Judges read the repo | Game rules kept apart from Unity code, tests, CI, a clear README |

**Owner's decisions:**
- It must be an **open world**, but **deep rather than huge**: a small map with a lot in it.
- Depth comes from **all three**: deep people, deep places and deep systems.
- **Unity** is the engine.
- **The budget is $150 or more**, so quality isn't skimped on.
- **Schedule and time are the owner's to manage.** Scope must not be cut on the builder's estimate of how long things take.

**Why this can win:** most entries will be modern, sunny, neon crime cities, or thin demos. A rain-soaked 1929 neighbourhood whose residents remember what you did, gossip about it and talk back by voice is something judges won't see elsewhere. It hits all four scores and the ElevenLabs prize.

## 2. The game

**Pitch:** 1929, a fictional American port city, Prohibition. You start as a bootlegger's driver in one waterfront neighbourhood and fight your way up to running it. Every resident has a life, a memory and a voice. Witnesses can put you away, so you must find them, then charm, pay or scare them into silence. A rival gang wants your corners, a federal Prohibition agent wants your head, and by morning everything you did is on the front page.

### 2.1 Setting and look
- **Place:** one dense neighbourhood of a fictional city (no real city, no real gangsters). It's about 8–10 blocks, running from the docks through tenement streets and a market to the edge of downtown. It's built in layers: streets, alleys, rooftops, interiors and bootlegger tunnels underneath.
- **Era:** 1929. Heavy period cars, streetcars, newsboys, radio, jazz, tommy guns.
- **Look:** nearly black-and-white, plus one warm accent colour (neon signs, headlights, muzzle flash, important objects). Rain, wet reflective streets, fog, pools of streetlamp light, film grain, vignette.
- **Time of day:** play happens from **dusk to dawn**. Each night ends at dawn with the morning paper; days are skipped. Noir lives at night, and lighting only has to look right for one time of day. *(Claude's call)*

### 2.2 Playing the game
- **On foot and in cars.** Walk, run, climb onto low roofs and fire escapes, enter interiors without loading screens where they're small, take or steal cars, drive, and fight.
- **Camera:** third-person over-the-shoulder on foot; a chase camera when driving.
- **Combat:** fists and melee, pistol, shotgun, tommy gun; shooting from cars. Third-person aiming with aim assist. Cover is soft: you take it by crouching behind objects, with no snap-to-cover system. *(Claude's call)*
- **Controls:** keyboard and mouse, and gamepad. A microphone is used to talk to people (2.3). Typing is always offered as an alternative.
- **Driving feel:** heavy, slidey old cars that stay responsive. Arcade handling, not a simulation.

### 2.3 Deep people
- **The cast:** about 30–40 **named residents**, each with a role (bartender, beat cop, newsboy, widow upstairs, dock foreman, priest, pawnbroker, rival lieutenant, and so on), a home, a workplace, a **nightly schedule**, a personality, relationships, at least one secret, and their own voice. Unnamed **crowd pedestrians** fill the streets with simpler behaviour.
- **Memory:** each named resident keeps a **structured memory** of facts: things they witnessed, heard as gossip, or were told by the player. Each fact records who, what, when, where and how sure they are.
- **Gossip:** when residents meet on their schedules, facts spread between them, getting weaker or distorted as they go. This happens inside the game's own rules, so it's predictable and testable.
- **Relationships:** each resident has trust, fear and debt toward the player, plus loyalty to a faction (you, the rivals, the law, nobody).
- **Conversations:** walk up to any named resident and talk **by voice** (or by typing). They answer in their own voice, in character and in the period, using what they know: their memory, the relationship and the current state of the neighbourhood. You can ask, persuade, lie, threaten, bribe, flirt, recruit or make a deal.
- **The game decides what happens, not the AI.** A conversation can only end in **structured outcomes** that the game checks and enforces. Examples: "agrees to stay quiet, price $40," "tells you where the rival stash is," "refuses, trust −10," "calls the cops." A bribe fails if you don't have the money. A resident can't reveal a fact they don't know. The AI chooses among allowed outcomes and writes the words.
- **Residents notice what you do.** They comment when you walk by and hold grudges. A resident you hurt may testify, and one you helped may hide you.

### 2.4 Deep places
- **Layers:** streets, alleys, rooftop routes (on-foot escape lines), and interiors.
- **Interiors, around 10–14:** speakeasies hidden behind other shops (a barber shop, a funeral parlour), the boss's club, a rival club, the police precinct front room, a garage (respray and car upgrades), your safehouse apartment, a church, a dock warehouse, a diner, a pawn shop, the newspaper office.
- **Bootlegger tunnels** connect some cellars. They're for smuggling and for escaping on foot.
- **Secrets:** hidden stashes, letters and ledgers that expose a resident's secret. These give you leverage in conversations, such as blackmail or proof.
- **Places change with the systems.** A speakeasy you supply gets livelier; one the feds raid is boarded up; a business you protect puts your mark on the window.

### 2.5 Deep systems
- **Witnesses and heat (the signature system):** when you commit a crime, anyone who sees it records a structured **observation**: what they saw of you and your car (clothes, car type and colour, damage, a partial plate), with accuracy reduced by distance, darkness, rain and the kind of witness. Observations become **police bulletins**. Police hunt whoever *matches* the bulletins, so changing coats, cars or paint cools the heat.
  - **The deep-people link:** a named witness *remembers*. Whether they tell the police can be changed by finding them and talking, paying, threatening or charming them. Unnamed witnesses report on their own after a delay.
- **Killing (owner's decision):** the player can kill named residents, and it has heavy consequences:
  - **The dead stay dead.** They disappear from schedules, gossip, missions and territory.
  - **It's never the easy way out.** A killing creates new witnesses, triggers a homicide investigation (the highest heat tier, led by the federal agent), and spreads gossip that makes the dead person's friends and family fear or hate you.
  - **Story-critical residents can't die during their own missions.** Outside those missions, losing them sends the story down another route. Every story mission must have a fallback if its giver is dead.
  - **Night 1 handles a dead bartender:** the raid starts sooner and the heat is higher.
  - **Who can't die:** there are no children in the cast; newsboys are teenagers and can't be harmed.
- **Police:** patrols and pursuit levels. Some named cops can be bribed, and they remember the bribe. An incorruptible federal agent is the main antagonist on the law's side.
- **Territory:** the neighbourhood is split into about 6 **turf zones**, each held by you, the rivals or nobody. Businesses in a zone pay protection to whoever holds it. Zones are won through missions, by persuading key residents, and by force, and lost when the rivals strike back.
- **Bootleg economy:** buy supply at the docks, a still or a rum boat; deliver it to speakeasies; prices move with supply, demand and police pressure. Cargo is heavy and breakable, so driving well earns money. This is the original "runs" loop, now one activity among many.
- **Businesses:** take over and protect fronts. They earn money, give you places to hide and unlock services.
- **The rival gang acts on its own:** between nights it raids your speakeasies, ambushes your deliveries, leans on your residents and tries to take turf. Its leaders are named residents with memories, so they can be negotiated with, turned or removed.
- **Overnight world update:** at dawn the game spreads gossip, makes the rivals' and the police's moves, settles territory and the economy, and writes the morning paper.

### 2.6 Structure and progression
- **Main story:** about 10–12 nights of story missions, from driver to boss of the neighbourhood. Missions are given by named residents. The ending is shaped by territory, relationships and what the witnesses said. There are **several endings**: running the neighbourhood, prison, dead, or leaving town. *(Claude's call on the count)* Claude drafts the story outline, missions, cast bios, schedules and secrets, and the owner approves them before they're built. *(Claude's call)*
- **Free roam between story missions:** bootleg runs, favours for residents, protection collections, finding secrets, taking and defending turf, and street races in old cars.
- **Failure:** arrest means a night in a cell and lost cargo and money; you can make bail or call in a favour. Being badly hurt means waking up at the doctor's poorer. Heat and memories carry over. There's no "game over" outside the story's endings.
- **Saving:** autosave at dawn plus manual saves at the safehouse.

### 2.7 The opening and the judges' path
Judges often play only 5–15 minutes, so **the first night is a showcase of all three kinds of depth**, playable in about 10 minutes. Night 1 is scripted but uses the real systems:
1. The boss phones you. You make a delivery run through the rain (driving).
2. A named witness, the bartender, sees you clip a cop car, and a bulletin goes out (witnesses and heat).
3. You go into the speakeasy on foot and talk the bartender into silence by voice, or fail and run (deep people).
4. Raid! You escape through the bootlegger tunnel (deep places).
5. Dawn. The morning paper and the overnight update show the rival gang's first move (deep systems).
6. The neighbourhood opens up.
- **Chapter select** on the title screen lets anyone start at any story night with a matching save state. It's labelled plainly, not as a cheat. *(Claude's call)*

### 2.8 AI inside the game
- **Resident conversations (2.3):** live voice in, live voice out. The game sends the conversation AI a compact **context pack**: who the resident is, their memory facts, the relationship, the allowed outcomes and the rules. It gets back the spoken line plus a structured outcome, which the game checks.
- **Barks:** short, live, context-aware lines residents say as you pass ("Heard the coppers were asking about a green sedan…").
- **Narrator:** a gravelly voiceover that comments on standout moments. It speaks at most once every ~10–20 seconds. A line that can't play within about 2.5 seconds of its moment is dropped.
- **Police radio:** bulletins voiced as crackly radio, written from the structured observations.
- **Morning paper:** a headline and story written from the night's event log, a period photo chosen from a pre-made bank, and a newsboy voicing the headline.
- **Fallback (required):** every kind of line also has a pre-written, pre-voiced bank made offline in the same voices. If live AI is slow, down, out of budget, or the player is offline, residents switch to **pre-written dialogue choices**, with the same outcomes, voiced from the bank. **The game must stay fully playable, and sound good, with live AI off.**
- **Who gets live AI during judging:** the itch.io page is public, so other builders can play too. To stop anyone draining the day's budget before the judges arrive:
  - each player gets their own daily allowance of live AI (around 15 minutes of live conversation), after which they get the pre-written fallback;
  - the overall daily cap is raised for the judging period;
  - an optional **judge key**, given in the submission notes and README, skips the per-player allowance.

  The game never *requires* the key. *(Claude's call)*
- **Safety and tone:** residents stay in period and in character, can't be talked into breaking the game's rules, and have content limits suited to a public showcase (period crime drama; no slurs; no sexual content).
- **The ElevenLabs side prize:** live ElevenLabs speech (and its speech-to-text, where used) must actually be heard in normal play. The README and the video must show the live path.

### 2.9 Audio
- Period jazz that changes intensity with action and heat; music playing inside speakeasies; a radio in cars.
- Sound effects: engines, tyres on wet stone, rain, sirens and police bells, gunfire, crowds, breaking glass.
- One distinct voice per named resident, plus the narrator, police radio and newsboy.

## 3. Goals, non-goals, anti-goals

**Goals**
- A neighbourhood that feels **alive and responsive** within the first 10 minutes.
- All three kinds of depth working *together*. The witness loop runs through people, places and systems.
- AI that does a job only AI can do, backed by fallbacks so it never breaks.
- Stable performance on target hardware (section 6) with no game-breaking bugs.
- A repo a judge would admire, and a strong submission package.

**Non-goals**
- A big map, multiplayer, mobile, playable daytime, realistic driving or gunfight simulation.

**Anti-goals (a failure even if it "works")**
- Anything taken from GTA, Mafia, L.A. Noire or other games: names, characters, maps, art, music, UI look. That's an instant disqualification. No real gangsters either.
- A judge who can't play: broken link, crash, paywall, giant download with no alternative, or a game that needs a microphone.
- AI residents who break character, contradict the game's state, lag or repeat themselves. That's worse than no AI.
- Missing the deadline or rushing the submission package.

## 4. Constraints
- **Deadline:** Sun 31 Jan 2027, 22:59 UTC (5:59 pm New York). Time management is the owner's.
- **Team:** one person (2–4 focused hours a day, plus up to ~6 hours a day of coding agents working with guidance).
- **Judges play for free.** Live AI runs through our own server with a hard spending cap and per-player limits, with fallbacks.
- **Budget:** $150 or more (section 7).
- **Asset rights:** only assets made, generated or licensed by us. Unity Asset Store assets are allowed if their licence permits and they're declared. Keep an **asset ledger** recording tool or source, plan, date and licence for every asset.
- **Required submission:** title (80 chars), summary (280 chars), cover image, technologies, PDF deck (≤50 MB), YouTube video (≤5 min), a playable free demo link, a public GitHub repo whose README covers how to run the game and how AI was used.
- **Rules checked (event page plus the general Starfield Labs rules; the event page wins where they differ):**
  - The demo must be "a link to a playable build, free for judges." A download page is allowed, but a browser build removes risk.
  - The game must be new and built for this hackathon. Engines, libraries, models and our own earlier tools are fine if declared.
  - Assets must be ones we made, generated or have the rights to, so licensed Asset Store packs are allowed if declared.
  - No sponsor technology is required.
  - Disqualified: work we didn't create passed off as ours, or a game the judges can't play.
- **Tools change mid-event:** download generated assets at once; avoid services that might close before judging.

## 5. Approaches considered

| | Approach | Trade-offs |
|---|---|---|
| **A (picked)** | **Unity 6 (URP)**, desktop builds plus a web build, AI behind a small server | Gives judges a browser link *and* full-quality downloads. Code is in C#, where coding agents are strong, and Unity's agent connection works today. A mature toolset for on-foot characters, navigation and cameras. Downside: the web build has tighter performance limits that must be planned for. |
| B | Unreal Engine 5 | The best visuals out of the box. But there's no official web export, so judges face multi-gigabyte downloads and Mac judges may be shut out. The agent connection is experimental, and it's slower to build in solo. |
| C | three.js in the browser | Zero install and fast to share. But an on-foot open world with characters, animation and navigation means building much of an engine ourselves. |

**Why A:** the owner chose Unity after Claude recommended it over Unreal, because of judge access and how well coding agents work with it.

## 6. How it's built (decided)
- **Engine:** Unity **6000.7.1f1** (long-term support), Universal Render Pipeline. *(Changed while planning: the installed 6000.5.1f1 cannot run the connection agents use to drive the Editor. In 6000.7, the browser's modern graphics mode, WebGPU, is no longer labelled experimental.)* Packages: Input System, Cinemachine, AI Navigation (NavMesh), URP post-processing (Volumes), Unity Test Framework. *(Claude's call)*
- **Builds:** **Windows and macOS desktop** (full quality) plus a **web build** (WebGPU where supported, otherwise WebGL 2) with a lower quality preset. All are hosted on one itch.io page, and that page is the demo link for judges. **The web build is the main way Mac judges play.** The macOS download is best-effort and unsigned, with opening instructions, unless the owner later buys an Apple Developer account (~$99/yr) and has a Mac to test on. *(Claude's call)* **The web build must be proven early.** If it can't run the open world acceptably, it becomes a cut-down "Night 1" web demo, and the desktop builds remain the full game. *(Claude's call)*
- **Target performance:** desktop at 60 fps on a mid-range gaming laptop (an RTX 3060 class GPU) at 1080p; web at 30 fps or more on a recent laptop. *(Claude's call)*
- **Code structure, for the architecture score:** separate assemblies (`.asmdef`):
  - `LastCall.Core`: **plain C#, no UnityEngine.** Contains witnesses and observations, heat, memory and gossip, relationships, territory, the economy, the overnight update, and the outcome rules for conversations. Fully unit-testable.
  - `LastCall.World`: districts, interiors, streaming, time of night, residents' schedules.
  - `LastCall.Characters`: player and resident controllers, animation, navigation, combat.
  - `LastCall.Vehicles`: arcade car physics, traffic, police pursuit driving.
  - `LastCall.AI`: context packs, the server client, voice in and out, barks, the narrator, the paper, the fallback banks, outcome validation.
  - **Voice input differs by build:** Unity's own microphone feature doesn't work in browsers, so the web build records through a small JavaScript plugin. The first plan proves this on itch.io.
  - `LastCall.Audio`, `LastCall.UI`, `LastCall.Content` (ScriptableObjects for cast, places, jobs, items and line banks).
  - The dependency direction is one-way: everything may use Core, and Core uses nothing.
- **AI server:** a small Cloudflare Worker, or similar, holds all API keys. It applies per-player rate limits, a **hard daily spending cap**, caching and timeouts. Any failure sends the client to the fallback. No keys ship in the game.
- **AI models *(Claude's call, can change)*:** a strong model for resident conversations (e.g. Claude Sonnet 5.5), a fast cheap one for barks, narration, bulletins and the paper (e.g. Claude Haiku 5.5). ElevenLabs for speech and speech-to-text. Whether conversations use ElevenLabs' conversational-agent product or our own speech-to-text → model → speech chain is left to the builder. Either way: reply audio starts within ~1.5 s, game facts come from the context pack, and every outcome is checked by `Core`.
- **Testing and CI:** EditMode unit tests for all of `Core`; PlayMode tests for controllers and the vehicle; **automated playthrough bots** that run Night 1 and a free-roam soak in batch mode; GitHub Actions runs the `Core` tests on every push. Unity tests and the Windows, macOS and web builds run from one local command. *(Changed while planning: building Unity in the cloud needs licence secrets and support for a brand-new Editor version. Revisit in the polish plan.)*
- **Lip movement:** residents' mouths move with speech, roughly (jaw and simple mouth shapes driven by the audio or ElevenLabs timing data). Exact method left to the builder.

### AI used to build it (for the README and the "Use of AI" score)
- **Claude Code:** most code, tests, bots, editor tools and the content pipeline, under the owner's direction.
- **Image models (e.g. FLUX.2):** textures, posters, signs, newspaper photos, concept art, cover and deck art.
- **Image-to-3D (Meshy, Tripo, TRELLIS.2):** period cars, props, building pieces, character base meshes.
- **Mixamo / UniRig:** rigging and animation.
- **ElevenLabs:** every voice (residents, narrator, radio, newsboy), pre-voiced banks, sound effects, music.
- **Language models (offline):** drafting resident bios, schedules, secrets and the fallback line banks, all reviewed by the owner.
- **Trailer:** real gameplay captured with OBS, optionally a few AI-made shots.
- Each one is logged in the asset ledger and the README with what it did.

## 7. Budget (owner: $150 or more)
*Rough figures. Check current prices before buying.*
- **ElevenLabs Pro** (~$99/month) for January, possibly also December and February. It covers dozens of voices, large pre-voiced banks, music and sound effects. Apply for the free Creator code too.
- **One paid month of an image-to-3D tool** (~$20–60), on a plan that allows commercial use.
- **Language model API:** development usage plus a judging-time cap of about $5–10 a day. The cap is set in the server and the game falls back when it's reached.
- **Optional:** Unity Asset Store packs for animations or character bases where AI output isn't good enough (declared in the README).
- **The server stays live until winners are announced.** The daily cap bounds the worst case.

## 7b. How the owner works with the agents
The owner is **mostly directing**: new to hands-on Unity, art and writing, steering while AI does the hands-on work. So the parts agents are weakest at need tools and review points built in from the start:
- **Feel tuning:** an in-game tuning panel, off in release builds, with sliders for car grip, weight, steering, camera distance, walk and run speed and aim assist. The owner plays, moves sliders and saves presets; agents never hand-tune feel by guesswork.
- **Level layout:** the neighbourhood is described as data (a block plan of streets, lots, building types and interiors) and an editor tool builds the scene from it. The owner reviews top-down map renders and walkthrough captures, not raw scenes.
- **Lighting and look:** a small set of named look presets (rain-heavy, foggy, clear night) and a review scene. Agents produce side-by-side screenshots, and the owner picks.
- **Content and story:** agents draft; the owner approves cast, missions and line banks from readable documents before anything is built.
- **Review loop:** every working session ends with a playable build and a short capture (screenshots or a clip) the owner can judge in a few minutes. Automated playthrough bots record videos of failures.
- **Approval points:** the owner signs off on (1) movement and driving feel, (2) the noir look, (3) the neighbourhood layout, (4) the cast and story, (5) Night 1 end to end, (6) the trailer and deck.

## 8. Build order
The game is built so there's **always a playable, submittable build**. Each step adds to a working game rather than leaving half-finished pieces. The owner sets the dates.
1. **Foundations:** the project, assemblies, CI, an itch.io test page, the web build proven on a grey-box street.
2. **Feel:** the on-foot controller and camera, the driving and its camera, entering and leaving cars, the first noir look pass. Gate: moving around is fun on its own.
3. **The witness loop end to end** in a grey-box block: a crime, an observation, a bulletin, police, a named witness, a conversation, an outcome.
4. **The AI layer:** server, context packs, live voice conversations, fallback, barks, narrator.
5. **The neighbourhood:** the real layout, interiors, tunnels, rooftops, traffic and crowds.
6. **The cast:** all named residents with schedules, memories, gossip, voices and secrets.
7. **Systems:** territory, economy, businesses, rival gang, federal agent, the overnight update, the morning paper.
8. **Story:** Night 1 showcase, the main missions, endings, chapter select.
9. **Polish and package:** performance, bugs, onboarding, trailer, deck, cover, README, asset ledger.

## 9. Left to the builder
- Arcade vehicle model details, character controller details, and how interiors stream in.
- Exact model names and prompt design, within the latency, cost and outcome-checking rules.
- Conversational-agent product vs own speech pipeline (see 6).
- Names: city, neighbourhood, residents, final title (must not echo existing games).
- Art pipeline mix (AI-generated, modular kit, Asset Store), within the rights rules.
- Balance numbers: prices, heat rates, gossip spread, turf income.

## 10. Risks
| Risk | Response |
|---|---|
| The web build can't run the open world | Prove it in step 1; fall back to a cut-down web demo plus desktop builds |
| AI residents break character or contradict the game | Context packs, outcomes checked by Core, tone limits, automated conversation tests |
| Voice lag kills immersion | ~1.5 s target, streaming audio, a "thinking" gesture, the 2.5 s drop rule for the narrator |
| API cost or outage during judging | Hard cap, caching, pre-written fallback dialogue, offline-playable |
| Many characters look samey or rough | Noir lighting, distinct silhouettes and costumes per role, Asset Store backup |
| Copyright / likeness | Original names and art, asset ledger, no real gangsters |
| The submission package gets rushed | Capture clips throughout; package work is the last build step and not optional |
