using System;

namespace OverlayHUD
{
    // Private sample data for the editor. Never dispatch events to the running game,
    // the network or the timestamp writer, even when the editor opens mid-level.
    internal sealed class NativeHudPreview
    {
        internal readonly NativeHudState State = new NativeHudState();
        private readonly double start;
        private double nextAlert;

        internal NativeHudPreview(double now)
        {
            start = now;
            State.Apply("level", "{\"level\":7}", now - 194);
            State.Apply("map-value", "{\"value\":42500,\"lost\":2800}", now);
            State.CosmeticBoxes = new NativeCosmeticBoxes(6, 0);
            for (int i = 0; i < NativeCosmeticBoxes.Rarities; i++) State.CosmeticBoxes.Add(i);
            State.Apply("upgrades", @"{
                'strength':4, 'range':2, 'extraJump':2, 'tumbleLaunch':1, 'tumbleWings':1,
                'health':3, 'stamina':5, 'mapPlayerCount':1, 'deathHeadBattery':2,
                'crouchRest':1, 'tumbleClimb':1, 'sprintSpeed':3
            }", now);
            State.Apply("roster", @"{'monsters':[
                {'id':1,'name':'Banger','tier':1,'health':10,'maxHealth':10,'strength':10,'strengthForceMax':10},
                {'id':2,'name':'Banger','tier':1,'health':10,'maxHealth':10},
                {'id':3,'name':'Banger','tier':1,'health':10,'maxHealth':10},
                {'id':4,'name':'Animal','tier':1,'alive':false},
                {'id':5,'name':'Rugrat','tier':1,'health':60,'maxHealth':60,'alive':false,'respawnRemaining':87},
                {'id':6,'name':'Bowtie','tier':2,'health':100,'maxHealth':100,'playerClose':true,'strength':24,'strengthForceMax':10},
                {'id':7,'name':'Reaper','tier':3},
                {'id':8,'name':'Headman','tier':3,'health':88,'maxHealth':120,'detection':100,'strength':'impossible'}
            ]}", now);
            foreach (int id in new[] { 1, 5, 6, 8 }) State.Apply("monster-seen", "{'id':" + id + "}", now);
        }

        internal void Advance(double now, string language, bool showAlerts)
        {
            double elapsed = now - start;
            var target = State.Monsters[6];
            target.Health = 100 - 20 * (int)(elapsed % 8 / 2);
            target.Detection = (int)Math.Min(100, 25 * (elapsed % 6));
            var dead = State.Monsters[5];
            if (dead.RespawnAt <= now) dead.RespawnAt = now + dead.RespawnDuration;
            if (!showAlerts)
            {
                nextAlert = 0;
                return;
            }
            // Keep a single example available for positioning, even just after enabling alerts.
            if (now >= nextAlert)
            {
                nextAlert = now + NativeAlertLifetime.ShowDuration;
                State.Apply("item-destroyed", "{'player':'Alex','item':'Vase'}", now);
            }
            State.DestroyedItems[State.DestroyedItems.Count - 1].Item = NativeHudLanguage.Text(language, "Vase");
        }
    }
}
