using System;
using System.Collections.Generic;

namespace CloudClimber
{
    public enum WindDirection { Calm, Left, Right, Up }
    public enum WindStrength { Weak, Medium, Strong }
    public enum WindEvent { None, Burst, Reversal }
    public enum WindEventPhase { None, Warning, Active, Finished }
    public struct WindSample
    {
        public float pushX, lift, warningSeconds;
        public WindDirection direction;
        public WindEventPhase phase;
    }
    public class WindZone
    {
        public float left, right, bottom, top, armedAt = -1;
        public WindDirection direction;
        public WindStrength strength;
        public WindEvent special;
        public WindEventPhase lastPhase;
        public bool Contains(float x,float y) { return x>=left && x<=right && y>=bottom && y<=top; }
        public WindSample Sample(float time,float walkingSpeed)
        {
            var sample=new WindSample { direction=direction };
            if(direction==WindDirection.Calm) return sample;
            float multiplier=1;
            if(special!=WindEvent.None && armedAt>=0)
            {
                float delay=special==WindEvent.Reversal?1.8f:1.5f;
                float duration=special==WindEvent.Reversal?2f:1f;
                float elapsed=time-armedAt;
                if(elapsed<delay) { sample.phase=WindEventPhase.Warning; sample.warningSeconds=delay-elapsed; }
                else if(elapsed<delay+duration)
                {
                    sample.phase=WindEventPhase.Active;
                    if(special==WindEvent.Burst) multiplier=1.5f;
                    else if(direction==WindDirection.Left) sample.direction=WindDirection.Right;
                    else if(direction==WindDirection.Right) sample.direction=WindDirection.Left;
                }
                else sample.phase=WindEventPhase.Finished;
            }
            float proportion=strength==WindStrength.Weak?.5f:strength==WindStrength.Medium?.6f:.68f;
            float push=Math.Min(strength==WindStrength.Weak?74:strength==WindStrength.Medium?145:220,walkingSpeed*proportion)*multiplier;
            push=Math.Min(push,walkingSpeed*.72f);
            if(sample.direction==WindDirection.Left) sample.pushX=-push;
            if(sample.direction==WindDirection.Right) sample.pushX=push;
            if(sample.direction==WindDirection.Up)
                sample.lift=Math.Min(ClimbGame.Gravity*.38f,(strength==WindStrength.Weak?140:strength==WindStrength.Medium?260:360)*multiplier);
            return sample;
        }
    }
    public partial class ClimbGame
    {
        public readonly List<WindZone> windZones=new List<WindZone>();
        public WindZone activeWind;
        public float windPushX, windLift;
        public int windEventSignal;
        public WindEvent lastWindEvent;
        public float WindHorizontalEffect { get { return windPushX*(grounded?(OnIce?.8f:.55f):1); } }
        public float WindSteeringScale { get { return moveInput==0 ? 1-.8f*Math.Min(1,Math.Abs(windPushX)/45) : 1; } }

        void GenerateWindZones()
        {
            if(level<2) return;
            float calmStart=0;
            int number=0;
            for(int row=4;row<clouds.Count-2;row+=8)
            {
                WindStrength strength=level>=8?WindStrength.Medium:WindStrength.Weak;
                if(level>=22 && number%4==3) strength=WindStrength.Strong;
                int start=row;
                if(level>=12 && number%4==1)
                    for(int candidate=row;candidate<=Math.Min(row+5,clouds.Count-3);candidate++)
                        if(clouds[candidate].kind==CloudKind.Ice) { start=candidate; break; }
                // Strong zones get a safe pair of landing clouds, rather than a breaking/storm trap.
                if(strength==WindStrength.Strong)
                {
                    while(start<Math.Min(row+5,clouds.Count-2) && (!WindSafeCloud(clouds[start])||!WindSafeCloud(clouds[start+1]))) start++;
                    if(start>=Math.Min(row+5,clouds.Count-2)) { strength=WindStrength.Medium; start=row; }
                }
                WindDirection direction=level>=8 && number%4==2?WindDirection.Up:(number+level)%2==0?WindDirection.Left:WindDirection.Right;
                float bottom=clouds[start].y-32;
                float height=strength==WindStrength.Strong?190:level<8?200:level<20?280+number%2*40:320+number%2*40;
                if(row+8<clouds.Count) height=Math.Min(height,clouds[row+8].y-32-bottom-112);
                if(calmStart<bottom) windZones.Add(new WindZone { left=0,right=540,bottom=calmStart,top=bottom,direction=WindDirection.Calm });
                float left=level<8?0:number%2==0?20:110;
                float right=level<8?540:number%2==0?430:520;
                WindEvent special=WindEvent.None;
                if(level>=20 && number%5==3 && direction!=WindDirection.Up) special=WindEvent.Reversal;
                else if(level>=10 && number%4==2) special=WindEvent.Burst;
                windZones.Add(new WindZone { left=left,right=right,bottom=bottom,top=bottom+height,direction=direction,strength=strength,special=special });
                calmStart=bottom+height; number++;
            }
            windZones.Add(new WindZone { left=0,right=540,bottom=calmStart,top=goalY+500,direction=WindDirection.Calm });
        }
        static bool WindSafeCloud(Cloud cloud)
        { return cloud.kind!=CloudKind.Fading && cloud.kind!=CloudKind.Ember && cloud.kind!=CloudKind.Thunder; }
        public WindZone WindAt(float px,float py)
        {
            foreach(var zone in windZones) if(zone.direction!=WindDirection.Calm && zone.Contains(px,py)) return zone;
            foreach(var zone in windZones) if(zone.direction==WindDirection.Calm && zone.Contains(px,py)) return zone;
            return null;
        }
        void StepWind(float dt)
        {
            activeWind=WindAt(x,y);
            foreach(var zone in windZones)
            {
                if(zone.special==WindEvent.None) continue;
                if(zone.armedAt<0 && y>=zone.bottom-160 && y<=zone.top && x>=zone.left-60 && x<=zone.right+60) zone.armedAt=time;
                var state=zone.Sample(time,WalkSpeed);
                if(state.phase==WindEventPhase.Active && zone.lastPhase!=WindEventPhase.Active && zone==activeWind)
                { windEventSignal++; lastWindEvent=zone.special; }
                zone.lastPhase=state.phase;
            }
            var target=activeWind==null?new WindSample():activeWind.Sample(time,WalkSpeed);
            windPushX+=Math.Max(-180*dt,Math.Min(180*dt,target.pushX-windPushX));
            windLift+=Math.Max(-480*dt,Math.Min(480*dt,target.lift-windLift));
        }
        public float WindVisualX(WindZone zone)
        {
            if(zone==activeWind && Math.Abs(windPushX)>1) return windPushX;
            return zone.Sample(time,WalkSpeed).pushX;
        }
        public float WindVisualUp(WindZone zone)
        { return zone==activeWind?windLift:zone.Sample(time,WalkSpeed).lift; }
    }
}
