using UnityEngine;
using Guide = OverlayHUD.NativeHudLayout.Guide;

namespace OverlayHUD;

public sealed partial class Plugin
{
    private static bool Close(float a, float b) => Math.Abs(a - b) < .001f;

    private void TestHudDrag()
    {
        var preview = NativeHud.Preview;
        var zoom = preview.Zoom;
        Vector2 At(float x, float y) => new(178 + zoom.X + (x - 960) * zoom.Scale,
            188 + zoom.Y + (540 - y) * zoom.Scale);
        void Grab()
        {
            var center = preview.HudBounds.center;
            SemiFunc.Mouse = At(center.x, center.y);
            Input.Held = Input.Pressed = true;
            Frame();
            Check(NativeMenuUI.VisibleGuides.HasValue, "Missing safe area when grabbing the HUD");
        }
        void Release()
        {
            var bounds = preview.HudBounds;
            Input.Held = false;
            Frame();
            Check(!NativeMenuUI.VisibleGuides.HasValue && !preview.PreviewHudPosition.HasValue &&
                Close(preview.HudBounds.x, bounds.x) && Close(preview.HudBounds.y, bounds.y),
                "HUD jumped on release or kept the drag overlay");
        }
        string before = File.ReadAllText(Config.ConfigFilePath);
        Grab();
        Release();
        Check(nativePreset.Value == "Default", "A click changed the preset");
        Grab();
        SemiFunc.Mouse = At(383, 950);
        Frame();
        Check(NativeMenuUI.VisibleGuides == (Guide.Start, Guide.End) && preview.HudBounds.x == 20 &&
            preview.HudBounds.y == 860 && before == File.ReadAllText(Config.ConfigFilePath),
            "Corner snap changed the config during drag or missed a guide");
        Release();
        Check(nativeAlignment.Value == "Left" && nativeOffsetX.Value == 0 && nativeOffsetY.Value == 20 &&
            nativeAnchorToBottom.Value && nativePreset.Value == "Custom", "Bottom-left anchor was not saved");
        Grab();
        SemiFunc.Mouse = At(949, 550);
        Frame();
        Check(NativeMenuUI.VisibleGuides == (Guide.Center, Guide.Center), "Missing centre guide");
        Release();
        Check(nativeAlignment.Value == "Center" && nativeCenterVertically.Value && nativeOffsetY.Value == 0 &&
            !nativeAnchorToBottom.Value, "Centre anchor was not saved");
        Grab();
        Input.Shift = true;
        SemiFunc.Mouse = At(972, 532);
        Frame();
        Check(NativeMenuUI.VisibleGuides == (Guide.None, Guide.None) && Close(preview.HudBounds.center.x, 972) &&
            Close(preview.HudBounds.center.y, 532), "Shift did not bypass snapping");
        Input.Shift = false;
        SemiFunc.Mouse = At(1600, 60);
        Frame();
        Check(NativeMenuUI.VisibleGuides == (Guide.End, Guide.Start), "Top-right snap failed");
        Release();
        Check(nativeAlignment.Value == "Right" && nativeOffsetY.Value == 20 && !nativeCenterVertically.Value &&
            !nativeAnchorToBottom.Value, "Top-right anchor was not saved");
        Click("Default");
        Click("+", zoomButton: true);
        Click("+", zoomButton: true);
        Grab();
        SemiFunc.Mouse = At(1080, 245);
        Frame();
        Check(Close(preview.HudBounds.center.x, 1080) && Close(preview.HudBounds.center.y, 245) &&
            Close(zoom.X, 0) && Close(zoom.Y, -81), "Zoomed drag lost the cursor");
        Release();
        Check(nativeOffsetX.Value == 120 && nativeOffsetY.Value == 145, "Zoom leaked into saved HUD position");
        Click("2x");
        Click("Default");
    }

    private void TestAlertControls()
    {
        var preview = NativeHud.Preview;
        foreach (var preset in new[] { "Fair", "Only Level", "Legacy", "Default" })
        {
            Click(preset);
            Check(!preview.Options.ShowDestroyedItemAlerts, $"{preset} enabled broken item alerts");
        }
        Click("Effects");
        Click("Off");
        Check(preview.Options.ShowDestroyedItemAlerts && nativePreset.Value == "Custom", "Alert toggle failed");
        Click("HUD");
        Check(preview.Options.AnchorAlertsToScreen, "Screen anchor not applied");
        Input.Shift = true;
        Click("-", 0);
        Input.Shift = false;
        Click("+", 1);
        Check(Close(preview.Options.AlertOffsetX, -.1f) && Close(preview.Options.AlertOffsetY, .01f),
            "Alert controls did not move the preview");
        Click("-10%");
        Click("1%");
        Check(preview.Options.AlertOffsetX == 0 && preview.Options.AlertOffsetY == 0, "Alert offset reset failed");

        void Drag(float x, float y, float dx, float dy)
        {
            string before = File.ReadAllText(Config.ConfigFilePath);
            SemiFunc.Mouse = new(x, y);
            Input.Held = Input.Pressed = true;
            Frame();
            SemiFunc.Mouse = new(x + dx, y + dy);
            Frame();
            Check(preview.PreviewAlertOffset.HasValue && before == File.ReadAllText(Config.ConfigFilePath),
                "Drag missed the alert or rewrote settings before release");
            Input.Held = false;
            Frame();
        }
        Drag(178, 188, 28.8f, 16.2f);
        Check(Close(nativeAlertOffsetX.Value, .1f) && Close(nativeAlertOffsetY.Value, -.1f),
            "Wrong position after drag at 1x");
        Click("+", zoomButton: true);
        Click("+", zoomButton: true);
        // The zoomed sample pans upwards in HUD space, so include the preview's Y offset.
        Drag(178 + 57.6f, 188 - 81 + 32.4f, -57.6f, -32.4f);
        Check(Close(nativeAlertOffsetX.Value, 0) && Close(nativeAlertOffsetY.Value, 0) &&
            Close(preview.Zoom.X, 0) && Close(preview.Zoom.Y, -81), "Zoomed drag panned instead of moving the alert");
        Click("2x");
        // Put the alert on the HUD. The topmost row must keep its own drag target.
        nativeAlertOffsetY.Value = -.36f;
        Frame();
        Drag(178, 246, 117, -130);
        Check(Close(preview.PreviewAlertBounds.x, 1600) && Close(preview.PreviewAlertBounds.y, 1023) &&
            preview.HudBounds.x == 610 && preview.HudBounds.y == 50, "Alert corner snap moved the HUD or missed its safe area");
        Click("Presets");
        Click("Default");
        Check(!preview.Options.ShowDestroyedItemAlerts && !preview.Options.AnchorAlertsToScreen,
            "Default retained custom alert settings");
    }

