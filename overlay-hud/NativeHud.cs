using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

namespace OverlayHUD
{
    internal sealed partial class NativeHud : IDisposable
    {
        private readonly NativeHudState state;
        private readonly Action<string> logRenderingStatus;
        private int columns;
        private bool horizontal;
        private NativeHudOptions options;
        private NativeHudLanguage.HeaderText headerText;
        private float layoutWidth;
        private CanvasScaler scaler;
        private float requestedScale = 1, offsetX, offsetY = 50;
        private int stripColumns = 11;
        private bool showHealth = true, showRespawn = true, showUpgrades = true, showStrength = true;
        private GameObject root;
        private RectTransform panel;
        private RectTransform previewViewport;
        private NativePreviewZoom previewZoom;
        internal Rect HudBounds { get; private set; }
        internal Vector2? PreviewHudPosition;
        private NativeFontAtlas teko, roboto, robotoBold, robotoRegular;
        private CanvasGroup visibilityGroup;
        private float visibilityAlpha;
        private double displayedLevelStart = double.NaN;
        private readonly Dictionary<string, Texture2D> textures;
        private readonly bool ownsTextures;
        private readonly Dictionary<int, Tile> tiles = new Dictionary<int, Tile>();
        private float nextRefresh;

        internal NativeHud(NativeHudState state, NativeHudOptions settings, Action<string> log = null, NativeHud assets = null)
        {
            this.state = state;
            logRenderingStatus = log;
            // The editor closes before the live HUD. Reuse its decoded artwork and
            // font metrics, keeping all scene objects and animation state separate.
            ownsTextures = assets == null;
            textures = assets?.textures ?? new Dictionary<string, Texture2D>();
            try
            {
                teko = assets?.teko ?? LoadFont("teko");
                roboto = assets?.roboto ?? LoadFont("roboto");
                robotoBold = assets?.robotoBold ?? LoadFont("roboto-bold");
                robotoRegular = assets?.robotoRegular;
                Configure(settings);
                layoutWidth = NativeHudLayout.Width(horizontal, horizontal ? stripColumns : columns);
                root = new GameObject("OverlayHUD.Native", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                UnityEngine.Object.DontDestroyOnLoad(root);
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 30000;
                scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 1;
                panel = Rect("Panel", root.transform, 0, 20, layoutWidth, 180);
                panel.anchorMin = panel.anchorMax = new Vector2(.5f, 1);
                panel.pivot = new Vector2(.5f, 1);
                visibilityGroup = panel.gameObject.AddComponent<CanvasGroup>();
                visibilityGroup.blocksRaycasts = false;
                visibilityGroup.interactable = false;
                CreateHeader();
                alertLayer = StretchStyleRect("Alerts", panel);
                root.SetActive(false);
            }
            catch { Dispose(); throw; }
        }

        private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.gameObject.layer = parent.gameObject.layer;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private static NativeBitmapText Text(Transform parent, NativeFontAtlas font, float size, float x, float y, float w, float h)
        {
            var label = Rect("Text", parent, x, y, w, h).gameObject.AddComponent<NativeBitmapText>();
            label.Atlas = font;
            label.Size = size;
            label.raycastTarget = false;
            return label;
        }

        private static Color TierColor(int? tier)
        {
            switch (tier)
            {
                case 1: return new Color32(76, 175, 80, 255);
                case 2: return new Color32(33, 150, 243, 255);
                case 3: return new Color32(244, 67, 54, 255);
                default: return new Color32(223, 184, 91, 255);
            }
        }

        internal void Configure(NativeHudOptions settings)
        {
            if (ReferenceEquals(options, settings)) return;
            if (headerText == null || options.Language != settings.Language)
                headerText = new NativeHudLanguage.HeaderText(settings.Language);
            options = settings;
            if (options.GameStyle && robotoRegular == null) robotoRegular = LoadFont("roboto-regular");
            foreach (var row in alertRows) row.LaidOut = null;
            lastPositionedSequence = 0;
            nextRefresh = 0;
            requestedScale = options.Scale;
            offsetX = options.OffsetX;
            offsetY = options.OffsetY;
            columns = options.Columns;
            horizontal = options.HorizontalLayout;
            stripColumns = options.HorizontalColumns;
            showHealth = options.ShowHealth;
            showRespawn = options.ShowRespawnTimer;
            showUpgrades = options.ShowUpgrades;
            showStrength = options.ShowStrength;
        }

        // The small preview lives on the game's menu page. Full screen uses the
        // regular HUD canvas, including the player's choice of camera and effects.
        internal void SetPreviewViewport(RectTransform viewport, NativePreviewZoom zoom)
        {
            if (viewport == previewViewport) return;
            lastPositionedSequence = 0;
            previewViewport = viewport;
            previewZoom = zoom;
            var parent = viewport ? viewport : root.transform;
            panel.SetParent(parent, false);
            SetGameUIEffectsLayer(panel, parent.gameObject.layer);
        }

        private void FitToScreen()
        {
            int viewportPixelWidth = Mathf.Max(1, Mathf.RoundToInt(Screen.height * HudViewportAspect));
            float viewportScale = NativeHudLayout.ViewportScale(requestedScale, viewportPixelWidth, Screen.height);
            float scale = NativeHudLayout.FitScale(viewportScale, viewportPixelWidth, Screen.height, layoutWidth, panel.sizeDelta.y);
            scaler.referenceResolution = new Vector2(1920 / scale, 1080 / scale);
            float viewportHeight = 1080 / scale;
            float viewportWidth = viewportHeight * HudViewportAspect;
            // Unoccupied grid columns must not prevent a short row from reaching the screen edge.
            int occupied = Math.Min(tiles.Count, horizontal ? stripColumns : columns);
            float width = Math.Max(headerPanel.sizeDelta.x, occupied * (options.MonsterSize + 10) - 10);
            float height = panel.sizeDelta.y;
            float gap = (layoutWidth - 20 - width) / 2;
            float alignmentShift = options.Alignment == "Left" ? -gap : options.Alignment == "Right" ? gap : 0;
            float center = (viewportWidth - width) / 2;
            float left = PreviewHudPosition?.x ?? NativeHudLayout.HorizontalOrigin(options.Alignment, viewportWidth, width) + offsetX;
            float centerX = NativeHudLayout.ClampX(left - center, viewportWidth, width);
            float top = PreviewHudPosition?.y ?? NativeHudLayout.ClampY(offsetY, viewportHeight, height,
                options.AnchorToBottom, options.CenterVertically);
            if (!previewViewport) top += (options.AnchorToBottom ? -18 : 18) * (1 - visibilityAlpha);
            HudBounds = new Rect(center + centerX, top, width, height);
            panel.anchoredPosition = new Vector2(centerX - alignmentShift, -top);
            if (previewViewport)
            {
                var frame = ((RectTransform)previewViewport.parent).rect;
                float centerY = (viewportHeight - height) / 2 - top;
                previewZoom.Fit(frame.width, frame.height, viewportWidth, viewportHeight,
                    centerX, centerY, width, height);
                previewViewport.sizeDelta = new Vector2(viewportWidth, viewportHeight);
                previewViewport.localScale = Vector3.one * previewZoom.Scale;
                previewViewport.anchoredPosition = new Vector2(previewZoom.X, previewZoom.Y);
            }
            else ApplyGameUIEffects();
        }

        internal void Tick(float now, bool suppressed = false)
        {
            if (!previewViewport) UpdateGameUIEffects();
            UpdateAlerts(now);
            ObserveLoss(now);
            // Game UI suppression and the user's master switch must be immediate.
            if (suppressed || state.Hidden || !options.Enabled)
            {
                root.SetActive(false);
                visibilityAlpha = 0;
                nextRefresh = 0;
                return;
            }
            visibilityAlpha = options.Animations
                ? Mathf.MoveTowards(visibilityAlpha, state.Visible ? 1 : 0, Time.unscaledDeltaTime / .28f)
                : state.Visible ? 1 : 0;
            if (!state.Visible && visibilityAlpha <= 0)
            {
                root.SetActive(false);
                return;
            }
            if (!root.activeSelf) { root.SetActive(true); nextRefresh = 0; }
            visibilityGroup.alpha = visibilityAlpha;
            if (state.Visible && (now >= nextRefresh || displayedLevelStart != state.StartedAt))
            {
                nextRefresh = now + .1f;
                // Instance IDs can be reused across levels; do not crossfade stale enemies.
                if (displayedLevelStart != state.StartedAt)
                {
                    foreach (var tile in tiles.Values) UnityEngine.Object.Destroy(tile.Root.gameObject);
                    tiles.Clear();
                    displayedLevelStart = state.StartedAt;
                }
                RefreshGameStyleSources(now);
                float gridY = RefreshHeader(now);
                var ordered = options.GetVisibleMonsters(state, now);
                var displayedIds = new HashSet<int>();
                foreach (var monster in ordered) displayedIds.Add(monster.Id);
                foreach (int id in new List<int>(tiles.Keys))
                    if (!displayedIds.Contains(id))
                    {
                        UnityEngine.Object.Destroy(tiles[id].Root.gameObject);
                        tiles.Remove(id);
                    }
                int gridColumns = horizontal ? stripColumns : columns;
                float rowPitch = NativeHudLayout.MonsterRowPitch(options.MonsterSize, showHealth);
                if (options.GameStyle && showRespawn)
                    rowPitch = Math.Max(rowPitch, options.MonsterSize * 1.55f);
                if (options.GameStyle)
                {
                    float bottom = CardSize + GameDamageOffset(showHealth, options.ShowDetectionBar, options.ShowDetectionBar, showRespawn);
                    if (options.ShowDamageNumbers) bottom += GameTileTextSize;
                    rowPitch = Math.Max(rowPitch, (bottom + 6) * options.MonsterSize / CardSize);
                }
                for (int index = 0; index < ordered.Count; index++)
                {
                    var monster = ordered[index];
                    bool created = !tiles.TryGetValue(monster.Id, out Tile tile);
                    if (created) tiles.Add(monster.Id, tile = CreateTile(now));
                    int rowCount = Math.Min(gridColumns, ordered.Count - index / gridColumns * gridColumns);
                    float rowWidth = rowCount * (options.MonsterSize + 10) - 10;
                    float rowX = options.Alignment == "Left" ? 10 : options.Alignment == "Right" ? layoutWidth - 10 - rowWidth : (layoutWidth - rowWidth) / 2;
                    tile.TargetPosition = new Vector2(rowX + index % gridColumns * (options.MonsterSize + 10),
                        -gridY - index / gridColumns * rowPitch);
                    tile.Root.localScale = Vector3.one * (options.MonsterSize / NativeHudLayout.MonsterSize);
                    if (created) tile.Position = tile.TargetPosition;
                    UpdateTile(tile, monster, now, created);
                }
                int rows = (ordered.Count + gridColumns - 1) / gridColumns;
                panel.sizeDelta = new Vector2(layoutWidth, gridY + rows * rowPitch);
            }
            AnimateHeader(Time.unscaledDeltaTime);
            Animate(now);
            FitToScreen();
            PositionAlerts(now);
            AnimateLoss(now);
        }

        private Texture2D Icon(string name)
        {
            string key = (name ?? "new").ToLowerInvariant();
            switch (key)
            {
                case "peeper": case "peepers": key = "eye_monster"; break;
                case "bangers": key = "banger"; break;
                case "animals": key = "animal"; break;
                case "upscreams": key = "upscream"; break;
                case "bowties": key = "bowtie"; break;
                case "mentalists": key = "mentalist"; break;
                case "spewers": key = "spewer"; break;
                case "gnomes": key = "gnome"; break;
                case "chef": case "chefs": key = "chef_frog"; break;
                case "clown": key = "clown_beamer"; break;
                case "shadow child": key = "shadow_child"; break;
                case "apex predator": key = "apex_predator"; break;
                case "pony": key = "snatcher"; break;
            }
            if (!HasResource(key + ".png")) key = "new";
            if (options.LegacyIcons && key != "new" && key != "unknown" && HasResource("legacy-" + key + ".png")) key = "legacy-" + key;
            return Texture(key + ".png");
        }

        private NativeFontAtlas LoadFont(string name)
        {
            var atlas = JsonConvert.DeserializeObject<NativeFontAtlas>(System.Text.Encoding.UTF8.GetString(Read(name + "-atlas.json")));
            atlas.Texture = Texture(name + "-atlas.png");
            atlas.Index = new Dictionary<int, NativeGlyph>();
            foreach (var glyph in atlas.glyphs) atlas.Index.Add(glyph.code, glyph);
            return atlas;
        }

        private Texture2D Texture(string name)
        {
            if (textures.TryGetValue(name, out var texture)) return texture;
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            // Bind Unity 6's netstandard 2.1 image API at runtime; the plugin is net472.
            try
            {
                var conversion = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule", true);
                var loadImage = conversion.GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) });
                if (loadImage == null || !(bool)loadImage.Invoke(null, new object[] { texture, Read(name), true }))
                    throw new InvalidDataException("Cannot decode native HUD asset " + name);
                texture.name = name;
                texture.filterMode = FilterMode.Trilinear;
                if (name.StartsWith("upgrade-", StringComparison.Ordinal))
                    texture.mipMapBias = -.65f;
                texture.wrapMode = TextureWrapMode.Clamp;
                textures.Add(name, texture);
                return texture;
            }
            catch { UnityEngine.Object.Destroy(texture); throw; }
        }

        private static string ResourceName(string name) => "OverlayHUD.NativeAssets." + name;
        private static bool HasResource(string name) => Assembly.GetExecutingAssembly().GetManifestResourceInfo(ResourceName(name)) != null;
        private static byte[] Read(string name)
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName(name)))
            using (var memory = new MemoryStream())
            {
                if (stream == null) throw new FileNotFoundException("Missing native HUD resource " + name);
                stream.CopyTo(memory);
                return memory.ToArray();
            }
        }

        public void Dispose()
        {
            if (previewViewport && panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            if (root != null) UnityEngine.Object.Destroy(root);
            ClearEmojiTextures();
            if (filteredBoxIcon != null) UnityEngine.Object.Destroy(filteredBoxIcon);
            if (!ownsTextures) return;
            foreach (var texture in textures.Values) UnityEngine.Object.Destroy(texture);
            textures.Clear();
        }
    }

    // Rounded fill also serves as the stencil mask for monster artwork.
    public sealed class NativeRoundedPanel : MaskableGraphic
    {
        internal float Radius = 9;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            if (rect.width <= 0 || rect.height <= 0) return;
            float radius = Mathf.Min(Radius, Mathf.Min(rect.width, rect.height) / 2);
            mesh.AddVert(rect.center, color, Vector2.zero);
            const int steps = 12;
            const int count = 4 * (steps + 1);
            float feather = 1f / Mathf.Max(.01f, canvas != null ? canvas.scaleFactor : 1);
            for (int ring = 0; ring < 2; ring++)
            {
                Color tint = color;
                if (ring == 1) tint.a = 0;
                for (int corner = 0; corner < 4; corner++)
                {
                    float cx = corner == 0 || corner == 3 ? rect.xMax - radius : rect.xMin + radius;
                    float cy = corner < 2 ? rect.yMax - radius : rect.yMin + radius;
                    for (int step = 0; step <= steps; step++)
                    {
                        float angle = (corner * 90 + step * 90f / steps) * Mathf.Deg2Rad;
                        mesh.AddVert(new Vector3(cx + Mathf.Cos(angle) * (radius + ring * feather),
                            cy + Mathf.Sin(angle) * (radius + ring * feather)), tint, Vector2.zero);
                    }
                }
            }
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                mesh.AddTriangle(0, i + 1, next + 1);
                mesh.AddTriangle(i + 1, count + i + 1, count + next + 1);
                mesh.AddTriangle(i + 1, count + next + 1, next + 1);
            }
        }
    }

    internal sealed class NativeGlyph
    {
        public int code { get; set; }
        public int x { get; set; }
        public int y { get; set; }
        public int width { get; set; }
        public int height { get; set; }
        public int left { get; set; }
        public int top { get; set; }
        public float advance { get; set; }
    }
    internal sealed class NativeFontAtlas
    {
        public float size { get; set; }
        public float lineTop { get; set; }
        public float lineBottom { get; set; }
        public NativeGlyph[] glyphs { get; set; }
        [JsonIgnore] internal Texture2D Texture;
        [JsonIgnore] internal Dictionary<int, NativeGlyph> Index;

        internal bool Covers(string text)
        {
            foreach (char c in text)
                if (!Index.ContainsKey(c)) return false;
            return true;
        }
    }

    // One UI mesh per label, with embedded glyphs rather than OS font fallback.
    public sealed class NativeBitmapText : MaskableGraphic
    {
        internal NativeFontAtlas Atlas;
        internal float Size;
        internal bool Centered;
        private string value = "";
        private int visibleCharacters = int.MaxValue;
        internal int VisibleCharacters
        {
            set { if (visibleCharacters != value) { visibleCharacters = value; SetVerticesDirty(); } }
        }
        internal string Value
        {
            set { if (this.value == value) return; this.value = value; SetVerticesDirty(); }
        }
        public override Texture mainTexture => Atlas?.Texture;
        internal float Measure(string text)
        {
            float advance = 0;
            foreach (char c in text)
                advance += (Atlas.Index.TryGetValue(c, out var glyph) ? glyph : Atlas.Index['?']).advance;
            return advance * Size / Atlas.size;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (Atlas == null) return;
            float scale = Size / Atlas.size;
            float totalAdvance = Measure(value) / scale;
            if (totalAdvance > 0) scale = Mathf.Min(scale, rectTransform.rect.width / totalAdvance);
            var bounds = rectTransform.rect;
            float x = bounds.xMin + (Centered ? (bounds.width - totalAdvance * scale) / 2f : 0);
            float baseline = NativeHudLayout.TextBaseline(bounds.center.y, Atlas.lineTop, Atlas.lineBottom, scale);
            int count = 0;
            foreach (char c in value)
            {
                if (count++ >= visibleCharacters) break;
                if (!Atlas.Index.TryGetValue(c, out var glyph)) glyph = Atlas.Index['?'];
                float left = x + glyph.left * scale;
                float top = baseline - glyph.top * scale;
                float right = left + glyph.width * scale;
                float bottom = top - glyph.height * scale;
                float u = (float)glyph.x / Atlas.Texture.width;
                float v = 1f - (float)glyph.y / Atlas.Texture.height;
                float u2 = (float)(glyph.x + glyph.width) / Atlas.Texture.width;
                float v2 = 1f - (float)(glyph.y + glyph.height) / Atlas.Texture.height;
                int start = mesh.currentVertCount;
                mesh.AddVert(new Vector3(left, bottom), color, new Vector2(u, v2));
                mesh.AddVert(new Vector3(left, top), color, new Vector2(u, v));
                mesh.AddVert(new Vector3(right, top), color, new Vector2(u2, v));
                mesh.AddVert(new Vector3(right, bottom), color, new Vector2(u2, v2));
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start + 2, start + 3, start);
                x += glyph.advance * scale;
            }
        }
    }
}
