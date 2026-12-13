using UnityEngine;
using CloudClimber;

public sealed partial class CloudClimberApp
{
    Texture2D darknessMask;
    Texture2D batSilhouette;
    bool survivalHelp;

    void InitSurvivalArt()
    {
        darknessMask = new Texture2D(128,128,TextureFormat.RGBA32,false);
        darknessMask.wrapMode = TextureWrapMode.Clamp;
        for (int y=0;y<128;y++) for(int x=0;x<128;x++)
        {
            float radius=Vector2.Distance(new Vector2(x,y),new Vector2(63.5f,63.5f))/63.5f;
            float alpha=Mathf.SmoothStep(0,1,Mathf.Clamp01((radius-.68f)/.32f));
            darknessMask.SetPixel(x,y,new Color(.02f,.025f,.07f,alpha));
        }
        darknessMask.Apply();
        Vector2[] batOutline={ new Vector2(0,.2f),new Vector2(.18f,.26f),new Vector2(.3f,.08f),new Vector2(.43f,.38f),
            new Vector2(.46f,.17f),new Vector2(.5f,.3f),new Vector2(.54f,.17f),new Vector2(.57f,.38f),new Vector2(.7f,.08f),
            new Vector2(.82f,.26f),new Vector2(1,.2f),new Vector2(.9f,.7f),new Vector2(.78f,.55f),new Vector2(.7f,.84f),
            new Vector2(.6f,.64f),new Vector2(.55f,.94f),new Vector2(.45f,.94f),new Vector2(.4f,.64f),new Vector2(.3f,.84f),new Vector2(.22f,.55f),new Vector2(.1f,.7f) };
        batSilhouette=Raster((x,y)=>InsidePolygon(new Vector2(x,y),batOutline));
    }
    void PlatformDetails(Cloud cloud,float sy)
    {
        if(cloud.kind==CloudKind.Spring)
        {
            float age=game.time-cloud.springAt;
            float squeeze=age>=0&&age<.35f?Mathf.Sin(age/.35f*Mathf.PI)*7:0;
            Color ink=Hex("578047");
            Box(new Rect(cloud.x-24,sy+19,48,4),ink);
            for(int i=0;i<5;i++)
            {
                float a=i%2==0?-16:16, b=i%2==0?16:-16;
                Line(new Vector2(cloud.x+a,sy+2+squeeze+i*(17-squeeze)/5),new Vector2(cloud.x+b,sy+2+squeeze+(i+1)*(17-squeeze)/5),3,ink);
            }
            Box(new Rect(cloud.x-24,sy-2+squeeze,48,5),Hex("FFE27A"));
            if(age>=0&&age<.4f)
                for(int i=-1;i<=1;i++) Disc(cloud.x+i*30,sy-20-age*70,4*(1-age/.4f),Hex("FFF2AD"));
        }
        if(cloud.kind==CloudKind.Ice)
        {
            Color crack=Hex("78B6D9");
            Line(new Vector2(cloud.x-40,sy+8),new Vector2(cloud.x-12,sy+17),2,crack);
            Line(new Vector2(cloud.x-12,sy+17),new Vector2(cloud.x+5,sy+5),2,crack);
            Line(new Vector2(cloud.x+5,sy+5),new Vector2(cloud.x+33,sy+16),2,crack);
            Line(new Vector2(cloud.x+12,sy+5),new Vector2(cloud.x+30,sy-5),2,Color.white);
        }
    }
    void Line(Vector2 from,Vector2 to,float width,Color color)
    {
        // Rotating GUI.matrix inside a scaled/clipped group can displace the line.
        // Axis-aligned spans and small overlapping discs keep local clipping intact.
        Vector2 delta=to-from;
        if(Mathf.Abs(delta.y)<.001f) { Box(new Rect(Mathf.Min(from.x,to.x),from.y-width/2,Mathf.Abs(delta.x),width),color); return; }
        if(Mathf.Abs(delta.x)<.001f) { Box(new Rect(from.x-width/2,Mathf.Min(from.y,to.y),width,Mathf.Abs(delta.y)),color); return; }
        int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/Mathf.Max(1,width)));
        for(int i=0;i<=steps;i++)
        { Vector2 point=Vector2.Lerp(from,to,i/(float)steps); Disc(point.x,point.y,width*.5f+.25f,color); }
    }
    void DrawEnemiesAndLava()
    {
        foreach(var enemy in game.enemies)
        {
            float sy=WorldY(enemy.y); if(!enemy.spawned||sy<100||sy>970) continue;
            bool warning=game.time<enemy.warningUntil;
            Color body=warning?new Color(.18f,.12f,.24f,.4f):Hex("302137");
            float flap=Mathf.Sin(game.time*11+enemy.phase)*7;
            Symbol(batSilhouette,new Rect(enemy.x-38,sy-25-flap*.25f,76,45+flap*.5f),body);
            Disc(enemy.x,sy,14,body);
            for(int i=-1;i<=1;i+=2)
            {
                Disc(enemy.x+i*6,sy-4,7,new Color(1,.12f,.18f,warning?.12f:.3f));
                Line(new Vector2(enemy.x+i*3,sy-2),new Vector2(enemy.x+i*11,sy-7),3,Hex("FF5363"));
                Line(new Vector2(enemy.x+i*4,sy+5),new Vector2(enemy.x+i*3,sy+11),2,Hex("FFF0D9"));
            }
            if(warning) Label("!",new Rect(enemy.x-10,sy-44,20,26),20,Hex("FFE3A2"),true);
        }
        float lavaTop=WorldY(game.lavaY);
        if(lavaTop<960)
        {
            Box(new Rect(0,Mathf.Max(112,lavaTop),540,960-Mathf.Max(112,lavaTop)),Hex("CE4948"));
            Box(new Rect(0,Mathf.Max(112,lavaTop),540,28),Hex("F28B45"));
            for(int i=0;i<19;i++)
            {
                float wave=Mathf.Sin(game.time*2.3f+i)*4;
                Disc(i*30,lavaTop+wave,18,Hex("FFB55B"));
                if(i%3==0) Disc(i*30+8,lavaTop-10-Mathf.Abs(Mathf.Sin(game.time+i))*18,3,Hex("FFE28C"));
            }
        }
    }
    void DrawDarkness()
    {
        if(game.darkness<=.005f) return;
        GUI.BeginGroup(new Rect(0,112,540,808));
        float r=ClimbGame.LightRadius, left=game.x-r, right=game.x+r;
        float top=WorldY(game.y)-112-r, bottom=top+r*2;
        Color shadow=new Color(.02f,.025f,.07f,game.darkness*.93f);
        if(left>0) Box(new Rect(0,0,left,808),shadow);
        if(right<540) Box(new Rect(right,0,540-right,808),shadow);
        if(top>0) Box(new Rect(left,0,r*2,top),shadow);
        if(bottom<808) Box(new Rect(left,bottom,r*2,808-bottom),shadow);
        GUI.color=new Color(1,1,1,game.darkness*.93f);
        GUI.DrawTexture(new Rect(left,top,r*2,r*2),darknessMask); GUI.color=Color.white;
        GUI.EndGroup();
    }
    void SurvivalStatus()
    {
        float top=phoneControls?806:890;
        Panel(new Rect(20,top,500,25),new Color(.18f,.13f,.19f,.88f));
        string status=game.time<7?"Lava starts rising in "+Mathf.CeilToInt(7-game.time)+"s":"LAVA  /  "+Mathf.Max(0,Mathf.RoundToInt(game.y-ClimbGame.Radius-game.lavaY))+" below";
        if(game.OnIce) status+="   /   ICE: slippery turns";
        if(game.darkness>.2f) status+="   /   DARK SECTION";
        Label(status,new Rect(26,top,488,25),12,Hex("FFE5C0"),true);
    }
    void SurvivalGuide(out string[] titles,out string[] details)
    {
        titles=new[]{"01  Spring clouds","02  Ice clouds","03  Dark sections","04  Flying sky bats","05  Rising lava"};
        details=new[]{
            "Green spring clouds launch you automatically, higher than a normal jump. Keep steering in the air. Springs do not consume your lightning charge.",
            "Blue cracked ice clouds are slippery. Turning takes longer while sliding. Normal steering returns as soon as you jump or leave the ice.",
            "From level 10, some height bands fade into darkness. Your circular light shows the next landing choices. The HUD and controls stay readable.",
            "Bats appear from level 4, mostly around the edges. A ! warning gives you time to react. Touching one uses the existing rescue-heart rules. The center route stays open.",
            "Lava rises slowly after seven seconds, independently of your jumps. Climb far enough and it leaves the screen; mistakes let it catch up again. Touching lava ends the run, even with hearts."
        };
    }
}