    private void TestZoom()
    {
        var zoom = NativeHud.Preview.Zoom;
        var config = File.ReadAllText(Config.ConfigFilePath);
        var layout = GetNativeOptions();
        Check(zoom.Factor == 1 && Close(zoom.Scale, .15f) && zoom.X == 0 && zoom.Y == 0, "Incorrect initial fit");

        void Wheel(float x, float y, float amount)
        {
            SemiFunc.Mouse = new(x, y);
            Input.mouseScrollDelta = new(0, amount);
            Frame();
        }

        Wheel(325, 210, 1);
        MenuPageTwoOptions.instance = true;
        Wheel(198, 246, 1);
        MenuPageTwoOptions.instance = false;
        Check(zoom.Factor == 1, "Zoomed outside preview or through a popup");

        // The frame centre is (178,188). A point on the top-centre sample should stay under the pointer.
        Wheel(198, 246, 1);
        Check(zoom.Factor == 1.5f && Close(zoom.X, -10) && Close(zoom.Y, -29), "Wheel lost cursor focus");
        Click("+", zoomButton: true);
        Check(zoom.Factor == 2 && Close(zoom.Scale, .3f) && Close(zoom.Y, -81), "Button lost top-anchored HUD");
        SemiFunc.Mouse = new(198, 170); // Grab empty space below the HUD to pan.
        Input.Pressed = Input.Held = true;
        Frame();
        SemiFunc.Mouse = new(228, 170);
        Frame();
        Check(Close(zoom.X, 30), "Dragging did not move preview");
        Input.Held = false;
        SemiFunc.Mouse = new(130, 170);
        Frame();
        Check(Close(zoom.X, 30), "Dragging continued after release");
        Click("Monsters");
        Click("Full screen");
        Wheel(178, 200, -1);
        Check(NativeHud.Preview.Viewport == null && zoom.Factor == 2, "Zoom applied in full screen");
        Frame(back: true);
        Check(NativeHud.Preview.Viewport != null && Close(zoom.X, 30) && zoom.Factor == 2, "Lost zoom on return");
        Click("Presets");
        Click("-", zoomButton: true);
        Check(zoom.Factor == 1.5f, "Zoom out button failed");
        for (int i = 0; i < 7; i++) Wheel(40, 110, 1);
        Check(zoom.Factor == 4 && !Visible.Single(b => b.Caption == "+").Enabled, "Missing zoom upper bound");
        Click("4x");
        Wheel(150, 200, -1);
        Check(zoom.Factor == 1 && zoom.X == 0 && zoom.Y == 0 && !Visible.Single(b => b.Caption == "-").Enabled,
            "Reset left stale zoom or pan");
        Check(ReferenceEquals(layout, GetNativeOptions()) && nativePreset.Value == "Default" &&
            config == File.ReadAllText(Config.ConfigFilePath) && nativeHud.Zoom == null,
            "Preview zoom modified the HUD, preset or config");

        foreach (float width in new[] { 1440f, 1920f, 2560f })
        foreach (float x in new[] { -width / 2 + 370, 0, width / 2 - 370 })
        foreach (float y in new[] { -420f, 0, 420f })
        {
            var view = new NativePreviewZoom();
            for (int i = 0; i <= 6; i++)
            {
                view.Fit(288, 162, width, 1080, x, y, 700, 200);
                Check(Math.Abs(view.X + x * view.Scale) <= 144 && Math.Abs(view.Y + y * view.Scale) <= 81,
                    "Zoom missed the sample on a non-default screen or anchor");
                view.Step(1);
            }
            view.Pan(-10000, 10000);
            view.Fit(288, 162, width, 1080, x, y, 700, 200);
            Check(Math.Abs(view.X) <= (width * view.Scale - 288) / 2 + .001f &&
                Math.Abs(view.Y) <= (1080 * view.Scale - 162) / 2 + .001f, "Dragged past virtual screen");
            Check(Math.Abs(view.X + x * view.Scale) < 144 + 350 * view.Scale &&
                Math.Abs(view.Y + y * view.Scale) < 81 + 100 * view.Scale, "Dragged HUD entirely out of view");
        }
    }
}
