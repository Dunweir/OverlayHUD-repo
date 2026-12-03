const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { execFileSync } = require('node:child_process');

const root = path.resolve(__dirname, '..');
const read = (name) => fs.readFileSync(path.join(root, name), 'utf8');
const files = ['Plugin.cs', 'Plugin.Native.cs', 'MonsterLocalization.cs', 'Plugin.Appearance.cs'];

// Deliberately limited to the directives used here; unknown/unbalanced guards
// fail closed instead of silently making a source-contract test pass.
function preprocess(source, nativeOnly) {
  const stack = [];
  let enabled = true;
  const output = [];
  for (const line of source.split(/\r?\n/)) {
    const directive = line.trim();
    if (!directive.startsWith('#')) {
      if (enabled) output.push(line);
      continue;
    }
    if (/^#if !?NATIVE_ONLY$/.test(directive)) {
      const condition = directive === '#if NATIVE_ONLY' ? nativeOnly : !nativeOnly;
      stack.push({ parent: enabled, condition, hadElse: false });
      enabled = enabled && condition;
    } else if (directive === '#else') {
      const frame = stack[stack.length - 1];
      assert.ok(frame && !frame.hadElse, 'Unexpected or duplicate #else');
      frame.hadElse = true;
      enabled = frame.parent && !frame.condition;
    } else if (directive === '#endif') {
      assert.ok(stack.length, 'Unexpected #endif');
      enabled = stack.pop().parent;
    } else {
      assert.fail(`Unhandled preprocessor directive: ${directive}`);
    }
  }
  assert.equal(stack.length, 0, 'Unclosed #if');
  return output.join('\n');
}

const variants = Object.fromEntries([['Full', false], ['Native', true]].map(([name, nativeOnly]) => [
  name, Object.fromEntries(files.map((file) => [file, preprocess(read(`overlay-hud/${file}`), nativeOnly)])),
]));

// These methods have their closing brace at class-member indentation. Avoid
// counting braces inside JSON strings, which are common in the bridge methods.
function method(source, name) {
  const match = source.match(new RegExp(`^        private [^\\r\\n]*\\b${name}\\([^\\r\\n]*\\)\\s*\\{[\\s\\S]*?^        \\}`, 'm'));
  assert.ok(match, `Missing method ${name}`);
  return match[0];
}

const desktopSymbols = [
  'StartOverlayAppIfNeeded', 'StopOverlayAppIfNeeded', 'ResolveOverlayAppPath',
  'EnsureOverlayAppExtracted', 'BundledAppStorage', 'launchedOverlayProcess',
  'autoStartOverlayApp', 'autoCloseOverlayApp', 'overlayAppRelativePath', 'overlayAppArchiveName',
  'RendererMode', 'QueueNetworkRequest', 'networkQueueLock', 'networkQueueTail',
  'latestMonsterStatusRequestVersion', 'latestMapValueRequestVersion',
  'BuildSiblingEndpoint', 'SendStateLevelFallback', 'SendHttpPost', 'SendHttpGet',
  'IsHttpSuccess', 'TrimHttpResult', 'HttpWebRequest', 'SendHttpRequest',
];

const desktopStrings = [
  'OverlayHUD_app.zip',
  '/api/monster-localization', 'http://127.0.0.1:8787',
];

test('preprocessor handles nested inactive branches and rejects unsupported guards', () => {
  const fixture = '#if NATIVE_ONLY\nnative\n#if !NATIVE_ONLY\nnever\n#else\nnested\n#endif\n#else\nfull\n#endif';
  assert.equal(preprocess(fixture, true), 'native\nnested');
  assert.equal(preprocess(fixture, false), 'full');
  for (const invalid of ['#if DEBUG\nx\n#endif', '#if NATIVE_ONLY', '#endif', '#else', '#if NATIVE_ONLY\n#else\n#else\n#endif']) {
    assert.throws(() => preprocess(invalid, true));
  }
});

