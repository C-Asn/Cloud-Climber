using System;
using UnityEngine;
using CloudClimber;

public sealed partial class CloudClimberApp
{
    Texture2D heartSymbol, boltSymbol, triangleSymbol;
    int shopPage;
    int wardrobeCharacter;
    AccessoryPreview accessoryPreview;
    static readonly string[][] accessoryNames = {
        new[]{"None","Beret","Crown"}, new[]{"None","Rosy boots","Gold boots"},
        new[]{"None","Pearls","Pendant"}, new[]{"None","Teal","Gold"}, new[]{"None","Round","Shades"}
    };

    void CreateSymbols()
    {
        heartSymbol = Raster((x, y) =>
        {
            float a = x * 2 - 1, b = (1-y) * 2 - .8f;
            float f = a*a + b*b - .65f;
            return f*f*f - a*a*b*b*b <= 0;
        });
        triangleSymbol = Raster((x,y) => y >= 0.05f && y <= .98f && Mathf.Abs(x-.5f) <= y*.49f);
        Vector2[] bolt = { new Vector2(.5f,0), new Vector2(.08f,.57f), new Vector2(.43f,.57f), new Vector2(.29f,1), new Vector2(.93f,.38f), new Vector2(.57f,.38f), new Vector2(.76f,0) };
        boltSymbol = Raster((x,y) => InsidePolygon(new Vector2(x,y), bolt));
    }
    Texture2D Raster(Func<float,float,bool> inside)
    {
        const int size = 96;
        var texture = new Texture2D(size,size,TextureFormat.RGBA32,false);
        for (int y=0; y<size; y++) for (int x=0; x<size; x++)
        {
            int hits=0;
            for (int sy=0; sy<2; sy++) for(int sx=0; sx<2; sx++)
                if (inside((x+(sx+.5f)/2)/size, 1-(y+(sy+.5f)/2)/size)) hits++;
            texture.SetPixel(x,y,new Color(1,1,1,hits/4f));
        }
        texture.Apply(); return texture;
    }
    static bool InsidePolygon(Vector2 p, Vector2[] points)
    {
        bool inside=false;
        for(int i=0,j=points.Length-1;i<points.Length;j=i++)
            if ((points[i].y>p.y)!=(points[j].y>p.y) && p.x < (points[j].x-points[i].x)*(p.y-points[i].y)/(points[j].y-points[i].y)+points[i].x) inside=!inside;
        return inside;
    }
    void Symbol(Texture2D texture, Rect rect, Color color)
    { GUI.color=color; GUI.DrawTexture(rect,texture); GUI.color=Color.white; }
    void Oval(Rect rect, Color color) { Symbol(circle,rect,color); }

