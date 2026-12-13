using System;
using System.Collections.Generic;

namespace CloudClimber
{
    public enum CloudKind { Soft, Moving, Fading, Ember, Thunder, Spring, Ice }
    public enum PickupKind { Coin, Boost, Rescue }
    [Serializable] public class CharacterOutfit
    {
        public bool[] purchased = new bool[15];
        public int[] slots = new int[5];
        public void Repair()
        {
            if (purchased == null || purchased.Length != 15) purchased = new bool[15];
            if (slots == null || slots.Length != 5) slots = new int[5];
            for (int c = 0; c < 5; c++)
            {
                purchased[c * 3] = true;
                if (slots[c] < 0 || slots[c] > 2 || !purchased[c * 3 + slots[c]]) slots[c] = 0;
            }
        }
    }
    [Serializable] public class Progress
    {
        public int coins, highestLevel = 1, equipped;
        public bool[] owned = CreateOwned();
        public int hat, shoes, necklace, bracelet, eyewear;
        public CharacterOutfit[] outfits = CreateOutfits();
        public int quality = 1;
        public bool music = true, sound = true, reducedMotion;
        public int controlMode; // 0 automatic, 1 computer, 2 phone
        public void ResetAdventure()
        {
            coins = 0; highestLevel = 1; equipped = 0;
            owned = new bool[Prices.Length]; owned[0] = true;
            hat = shoes = necklace = bracelet = eyewear = 0;
            outfits = CreateOutfits();
        }
        public static readonly int[] Prices = { 0, 80, 140, 220, 320, 480, 180, 260, 550, 600, 360, 420, 650, 720, 800, 880, 960, 1100 };
        public static readonly int[] AccessoryPrices = { 0, 45, 110, 0, 35, 85, 0, 55, 130, 0, 30, 70, 0, 65, 150 };
        static bool[] CreateOwned() { var result = new bool[Prices.Length]; result[0] = true; return result; }
        static CharacterOutfit[] CreateOutfits()
        {
            var result = new CharacterOutfit[Prices.Length];
            for (int i = 0; i < result.Length; i++) { result[i] = new CharacterOutfit(); result[i].Repair(); }
            return result;
        }
        public CharacterOutfit OutfitFor(int character)
        {
            if (character < 0 || character >= owned.Length || !owned[character] || outfits == null || character >= outfits.Length) return null;
            return outfits[character];
        }
        public bool BuyOrEquipAccessory(int character, int category, int variant)
        {
            if (category < 0 || category >= 5 || variant < 0 || variant > 2) return false;
            var outfit = OutfitFor(character); if (outfit == null) return false;
            int item = category * 3 + variant;
            if (!outfit.purchased[item])
            {
                if (coins < AccessoryPrices[item]) return false;
                coins -= AccessoryPrices[item]; outfit.purchased[item] = true;
            }
            outfit.slots[category] = variant; return true;
        }
        public bool EquipOrBuy(int index)
        {
            if (index < 0 || index >= Prices.Length) return false;
            if (!owned[index]) { if (coins < Prices[index]) return false; coins -= Prices[index]; owned[index] = true; }
            equipped = index; return true;
        }
        public void Repair()
        {
            if (owned == null || owned.Length != Prices.Length)
            {
                var expanded = new bool[Prices.Length];
                if (owned != null) Array.Copy(owned, expanded, Math.Min(owned.Length, expanded.Length));
                owned = expanded;
            }
            owned[0] = true; coins = Math.Max(0, coins); highestLevel = Math.Max(1, Math.Min(30, highestLevel));
            var expandedOutfits = CreateOutfits();
            if (outfits != null)
                for (int i = 0; i < Math.Min(outfits.Length, expandedOutfits.Length); i++)
                    if (outfits[i] != null && owned[i]) { outfits[i].Repair(); expandedOutfits[i] = outfits[i]; }
            outfits = expandedOutfits;
            equipped = Math.Max(0, Math.Min(Prices.Length - 1, equipped)); if (!owned[equipped]) equipped = 0;
            quality = Math.Max(0, Math.Min(2, quality));
            controlMode = Math.Max(0, Math.Min(2, controlMode));
            // Old free, shared accessories are retired. Paid outfits belong to each character.
            hat = shoes = necklace = bracelet = eyewear = 0;
        }
    }
    // Selection state is deliberately separate from the saved, paid outfit.
    public class AccessoryPreview
    {
        public readonly int character;
        public int category = -1, variant;
        public AccessoryPreview(int character) { this.character = character; }
        public bool Select(Progress progress, int selectedCategory, int selectedVariant)
        {
            if (progress.OutfitFor(character) == null || selectedCategory < 0 || selectedCategory >= 5 || selectedVariant < 0 || selectedVariant > 2) return false;
            category = selectedCategory; variant = selectedVariant; return true;
        }
        public int[] RenderSlots(Progress progress)
        {
            var outfit = progress.OutfitFor(character); if (outfit == null) return null;
            var result = (int[])outfit.slots.Clone();
            if (category >= 0) result[category] = variant;
            return result;
        }
        public bool Confirm(Progress progress)
        { return category >= 0 && progress.BuyOrEquipAccessory(character, category, variant); }
    }
    public class Cloud
    {
        public float x, y, origin, width, phase, touched = -1;
        public CloudKind kind;
        public bool active = true;
        public int replacements;
        public float replacedAt = -10;
        public float respawnAt = -1, springAt = -10;
    }
    public class Pickup
    {
        public float x, y; public PickupKind kind; public bool taken;
    }
    public partial class ClimbGame
    {
        public const float Radius = 21, Gravity = 1100, JumpSpeed = 620;
        public readonly List<Cloud> clouds = new List<Cloud>();
        public readonly List<Pickup> pickups = new List<Pickup>();
        public float x, y, vy, time, cameraY, goalY, jumpBuffer, shieldUntil, scaredUntil, respawnUntil;
        public float jumpGraceUntil = -1;
        public int boostCharges, direction = 1, lastLanded;
        public bool hasSteered;
        public float WalkSpeed { get { return level < 8 ? 82 + level * 2 : 110 + (level - 8) * 5 + (level >= 10 ? 12 : 0); } }
        public int level, lives, earned, streak, checkpoint;
        public bool won, lost, grounded;
        public int standing;
        public float moveInput;
        public int precisionLandings;
        public string notice = "";
        public float noticeUntil;
        public Action<string> OnEvent;
        float lastCoin = -99;
        public ClimbGame(int number)
        {
            level = Math.Max(1, Math.Min(30, number)); lives = 0;
            var random = new Random(8100 + level);
            int extra = Math.Max(0, level - 5);
            int count = level <= 5 ? 10 + level * 2 : 20 + extra * 4 + extra * extra / 5;
            for (int i = 0; i < count; i++)
            {
                CloudKind kind = CloudKind.Soft;
                if (i > 1 && i != count / 2 && i != count - 1)
                {
                    if (level >= 6 && i % 3 == 0) kind = CloudKind.Moving;
                    if (level >= 11 && i % 4 == 0) kind = CloudKind.Fading;
                    if (level >= 21 && i % 5 == 0) kind = CloudKind.Ember;
                    if (level >= 26 && i % 6 == 0) kind = CloudKind.Thunder;
                }
                float cx = i == 0 ? 270 : 195 + (float)random.NextDouble() * 150;
                if (level >= 5 && i > 0)
                {
                    float target = i % 2 == 0 ? 320 + (float)random.NextDouble() * 90 : 130 + (float)random.NextDouble() * 90;
                    float previous = clouds[i - 1].x;
                    cx = Math.Max(previous - 190, Math.Min(previous + 190, target));
                }
                var cloud = new Cloud { x = cx, origin = cx, y = 60 + i * 112,
                    width = i == 0 ? 390 : Math.Max(128, 230 - level * 3.4f), kind = kind, phase = i * 1.7f };
                clouds.Add(cloud);
                if (i > 0 && (i == 4 || i % (level >= 16 ? 5 : 4) == 2))
                    pickups.Add(new Pickup { x = cx, y = cloud.y + 48,
                        kind = i == 4 ? PickupKind.Boost : PickupKind.Coin });
            }
            x = 270; y = 60 + Radius; grounded = true; standing = 0; goalY = clouds[count - 1].y;
            GenerateSurvival();
            GenerateWindZones();
            GenerateRareHeart();
        }
        void GenerateRareHeart()
        {
            // A single, optional treasure in one course out of three, never a starting safety net.
            if (level % 3 != 1) return;
            var candidates = new List<Cloud>();
            for (int i = (int)(clouds.Count * .65f); i < clouds.Count - 1; i++)
                if (clouds[i].kind == CloudKind.Soft) candidates.Add(clouds[i]);
            if (candidates.Count == 0) return;
            var random = new Random(19071 + level);
            var cloud = candidates[random.Next(candidates.Count)];
            float offset = cloud.width * .36f * (random.Next(2) == 0 ? -1 : 1);
            pickups.Add(new Pickup { x = Math.Max(35, Math.Min(505, cloud.x + offset)), y = cloud.y + 78, kind = PickupKind.Rescue });
        }
        public void QueueJump() { jumpBuffer = .16f; hasSteered = true; }
        public bool Charged(Cloud c) { return c.kind == CloudKind.Thunder && Math.Sin(time * 2.8f + c.phase) > .55; }
        void Collapse(Cloud c)
        {
            c.touched = time; c.active = false; c.respawnAt = time + 3;
            grounded = false; jumpGraceUntil = time + .12f;
            Notify("Cloud broken! A new challenge returns in 3 seconds.");
        }
        void TryJump()
        {
            if (jumpBuffer <= 0 || (!grounded && time > jumpGraceUntil)) return;
            bool boosted = boostCharges > 0;
            vy = JumpSpeed * (boosted ? 1.35f : 1); if (boosted) boostCharges--;
            grounded = false; jumpBuffer = 0; jumpGraceUntil = -1;
            if (OnEvent != null) OnEvent("jump");
        }
        void Notify(string message) { notice = message; noticeUntil = time + 2.2f; if (OnEvent != null) OnEvent(message); }
        public void Step(float dt)
        {
            if (won || lost) return;
            dt = Math.Min(dt, .025f); time += dt; jumpBuffer -= dt;
            StepSurvival(dt);
            StepWind(dt);
            if (CheckLavaDamage()) return;
            if (moveInput != 0) { direction = moveInput < 0 ? -1 : 1; hasSteered = true; }
            foreach (var c in clouds)
            {
                if (!c.active && c.respawnAt >= 0 && time >= c.respawnAt) ReplaceCloud(c);
                float previousX = c.x;
                if (c.kind == CloudKind.Moving) c.x = c.origin + (float)Math.Sin(time * (1 + level * .025f) + c.phase) * 42;
                if (grounded && c == clouds[standing]) x += c.x - previousX;
            }
            if (grounded && (!clouds[standing].active || Math.Abs(x - clouds[standing].x) > clouds[standing].width / 2 + Radius * .4f)) grounded = false;
            if (grounded && clouds[standing].kind == CloudKind.Fading && time >= respawnUntil) Collapse(clouds[standing]);
            TryJump();
            // Direction inputs latch; releasing the key keeps walking in that direction.
            if (time >= respawnUntil) x += (HorizontalSpeed(dt, direction * WalkSpeed * WindSteeringScale) + WindHorizontalEffect) * dt;
            if (x < 25) { x = 25; direction = 1; }
            if (x > 515) { x = 515; direction = -1; }
            float oldBottom = y - Radius;
            if (!grounded) { vy -= (Gravity - windLift) * dt; y += vy * dt; }
            if (vy <= 0 && !grounded)
            {
                for (int i = clouds.Count - 1; i >= 0; i--)
                {
                    var c = clouds[i];
                    if (!c.active || oldBottom < c.y - .5f || y - Radius > c.y || Math.Abs(x - c.x) > c.width / 2 + Radius * .4f) continue;
                    y = c.y + Radius; vy = 0; grounded = true; standing = i;
                    if (i > precisionLandings && i % 3 == 0 && Math.Abs(x - c.x) < 18)
                    {
                        precisionLandings = i; earned++; Notify("Cloud kiss! Precision landing +1 coin");
                    }
                    if (c.kind == CloudKind.Ember) c.touched = time;
                    if (Charged(c) && time >= shieldUntil) { Hurt(); return; }
                    lastLanded = i;
                    if (c.kind == CloudKind.Fading) { Collapse(c); TryJump(); }
                    if (c.kind == CloudKind.Spring) ActivateSpring(c);
                    if (i == clouds.Count - 1) { won = true; earned += 8 + level / 3; Notify("Summit reached!"); }
                    break;
                }
            }
            if (grounded && ((clouds[standing].kind == CloudKind.Ember && time - clouds[standing].touched > .65f) || Charged(clouds[standing])) && time >= shieldUntil) { Hurt(); return; }
            foreach (var p in pickups)
            {
                if (p.taken || Math.Abs(x - p.x) > 35 || Math.Abs(y - p.y) > 40) continue;
                p.taken = true;
                if (p.kind == PickupKind.Coin)
                {
                    streak = time - lastCoin < 4 ? streak + 1 : 1; lastCoin = time;
                    int reward = streak >= 3 ? 3 : 1; earned += reward; Notify(streak >= 3 ? "Cloud combo! +3 coins" : "+1 coin");
                }
                else if (p.kind == PickupKind.Boost) { boostCharges = 1; Notify("Lightning ready! Your next jump gets one boost."); }
                else { lives = Math.Min(3, lives + 1); Notify("Rare sky heart found! +1 rescue heart."); }
            }
            cameraY = Math.Max(cameraY, y - 300);
            if (!OnIce) horizontalVelocity = direction * WalkSpeed;
            if (CheckSurvivalDamage()) return;
            if (y < cameraY - 60) Hurt();
        }
        void Hurt()
        {
            streak = 0; scaredUntil = time + 1.5f;
            if (lives <= 0) { lost = true; Notify("No rescue hearts left. Game over."); return; }
            // A spring can carry the player far above a rescue cloud later submerged by lava.
            if (clouds[lastLanded].y <= lavaY + 32)
            {
                int safe = -1;
                for (int i = lastLanded + 1; i < clouds.Count; i++)
                    if (clouds[i].y > lavaY + 32 && clouds[i].y + Radius <= highestY && clouds[i].kind != CloudKind.Ember && clouds[i].kind != CloudKind.Thunder) { safe = i; break; }
                if (safe < 0) { lost = true; Notify("Lava covered the rescue clouds."); return; }
                lastLanded = safe;
            }
            lives--; boostCharges = 0; jumpBuffer = 0; jumpGraceUntil = -1;
            var c = clouds[lastLanded]; c.active = true; c.touched = -1; c.respawnAt = -1;
            x = c.x; y = c.y + Radius; vy = 0; standing = lastLanded;
            grounded = true; cameraY = Math.Max(0, y - 200); shieldUntil = time + 3;
            respawnUntil = time + 1;
            if (c.kind == CloudKind.Ember || c.kind == CloudKind.Fading) c.touched = time;
            Notify("Heart used! Back on your last cloud.");
        }
    }
}
