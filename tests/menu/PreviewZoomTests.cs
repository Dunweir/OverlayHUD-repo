using UnityEngine;

namespace OverlayHUD;

public sealed partial class Plugin
{
    private static bool Close(float a, float b) => Math.Abs(a - b) < .001f;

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
        Input.Pressed = Input.Held = true;
        Frame();
        SemiFunc.Mouse = new(228, 246);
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
