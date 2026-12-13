using System;
using System.Collections.Generic;

namespace CloudClimber
{
    public class FlyingEnemy
    {
        public float x, y, baseY, phase, warningUntil;
        public int side;
        public bool spawned;
    }

    // These rules use the same fixed-step loop, world coordinates and heart system as the original game.
    public partial class ClimbGame
    {
        public const float SpringSpeed = JumpSpeed * 1.55f, LightRadius = 270;
        public readonly List<FlyingEnemy> enemies = new List<FlyingEnemy>();
        public float horizontalVelocity, darkness, lavaY = -90, highestY = 81;
        public bool OnIce { get { return grounded && clouds[standing].active && clouds[standing].kind == CloudKind.Ice; } }
        public float LavaSpeed { get { return 7 + level * .18f + Math.Min(4, time / 120); } }
        public int EnemyInterval { get { return level >= 22 ? 6 : level >= 12 ? 8 : 12; } }

        void GenerateSurvival()
        {
            horizontalVelocity = WalkSpeed;
            for (int i = 3; i < clouds.Count - 1; i++)
            {
                var c = clouds[i];
                if (c.kind != CloudKind.Soft || i == clouds.Count / 2) continue;
                if (level >= 2 && i % 9 == 5) c.kind = CloudKind.Spring;
                else if (level >= 3 && i % 7 == 0) c.kind = CloudKind.Ice;
            }
            if (level < 4) return;
            int next = 6;
            for (int i = 6; i < clouds.Count - 2; i++)
            {
                if (i < next || !SafeEnemyCloud(clouds[i]) || !SafeEnemyCloud(clouds[i + 1])) continue;
                enemies.Add(new FlyingEnemy { baseY = clouds[i].y + 56, y = clouds[i].y + 56,
                    phase = i * 1.73f + level, side = enemies.Count % 2 });
                next = i + EnemyInterval;
            }
        }
        static bool SafeEnemyCloud(Cloud c) { return c.kind == CloudKind.Soft || c.kind == CloudKind.Moving || c.kind == CloudKind.Ice; }

        void ReplaceCloud(Cloud c)
        {
            int index = clouds.IndexOf(c);
            c.kind = (index / 4 + level) % 2 == 0 ? CloudKind.Moving : CloudKind.Soft;
            c.touched = -1; c.active = true; c.respawnAt = -1; c.replacements++; c.replacedAt = time;
            c.origin = c.x;
            if (c.kind == CloudKind.Moving) c.origin -= (float)Math.Sin(time * (1 + level * .025f) + c.phase) * 42;
            Notify(c.kind == CloudKind.Moving ? "Pop! A moving cloud returned." : "Pop! A still cloud returned.");
        }
        void ActivateSpring(Cloud c)
        {
            if (time - c.springAt < .3f) return;
            c.springAt = time; vy = SpringSpeed; grounded = false; jumpBuffer = 0; jumpGraceUntil = -1;
            // A spring does not consume the separately collected lightning charge.
            if (OnEvent != null) OnEvent("spring");
        }
        float HorizontalSpeed(float dt, float target)
        {
            if (!OnIce) { horizontalVelocity = target; return target; }
            // Low acceleration makes reversing direction take time on ice.
            float change = target - horizontalVelocity;
            horizontalVelocity += Math.Max(-65 * dt, Math.Min(65 * dt, change));
            return horizontalVelocity;
        }
        public float DarknessTarget(float height)
        {
            if (level < 10 || height < 60 + 8 * 112) return 0;
            float phase = ((height - 60 - 8 * 112) / 112) % 14;
            int span = level >= 26 ? 6 : level >= 20 ? 5 : 3;
            return phase >= 5 && phase < 5 + span ? 1 : 0;
        }
        void StepSurvival(float dt)
        {
            highestY = Math.Max(highestY, y);
            float targetDarkness = DarknessTarget(y);
            darkness += Math.Max(-dt * .75f, Math.Min(dt * .75f, targetDarkness - darkness));
            if (time > 7)
            {
                // Independent world-space rise: jumps, altitude and camera never pull lava upward.
                lavaY += LavaSpeed * dt;
            }
            foreach (var enemy in enemies)
            {
                float wave = (float)Math.Sin(time * (.7f + level * .015f) + enemy.phase) * 42
                    + (float)Math.Sin(time * .37f + enemy.phase * 2) * 12;
                enemy.x = enemy.side == 0 ? 90 + wave : 450 - wave;
                enemy.y = enemy.baseY + (float)Math.Sin(time * .8f + enemy.phase) * 9;
                if (!enemy.spawned && enemy.y <= y + 340 && enemy.y >= cameraY - 100)
                {
                    float dx = enemy.x - x, dy = enemy.y - y;
                    if (dx * dx + dy * dy > 150 * 150) { enemy.spawned = true; enemy.warningUntil = time + .8f; }
                }
            }
        }
        bool CheckSurvivalDamage()
        {
            if (won || lost) return false;
            if (CheckLavaDamage()) return true;
            if (time < shieldUntil) return false;
            foreach (var enemy in enemies)
            {
                if (!enemy.spawned || time < enemy.warningUntil) continue;
                float dx = enemy.x - x, dy = enemy.y - y;
                if (dx * dx + dy * dy < 34 * 34) { Hurt(); return true; }
            }
            return false;
        }
        bool CheckLavaDamage()
        {
            if (won || lost || y - Radius > lavaY) return false;
            lost = true; scaredUntil = time + 2; Notify("The rising lava caught you!"); return true;
        }
    }
}
