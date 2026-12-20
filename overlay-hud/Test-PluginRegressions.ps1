$ErrorActionPreference = 'Stop'
# Run the actual plugin methods with small runtime doubles; no Unity player required.
$source = (Get-Content (Join-Path $PSScriptRoot 'Plugin.cs') -Raw -Encoding UTF8) + (Get-Content (Join-Path $PSScriptRoot 'Plugin.ValuableBox.cs') -Raw -Encoding UTF8)
function Get-PluginMethod([string] $name) {
    $match = [regex]::Match($source, '(?m)^        private [^\r\n]*\b' + $name + '\(')
    if (-not $match.Success) { throw "Method not found: $name" }
    $end = $source.IndexOf("`n        private ", $match.Index + $match.Length)
    if ($end -lt 0) { throw "Method end not found: $name" }
    return $source.Substring($match.Index, $end - $match.Index)
}
$methods = @('PhysGrabObjectBreakPostfix', 'PhysGrabObjectDestroyingPrefix', 'ValuableBoxImpactPrefix', 'ReportDestroyedItem', 'SyncMonsterRoster', 'FindKnownMonster', 'Normalize', 'SyncGameUiVisibilityIfChanged') |
    ForEach-Object { Get-PluginMethod $_ }
$methods += [regex]::Match($source, '(?ms)^        private static readonly Dictionary<string, string> KnownMonsters = .*?^        };').Value
$harness = @'
using System;
using System.Collections.Generic;
using System.Text;
public class PluginRegressionTests
{
    class Component
    {
        public int Id;
        public bool Dead, InHaul;
        public float Current = 80, Original = 100;
        public int GetInstanceID() { return Id; }
        public Component GetComponent(string name) { return this; }
    }
    class EnemyCandidate { public Component Root; }
    class ResolvedEnemyCandidate { public EnemyCandidate Candidate; public string MonsterName; }
    static PluginRegressionTests instance;
    class PhotonMessageInfo { public object Sender; }
    static class PhotonNetwork { public static bool InRoom, IsMasterClient; public static readonly object MasterClient = new object(); }
    bool gameplayActive = true;
    readonly Toggle debugLogging = new Toggle();
    static class Logger { public static void LogInfo(string message) {} }
    static void ValuableBoxExplodePrefix(object source) {}
    static readonly HashSet<int> reportedDestroyedItems = new HashSet<int>();
    class Toggle { public bool Value; }
    class GameObject { public bool activeInHierarchy; }
    class Behaviour : Component { public bool isActiveAndEnabled = true; }
    class Transform { public GameObject gameObject = new GameObject(); }
    class Field
    {
        public object Value;
        public object GetValue(object target) => Value;
    }
    static class GameUiFields
    {
        public static Field MapInstance = new Field(), MapVisual = new Field(), MoonInstance = new Field(),
            MoonVisual = new Field(), MenuInstance = new Field(), CurrentMenuPage = new Field(), EscapePageInstance = new Field();
    }
    readonly Toggle hideInPauseMenu = new Toggle();
    bool inPauseMenu, quotaVisible;
    string lastGameUiFingerprint;
    bool IsCurrencyUiVisible() => quotaVisible;
    string PostGameUiVisibility(string json) => json;
    readonly Toggle alwaysShowMonsters = new Toggle();
    bool rosterPublished;
    int rosterStableScans, reports;
    string pendingRosterFingerprint = "", lastRosterFingerprint = "";
    float mapValue = 1000, lostValue;
    static readonly HashSet<int> destroyedValuablesAccounted = new HashSet<int>();
    readonly List<string> posts = new List<string>();
    readonly Dictionary<int, string> rosterMetadataBySourceId = new Dictionary<int, string>();
    static string GetEnemyTierJson(EnemyCandidate candidate) { return "1"; }
    static string GetMonsterMetadata(EnemyCandidate candidate) { return ""; }
    static bool IsValuableTransferredToBox(Component valuable) { return false; }
    static void AccountForDestroyedValuableBox(object source) {}
    static bool IsRunLevel() { return true; }
    static Component GetValuableComponent(object source) { return source as Component; }
    static float ReadValuableCurrentValue(Component value) { return value.Current; }
    static float ReadValuableOriginalValue(Component value) { return value.Original; }
    static bool IsValuableInDollarHaul(Component value) { return value.InHaul; }
    static int GetValuableKey(object source) { return ((Component)source).Id; }
    static object ReadMember(object source, string name) { return ((Component)source).Dead; }
    void AddMapValue(float value, string reason) { mapValue += value; }
    void AddLostValue(float value, string reason) { lostValue += value; }
    static string ResolveLastGrabberName(object source) { return "Player"; }
    static string ResolveDestroyedItemName(Component source) { return "Vase"; }
    string PostItemDestroyed(string player, string item) { reports++; return item; }
    static string EscapeJson(string value) { return value; }
    string PostMonsterRoster(string json) { return json; }
    void StartCoroutine(string json) { posts.Add(json); }
    static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAIL: " + name);
        Console.WriteLine("PASS: " + name);
    }
    static PluginRegressionTests Reset()
    {
        instance = new PluginRegressionTests();
        destroyedValuablesAccounted.Clear();
        reportedDestroyedItems.Clear();
        return instance;
    }
    public static void Run()
    {
        var ui = Reset();
        var moon = new GameObject();
        var map = new Transform();
        GameUiFields.MapInstance.Value = new Behaviour();
        GameUiFields.MapVisual.Value = map;
        GameUiFields.MoonInstance.Value = new Behaviour();
        GameUiFields.MoonVisual.Value = moon;
        void CheckHidden(bool hidden, string label)
        {
            ui.SyncGameUiVisibilityIfChanged();
            Check(ui.posts[ui.posts.Count - 1].Contains("\"hidden\":" + (hidden ? "true" : "false")), label);
        }
        CheckHidden(false, "Idle MoonUI does not hide HUD");
        moon.activeInHierarchy = true;
        CheckHidden(true, "Fullscreen moon hides HUD independently of pause settings");
        moon.activeInHierarchy = false;
        CheckHidden(false, "Closing or skipping moon restores HUD");
        moon.activeInHierarchy = true;
        map.gameObject.activeInHierarchy = true;
        CheckHidden(true, "Moon with map hides HUD");
        moon.activeInHierarchy = false;
        CheckHidden(true, "Map keeps HUD hidden after moon closes");
        map.gameObject.activeInHierarchy = false;
        ui.quotaVisible = true;
        CheckHidden(true, "Quota keeps HUD hidden after map closes");
        ui.quotaVisible = false;
        GameUiFields.MoonInstance = null;
        CheckHidden(false, "Missing MoonUI does not hide HUD");

        foreach (var pair in new Dictionary<string, string> {
            { "Duck", "Apex Predator" }, { "Runner", "Reaper" }, { "Thin Man", "Shadow Child" },
            { "Tumbler", "Chef" }, { "Spinny", "Gambit" }, { "Shadow", "Loom" }, { "Tricycle", "Bella" },
            { "Bomb Thrower", "Cleanup Crew" }, { "Valuable Thrower", "Rugrat" }, { "Gnome", "Gnomes" },
            { "Snatcher", "Pony" }, { "\u041f\u043e\u043d\u0438", "Pony" }
        })
            Check(FindKnownMonster(pair.Key) == pair.Value && FindKnownMonster(pair.Value) == pair.Value,
                "Enemy prefab and HUD name agree: " + pair.Key);
        Check(FindKnownMonster("Shadow Beast") == null, "Custom names do not match partial aliases");
        var p = Reset();
        PhysGrabObjectBreakPostfix(new Component { InHaul = true }, 20, true);
        Check(p.lostValue == 20 && p.mapValue == 980, "Damage during extraction counts");
        PhysGrabObjectBreakPostfix(new Component(), 20, false);
        Check(p.lostValue == 20 && p.mapValue == 980, "Cosmetic break does not count");

        p = Reset();
        PhysGrabObjectDestroyingPrefix(new Component { InHaul = true });
        Check(p.lostValue == 0 && p.mapValue == 920 && p.reports == 0,
            "Normal submitted valuable leaves map without loss or alert");

        p = Reset();
        PhysGrabObjectDestroyingPrefix(new Component { InHaul = true, Dead = true });
        Check(p.lostValue == 80 && p.mapValue == 920 && p.reports == 1,
            "Destroyed valuable in haul is a loss, not a submission");

        p = Reset();
        PhysGrabObjectDestroyingPrefix(new Component { Dead = true });
        Check(p.lostValue == 80 && p.mapValue == 920 && p.reports == 1,
            "Destroyed valuable outside haul counts");

        p = Reset();
        // BreakRPC replaces valueLost with the full pre-break remainder below 15%.
        PhysGrabObjectBreakPostfix(new Component { InHaul = true }, 80, true);
        PhysGrabObjectDestroyingPrefix(new Component { InHaul = true, Dead = true, Current = 10 });
        Check(p.lostValue == 80 && p.mapValue == 920 && p.reports == 1,
            "Threshold break is not counted twice on removal");

        p = Reset();
        var destroyed = new Component { Id = 42, Dead = true };
        PhysGrabObjectDestroyingPrefix(destroyed);
        PhysGrabObjectDestroyingPrefix(destroyed);
        Check(p.lostValue == 80 && p.mapValue == 920 && p.reports == 1,
            "Destroy method and RPC fallback are counted once");

        p = Reset();
        PhotonNetwork.InRoom = true;
        PhotonNetwork.IsMasterClient = false;
        ValuableBoxImpactPrefix(destroyed, new PhotonMessageInfo());
        Check(p.reports == 0, "Client ignores unconfirmed impact");
        ValuableBoxImpactPrefix(destroyed, new PhotonMessageInfo { Sender = PhotonNetwork.MasterClient });
        Check(p.reports == 1, "Client receives break alert before direct Photon removal");
        PhysGrabObjectDestroyingPrefix(destroyed);
        Check(p.reports == 1, "Client receiving both impact and removal reports once");
        PhotonNetwork.InRoom = false;

        p = Reset();
        var empty = new List<ResolvedEnemyCandidate>();
        Check(!p.SyncMonsterRoster(empty) && p.posts.Count == 0, "Empty roster waits for stability");
        Check(p.SyncMonsterRoster(empty) && p.posts.Count == 1 && p.posts[0] == "{\"monsters\":[]}",
            "First stable empty roster is published");
        p.SyncMonsterRoster(empty);
        Check(p.posts.Count == 1, "Unchanged empty roster is not duplicated");
        var enemies = new List<ResolvedEnemyCandidate> {
            new ResolvedEnemyCandidate { Candidate = new EnemyCandidate { Root = new Component { Id = 7 } }, MonsterName = "Spewer" }
        };
        p.SyncMonsterRoster(enemies);
        Check(p.posts.Count == 2 && p.posts[1].Contains("Spewer"), "Late enemy replaces empty roster");
        p.SyncMonsterRoster(empty);
        Check(p.posts.Count == 3 && p.posts[2] == "{\"monsters\":[]}", "Nonempty roster can become empty");

        p = Reset();
        Check(!p.SyncMonsterRoster(enemies) && !p.SyncMonsterRoster(enemies)
            && p.SyncMonsterRoster(enemies) && p.posts.Count == 1,
            "Nonempty roster keeps existing stabilization");
        p = Reset();
        p.alwaysShowMonsters.Value = true;
        Check(p.SyncMonsterRoster(enemies) && p.posts.Count == 1, "AlwaysShowMonsters publishes the first roster immediately");
    }
    // METHODS
}
'@
$testDirectory = Join-Path $PSScriptRoot 'obj/PluginRegressionTests'
New-Item -ItemType Directory -Force $testDirectory | Out-Null
$project = Join-Path $testDirectory 'PluginRegressionTests.csproj'
@'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net472</TargetFramework>
    <OutputType>Exe</OutputType>
    <LangVersion>latest</LangVersion>
  </PropertyGroup>
