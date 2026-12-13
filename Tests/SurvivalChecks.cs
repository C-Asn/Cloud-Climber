using System;
using CloudClimber;

static partial class Program
{
    static void Advance(ClimbGame g,float seconds)
    { for(int i=0;i<(int)(seconds*120);i++) g.Step(1f/120); }
    static void SurvivalTests()
    {
        Check(new ClimbGame(1).clouds.TrueForAll(c=>c.kind!=CloudKind.Spring&&c.kind!=CloudKind.Ice),"Level 1 keeps ordinary clouds");
        var spring=new ClimbGame(2); int springIndex=spring.clouds.FindIndex(c=>c.kind==CloudKind.Spring);
        Check(springIndex>=0,"Level 2 introduces occasional springs");
        int springEvents=0; spring.OnEvent=message=>{if(message=="spring") springEvents++;};
        PlaceOn(spring,springIndex); spring.boostCharges=1; spring.Step(.01f);
        Check(!spring.grounded&&spring.vy>ClimbGame.JumpSpeed*1.5f&&spring.clouds[springIndex].springAt==spring.time,"Spring automatically launches on descending contact");
        Check(spring.boostCharges==1&&springEvents==1,"Spring preserves lightning and emits one spring sound event");
        spring.moveInput=-1; float px=spring.x, pv=spring.vy; spring.Step(.01f);
        Check(spring.x<px&&spring.vy<pv&&springEvents==1,"Air control works and spring does not repeatedly fire");
        spring.time+=.5f; PlaceOn(spring,springIndex); spring.Step(.01f); Check(springEvents==2,"A new landing can reactivate a spring");

        var ice=new ClimbGame(3); int iceIndex=ice.clouds.FindIndex(c=>c.kind==CloudKind.Ice);
        Check(iceIndex>=0,"Level 3 introduces occasional ice");
        PlaceOn(ice,iceIndex); ice.Step(.01f); Check(ice.OnIce,"Landing enables ice friction");
        ice.horizontalVelocity=ice.WalkSpeed; ice.moveInput=-1; px=ice.x; ice.Step(.01f);
        Check(ice.direction==-1&&ice.x>px&&ice.horizontalVelocity>0,"Ice retains sliding inertia after turning left");
        ice.QueueJump(); ice.Step(.01f); Check(!ice.OnIce&&ice.horizontalVelocity<0,"Jumping restores normal steering immediately");
        PlaceOn(ice,0); ice.Step(.01f); Check(!ice.OnIce,"Normal clouds do not retain ice friction");

        var dark=new ClimbGame(10); float darkHeight=60+14*112;
        Check(new ClimbGame(9).DarknessTarget(darkHeight)==0,"Early levels have normal visibility");
        Check(dark.DarknessTarget(darkHeight)==1&&dark.DarknessTarget(60+18*112)==0,"Darkness uses specific height bands with exits");
        dark.y=darkHeight; dark.grounded=true; dark.standing=0; dark.x=270; dark.respawnUntil=999; dark.shieldUntil=999; dark.lavaY=-10000;
        dark.Step(.01f); Check(dark.darkness>0&&dark.darkness<.02f,"Darkness fades in rather than switching instantly");
        // Keep an artificial fixed-height fixture for the transition, independent of platform jumping.
        for(int i=0;i<200;i++) { dark.y=darkHeight; dark.vy=0; dark.grounded=true; dark.Step(.01f); }
        Check(dark.darkness>.95f,"Darkness reaches its target smoothly");
        dark.y=60+18*112; dark.grounded=true; dark.vy=0; float before=dark.darkness; dark.Step(.01f);
        Check(dark.darkness<before&&dark.darkness>.9f,"Leaving darkness fades out smoothly");
        Check(ClimbGame.LightRadius>112*2,"Light reveals at least the next two vertical landing choices");

        for(int level=1;level<=30;level++)
        {
            var layout=new ClimbGame(level);
            Check(layout.clouds[0].kind==CloudKind.Soft&&layout.clouds[layout.clouds.Count-1].kind==CloudKind.Soft,"Start and summit remain safe");
            Check(layout.clouds.FindAll(c=>c.kind==CloudKind.Spring||c.kind==CloudKind.Ice).Count<layout.clouds.Count/2,"Special clouds are occasional");
            if(level<4) Check(layout.enemies.Count==0,"No enemies before their introduction");
            for(int i=1;i<layout.clouds.Count;i++)
            {
                float gap=layout.clouds[i].y-layout.clouds[i-1].y;
                Check(gap<=ClimbGame.JumpSpeed*ClimbGame.JumpSpeed/(2*ClimbGame.Gravity),"No spring-dependent impossible vertical gaps");
            }
            foreach(var enemy in layout.enemies)
            {
                Check(enemy.baseY>layout.clouds[3].y,"Enemies do not start on spawn cloud");
                int row=(int)Math.Round((enemy.baseY-56-60)/112);
                Check(layout.clouds[row].kind!=CloudKind.Fading&&layout.clouds[row+1].kind!=CloudKind.Fading,"Enemies avoid breaking-only landing combinations");
            }
            layout.y=layout.goalY; layout.grounded=true; layout.respawnUntil=999; layout.shieldUntil=999; layout.lavaY=-10000;
            for(int step=0;step<120;step++)
            {
                layout.y=layout.goalY; layout.grounded=true; layout.vy=0; layout.Step(.01f);
                foreach(var enemy in layout.enemies) Check(enemy.x>=36&&enemy.x<=504&&(enemy.x<=145||enemy.x>=395),"Enemy patterns preserve the central route");
            }
        }
        Check(new ClimbGame(30).EnemyInterval<new ClimbGame(4).EnemyInterval,"Enemy spacing increases pressure gradually");
        var closeSpawn=new ClimbGame(12); closeSpawn.Step(.001f); var waitingBat=closeSpawn.enemies[0];
        closeSpawn.x=waitingBat.x; closeSpawn.y=waitingBat.y; closeSpawn.grounded=false; closeSpawn.vy=0; closeSpawn.Step(.001f);
        Check(!waitingBat.spawned,"Enemy spawn is deferred when the player is already at its location");
        var bats=new ClimbGame(12); Check(bats.enemies.Count>0,"Appropriate courses contain flying enemies");
        var bat=bats.enemies[0]; bats.x=270; bats.y=bat.baseY; bats.grounded=false; bats.Step(.001f);
        Check(bat.spawned&&bat.warningUntil>bats.time,"Enemy spawns away from player with a warning period");
        bats.lives=1; bats.x=bat.x; bats.y=bat.y; bats.vy=0; bats.lavaY=-10000; bat.warningUntil=0; bats.Step(.001f);
        Check(!bats.lost&&bats.lives==0&&bats.shieldUntil>bats.time,"Enemy contact uses a rescue heart and existing protection");
        bats.time=bats.shieldUntil+1; bats.x=bat.x; bats.y=bat.y; bats.grounded=false; bats.vy=0; bats.Step(.001f);
        // Pattern time changed: place at the updated enemy position for a second contact.
        bats.x=bat.x; bats.y=bat.y; bats.grounded=false; bats.vy=0; bats.Step(.001f);
        Check(bats.lost,"Enemy contact with no heart ends the run");
        var safeRescue=new ClimbGame(12); safeRescue.lives=1; safeRescue.y=900; safeRescue.highestY=1200;
        safeRescue.lavaY=700; safeRescue.grounded=false; safeRescue.Step(.001f);
        var rescueBat=safeRescue.enemies[0]; rescueBat.spawned=true; rescueBat.warningUntil=0;
        safeRescue.x=rescueBat.x; safeRescue.y=rescueBat.y; safeRescue.vy=0; safeRescue.Step(.001f);
        Check(!safeRescue.lost&&safeRescue.lives==0&&safeRescue.lastLanded>0&&safeRescue.y-ClimbGame.Radius>safeRescue.lavaY+32,"Enemy rescue after a spring cannot place the player in submerged lava");

        var lava=new ClimbGame(1); float start=lava.lavaY; lava.respawnUntil=999;
        Advance(lava,1); Check(lava.lavaY==start,"Lava gives the opening seven-second grace period");
        lava.time=8; lava.Step(.01f); Check(lava.lavaY>start,"Lava rises continuously after the grace period");
        float earlySpeed=lava.LavaSpeed; lava.highestY=6000; Check(lava.LavaSpeed==earlySpeed,"Lava speed does not depend on jump height");
        lava.time=180; Check(lava.LavaSpeed>earlySpeed,"Lava speed changes slowly with elapsed time");
        lava.y=2000; lava.cameraY=1700; lava.grounded=false; lava.vy=0; start=lava.lavaY; lava.Step(.01f);
        Check(lava.lavaY>start&&Math.Abs((lava.lavaY-start)-lava.LavaSpeed*.01f)<.001f,"Lava uses only its slow independent rise speed");
        var low=new ClimbGame(10); var high=new ClimbGame(10); low.time=high.time=10;
        high.y=4000; high.cameraY=3700; high.highestY=4000; low.shieldUntil=high.shieldUntil=999;
        low.Step(.01f); high.Step(.01f);
        Check(Math.Abs(low.lavaY-high.lavaY)<.0001f,"Jumping far above lava or moving the camera never pulls it upward");
        lava.lives=3; lava.shieldUntil=999; lava.lavaY=lava.y-ClimbGame.Radius; lava.Step(.001f);
        Check(lava.lost&&lava.lives==3,"Lava directly ends the run even with hearts or a shield");
    }
}
