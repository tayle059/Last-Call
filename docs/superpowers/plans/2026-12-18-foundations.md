# Foundations Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A rainy grey-box neighbourhood at the game's real size, running in a browser on itch.io, with measured frame times and a working microphone test, on top of a tested project structure.

**Architecture:** One repo holds the Unity project (`game/`) and a plain .NET project (`core/`) that compiles the same rule files, so game rules are tested in seconds without Unity. Streets come from a text map that an editor tool turns into a scene. A stress scene loads the street with the number of characters, cars and lights the final game needs, so the browser decision rests on measurements.

**Tech Stack:** Unity 6000.7.1f1 (URP), C# 9, .NET 9 SDK with NUnit, Node 22, butler (itch.io's uploader), GitHub Actions.

**Spec:** [2026-12-18-last-call-design.md](../specs/2026-12-18-last-call-design.md) · **Roadmap:** [2026-12-18-roadmap.md](2026-12-18-roadmap.md)

## Global Constraints

- Unity **6000.7.1f1**, Universal Render Pipeline, modules `webgl` and `mac-mono`.
- `LastCall.Core` is **plain C#, no UnityEngine**. Everything may use Core; Core uses nothing.
- Web graphics: WebGPU first, WebGL 2 as fallback. Never remove WebGL 2.
- Target performance: desktop 60 fps at 1080p on an RTX 3060 class laptop; web 30 fps or more on a recent laptop.
- itch.io browser limits: 500 MB extracted, 200 MB per file, 1,000 files, 240-character paths.
- The game must never need a microphone. Typing is always offered.
- No secrets in the repo or in any build.
- Nothing from GTA, Mafia, L.A. Noire or any other game. Every third-party or generated asset gets a row in `docs/asset-ledger.md`.
- One `MonoBehaviour` per file, named after its class.
- Don't hand-edit `.unity`, `.prefab`, `.asset` or `Packages/manifest.json`. Drive the Editor with the `unity-cli` skill; add packages with `unity-package-management`.
- Close the project's Editor before `unity test` or `unity build`. Both start their own.
- Commit at the end of each task. End commit messages with the attribution line the session specifies.

## Review Focus

1. **Microphone refused, missing, or blocked by itch.io's frame:** the player sees why within 10 seconds and typing still works (Task 7).
2. **Browser without WebGPU:** the game loads with WebGL 2 instead of a blank page (Task 6).
3. **Map file saved with Windows line endings, a trailing newline, or uneven rows:** the first two load normally; uneven rows give an error naming the line (Task 3).
4. **Player switches tabs mid-game:** no giant time jump on return, and the recording stops (Tasks 5 and 7).
5. **High-resolution screen or resized window:** the picture fills the frame without rendering at a needlessly huge size (Task 6).

## Before Task 1

Work in the owner's clone of `https://github.com/tayle059/Last-Call` (empty when this was written), in a folder that isn't synced by OneDrive. It must already hold `docs/superpowers/`. Push only once the owner has agreed to it; CI runs from the first push.

## File Structure

```
core/LastCall.Core/LastCall.Core.csproj              compiles game/Assets/LastCall/Core/**/*.cs
core/LastCall.Core.Tests/                            NUnit tests
game/                                                Unity project
game/Assets/LastCall/Core/                           SeededRandom, BlockPlan and its types
game/Assets/LastCall/World/                          RainFollower, StressScene, NoirPalette
game/Assets/LastCall/World/Editor/                   StreetBuilder, MapRenderer
game/Assets/LastCall/Diagnostics/                    FrameStats, PerfProbe
game/Assets/LastCall/AI/Mic/                         microphone capture, one file per platform
game/Assets/LastCall/Build/Editor/                   Builder
game/Assets/LastCall/Tests/EditMode/                 Unity EditMode tests
game/Assets/LastCall/Content/Maps/test-street.txt    the grey-box map
tools/build.ps1, tools/serve.mjs, tools/check-web-build.mjs
docs/asset-ledger.md, docs/decisions/0001-web-build.md
```

---

### Task 1: Repo and tested rules project

