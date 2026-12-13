using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace OverlayHUD
{
    public sealed partial class Plugin
    {
        private float nextCosmeticBoxRefresh;
        private bool cosmeticBoxReadFailed;
        private FieldInfo cosmeticDirector, cosmeticRoster, cosmeticRarity, cosmeticBody, cosmeticDead;

        private void RefreshCosmeticBoxes(float now)
        {
            if (cosmeticBoxReadFailed || now < nextCosmeticBoxRefresh) return;
            nextCosmeticBoxRefresh = now + .2f;
            try
            {
                if (cosmeticDirector == null)
                {
                    var directorType = ResolveGameType("RoundDirector");
                    var boxType = ResolveGameType("CosmeticWorldObject");
                    cosmeticDirector = directorType?.GetField("instance");
                    cosmeticRoster = directorType?.GetField("cosmeticWorldObjects");
                    cosmeticRarity = boxType?.GetField("rarity");
                    cosmeticBody = boxType?.GetField("physGrabObject", BindingFlags.NonPublic | BindingFlags.Instance);
                    cosmeticDead = cosmeticBody?.FieldType.GetField("dead");
                    if (cosmeticDirector == null || cosmeticRoster == null || cosmeticRarity == null)
                        throw new MissingFieldException("RoundDirector.cosmeticWorldObjects / CosmeticWorldObject.rarity");
                }
                var director = cosmeticDirector.GetValue(null) as Component;
                var roster = director != null ? cosmeticRoster.GetValue(director) as IList : null;
                if (roster == null) return;

                // Both host and clients register boxes on Start. Delivery destroys the
                // object but leaves its Unity-null slot. Entering the quota alone does not.
                var sample = new NativeCosmeticBoxes(roster.Count, nativeState.CosmeticBoxes.Total);
                for (int i = 0; i < roster.Count; i++)
                {
                    var box = roster[i] as Component;
                    if (box == null) continue;
                    // A broken object can stay alive while a player is still holding it.
                    var body = cosmeticBody?.GetValue(box) as Component;
                    if (body != null && cosmeticDead?.GetValue(body) is bool dead && dead) continue;
                    sample.Add(Convert.ToInt32(cosmeticRarity.GetValue(box)));
                }
                nativeState.CosmeticBoxes = sample;
            }
            catch (Exception error)
            {
                cosmeticBoxReadFailed = true;
                nativeState.CosmeticBoxes = default;
                Logger.LogWarning("Cosmetic box counter unavailable: " + error.Message);
            }
        }
    }
}