    void Help()
    {
        Header("Before you climb", "Little feet. Big courage. Learn the rules of this sky.");
        string[] titles={ "01  Choose your direction", "02  Time your jumps", "03  Rescue hearts", "04  One lightning, one leap", "05  Beware the clouds" };
        string[] details={
            "You walk automatically, starting right. A / Left arrow turns left; D / Right arrow turns right. You keep that direction after release. The screen edge turns you around.",
            "SPACE jumps on computer. On a phone, tap < or > to turn and press JUMP. Normal jumps climb one cloud at a time. ESC or II pauses.",
            "Three heart slots start empty. Collect + to add a heart. A fall spends one heart and returns you to your last landed cloud. With no hearts, a fall means game over.",
            "The lightning symbol stores one boosted jump. Your very next jump uses it, then jumps return to normal. Boosts do not stack.",
            "Moving and breaking clouds look ordinary. A broken cloud leaves a gap for three seconds, then returns with a still or moving challenge. Use the survival guide for springs, ice, enemies, and lava."
        };
        if(survivalHelp) SurvivalGuide(out titles,out details);
        for(int i=0;i<titles.Length;i++)
        {
            float y=142+i*137; Panel(new Rect(30,y,480,124),new Color(1,1,1,.91f));
            Label(titles[i],new Rect(47,y+8,446,29),20,Hex("254451"),true,TextAnchor.MiddleLeft);
            Label(details[i],new Rect(47,y+40,446,77),14,Hex("426E7C"),false,TextAnchor.MiddleLeft);
        }
        if(Button("Ready / Play game >",70,852,400,58,Hex("FFD780"))) StartLevel(progress.highestLevel);
        if(Button(survivalHelp?"< Basic controls":"Survival guide >",140,920,260,29,Color.white)) survivalHelp=!survivalHelp;
    }
    void Wardrobe()
    {
        var outfit = progress.OutfitFor(wardrobeCharacter);
        if (outfit == null) { page = Page.Characters; return; }
        if (accessoryPreview == null || accessoryPreview.character != wardrobeCharacter) accessoryPreview = new AccessoryPreview(wardrobeCharacter);
        Header("Dress up " + names[wardrobeCharacter], progress.coins + " coins / Purchases belong to this character only.");
        if (page == Page.Home) page = Page.Characters;
        Panel(new Rect(80,145,380,235),new Color(1,1,1,.72f));
        Character(270,235,1.85f,wardrobeCharacter,false);
        Label(names[wardrobeCharacter],new Rect(100,326,340,35),25,Hex("254451"),true);
        Label("Select to preview. Only Buy spends coins.",new Rect(90,357,360,23),12,Hex("426E7C"));
        OutfitRow("Hat",accessoryNames[0],414,0,outfit);
        OutfitRow("Shoes",accessoryNames[1],502,1,outfit);
        OutfitRow("Necklace",accessoryNames[2],590,2,outfit);
        OutfitRow("Bracelet",accessoryNames[3],678,3,outfit);
        OutfitRow("Glasses",accessoryNames[4],766,4,outfit);
        bool selected=accessoryPreview.category>=0;
        bool purchased=selected && outfit.purchased[accessoryPreview.category*3+accessoryPreview.variant];
        bool equipped=selected && purchased && outfit.slots[accessoryPreview.category]==accessoryPreview.variant;
        int price=selected ? Progress.AccessoryPrices[accessoryPreview.category*3+accessoryPreview.variant] : 0;
        string selectedName=selected ? accessoryNames[accessoryPreview.category][accessoryPreview.variant] : "";
        Label(selected ? "Preview: "+selectedName+(purchased?" / owned":" / "+price+" coins") : "Choose an accessory above to preview it.",new Rect(35,827,470,33),15,Hex("254451"),true);
        GUI.enabled=selected&&!equipped;
        string action=!selected?"Buy":equipped?"Equipped":purchased?"Equip":"Buy / "+price+" coins";
        if(Button(action,90,874,360,52,Hex("FFD780")))
        {
            if(accessoryPreview.Confirm(progress)) { Save(); Toast(purchased?"Outfit saved.":selectedName+" purchased for "+names[wardrobeCharacter]+"."); }
            else Toast("You need "+Mathf.Max(0,price-progress.coins)+" more coins.");
        }
        GUI.enabled=true;
        if(Button("Back to companions",155,934,230,24,Color.white)) { accessoryPreview=null; page=Page.Characters; }
    }
    void OutfitRow(string title,string[] options,float y,int category,CharacterOutfit outfit)
    {
        Label(title,new Rect(35,y-27,470,27),17,Hex("254451"),true,TextAnchor.MiddleLeft);
        for(int i=0;i<options.Length;i++)
        {
            int item=category*3+i;
            string caption=options[i]+(outfit.purchased[item] ? " / owned" : " / "+Progress.AccessoryPrices[item]);
            bool previewing=accessoryPreview.category==category&&accessoryPreview.variant==i;
            if(Button(caption,35+i*160,y+7,150,40,previewing?Hex("B5E5D3"):Color.white))
            {
                accessoryPreview.Select(progress,category,i);
            }
        }
    }
    void Accessories(float x,float y,float s,Color body,int character,int[] renderSlots)
    {
        var outfit=progress.OutfitFor(character); if(outfit==null) return;
        int[] slots=renderSlots??outfit.slots;
        int hat=slots[0], necklace=slots[2], bracelet=slots[3], eyewear=slots[4];
        Color gold=Hex("D5A94B"), ink=Hex("344456");
        if(necklace!=0)
        {
            for(int i=-2;i<=2;i++) Disc(x+i*8*s,y+(23+Mathf.Abs(i)*-2)*s,2.6f*s,necklace==1?Color.white:gold);
            if(necklace==2) Disc(x,y+28*s,5*s,gold);
        }
        if(bracelet!=0) Oval(new Rect(x+30*s,y+7*s,10*s,5*s),bracelet==1?Hex("56AEAB"):gold);
        if(hat==1)
        { Oval(new Rect(x-26*s,y-48*s,52*s,22*s),Hex("D37E9A")); Disc(x+8*s,y-48*s,4*s,Hex("9F5A7B")); }
        if(hat==2)
        {
            Box(new Rect(x-23*s,y-40*s,46*s,9*s),gold);
            for(int i=-1;i<=1;i++) Symbol(triangleSymbol,new Rect(x+(i*16-9)*s,y-57*s,18*s,23*s),Hex("FFD780"));
        }
        if(eyewear==1)
        {
            for(int i=-1;i<=1;i+=2) { Disc(x+i*13*s,y-5*s,10*s,ink); Disc(x+i*13*s,y-5*s,7*s,body); Disc(x+i*13*s,y-5*s,2.5f*s,ink); }
            Box(new Rect(x-5*s,y-7*s,10*s,3*s),ink);
        }
        if(eyewear==2)
        {
            Panel(new Rect(x-26*s,y-13*s,23*s,17*s),ink); Panel(new Rect(x+3*s,y-13*s,23*s,17*s),ink);
            Box(new Rect(x-6*s,y-10*s,12*s,3*s),ink);
            Box(new Rect(x-21*s,y-10*s,7*s,2*s),Hex("A5CFDB")); Box(new Rect(x+8*s,y-10*s,7*s,2*s),Hex("A5CFDB"));
        }
    }
    void CharacterDetails(float x,float y,float s,int skin,bool behind)
    {
        Color body=skins[skin], gold=Hex("F4CB74"), ink=Hex("344456");
        if(behind)
        {
            if(skin==10) { Oval(new Rect(x-62*s,y-20*s,31*s,63*s),body); Oval(new Rect(x+31*s,y-20*s,31*s,63*s),body); }
            if(skin==11) for(int i=-1;i<=1;i+=2) { Disc(x+i*22*s,y-29*s,14*s,body); Disc(x+i*22*s,y-31*s,7*s,Color.white); Disc(x+i*22*s,y-31*s,3*s,ink); }
            if(skin==12) { Box(new Rect(x-2*s,y-53*s,4*s,25*s),ink); Disc(x,y-54*s,7*s,Hex("F5A7BC")); Box(new Rect(x-40*s,y-10*s,80*s,19*s),Hex("7C9CC7")); }
            if(skin==13) for(int i=-1;i<=1;i+=2) Symbol(triangleSymbol,new Rect(x+(i*24-13)*s,y-50*s,26*s,36*s),body);
            if(skin==14) for(int i=-2;i<=2;i++) Disc(x+i*13*s,y+28*s,10*s,body);
            if(skin==15) for(int i=-1;i<=1;i+=2) { Disc(x+i*25*s,y-30*s,13*s,body); Disc(x+i*25*s,y-31*s,7*s,Hex("B88D58")); }
            if(skin==16) for(int i=-1;i<=1;i+=2) { Oval(new Rect(x+(i*17-10)*s,y-73*s,20*s,55*s),body); Oval(new Rect(x+(i*17-5)*s,y-65*s,10*s,35*s),Hex("EBA7C7")); }
            if(skin==17) for(int i=-1;i<=1;i+=2)
            {
                Oval(new Rect(x+(i<0?-60:27)*s,y-24*s,33*s,30*s),Color.white);
                Oval(new Rect(x+(i<0?-54:26)*s,y-4*s,28*s,22*s),Color.white);
            }
        }
        else
        {
            if(skin==10) { Disc(x-23*s,y+8*s,6*s,Hex("8FC6E8")); Disc(x+23*s,y+8*s,6*s,Hex("8FC6E8")); }
            if(skin==12) { Box(new Rect(x-20*s,y+22*s,40*s,4*s),Hex("7398B5")); for(int i=-1;i<=1;i++) Disc(x+i*11*s,y+24*s,2*s,Color.white); }
            if(skin==13) { Symbol(triangleSymbol,new Rect(x-20*s,y+9*s,40*s,26*s),Hex("FFF0DC")); Disc(x,y+12*s,3*s,ink); }
            if(skin==15) { Oval(new Rect(x-14*s,y+2*s,28*s,20*s),Hex("F8DCA3")); Disc(x,y+5*s,4*s,ink); }
            if(skin==16) { Disc(x+23*s,y-24*s,7*s,Hex("DE91B4")); Disc(x+33*s,y-24*s,7*s,Hex("DE91B4")); }
            if(skin==17)
            {
                Oval(new Rect(x-21*s,y-51*s,42*s,12*s),gold); Oval(new Rect(x-15*s,y-49*s,30*s,6*s),Hex("EEE0F9"));
                Label("*",new Rect(x-9*s,y-32*s,18*s,20*s),Mathf.RoundToInt(19*s),gold,true);
                for(int i=-1;i<=1;i+=2) Label("+",new Rect(x+i*45*s-5*s,y-33*s,12*s,18*s),Mathf.RoundToInt(15*s),gold,true);
            }
        }
    }
    void DarkSky(int theme)
    {
        // Layered dark silhouettes and watchful eyes, rather than bright decorative stars.
        Color shadow=new Color(.05f,.05f,.1f,.18f+theme*.05f);
        for(int i=0;i<7;i++) Symbol(triangleSymbol,new Rect(i*100-70,650-i%3*90,200,400),shadow);
        if(theme>=3)
        {
            float alpha=progress.reducedMotion?.3f:.2f+.12f*Mathf.Sin(uiTime*.7f);
            for(int i=0;i<3;i++)
            {
                float x=60+i*195,y=280+i%2*180;
                Disc(x,y,3,new Color(1,.45f,.45f,alpha)); Disc(x+16,y,3,new Color(1,.45f,.45f,alpha));
            }
        }
        if(theme==4) Box(new Rect(0,0,540,960),new Color(.18f,0,.06f,.09f));
    }
}