</Project>
'@ | Set-Content $project -Encoding UTF8
$code = $harness.Replace('// METHODS', ($methods -join "`n"))
$contextHarness = @'
public class GameplayContextTests
{
    static object runLevel;
    static string levelName;
    static string sceneName;
    static System.Type ResolveGameType(string name) { return typeof(GameplayContextTests); }
    static object ReadMember(object source, string name) { return name == "levelCurrent" ? levelName : (object)typeof(GameplayContextTests); }
    static object InvokeNoArgMethod(object source, string name) { return runLevel; }
    static string DescribeLevelObject(object level) { return (string)level; }
    static class SceneManager
    {
        public struct Scene { public string name; }
        public static Scene GetActiveScene() { return new Scene { name = sceneName }; }
    }
    static void Check(string level, string scene, object classification, bool expected)
    {
        levelName = level; sceneName = scene; runLevel = classification;
        if (IsNonGameplayContext() != expected) throw new Exception("Context failed: " + level);
        Console.WriteLine("PASS: gameplay context " + level + " / " + scene);
    }
    public static void Run()
    {
        Check("Level - Manor", "Main", true, false);
        Check("Level - Tutorial", "Main", false, true);
        Check("Level - Arena", "Main", false, true);
        Check("Level - Custom Death Arena", "Main", false, true);
        Check("Level - Special", "Main", false, true);
        Check("Level - Tutorial", "Main", null, true);
        Check("Level - Arena", "Main", null, true);
        Check("Level - Manor", "Level - Arena", true, true);
        Check("Level - Modded", "Main", null, false);
        Check("Level - Shop", "Main", false, true);
    }
    // CONTEXT METHODS
}
'@
$contextMethods = @('IsNonGameplayContext', 'IsNonGameplayLevelName') | ForEach-Object { Get-PluginMethod $_ }
$code += $contextHarness.Replace('// CONTEXT METHODS', ($contextMethods -join "`n"))
$code += "`npublic static class Program { public static void Main() { PluginRegressionTests.Run(); GameplayContextTests.Run(); } }"
$code | Set-Content (Join-Path $testDirectory 'Program.cs') -Encoding UTF8
& dotnet build $project -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'Regression harness build failed' }
& (Join-Path $testDirectory 'bin/Release/net472/PluginRegressionTests.exe')
if ($LASTEXITCODE -ne 0) { throw 'Plugin regression tests failed' }
