using System;
using UnityEngine;
using Guide = OverlayHUD.NativeHudLayout.Guide;

namespace OverlayHUD
{
    public sealed partial class Plugin
    {
        private sealed partial class HudMenu
        {
            private enum DragTarget { None, Pan, Hud, Alert }
            private const float SnapRadius = 4;
            private DragTarget drag;
            private Vector2 dragStart;
            private Rect dragBounds;
            private Guide snapX, snapY;
            private NativeMenuUI.Guides guides;

            private void CancelPreviewDrag()
            {
                drag = DragTarget.None;
                preview.PreviewHudPosition = null;
                preview.PreviewAlertOffset = null;
                guides?.Hide();
            }

            private void UpdatePreviewInput()
            {
                if (drag != DragTarget.None && !Input.GetMouseButton(0))
                {
                    if (preview.PreviewHudPosition is Vector2 position) SaveHudPosition(position);
                    if (preview.PreviewAlertOffset is Vector2 offset)
                    {
                        if (offset.x != mod.nativeAlertOffsetX.Value) mod.nativeAlertOffsetX.Value = (float)Math.Round(offset.x, 6);
                        if (offset.y != mod.nativeAlertOffsetY.Value) mod.nativeAlertOffsetY.Value = (float)Math.Round(offset.y, 6);
                    }
                    CancelPreviewDrag();
                }
                float wheel = Input.mouseScrollDelta.y;
                bool pressed = Input.GetMouseButtonDown(0);
                if (drag == DragTarget.None && wheel == 0 && !pressed) return;

                // Use the game's menu coordinates, including its UI camera and letterboxing.
                Vector2 mouse = SemiFunc.UIMouseGetLocalPositionWithinRectTransform(previewFrame);
                if (drag != DragTarget.None)
                {
                    var delta = mouse - dragStart;
                    if (drag == DragTarget.Pan)
                    {
                        zoom.Pan(delta.x, delta.y);
                        dragStart = mouse;
                    }
                    else MovePreviewObject(delta);
                    return;
                }
                if (!previewFrame.rect.Contains(mouse)) return;
                var point = mouse - previewFrame.rect.center;
                if (wheel != 0)
                {
                    zoom.Step(Math.Sign(wheel), point.x, point.y);
                    mod.menuDirty = true;
                }
                if (!pressed || zoom.Scale <= 0) return;
                var hit = new Vector2(viewport.rect.width / 2 + (point.x - zoom.X) / zoom.Scale,
                    viewport.rect.height / 2 - (point.y - zoom.Y) / zoom.Scale);
                dragStart = mouse;
                // Alerts render on top of the HUD. Empty space pans a magnified view.
                if (preview.PreviewAlertBounds.Contains(hit)) drag = DragTarget.Alert;
                else if (preview.HudBounds.Contains(hit)) drag = DragTarget.Hud;
                else if (zoom.Factor > 1) drag = DragTarget.Pan;
                if (drag != DragTarget.Hud && drag != DragTarget.Alert) return;
                dragBounds = drag == DragTarget.Alert ? preview.PreviewAlertBounds : preview.HudBounds;
                guides ??= new NativeMenuUI.Guides(viewport);
                guides.Show(zoom.Scale, Guide.None, Guide.None);
            }

            private void MovePreviewObject(Vector2 delta)
            {
                var current = drag == DragTarget.Alert ? preview.PreviewAlertBounds : preview.HudBounds;
                if (current.width <= 0 || current.height <= 0) { CancelPreviewDrag(); return; }
                // Keep the grab radius constant on the menu at every zoom level.
                float radius = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 0 : SnapRadius / zoom.Scale;
                var screen = viewport.rect;
                var x = NativeHudLayout.Snap(dragBounds.x + delta.x / zoom.Scale, screen.width, current.width, delta.x == 0 ? 0 : radius);
                var y = NativeHudLayout.Snap(dragBounds.y - delta.y / zoom.Scale, screen.height, current.height, delta.y == 0 ? 0 : radius);
                snapX = x.Guide;
                snapY = y.Guide;
                guides.Show(zoom.Scale, snapX, snapY);
                if (drag == DragTarget.Hud)
                {
                    zoom.StopFollowingHud();
                    preview.PreviewHudPosition = new Vector2(x.Position, y.Position);
                }
                else
                {
                    var origin = preview.AlertAnchor;
                    preview.PreviewAlertOffset = new Vector2(
                        delta.x == 0 ? mod.nativeAlertOffsetX.Value : AlertOffset(x, current.width, screen.width, origin.X),
                        delta.y == 0 ? mod.nativeAlertOffsetY.Value : AlertOffset(y, current.height, screen.height, origin.Y));
                }
            }

            private static float AlertOffset((float Position, Guide Guide) axis, float size, float viewport, float anchor)
            {
                // Let the renderer align each message's own width to the same safe edge.
                if (axis.Guide == Guide.Start) return -anchor;
                if (axis.Guide == Guide.End) return 1 - anchor;
                return (axis.Position + size / 2) / viewport - anchor;
            }

            private void SaveHudPosition(Vector2 position)
            {
                var screen = viewport.rect;
                var bounds = preview.HudBounds;
                if (position.x != dragBounds.x)
                {
                    string alignment = snapX == Guide.Start ? "Left" : snapX == Guide.End ? "Right" :
                        snapX == Guide.Center ? "Center" : mod.nativeAlignment.Value;
                    float offset = position.x - NativeHudLayout.HorizontalOrigin(alignment, screen.width, bounds.width);
                    if (Math.Abs(offset) > 1920)
                    {
                        float space = screen.width - bounds.width;
                        alignment = position.x < space / 4 ? "Left" : position.x > 3 * space / 4 ? "Right" : "Center";
                        offset = position.x - NativeHudLayout.HorizontalOrigin(alignment, screen.width, bounds.width);
                    }
                    mod.nativeAlignment.Value = alignment;
                    mod.nativeOffsetX.Value = (float)Math.Round(offset, 2);
                }
                if (position.y != dragBounds.y)
                {
                    float space = screen.height - bounds.height;
                    bool center = snapY == Guide.Center;
                    bool bottom = !center && position.y > space / 2;
                    mod.nativeCenterVertically.Value = center;
                    mod.nativeAnchorToBottom.Value = bottom;
                    mod.nativeOffsetY.Value = center ? 0 : (float)Math.Round(bottom ? space - position.y : position.y, 2);
                }
            }
        }
    }
}