test('Native compiles out desktop startup, shutdown, configuration and HTTP client', () => {
  const native = Object.values(variants.Native).join('\n');
  const full = Object.values(variants.Full).join('\n');
  for (const symbol of desktopSymbols) {
    const pattern = new RegExp(`\\b${symbol}\\b`);
    assert.doesNotMatch(native, pattern, `Native leaked ${symbol}`);
    assert.match(full, pattern, `Full lost ${symbol}`);
  }
  for (const text of desktopStrings) {
    assert.ok(!native.includes(text), `Native leaked ${text}`);
    assert.ok(full.includes(text), `Full lost ${text}`);
  }
  assert.doesNotMatch(native, /\b(?:endpoint|levelEndpoint|HttpClient|HttpWebRequest|WebClient)\b|System\.Net|System\.IO\.Compression|Process\.(?:Start|GetCurrentProcess)|ProcessStartInfo/);
  const awake = method(variants.Native['Plugin.cs'], 'Awake');
  assert.match(awake, /InitializeNativeHud\(\);/);
  assert.doesNotMatch(awake, /SyncMonsterLocalization/);
  assert.match(method(variants.Native['Plugin.cs'], 'HandleGameplayDetected'),
    /if \(!hudLocalizationStarted\)\s*\{\s*hudLocalizationStarted = true;\s*StartCoroutine\(SyncMonsterLocalization\(\)\);/);
  const destroy = method(variants.Native['Plugin.cs'], 'OnDestroy');
  assert.match(destroy, /DisposeNativeConfig\(\);/);
  assert.match(destroy, /nativeHud\?\.Dispose\(\);/);
});

test('Full defaults to Electron and retains desktop lifecycle; Native cannot fall back', () => {
  const full = method(variants.Full['Plugin.Native.cs'], 'InitializeNativeHud');
  assert.match(full, /BindNativeSetting\("General", "Renderer", RendererMode\.Electron,/);
  assert.match(full, /nativeMode = false;/);
  const awake = method(variants.Full['Plugin.cs'], 'Awake');
  assert.ok(awake.indexOf('InitializeNativeHud();') < awake.indexOf('StartOverlayAppIfNeeded();'));
  assert.match(awake, /if \(!nativeMode\)\s*\{\s*StartOverlayAppIfNeeded\(\);\s*StartCoroutine\(SyncIconAppearance\(\)\);/);
  assert.match(method(variants.Full['Plugin.cs'], 'OnDestroy'), /StopOverlayAppIfNeeded\(\);/);
  const native = method(variants.Native['Plugin.Native.cs'], 'InitializeNativeHud');
  assert.match(native, /nativeMode = true;/);
  assert.doesNotMatch(native, /nativeMode = false|"Renderer"|Electron/);
  assert.match(native, /Logger\.LogError\("Native HUD initialization failed:/);
});

test('both variants retain local localization; only Full retains the guarded HTTP retry loop', () => {
  for (const variant of Object.values(variants)) {
    const source = variant['MonsterLocalization.cs'];
    assert.match(source, /LocalizedHudNames\.Clear\(\)/);
    assert.match(source, /LocalizedHudNames\.SetTable\(/);
    assert.match(source, /GetTableAsync\("HUD", locale\)/);
    assert.match(source, /attempt < 6/);
  }
  const native = variants.Native['MonsterLocalization.cs'];
  assert.doesNotMatch(native, /while\s*\(true\)|JsonConvert|Task\b|QueueNetworkRequest|SendHttpPost|\/api\//);
  const full = method(variants.Full['MonsterLocalization.cs'], 'SyncMonsterLocalization');
  assert.match(full, /if \(nativeMode\) yield break;/);
  assert.ok(full.indexOf('if (nativeMode) yield break;') < full.indexOf('JsonConvert.SerializeObject'));
  assert.match(full, /while \(true\)[\s\S]*BuildSiblingEndpoint\(levelEndpoint\.Value, "\/api\/monster-localization"\)/);
  assert.match(full, /QueueNetworkRequest\(\(\) => SendHttpPost\(url, json\)\)/);
  assert.match(full, /WaitForSecondsRealtime\(success \? 60f : 5f\)/);
});

const routes = {
  PostSeenMonster: 'monster-seen', PostMonsterRoster: 'roster',
  PostMonsterStatuses: 'monster-status', PostLevel: 'level',
  PostGameUiVisibility: 'tab-hidden', PostPlayerUpgrades: 'upgrades',
  PostMapValue: 'map-value', PostItemDestroyed: 'item-destroyed',
};

test('native dispatch short-circuits every bridge route before any endpoint use', () => {
  for (const [name, variant] of Object.entries(variants)) {
    for (const [handler, route] of Object.entries(routes)) {
      const body = method(variant['Plugin.cs'], handler);
      const dispatch = `if (DispatchNative("${route}", json)) yield break;`;
      assert.ok(body.includes(dispatch), `${name}: ${handler} lost native dispatch`);
      const beforeDispatch = body.slice(0, body.indexOf(dispatch));
      assert.doesNotMatch(beforeDispatch, /\b\w*endpoint\w*\b|SendHttp\w*|QueueNetworkRequest/i, `${name}: ${handler} uses HTTP before dispatch`);
      if (name === 'Full') assert.match(body.slice(body.indexOf(dispatch) + dispatch.length), /SendHttpPost\(/);
    }
    assert.match(method(variant['Plugin.cs'], 'PostVisibility'), /if \(nativeMode\) \{ nativeState.Visible = visible; yield break; \}/);
    const map = method(variant['Plugin.cs'], 'PostMapValue');
    for (const value of ['value', 'initial', 'lost']) assert.ok(map.includes(`${value}.ToString(CultureInfo.InvariantCulture)`));
    assert.match(map, /if \(goal.HasValue\)[^\n]*goal.Value.ToString\(CultureInfo.InvariantCulture\)/);
    assert.ok(map.indexOf('json += "}";') < map.indexOf('DispatchNative("map-value", json)'));
  }
});

test('project defaults to Native and conditionally excludes desktop source and compression references', () => {
  const project = read('overlay-hud/OverlayHUD.csproj');
  assert.match(project, /<NativeOnly Condition="'\$\(NativeOnly\)' == ''">true<\/NativeOnly>/);
  const group = project.match(/<PropertyGroup Condition="'\$\(NativeOnly\)' == 'true'">([\s\S]*?)<\/PropertyGroup>/);
  assert.ok(group, 'Missing native-only property group');
  assert.match(group[1], /<DefineConstants>\$\(DefineConstants\);NATIVE_ONLY<\/DefineConstants>/);
  assert.equal((project.match(/NATIVE_ONLY/g) || []).length, 1, 'Symbol must not be defined unconditionally');
  assert.match(project, /<Compile Remove="BundledAppStorage.cs" Condition="'\$\(NativeOnly\)' == 'true'"\s*\/>/);
  const compression = [...project.matchAll(/<Reference\b[^>]*Include="System\.IO\.Compression(?:\.FileSystem)?"[^>]*>/g)];
  assert.equal(compression.length, 2);
  for (const [reference] of compression) assert.match(reference, /Condition="'\$\(NativeOnly\)' != 'true'"/);
  const excludes = project.match(/<DefaultItemExcludes>([^<]+)<\/DefaultItemExcludes>/);
  assert.ok(excludes, 'Isolated build trees must not enter default Compile globs');
  for (const directory of ['bin', 'obj', 'dist']) assert.ok(excludes[1].includes(`${directory}\\**`));
});

test('release packager builds only the in-game HUD in isolated staging', () => {
  const script = read('tools/Build-Packages.ps1');
  for (const value of ['-p:NativeOnly=true', '-p:BaseIntermediateOutputPath=$intermediate', 'dist/packages/$runId',
    'EgorSalad-OverlayHUD-$version-Native.zip', 'New-FlatArchive -Stage $stage']) assert.ok(script.includes(value), value);
  assert.doesNotMatch(script, /-Full\.zip|OverlayHUD_app\.zip|npm/);
});

// Optional, read-only artifact smoke check (no build, extraction or assembly load):
// OVERLAYHUD_CHECK_PACKAGES=1 node --test tests/package-variants.test.js
// Uses Windows PowerShell (pwsh elsewhere) and versioned ZIPs in the repo root.
// Binary marker checks catch a swapped/stale Full DLL, not arbitrary IL behavior.
function inspectArchive(archivePath) {
  const script = String.raw`
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.IO.Compression
$zip = [IO.Compression.ZipFile]::OpenRead($env:OVERLAYHUD_TEST_ZIP)
try {
    $entry = $zip.GetEntry('OverlayHUD.dll')
    if ($null -eq $entry) { throw 'Missing OverlayHUD.dll' }
    $stream = $entry.Open()
    $memory = New-Object IO.MemoryStream
    try { $stream.CopyTo($memory); $bytes = $memory.ToArray() }
    finally { $stream.Dispose(); $memory.Dispose() }
    $ascii = [Text.Encoding]::UTF8.GetString($bytes)
    $hex = [BitConverter]::ToString($bytes)
    # Direct assignment avoids nesting the JSON array in Windows PowerShell 5.1.
    $markers = ConvertFrom-Json -InputObject $env:OVERLAYHUD_TEST_MARKERS
    $found = @($markers | Where-Object {
        $ascii.Contains($_) -or
        $hex.Contains([BitConverter]::ToString([Text.Encoding]::Unicode.GetBytes($_)))
    })
    $sha = [Security.Cryptography.SHA256]::Create()
    try { $hash = [BitConverter]::ToString($sha.ComputeHash($bytes)) }
    finally { $sha.Dispose() }
    [pscustomobject]@{
        Entries = @($zip.Entries | ForEach-Object { $_.FullName })
        Empty = @($zip.Entries | Where-Object { $_.Length -eq 0 } | ForEach-Object { $_.FullName })
        Markers = $found; Hash = $hash; Magic = [Text.Encoding]::ASCII.GetString($bytes, 0, 2)
    } | ConvertTo-Json -Depth 4 -Compress
} finally { $zip.Dispose() }
`;
  return JSON.parse(execFileSync(process.platform === 'win32' ? 'powershell.exe' : 'pwsh', [
    '-NoProfile', '-NonInteractive', '-EncodedCommand', Buffer.from(script, 'utf16le').toString('base64'),
  ], {
    encoding: 'utf8', timeout: 60000,
    env: { ...process.env, OVERLAYHUD_TEST_ZIP: archivePath,
      OVERLAYHUD_TEST_MARKERS: JSON.stringify([...desktopSymbols, ...desktopStrings, 'NativeHud', 'DispatchNative']) },
  }).replace(/^\uFEFF/, '').trim());
}

test('release ZIP has a native-only DLL and the seven Thunderstore files', {
  skip: process.env.OVERLAYHUD_CHECK_PACKAGES !== '1' && 'Set OVERLAYHUD_CHECK_PACKAGES=1 after packaging',
}, () => {
  const manifest = JSON.parse(read('overlay-hud/package-native/manifest.json'));
  const release = read('overlay-hud/OverlayHUD.csproj').match(/<Version>([^<]+)<\/Version>/)[1];
  assert.equal(release, manifest.version_number);
  const archive = inspectArchive(path.join(root, `EgorSalad-OverlayHUD-${release}-Native.zip`));
  const entries = ['icon.png', 'manifest.json', 'OverlayHUD.dll', 'README.md', 'CHANGELOG.md', 'LICENSE', 'THIRD_PARTY_NOTICES.md'];
  assert.deepEqual(archive.Entries.sort(), entries.sort());
  assert.deepEqual(archive.Empty, []);
  assert.equal(archive.Magic, 'MZ');
  for (const marker of ['NativeHud', 'DispatchNative']) assert.ok(archive.Markers.includes(marker), marker);
  for (const marker of [...desktopSymbols, ...desktopStrings]) assert.ok(!archive.Markers.includes(marker), marker);
});
