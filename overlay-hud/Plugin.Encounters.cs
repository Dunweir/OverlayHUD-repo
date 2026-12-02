using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace OverlayHUD
{
    public sealed partial class Plugin
    {
        private const float EncounterInterval = .25f, FallbackSightRange = 12f;
        private readonly List<EncounterTarget> encounterTargets = new List<EncounterTarget>();
        private int encounterCursor;
        private float nextEncounterCheck;

        private sealed class EncounterTarget
        {
            internal Component Parent;
            internal GameObject Root;
            internal int Id;
            internal Transform Center, Eyes;
            internal Behaviour Screen;
            internal Transform[] ScreenPoints;
            internal float ScreenRange;
            internal bool HasVision;
            internal bool PersonalDetectionReveals;
            internal HiddenCue[] HiddenEffects;
            internal Transform Body => Center != null ? Center : Root.transform;
        }

        private readonly struct HiddenCue
        {
            internal readonly ParticleSystem Particles;
            internal readonly ParticleSystemRenderer Renderer;
            internal HiddenCue(ParticleSystem particles)
            {
                Particles = particles;
                Renderer = particles != null ? particles.GetComponent<ParticleSystemRenderer>() : null;
            }
        }

        // Read live flags without looking up game members or building cache keys in the sampling loop.
        private static class EncounterFields
        {
            internal static readonly FieldInfo Spawned = Field("EnemyParent", "Spawned");
            internal static readonly FieldInfo Avatar = Field("PlayerAvatar", "instance");
            internal static readonly FieldInfo Disabled = Field("PlayerAvatar", "isDisabled");
            internal static readonly FieldInfo Spectating = Field("PlayerAvatar", "spectating");
            internal static readonly int Obstacles = LayerMask.GetMask("Default", "PhysGrabObject", "PhysGrabObjectCart",
                "PhysGrabObjectHinge", "StaticGrabObject");
            internal static readonly int AimMask = Obstacles | LayerMask.GetMask("Enemy");
            private static FieldInfo Field(string type, string name) => ResolveGameType(type)?.GetField(name,
                BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        }

        private void TrackEncounterTarget(Component parent, Component enemy)
        {
            if (IsEnemySent(enemy.gameObject.GetInstanceID())) return;
            var screen = enemy.GetComponent("EnemyOnScreen") as Behaviour;
            var vision = enemy.GetComponent("EnemyVision");
            var target = new EncounterTarget
            {
                Parent = parent, Root = enemy.gameObject, Id = enemy.gameObject.GetInstanceID(),
                Center = ReadMember(enemy, "CenterTransform") as Transform ?? enemy.transform,
                Eyes = ReadMember(vision, "VisionTransform") as Transform, HasVision = vision != null,
                PersonalDetectionReveals = screen == null || !screen.enabled || enemy.GetComponent("EnemyTick") != null,
                Screen = screen, ScreenPoints = ReadMember(screen, "points") as Transform[],
                ScreenRange = ReadMember(screen, "maxDistance") is float range ? range : 0f
            };
            var hidden = enemy.GetComponent("EnemyHidden");
            if (hidden != null)
            {
                var anim = ReadMember(hidden, "enemyHiddenAnim");
                target.HiddenEffects = Array.ConvertAll(HiddenCueFields,
                    field => new HiddenCue(ReadMember(anim, field) as ParticleSystem));
            }
            encounterTargets.Add(target);
        }

        private void RecordPersonalDetection(Component parent, int id)
        {
            if (IsEnemySent(id) || pendingEncounterIds.Contains(id)) return;
            RegisterEnemyParent(parent);
            if (!preferPlayerVisionDetection.Value)
            {
                RecordLocalEncounter(parent, id);
                return;
            }
            // Keep the existing personal encounter signal for Tick, Upscream and enemies without a sensor.
            foreach (var target in encounterTargets)
                if (target.Id == id && target.PersonalDetectionReveals)
                {
                    RecordLocalEncounter(parent, id);
                    return;
                }
        }

        private static Component LocalEncounterPlayer()
        {
            var player = EncounterFields.Avatar?.GetValue(null) as Component;
            return player == null || EncounterFields.Disabled?.GetValue(player) is true || EncounterFields.Spectating?.GetValue(player) is true
                ? null : player;
        }

        private void TickLocalEncounters()
        {
            int count = encounterTargets.Count;
            if (count == 0) return;
            float now = Time.time;
            if (now < nextEncounterCheck) return;
            // Round robin, at most one monster per frame even after a stall or when a whole pack spawns.
            float interval = EncounterInterval / count;
            nextEncounterCheck = nextEncounterCheck + interval > now ? nextEncounterCheck + interval : now + interval;
            if (encounterCursor >= count) encounterCursor = 0;
            var target = encounterTargets[encounterCursor];
            if (target.Parent == null || target.Root == null || IsEnemySent(target.Id))
            {
                encounterTargets.RemoveAt(encounterCursor);
                return;
            }
            encounterCursor++;
            if (!target.Root.activeInHierarchy || pendingEncounterIds.Contains(target.Id)
                || !(EncounterFields.Spawned?.GetValue(target.Parent) is true)) return;
            var player = LocalEncounterPlayer();
            if (player == null) return;
            if (!preferPlayerVisionDetection.Value)
            {
                // EnemyParent.playerVeryClose includes every teammate and ignores vertical distance.
                if (!target.HasVision && (player.transform.position - target.Body.position).sqrMagnitude <= 36f)
                    RecordLocalEncounter(target.Parent, target.Id);
                return;
            }
            var camera = Camera.main;
            if (camera != null && CanSeeEncounter(target, camera))
                RecordLocalEncounter(target.Parent, target.Id);
        }

        private static bool CanSeeEncounter(EncounterTarget target, Camera camera)
        {
            var origin = camera.transform.position;
            var parent = target.Parent.transform;
            if (target.HiddenEffects != null)
                return CanSeeHiddenEffects(target.HiddenEffects, camera, origin, parent);

            // EnemyOnScreen is an AI signal sampled on its own timer. Test its authored points
            // directly so a stale negative (or a not-yet-initialized player list) cannot veto a sighting.
            var body = target.Body;
            bool bodyTested = false, eyesTested = target.Eyes == body;
            float bodyRange = FallbackSightRange;
            if (target.Screen != null && target.Screen.isActiveAndEnabled)
            {
                float range = Mathf.Max(FallbackSightRange, target.ScreenRange);
                if (target.ScreenPoints == null || target.ScreenPoints.Length == 0) bodyRange = range;
                else foreach (var point in target.ScreenPoints)
                {
                    if (point == null) continue;
                    if (VisiblePoint(camera, origin, point.position, parent, range)) return true;
                    bodyTested |= point == body;
                    eyesTested |= point == target.Eyes;
                }
            }
            if (!bodyTested && VisiblePoint(camera, origin, body.position, parent, bodyRange)) return true;
            if (!eyesTested && target.Eyes != null && VisiblePoint(camera, origin, target.Eyes.position, parent, FallbackSightRange)) return true;

            // At arm's length the torso may fill the view while all point samples sit outside it.
            // Only a direct hit on this enemy counts; nearby enemies across a wall stay concealed.
            const float reach = 3f;
            return (body.position - origin).sqrMagnitude <= 36f
                && Physics.Raycast(origin, camera.transform.forward, out var hit, reach, EncounterFields.AimMask, QueryTriggerInteraction.Ignore)
                && hit.transform.IsChildOf(parent);
        }

        private static bool VisiblePoint(Camera camera, Vector3 origin, Vector3 point, Transform parent, float range)
        {
            if ((point - origin).sqrMagnitude > range * range) return false;
            var view = camera.WorldToViewportPoint(point);
            if (view.z < camera.nearClipPlane || view.x < 0 || view.x > 1 || view.y < 0 || view.y > 1) return false;
            // EnemyOnScreen uses padded screen bounds and casts only the first 12 m towards the player.
            return !Physics.Linecast(origin, point, out var hit, EncounterFields.Obstacles, QueryTriggerInteraction.Ignore)
                || hit.transform.IsChildOf(parent);
        }

        private static readonly string[] HiddenCueFields = { "particleFootstepShapeLeft", "particleFootstepShapeRight",
            "particleFootstepSmoke", "particleBreath", "particleBreathFast", "particleBreathConstant" };
        private static readonly ParticleSystem.Particle[] hiddenParticle = new ParticleSystem.Particle[1];

        private static bool CanSeeHiddenEffects(HiddenCue[] effects, Camera camera, Vector3 origin, Transform parent)
        {
            foreach (var cue in effects)
            {
                if (cue.Renderer == null || !cue.Renderer.enabled || cue.Renderer.forceRenderingOff) continue;
                var effect = cue.Particles;
                if (effect == null || !effect.gameObject.activeInHierarchy || effect.particleCount == 0) continue;
                if (effect.GetParticles(hiddenParticle, 1) == 0) continue;
                var position = hiddenParticle[0].position;
                var settings = effect.main;
                if (settings.simulationSpace == ParticleSystemSimulationSpace.Local)
                    position = effect.transform.TransformPoint(position);
                else if (settings.simulationSpace == ParticleSystemSimulationSpace.Custom && settings.customSimulationSpace != null)
                    position = settings.customSimulationSpace.TransformPoint(position);
                if (VisiblePoint(camera, origin, position, parent, FallbackSightRange)) return true;
            }
            return false;
        }
    }
}
