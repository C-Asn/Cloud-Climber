using UnityEngine;
using CloudClimber;

public sealed partial class CloudClimberApp
{
    AudioSource windAudio;
    ClimbGame windAudioGame;
    int lastWindAudioSignal;

    void InitWindAudio()
    {
        const int rate=22050;
        var samples=new float[rate*2]; var random=new System.Random(303);
        float filtered=0;
        for(int i=0;i<samples.Length;i++)
        {
            filtered=filtered*.965f+((float)random.NextDouble()*2-1)*.035f;
            float envelope=(.8f+.2f*Mathf.Sin(i/(float)rate*Mathf.PI))*Mathf.Clamp01(i/(rate*.04f))*Mathf.Clamp01((samples.Length-1-i)/(rate*.04f));
            samples[i]=filtered*envelope*2;
        }
        var clip=AudioClip.Create("Soft sky wind",samples.Length,1,rate,false); clip.SetData(samples,0);
        windAudio=gameObject.AddComponent<AudioSource>(); windAudio.loop=true; windAudio.clip=clip; windAudio.volume=0; windAudio.Play();
    }
    void UpdateWindAudio()
    {
        if(windAudio==null) return;
        if(windAudioGame!=game) { windAudioGame=game; lastWindAudioSignal=game==null?0:game.windEventSignal; }
        bool playing=page==Page.Game&&game!=null;
        float intensity=playing?Mathf.Clamp01(Mathf.Abs(game.windPushX)/60+game.windLift/260):0;
        windAudio.volume=Mathf.MoveTowards(windAudio.volume,intensity*.12f,Time.unscaledDeltaTime*.2f);
        windAudio.mute=!progress.sound;
        if(playing&&lastWindAudioSignal!=game.windEventSignal)
        {
            lastWindAudioSignal=game.windEventSignal;
            if(progress.sound) Tone(game.lastWindEvent==WindEvent.Reversal?450:730);
        }
    }
    static string WindName(WindDirection direction)
    { return direction==WindDirection.Left?"LEFT WIND":direction==WindDirection.Right?"RIGHT WIND":direction==WindDirection.Up?"UPWARD WIND":"CALM"; }
    void DrawWindZones()
    {
        foreach(var zone in game.windZones)
        {
            float top=WorldY(zone.top), bottom=WorldY(zone.bottom);
            if(bottom<112||top>920) continue;
            if(zone.direction==WindDirection.Calm)
            {
                if(top>=120&&top<880)
                { Panel(new Rect(22,top+4,85,23),new Color(.8f,1,.9f,.45f)); Label("CALM",new Rect(22,top+4,85,23),11,Hex("365A59"),true); }
                continue;
            }
            var sample=zone.Sample(game.time,game.WalkSpeed);
            float vx=game.WindVisualX(zone), up=game.WindVisualUp(zone);
            bool upward=sample.direction==WindDirection.Up;
            bool left=vx<0;
            Color color=upward?Hex("8EDDBB"):left?Hex("9BD5EF"):Hex("F0D29B");
            Box(new Rect(zone.left,Mathf.Max(112,top),zone.right-zone.left,Mathf.Max(0,Mathf.Min(920,bottom)-Mathf.Max(112,top))),new Color(color.r,color.g,color.b,.11f));
            Box(new Rect(zone.left,top,zone.right-zone.left,2),new Color(color.r,color.g,color.b,.6f));
            Box(new Rect(zone.left,bottom,zone.right-zone.left,2),new Color(color.r,color.g,color.b,.6f));
            int count=progress.quality==0?4:8;
            for(int i=0;i<count;i++)
            {
                float phase=Mathf.Repeat(game.time*(.2f+Mathf.Abs(vx)/120+up/450)+i*.161f,1);
                float px=upward?Mathf.Lerp(zone.left+12,zone.right-12,Mathf.Repeat(i*.317f,1)):Mathf.Lerp(zone.left,zone.right,left?1-phase:phase);
                float py=upward?Mathf.Lerp(bottom,top,phase):Mathf.Lerp(top+12,bottom-12,Mathf.Repeat(i*.273f,1))+Mathf.Sin(game.time+i)*4;
                if(py<115||py>915) continue;
                float length=48+(int)zone.strength*15;
                Vector2 previous=new Vector2(px,py);
                for(int segment=1;segment<=8;segment++)
                {
                    float t=segment/8f;
                    float curl=Mathf.Sin(t*Mathf.PI*2+game.time*2+i)*9*t;
                    Vector2 point=upward?new Vector2(px+curl,py+t*length):new Vector2(px+(left?1:-1)*t*length,py+curl);
                    float alpha=.65f*(1-t*.8f);
                    Line(previous,point,zone.strength==WindStrength.Strong?3:2,new Color(.9f,.98f,1,alpha));
                    previous=point;
                }
                if(i%3==0)
                {
                    // A loose spiral and a carried leaf give the gusts a flowing, organic shape.
                    Vector2 previousCurl=new Vector2(px+7,py);
                    for(int c=1;c<=10;c++)
                    {
                        float angle=c*.48f+game.time*.7f, radius=7*(1-c/13f);
                        Vector2 point=new Vector2(px+Mathf.Cos(angle)*radius,py+Mathf.Sin(angle)*radius);
                        Line(previousCurl,point,2,new Color(.92f,1,1,.4f)); previousCurl=point;
                    }
                    Oval(new Rect(px+7,py+5,8,4),new Color(.68f,.83f,.63f,.65f));
                }
            }
        }
    }
    void DrawWindLabels()
    {
        foreach(var zone in game.windZones)
        {
            float top=WorldY(zone.top), bottom=WorldY(zone.bottom);
            if(zone.direction==WindDirection.Calm||bottom<112||top>920) continue;
            var sample=zone.Sample(game.time,game.WalkSpeed);
            WindDirection direction=sample.direction==WindDirection.Up?WindDirection.Up:game.WindVisualX(zone)<0?WindDirection.Left:WindDirection.Right;
            string label=WindName(direction)+" / "+zone.strength.ToString().ToUpperInvariant();
            if(direction!=WindDirection.Up && zone==game.activeWind) label+=" / HOLD TO RESIST";
            if(sample.phase==WindEventPhase.Active) label+=zone.special==WindEvent.Burst?" / BURST":" / REVERSING";
            float labelY=Mathf.Clamp(top-55,116,880);
            Panel(new Rect(zone.left+8,labelY,Mathf.Min(285,zone.right-zone.left-16),25),new Color(1,1,1,.83f));
            Label(label,new Rect(zone.left+10,labelY,Mathf.Min(281,zone.right-zone.left-20),25),11,Hex("36505D"),true);
        }
    }
    void DrawWindWarnings()
    {
        string warning="";
        foreach(var zone in game.windZones)
        {
            if(zone.direction==WindDirection.Calm||game.y<zone.bottom-180||game.y>zone.top||game.x<zone.left-60||game.x>zone.right+60) continue;
            var sample=zone.Sample(game.time,game.WalkSpeed);
            if(sample.phase==WindEventPhase.Warning)
            { warning=(zone.special==WindEvent.Reversal?"WIND REVERSAL":"WIND BURST")+" IN "+sample.warningSeconds.ToString("0.0")+"s"; break; }
            if(zone.strength==WindStrength.Strong&&game.y<zone.bottom) warning="STRONG WIND AHEAD";
        }
        if(warning.Length==0) return;
        float x=Mathf.Clamp(game.x-130,20,260), y=Mathf.Clamp(WorldY(game.y)-90,185,740);
        Panel(new Rect(x,y,260,34),Hex("4A4964")); Label(warning,new Rect(x+5,y,250,34),13,Hex("FFE2A2"),true);
    }
}