**Files:**
- Create: `.gitignore` (GitHub's Unity template scoped to `game/`, plus `bin/`, `obj/`, `Builds/`, `reports/`, `node_modules/`), `.gitattributes`, `README.md`, `docs/asset-ledger.md`
- Create: `core/LastCall.Core/LastCall.Core.csproj`, `core/LastCall.Core.Tests/LastCall.Core.Tests.csproj`, `core/LastCall.sln`
- Create: `game/Assets/LastCall/Core/SeededRandom.cs`
- Create: `.github/workflows/core-tests.yml`
- Test: `core/LastCall.Core.Tests/SeededRandomTests.cs`

**Interfaces:**
- Produces: `LastCall.Core.SeededRandom` with `SeededRandom(ulong seed)`, `ulong NextUInt64()`, `float NextFloat()` (0 ≤ x < 1), `int Range(int minInclusive, int maxExclusive)`, `SeededRandom Fork(string label)`

- [ ] **Step 1: Create the two projects.** `LastCall.Core` targets `netstandard2.1` with `LangVersion` 9.0, warnings as errors, and includes `../../game/Assets/LastCall/Core/**/*.cs`. Tests target `net9.0` with NUnit. `.gitattributes` sends `*.png *.jpg *.psd *.fbx *.glb *.wav *.mp3 *.ogg *.ttf *.otf *.exr *.hdr` to Git LFS.

- [ ] **Step 2: Write the failing tests**

```csharp
[Test] public void MatchesSplitMix64ReferenceVector() {
    var r = new SeededRandom(1234567UL);
    Assert.That(r.NextUInt64(), Is.EqualTo(6457827717110365317UL));
    Assert.That(r.NextUInt64(), Is.EqualTo(3203168211198807973UL));
    Assert.That(r.NextUInt64(), Is.EqualTo(9817491932198370423UL));
}
[Test] public void FloatsStayInRange() {
    var r = new SeededRandom(1);
    for (int i = 0; i < 100_000; i++) Assert.That(r.NextFloat(), Is.InRange(0f, 0.99999994f));
}
[Test] public void RangeCoversBothEndsAndNeverReachesMax() {
    var r = new SeededRandom(2); var seen = new HashSet<int>();
    for (int i = 0; i < 10_000; i++) seen.Add(r.Range(3, 6));
    Assert.That(seen, Is.EquivalentTo(new[] { 3, 4, 5 }));
}
[Test] public void RangeRejectsEmptyInterval() =>
    Assert.Throws<ArgumentOutOfRangeException>(() => new SeededRandom(3).Range(5, 5));
[Test] public void ForkIsRepeatableIndependentAndLeavesParentAlone() {
    var a = new SeededRandom(9); var b = new SeededRandom(9);
    ulong heights = a.Fork("heights").NextUInt64();
    Assert.That(b.Fork("heights").NextUInt64(), Is.EqualTo(heights));
    Assert.That(a.Fork("lamps").NextUInt64(), Is.Not.EqualTo(heights));
    Assert.That(a.NextUInt64(), Is.EqualTo(new SeededRandom(9).NextUInt64()));
}
```

- [ ] **Step 3: Run `dotnet test core/LastCall.sln`.** Expected: build error, `SeededRandom` not found.

- [ ] **Step 4: Implement `SeededRandom`** with SplitMix64. `NextFloat` uses the top 24 bits. `Fork` mixes the current state with a 64-bit FNV-1a hash of the label's UTF-8 bytes; never `string.GetHashCode`, which differs between runs.

- [ ] **Step 5: Run `dotnet test core/LastCall.sln`.** Expected: 5 passed.

- [ ] **Step 6: Add CI and docs.** The workflow runs that command on `ubuntu-latest` with .NET 9 for every push and pull request. The README has: what the game is, how to run the tests, and a "How AI was used" table (tool, what it did) starting with Claude Code. The ledger has the columns: asset, tool or source, plan, date, licence, where used.

- [ ] **Step 7: Commit** `Add tested rules project and CI`.

---

### Task 2: Unity project and module boundaries

**Files:**
- Create: `game/` from template `com.unity.template.urp-blank`
- Create: `LastCall.Core.asmdef` (`noEngineReferences: true`, no references), `LastCall.World.asmdef`, `LastCall.World.Editor.asmdef`, `LastCall.Diagnostics.asmdef`, `LastCall.AI.asmdef`, `LastCall.Build.Editor.asmdef`, `LastCall.Tests.EditMode.asmdef`, each in its folder from File Structure
- Test: `game/Assets/LastCall/Tests/EditMode/ModuleBoundaryTests.cs`

**Interfaces:**
- Consumes: `SeededRandom` (Task 1)
- Produces: the assembly names above; `unity test game --mode EditMode` as the Unity test command

- [ ] **Step 1: OWNER sign-in and licence.** Ask for one yes covering: signing in to Unity, the free Personal licence and its [terms](https://unity.com/legal/editor-terms-of-service/software), and downloading Unity 6000.7.1f1 with its web and Mac modules (state the size the CLI reports). The machine had 52 GB free at planning time; if under 40 GB, stop and ask before going on. Then run `unity auth login` and `unity license activate --personal --accept-eula`. The owner completes the browser page.

- [ ] **Step 2: Create the project.** Task 1 already made `game/Assets`, so create it as `game-new` beside it, then move `game-new`'s contents into `game/`, keeping `Assets/LastCall`.

```powershell
unity projects create game-new --path . --editor-version 6000.7.1f1 --template com.unity.template.urp-blank --install-editor --module webgl --module mac-mono --accept-eula --no-cloud --format json
```

Expected: `success: true` and `game/ProjectSettings/ProjectVersion.txt` says `6000.7.1f1` after the move. Remove the stale `game-new` entry from the Unity project list.

- [ ] **Step 3: Install the Pipeline package, open the Editor and wait.** `unity pipeline install --project-path game`, `unity open game`, `unity status --until-ready --project-path game`. Then add `com.unity.cinemachine` and `com.unity.ai.navigation`. Input System and Test Framework: add only if the template lacks them.

- [ ] **Step 4: Write the boundary tests**

```csharp
[Test] public void CoreDependsOnNothingOfOurs_OrUnitys() {
    var bad = typeof(SeededRandom).Assembly.GetReferencedAssemblies().Select(a => a.Name)
        .Where(n => n.StartsWith("UnityEngine") || n.StartsWith("UnityEditor") || n.StartsWith("LastCall"));
    Assert.That(bad, Is.Empty);
}
[Test] public void RuntimeCodeNeverReferencesEditorCode() {
    var bad = CompilationPipeline.GetAssemblies(AssembliesType.Player)
        .Where(a => a.name.StartsWith("LastCall"))
        .SelectMany(a => a.assemblyReferences.Select(r => (a.name, r.name)))
        .Where(p => p.Item2.EndsWith(".Editor"));
    Assert.That(bad, Is.Empty);
}
[Test] public void SeededRandomMatchesDotnetInsideUnity() =>
    Assert.That(new SeededRandom(1234567UL).NextUInt64(), Is.EqualTo(6457827717110365317UL));
```

- [ ] **Step 5: Prove the first test can fail.** Temporarily set `noEngineReferences` to false and add `UnityEngine.Debug.Log` to Core. Run the tests. Expected: `CoreDependsOnNothingOfOurs_OrUnitys` fails. Revert both.

- [ ] **Step 6: Close the Editor and run** `unity test game --mode EditMode --output reports/editmode.xml`. Expected: exit 0, 3 passed.

- [ ] **Step 7: Check `git status`** shows no `Library/`, `Temp/` or `Logs/`, then **commit** `Add Unity project with enforced module boundaries`.

---

### Task 3: The neighbourhood as a text map

**Files:**
- Create: `game/Assets/LastCall/Core/Map/CellKind.cs`, `GridPoint.cs`, `BuildingLot.cs`, `BlockPlan.cs`, `BlockPlanException.cs`
- Create: `game/Assets/LastCall/Content/Maps/test-street.txt`
- Test: `core/LastCall.Core.Tests/BlockPlanTests.cs`

**Interfaces:**
- Produces, in `LastCall.Core.Map`:
  - `enum CellKind { Road, Sidewalk, Alley, Building, Water }`
  - `readonly struct GridPoint { int X; int Y; }` (X runs east, Y runs south, 0,0 is the top-left character)
  - `sealed class BuildingLot { int Id; IReadOnlyList<GridPoint> Cells; }`
  - `sealed class BlockPlan { const float CellSize = 4f; int Width; int Height; GridPoint Start; IReadOnlyList<GridPoint> Lamps; IReadOnlyList<BuildingLot> Lots; CellKind At(int x, int y); static BlockPlan Parse(string text); }`
  - `sealed class BlockPlanException : Exception { int Line; int Column; }` (both 1-based; 0 when the error isn't at one spot)

**Map characters:** `=` road, `.` sidewalk, `L` sidewalk with a streetlamp, `S` sidewalk with the player start, `a` alley, `#` building, `w` water. One cell is 4 × 4 metres. Building cells that touch edge to edge form one lot.

- [ ] **Step 1: Write the failing tests**

```csharp
const string Good = "####\n.LS.\n====\n....\n##a#\nwwww";

[Test] public void ReadsAValidMap() {
    var p = BlockPlan.Parse(Good);
    Assert.That((p.Width, p.Height), Is.EqualTo((4, 6)));
    Assert.That((p.Start.X, p.Start.Y), Is.EqualTo((2, 1)));
    Assert.That(p.Lamps.Select(l => (l.X, l.Y)), Is.EqualTo(new[] { (1, 1) }));
    Assert.That(p.At(1, 1), Is.EqualTo(CellKind.Sidewalk));
    Assert.That(p.At(2, 4), Is.EqualTo(CellKind.Alley));
    Assert.That(p.Lots.Select(l => l.Cells.Count), Is.EqualTo(new[] { 4, 2, 1 }));
}
[Test] public void AcceptsWindowsLineEndingsAndTrailingNewline() =>
    Assert.That(BlockPlan.Parse(Good.Replace("\n", "\r\n") + "\r\n").Height, Is.EqualTo(6));

[TestCase("####\n.S.\n====", 2, 0, "row 2 is 3 wide, expected 4")]
[TestCase("..S.\n=x==", 2, 2, "unknown map character 'x'")]
[TestCase("....\n====", 0, 0, "no player start (S)")]
[TestCase(".SS.\n====", 1, 3, "second player start")]
[TestCase("....\n====\n..S.\n====", 0, 0, "road is split into 2 parts")]
[TestCase("..S.\n====\n####", 3, 1, "building can't be reached on foot")]
[TestCase("", 0, 0, "map is empty")]
public void ExplainsWhatIsWrong(string map, int line, int column, string message) {
    var e = Assert.Throws<BlockPlanException>(() => BlockPlan.Parse(map));
    Assert.That((e.Line, e.Column), Is.EqualTo((line, column)));
    Assert.That(e.Message, Does.Contain(message));
}
[Test] public void ShippedTestStreetIsFullSize() {
    var p = BlockPlan.Parse(File.ReadAllText(TestPaths.Map("test-street.txt")));
    Assert.That(p.Width * BlockPlan.CellSize, Is.GreaterThanOrEqualTo(240f));
    Assert.That(p.Height * BlockPlan.CellSize, Is.GreaterThanOrEqualTo(160f));
    Assert.That(p.Lots.Count, Is.GreaterThanOrEqualTo(30));
    Assert.That(p.Lamps.Count, Is.InRange(40, 80));
}
```

`TestPaths.Map(string)` is a helper in the test project that walks up from the test folder to the repo root.

- [ ] **Step 2: Run `dotnet test core/LastCall.sln`.** Expected: build error, `BlockPlan` not found.

- [ ] **Step 3: Implement `Parse`.** Check in this order: empty, row widths, characters, start, road connectivity, building reach. A lot is reachable when any of its cells touches a sidewalk or alley cell; the error points at the lot's first cell. Lots are numbered top to bottom, then left to right.

- [ ] **Step 4: Draw `test-street.txt`**, at least 60 × 40 cells: docks and water on the south edge, 8–10 blocks, two wide avenues, narrower cross streets, and an alley through most blocks. Original layout, not traced from any game or real city.

- [ ] **Step 5: Run the tests.** Expected: all pass. **Commit** `Add text map format and full-size test street`.

---

### Task 4: Turn the map into a street you can see

**Files:**
- Create: `game/Assets/LastCall/World/NoirPalette.cs`, `game/Assets/LastCall/World/Editor/StreetBuilder.cs`, `game/Assets/LastCall/World/Editor/MapRenderer.cs`
- Create (by tool): `game/Assets/Scenes/TestStreet.unity`
- Test: `game/Assets/LastCall/Tests/EditMode/StreetBuilderTests.cs`

**Interfaces:**
- Consumes: `BlockPlan`, `SeededRandom`
- Produces:
  - `static class NoirPalette` with `Color` fields `Wall #3A3A3C`, `Road #1B1B1D`, `Sidewalk #4A4A4C`, `Water #0E0F11`, `Fog #15161A`, `LampLight #E8E2D6`, `Accent #F2A33A`
  - `StreetBuilder.Build(BlockPlan plan, ulong seed) : GameObject` (root named `Street`, children `Ground`, `Buildings`, `Lamps`, and an empty `PlayerStart`)
  - `StreetBuilder.ToWorld(GridPoint p) : Vector3` = `(x * 4, 0, -y * 4)`, the cell's centre
  - `StreetBuilder.BuildTestScene()`, menu `Last Call/Build Test Street`, seed 1929
  - `MapRenderer.RenderTopDown(BlockPlan plan, string pngPath, int pixelsPerCell = 16)`

- [ ] **Step 1: Write the failing tests**

```csharp
const string Map = "####\n.LS.\n====\n....\n##a#\nwwww";

[Test] public void BuildsOneObjectPerLotAndLamp() {
    var root = StreetBuilder.Build(BlockPlan.Parse(Map), 1929);
    Assert.That(root.transform.Find("Buildings").childCount, Is.EqualTo(3));
    Assert.That(root.transform.Find("Lamps").GetComponentsInChildren<Light>().Length, Is.EqualTo(1));
    Assert.That(root.transform.Find("PlayerStart").position, Is.EqualTo(new Vector3(8, 0, -4)));
}
[Test] public void BuildingsAreSolidAndBetween9And21Metres() {
    var root = StreetBuilder.Build(BlockPlan.Parse(Map), 1929);
    foreach (Transform b in root.transform.Find("Buildings")) {
        Assert.That(b.GetComponent<Collider>(), Is.Not.Null);
        Assert.That(b.GetComponent<Renderer>().bounds.size.y, Is.InRange(9f, 21f));
    }
}
[Test] public void SameSeedGivesSameHeights() =>
    Assert.That(Heights(1929), Is.EqualTo(Heights(1929)));
[Test] public void TopDownMapHasExpectedSize() {
    var path = Path.Combine(Application.temporaryCachePath, "map.png");
    MapRenderer.RenderTopDown(BlockPlan.Parse(Map), path);
    var t = new Texture2D(2, 2); t.LoadImage(File.ReadAllBytes(path));
    Assert.That((t.width, t.height), Is.EqualTo((64, 96)));
}
```

`Heights(seed)` is a test helper returning each building's `bounds.size.y` in child order. Destroy created roots in `[TearDown]`.

- [ ] **Step 2: Run the EditMode tests.** Expected: compile error, `StreetBuilder` not found.

- [ ] **Step 3: Implement.** One merged mesh per lot and per ground kind, with mesh colliders, marked static. Heights come from `seed.Fork("heights")`. A lamp is a 4.5 m post with a downward spot light (range 12, no shadows). `MapRenderer` draws the plan's cells straight to pixels from `NoirPalette`, lamps as `LampLight` dots and the start as an `Accent` square; it needs no camera.

- [ ] **Step 4: Run the tests.** Expected: all pass.

- [ ] **Step 5: Build the scene in the open Editor.** Run the menu item, save `TestStreet.unity`, and render the map to `docs/captures/test-street-map.png`. Capture the Game view. Expected: streets, lamps and buildings visible, no pink materials, no console errors. **Commit** `Build streets from the text map`.

---

### Task 5: Rain, noir light, and a realistic load

**Files:**
- Create: `game/Assets/LastCall/Diagnostics/FrameStats.cs`, `PerfProbe.cs`
- Create: `game/Assets/LastCall/World/RainFollower.cs`, `StressScene.cs`, `StressFlythrough.cs`
- Create (in the Editor): `game/Assets/Settings/NoirVolume.asset`, `WebQuality.asset`, `DesktopQuality.asset`
- Test: `game/Assets/LastCall/Tests/EditMode/FrameStatsTests.cs`, `StressSceneTests.cs`

**Interfaces:**
- Consumes: the `Street` hierarchy (Task 4)
- Produces:
  - `readonly struct FrameStats { float MedianMs, P95Ms, WorstMs; int Frames; static FrameStats From(IReadOnlyList<float> frameMs) }` (nearest-rank percentiles)
  - `PerfProbe`: skips 5 s, samples 30 s, then logs one line: `[PERF] api=<graphics API> quality=<level> frames=<n> median=<ms> p95=<ms> worst=<ms>`
  - `StressScene.Populate(Transform street, ulong seed)` with constants `Characters = 60`, `Cars = 12`

**Load (Claude's call, sized from the design):** 60 animated characters (40 residents plus crowd) of about 8,000 triangles and 30 bones each, 12 cars with two headlight spots each, every streetlamp lit, 6,000 rain particles.

- [ ] **Step 1: Write the failing tests**

```csharp
[Test] public void PercentilesUseNearestRank() {
    var s = FrameStats.From(Enumerable.Range(1, 100).Select(i => (float)i).ToList());
    Assert.That((s.MedianMs, s.P95Ms, s.WorstMs, s.Frames), Is.EqualTo((50f, 95f, 100f, 100)));
}
[Test] public void EmptySampleIsRejected() =>
    Assert.Throws<ArgumentException>(() => FrameStats.From(new List<float>()));
[Test] public void ProbeDiscardsTheFrameAfterLosingFocus() {
    var probe = new GameObject().AddComponent<PerfProbe>();
    probe.BeginSampling();
    probe.AddFrame(16f); probe.OnFocusChanged(false); probe.OnFocusChanged(true);
    probe.AddFrame(4000f); probe.AddFrame(17f);
    Assert.That(probe.Samples, Is.EqualTo(new[] { 16f, 17f }));
}
[Test] public void StressSceneHasTheAgreedLoad() {
    var street = StreetBuilder.Build(BlockPlan.Parse(Map), 1);
    StressScene.Populate(street.transform, 1);
    Assert.That(street.GetComponentsInChildren<SkinnedMeshRenderer>().Length, Is.EqualTo(60));
    Assert.That(street.transform.Find("Cars").childCount, Is.EqualTo(12));
}
[Test] public void LongPausesCannotCauseAGiantTimeStep() =>
    Assert.That(Time.maximumDeltaTime, Is.LessThanOrEqualTo(0.1f));
```

`Map` is the same six-row string as in Task 4.

- [ ] **Step 2: Run the EditMode tests.** Expected: compile error, `FrameStats` not found.

- [ ] **Step 3: Implement the scripts.** Generate the stand-in character mesh, bones and a looping walk in code; it exists only for measuring. `StressFlythrough` moves the camera at 8 m/s along the avenues at 2 m height, the same path every run. Set the project's maximum time step to 0.1.

- [ ] **Step 4: Set up the look** with the `unity:craft-game-floors` (art direction, scene lighting) and `unity:urp-postprocessing` skills: Forward+ rendering, wet low-roughness road, fog in `NoirPalette.Fog`, film grain, vignette 0.3, gentle bloom, dim moonlight. **The black-and-white comes from grey materials, not a desaturation filter,** so accent-coloured objects keep their colour. `WebQuality`: render scale 0.85, no additional-light shadows, 25 m shadow distance. `DesktopQuality`: render scale 1, four shadow-casting lamps nearest the camera, 60 m.

- [ ] **Step 5: Run the tests.** Expected: all pass. Enter Play mode, follow `unity-cli`'s play-mode check to confirm frames advance, and save a capture to `docs/captures/noir-first-look.png`. **Commit** `Add noir baseline and measured stress scene`.

---

### Task 6: One-command builds, running in a browser

**Files:**
- Create: `game/Assets/LastCall/Build/Editor/Builder.cs`, `game/Assets/WebGLTemplates/LastCall/index.html`
- Create: `tools/build.ps1`, `tools/serve.mjs`, `tools/check-web-build.mjs`, `tools/package.json`
- Test: `game/Assets/LastCall/Tests/EditMode/WebSettingsTests.cs`

**Interfaces:**
- Produces:
  - `Builder.ApplyWebSettings()`, `Builder.BuildWeb()`, `Builder.BuildWindows()`, `Builder.BuildMac()`; each build honours `-buildOutput` and exits non-zero on failure
  - `tools/build.ps1 -Target Web|Windows|Mac|All`, writing `Builds/<Target>/`
  - `node tools/serve.mjs <folder> [port=8080]`
  - `node tools/check-web-build.mjs <folder> [--no-webgpu]`, exit 0 when the build loads and prints a `[PERF]` line

- [ ] **Step 1: Write the failing test**

```csharp
[Test] public void WebBuildKeepsFallbackAndReleaseSettings() {
    Builder.ApplyWebSettings();
    Assert.That(PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.WebGL), Is.False);
    Assert.That(PlayerSettings.GetGraphicsAPIs(BuildTarget.WebGL),
        Is.EqualTo(new[] { GraphicsDeviceType.WebGPU, GraphicsDeviceType.OpenGLES3 }));
    Assert.That(PlayerSettings.WebGL.compressionFormat, Is.EqualTo(WebGLCompressionFormat.Brotli));
    Assert.That(PlayerSettings.WebGL.decompressionFallback, Is.False);
    Assert.That(PlayerSettings.WebGL.exceptionSupport,
        Is.EqualTo(WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly));
}
```

- [ ] **Step 2: Run it.** Expected: compile error, `Builder` not found.

- [ ] **Step 3: Implement `Builder`** following the `unity:optimize-web` skill: size-optimised code, high stripping, memory growth geometric, `WebQuality` as the web default, saved with `AssetDatabase.SaveAssets()`. Assign a WebGPU Device Filter asset with Unity's defaults. The page template fills its frame, caps `devicePixelRatio` at 1.5, shows loading progress, and shows a readable message if neither graphics mode works. Show the game version and graphics API in a corner of the stress scene.

- [ ] **Step 4: Run the EditMode tests.** Expected: all pass.

- [ ] **Step 5: Write the tools.** `serve.mjs` uses only Node's standard library, binds to 127.0.0.1, refuses paths outside the folder, and sends `Content-Encoding: br` for `.br` files with the right `Content-Type`. `check-web-build.mjs` uses Playwright's Chromium. It fails on a page error, on no `[PERF]` line within 120 s, if the canvas doesn't fill the window after resizing from 1280×720 to 1600×900, or if the folder breaks an itch.io limit. `--no-webgpu` hides `navigator.gpu` before the page loads and requires an API of `OpenGLES3`.

- [ ] **Step 6: Build and check**

```powershell
tools/build.ps1 -Target Web
node tools/check-web-build.mjs Builds/Web
node tools/check-web-build.mjs Builds/Web --no-webgpu
```

Expected: exit 0 each time. The first reports `api=WebGPU` and the second `api=OpenGLES3`. If automated Chromium has no WebGPU, check that one by hand in Chrome and say so in the report.

- [ ] **Step 7: Build Windows**, start it, and confirm the log has a `[PERF]` line. **Commit** `Add one-command builds and browser checks`.

---

### Task 7: Microphone test

**Files:**
- Create in `game/Assets/LastCall/AI/Mic/`: `MicState.cs`, `MicClip.cs`, `IMicCapture.cs`, `IMicBackend.cs`, `MicCapture.cs`, `DesktopMicBackend.cs`, `WebMicBackend.cs`, `WebMic.jslib`, `MicTestPanel.cs`
- Test: `game/Assets/LastCall/Tests/EditMode/MicCaptureTests.cs`

**Interfaces:**
- Produces (plan 4 sends these clips to speech-to-text):
  - `enum MicState { Idle, RequestingPermission, Recording, Denied, Unavailable }`
  - `sealed class MicClip { byte[] Bytes; string MimeType; float Seconds; }`
  - `interface IMicCapture { MicState State { get; } event Action<MicClip> Recorded; void Begin(); void End(); void Cancel(); void Tick(float unscaledDeltaTime); }`
  - `interface IMicBackend { event Action Granted; event Action Refused; event Action Missing; event Action<MicClip> Finished; void Open(); void Close(); void Abort(); }`
  - `MicCapture(IMicBackend backend) : IMicCapture`, with `MaxSeconds = 20` and `PermissionTimeoutSeconds = 10`

- [ ] **Step 1: Write the failing tests** with a `FakeMicBackend` that records calls and raises events on demand:

```csharp
[Test] public void HoldToTalkDeliversAClip()          // Begin, Granted, End, Finished(clip) → Recorded fires once with that clip, State Idle
[Test] public void RefusedPermissionEndsInDenied()    // Begin, Refused → Denied
[Test] public void CanTryAgainAfterDenied()           // ...then Begin → RequestingPermission
[Test] public void NoMicrophoneEndsInUnavailable()    // Begin, Missing → Unavailable
[Test] public void SilentPermissionPromptTimesOut()   // Begin, Tick(10.1f) → Unavailable, backend.Abort called
[Test] public void ReleasingBeforePermissionRecordsNothing() // Begin, End, Granted → Idle, Abort called, Recorded never fires
[Test] public void StopsItselfAt20Seconds()           // Begin, Granted, Tick(20.1f) → backend.Close called
[Test] public void CancelDropsTheRecording()          // Begin, Granted, Cancel, Finished(clip) → Recorded never fires
```

Each test asserts exactly what its comment says.

- [ ] **Step 2: Run them.** Expected: compile error, `MicCapture` not found.

- [ ] **Step 3: Implement.** Desktop uses `UnityEngine.Microphone` at 16 kHz mono and returns `audio/wav`. Web uses `getUserMedia` with `MediaRecorder`, returns the browser's own type (`audio/webm` or `audio/mp4`), and stops the microphone track after every recording so the browser's recording light goes off. `MicCapture` calls `Cancel` when the app loses focus.

- [ ] **Step 4: Add `MicTestPanel`** to the test scene: hold **V** to record, then it plays the clip back. A text box is always visible. Messages: Denied → "Microphone is blocked. You can type instead." Unavailable → "No microphone found. You can type instead."

- [ ] **Step 5: Run the tests.** Expected: all pass. Then check by hand in the Windows build and in Chrome through `serve.mjs`: record and play back, then block permission and confirm the message. **Commit** `Add microphone capture for desktop and web`.

---

### Task 8: Prove it on itch.io and decide

**Files:**
- Create: `docs/decisions/0001-web-build.md`
- Modify: `README.md` (how to build and run), `docs/asset-ledger.md`

**Interfaces:**
- Consumes: `tools/build.ps1`, `[PERF]` lines, `MicTestPanel`
- Produces: the decision plans 2–9 rely on: **Full** or **Night 1 demo** for the browser version

- [ ] **Step 1: OWNER itch.io setup.** The owner creates the account and a page with kind "HTML", and leaves it as **Draft**. With their yes, download butler from itch.io's official site and run `butler login`; they approve it in the browser.

- [ ] **Step 2: Upload the drafts, after asking.** Use channels `web`, `windows` and `mac`. Tick "This file will be played in the browser" for `web`.

- [ ] **Step 3: Measure on the itch.io page**, twice each, using the `[PERF]` line:

| Where | Pass |
|---|---|
| Chrome, NVIDIA graphics | p95 ≤ 33.3 ms |
| Chrome, built-in AMD 780M graphics | p95 ≤ 33.3 ms |
| Firefox | loads, median ≤ 33.3 ms |
| Windows build at 1080p | p95 ≤ 16.7 ms |
| First load on the owner's connection | under 60 s |

This laptop's RTX 5060 is faster than the design's RTX 3060 target, so also record the Windows result on the built-in graphics.

- [ ] **Step 4: Test the microphone on the itch.io page.** If itch.io's frame blocks it, try the page's fullscreen launch mode. If that fails too, host the web build on Cloudflare Pages and link it from itch.io, and test there.

- [ ] **Step 5: If a browser row fails,** tune for at most three rounds, one change at a time, recording each result: fewer lit lamps at once, cheaper rain, lower character detail at distance, render scale 0.7.

- [ ] **Step 6: Write the decision** with the numbers: **Full** if every browser row passes; otherwise **Night 1 demo** in the browser with the downloads as the full game, as the design says. Include the caps later plans must respect (characters, lights and particles on screen). **OWNER signs off.**

- [ ] **Step 7: Commit** `Record web build decision`. Send the owner the page link, a short clip and the measured table.
