using System;
using CloudClimber;

static partial class Program
{
    static ClimbGame WindFixture(WindDirection direction,WindStrength strength)
    {
        var game=new ClimbGame(10); game.windZones.Clear(); game.enemies.Clear();
        game.windZones.Add(new WindZone { left=0,right=540,bottom=0,top=10000,direction=direction,strength=strength });
        game.y=600; game.vy=0; game.grounded=false; game.lavaY=-10000; game.shieldUntil=999;
        return game;
    }
    static void HoldWind(ClimbGame game,float seconds)
    {
        for(int i=0;i<(int)(seconds*120);i++) { game.x=270; game.y=600; game.vy=0; game.grounded=false; game.Step(1f/120); }
    }
    static void WindTests()
    {
        Check(new ClimbGame(1).windZones.Count==0,"Level 1 is calm");
        int strongCount=0, iceCombinations=0, upwardCount=0, reversalCount=0, burstCount=0;
        for(int level=2;level<=30;level++)
        {
            var game=new ClimbGame(level); float previousTop=-1; int zones=0,strong=0;
            foreach(var zone in game.windZones)
            {
                Check(zone.left>=0&&zone.right<=540&&zone.right>zone.left&&zone.top>zone.bottom,"Zone bounds stay valid and inside the play area");
                if(zone.direction==WindDirection.Calm) continue;
                zones++; Check(previousTop<0||zone.bottom-previousTop>=100,"Wind sections have substantial calm breaks"); previousTop=zone.top;
                Check(zone.bottom>game.clouds[2].y,"Wind does not begin on the spawn cloud");
                if(level<8) Check(zone.strength==WindStrength.Weak&&(zone.direction==WindDirection.Left||zone.direction==WindDirection.Right),"Early zones teach weak horizontal winds");
                if(zone.strength==WindStrength.Strong)
                {
                    strong++; strongCount++; Check(level>=22,"Strong wind is reserved for late stages");
                    foreach(var cloud in game.clouds)
                        if(cloud.y+ClimbGame.Radius>=zone.bottom&&cloud.y+ClimbGame.Radius<=zone.top)
                            Check(cloud.kind!=CloudKind.Fading&&cloud.kind!=CloudKind.Ember&&cloud.kind!=CloudKind.Thunder,"Strong wind avoids instant-breaking and storm landing traps");
                }
                if(zone.direction==WindDirection.Up) { upwardCount++; Check(level>=8,"Updrafts appear after horizontal wind introduction"); }
                if(zone.special==WindEvent.Burst) { burstCount++; Check(level>=10,"Bursts appear in middle stages"); }
                if(zone.special==WindEvent.Reversal) { reversalCount++; Check(level>=20&&zone.direction!=WindDirection.Up,"Reversals are late horizontal events"); }
                foreach(var cloud in game.clouds)
                    if(cloud.kind==CloudKind.Ice&&zone.Contains(cloud.x,cloud.y+ClimbGame.Radius)&&zone.direction!=WindDirection.Up) iceCombinations++;
                foreach(WindStrength strength in Enum.GetValues(typeof(WindStrength)))
                {
                    var sampleZone=new WindZone { direction=zone.direction,strength=strength,special=WindEvent.Burst,armedAt=0 };
                    var sample=sampleZone.Sample(2,game.WalkSpeed);
                    Check(Math.Abs(sample.pushX)<=game.WalkSpeed*.72f+.001f,"Even a burst preserves enough counter-steering for staggered landings");
                    Check(sample.lift<=ClimbGame.Gravity*.38f+.001f,"Updraft force never cancels gravity");
                }
            }
            Check(zones>0&&strong<=Math.Max(1,zones/4),"Wind is occasional and strong zones are rare");
            // Existing generated heights need no wind or spring assistance to be reachable.
            for(int i=1;i<game.clouds.Count;i++) Check(game.clouds[i].y-game.clouds[i-1].y<ClimbGame.JumpSpeed*ClimbGame.JumpSpeed/(2*ClimbGame.Gravity),"Wind generation does not move clouds into impossible gaps");
        }
        Check(strongCount>0&&upwardCount>0&&reversalCount>0&&burstCount>0&&iceCombinations>0,"Progression actually generates all wind types, events, and late ice combinations");

        var left=WindFixture(WindDirection.Left,WindStrength.Weak); left.Step(.01f);
        Check(left.windPushX<0&&left.windPushX>-2,"Left wind begins with a smooth force ramp");
        HoldWind(left,.5f); left.moveInput=1; float x=left.x; left.Step(.01f);
        Check(left.x>x&&left.x-x<left.WalkSpeed*.01f,"Right input still moves right against left wind, at reduced speed");
        left.moveInput=-1; x=left.x; left.Step(.01f); Check(left.x<x&&x-left.x>left.WalkSpeed*.01f,"Moving with left wind is faster");
        var right=WindFixture(WindDirection.Right,WindStrength.Medium); HoldWind(right,.6f); right.moveInput=-1; x=right.x; right.Step(.01f);
        Check(right.windPushX>0&&right.x<x,"Left input can overcome right wind");
        Check(right.WindVisualX(right.activeWind)>0,"Right-wind particles follow the applied push");
        var up=WindFixture(WindDirection.Up,WindStrength.Strong); HoldWind(up,1);
        Check(up.windLift>0&&up.windLift<ClimbGame.Gravity,"Updraft stays a controlled force");
        up.vy=500; up.Step(.01f); Check(up.vy<500&&up.vy>500-ClimbGame.Gravity*.01f,"Updraft slows upward deceleration without runaway launch");
        up.vy=-200; up.Step(.01f); Check(up.vy>-200-ClimbGame.Gravity*.01f,"Updraft also affects falling");
        Check(up.WindVisualUp(up.activeWind)>0,"Upward particles match upward force");

        var eventZone=new WindZone { left=0,right=540,bottom=0,top=1000,direction=WindDirection.Left,strength=WindStrength.Medium,special=WindEvent.Burst,armedAt=10 };
        Check(eventZone.Sample(10.1f,200).phase==WindEventPhase.Warning&&eventZone.Sample(10.1f,200).warningSeconds>1,"Burst has an advance visual-warning phase");
        float normal=Math.Abs(eventZone.Sample(9,200).pushX); var burst=eventZone.Sample(11.6f,200);
        Check(burst.phase==WindEventPhase.Active&&Math.Abs(burst.pushX)>normal,"Burst briefly increases wind strength");
        Check(eventZone.Sample(12.6f,200).phase==WindEventPhase.Finished&&Math.Abs(eventZone.Sample(12.6f,200).pushX)==normal,"Burst ends and restores its base strength");
        eventZone.special=WindEvent.Reversal;
        Check(eventZone.Sample(11,200).phase==WindEventPhase.Warning&&eventZone.Sample(11,200).pushX<0,"Reversal warns before changing direction");
        Check(eventZone.Sample(12,200).pushX>0&&eventZone.Sample(14,200).pushX<0,"Reversal is temporary and returns to the original direction");
        var reversed=WindFixture(WindDirection.Left,WindStrength.Medium); var zoneRef=reversed.windZones[0]; zoneRef.special=WindEvent.Reversal;
        HoldWind(reversed,1); float oldPush=reversed.windPushX; reversed.time=zoneRef.armedAt+1.81f; reversed.Step(.01f);
        Check(Math.Abs(reversed.windPushX-oldPush)<=1.81f&&reversed.windEventSignal==1,"Reversal changes force smoothly and signals one sound event");
        HoldWind(reversed,.8f); Check(reversed.windPushX>0&&reversed.WindVisualX(zoneRef)>0,"Reversal particles match the actual reversed push");
        int signal=reversed.windEventSignal; reversed.Step(.01f); Check(reversed.windEventSignal==signal,"Active event does not replay its sound every frame");

        float pushBefore=right.windPushX; right.windZones.Clear(); right.windZones.Add(new WindZone {left=0,right=540,bottom=0,top=10000,direction=WindDirection.Calm});
        right.Step(.01f); Check(right.windPushX<pushBefore&&right.windPushX>0,"Calm entry fades existing wind instead of snapping velocity");
        HoldWind(right,1); Check(Math.Abs(right.windPushX)<.001f&&right.windLift==0,"Calm zones restore normal movement");
        up.windZones.Clear(); HoldWind(up,1); Check(up.windLift==0&&up.windPushX==0,"Leaving zones removes all residual forces");
        left.x=25; left.y=600; left.moveInput=-1; left.Step(.025f); Check(left.x>=25,"Left wind cannot push outside the screen");
        right=WindFixture(WindDirection.Right,WindStrength.Strong); HoldWind(right,1); right.x=515; right.moveInput=1; right.Step(.025f); Check(right.x<=515,"Right wind cannot push outside the screen");

        var spring=new ClimbGame(3); spring.windZones.Clear(); spring.windZones.Add(new WindZone { left=0,right=540,bottom=0,top=10000,direction=WindDirection.Up,strength=WindStrength.Medium });
        int springIndex=spring.clouds.FindIndex(c=>c.kind==CloudKind.Spring); PlaceOn(spring,springIndex); spring.Step(.01f);
        Check(spring.vy==ClimbGame.SpringSpeed&&!spring.grounded,"Spring launch force remains intact inside wind");
        spring.moveInput=-1; x=spring.x; spring.Step(.01f); Check(spring.x<x&&spring.vy<ClimbGame.SpringSpeed,"Spring air control and bounded gravity work with updrafts");
        var ice=new ClimbGame(3); ice.windZones.Clear(); ice.windZones.Add(new WindZone { left=0,right=540,bottom=0,top=10000,direction=WindDirection.Right,strength=WindStrength.Medium });
        int iceIndex=ice.clouds.FindIndex(c=>c.kind==CloudKind.Ice); PlaceOn(ice,iceIndex); ice.Step(.01f); ice.horizontalVelocity=ice.WalkSpeed; ice.moveInput=-1; ice.Step(.01f);
        Check(ice.OnIce&&ice.horizontalVelocity>0&&ice.WindHorizontalEffect>0,"Ice keeps its sliding inertia under wind");
        ice.QueueJump(); ice.Step(.01f); Check(!ice.OnIce&&ice.horizontalVelocity<0,"Leaving icy wind restores normal steering without removing wind too abruptly");
        var noticeable=WindFixture(WindDirection.Right,WindStrength.Medium); HoldWind(noticeable,1);
        noticeable.direction=-1; noticeable.moveInput=0; x=noticeable.x; noticeable.Step(.01f);
        Check(noticeable.x>x,"Wind visibly carries an unassisted airborne character in its direction");
        noticeable.moveInput=-1; x=noticeable.x; noticeable.Step(.01f);
        Check(noticeable.x<x,"Holding the opposing control overcomes the stronger wind");
    }
}
