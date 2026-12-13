using System;
using CloudClimber;

static partial class Program
{
    static int checks;
    static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    static void PlaceOn(ClimbGame g, int index)
    {
        g.x=g.clouds[index].x; g.y=g.clouds[index].y+ClimbGame.Radius+1;
        g.vy=-200; g.grounded=false; g.jumpBuffer=0; g.cameraY=0; g.moveInput=0;
        g.lavaY=-10000;
    }
    static void Main()
    {
        try { Run(); }
        catch(Exception error) { Console.Error.WriteLine("FAIL: "+error.Message); Environment.Exit(1); }
    }
    static void Run()
    {
        var p=new Progress(); Check(!p.EquipOrBuy(1),"Cannot buy without coins");
        p.coins=700; Check(p.EquipOrBuy(8)&&p.coins==150&&p.owned[8],"New puppy can be purchased");
        Check(p.EquipOrBuy(0)&&p.EquipOrBuy(8)&&p.coins==150,"Reequipping never charges again");
        p.owned=new[]{true,true,false,false,false,false}; p.equipped=1; p.Repair();
        Check(p.owned.Length==18&&p.owned[1]&&p.equipped==1,"Save migration preserves existing unlocks");
        p.coins=999; p.highestLevel=30; p.hat=2; p.shoes=1; p.eyewear=2; p.controlMode=2;
        p.ResetAdventure(); Check(p.coins==0&&p.highestLevel==1&&p.equipped==0&&p.hat==0&&p.shoes==0&&p.eyewear==0&&p.controlMode==2,"New Game resets outfit and adventure, preserves settings");
        int previousCount=0; float previousSpeed=0;
        Check(new ClimbGame(5).clouds.Count==20,"Level 5 begins with twenty platforms");
        Check(new ClimbGame(18).clouds.Count==105&&new ClimbGame(30).clouds.Count==245,"Higher stages have substantially longer climbs");
        for(int level=1;level<=30;level++)
        {
            var g=new ClimbGame(level);
            Check(g.clouds.Count>previousCount,"Every level adds platforms"); previousCount=g.clouds.Count;
            if(level>=5)
            {
                Check(g.clouds.Exists(c=>Math.Abs(c.x-270)>c.width/2+ClimbGame.Radius*.4f),"Later levels cannot be cleared by jumping in the center column");
                for(int i=1;i<g.clouds.Count;i++)
                {
                    float gap=Math.Max(0,Math.Abs(g.clouds[i].origin-g.clouds[i-1].origin)-(g.clouds[i].width+g.clouds[i-1].width)/2-ClimbGame.Radius*.8f);
                    Check(gap<g.WalkSpeed*.28f*.9f,"Staggered static routes remain reachable against capped wind with edge positioning");
                }
            }
            Check(g.WalkSpeed>previousSpeed,"Every level increases walking speed"); previousSpeed=g.WalkSpeed;
            Check(g.lives==0&&g.grounded,"Start with three empty rescue slots on first cloud");
            int coinCount=g.pickups.FindAll(c=>c.kind==PickupKind.Coin).Count;
            Check(coinCount<g.clouds.Count/2,"Coins must be sparse");
            float start=g.x; g.Step(.01f); Check(g.x>start,"Auto-walk starts right");
            g.moveInput=-1; float before=g.x; g.Step(.01f); Check(g.x<before&&g.hasSteered,"Left input turns left and dismisses banner");
            g.moveInput=0; before=g.x; g.Step(.01f); Check(g.x<before,"Direction persists after release");
            g.moveInput=1; before=g.x; g.Step(.01f); Check(g.x>before,"Right input turns right");
            g.x=515; g.Step(.01f); Check(g.direction==-1,"Right edge reverses walking");
            g.moveInput=0; g.x=270; g.y=81; g.grounded=true; g.standing=0; g.QueueJump(); g.Step(.01f); Check(!g.grounded&&g.vy>0,"Normal jump launches");
            float vy=g.vy; g.QueueJump(); g.Step(.01f); Check(g.vy<vy,"No midair jump");
            for(int i=1;i<g.clouds.Count;i++)
            {
                Check(g.clouds[i].y-g.clouds[i-1].y<ClimbGame.JumpSpeed*ClimbGame.JumpSpeed/(2*ClimbGame.Gravity),"Normal jump reaches next platform");
                PlaceOn(g,i); g.shieldUntil=999; g.Step(.01f);
                bool autoLaunch=g.clouds[i].kind==CloudKind.Fading||g.clouds[i].kind==CloudKind.Spring;
                Check(g.standing==i&&g.lastLanded==i&&(autoLaunch?!g.grounded:g.grounded),"Descending collision and last cloud tracking");
            }
            Check(g.won&&g.earned>=8+level/3,"Goal completes course with reward");
        }
        Check(new ClimbGame(8).WalkSpeed>new ClimbGame(7).WalkSpeed+10,"Level 8 speed step");
        Check(new ClimbGame(10).WalkSpeed>new ClimbGame(9).WalkSpeed+10,"Level 10 speed step");
        var noHeart=new ClimbGame(1); noHeart.grounded=false; noHeart.y=-100; noHeart.Step(.01f);
        Check(noHeart.lost&&noHeart.lives==0,"Fall with no heart means game over");
        var rescue=new ClimbGame(12); rescue.lives=1; rescue.lastLanded=4; rescue.lavaY=-10000;
        rescue.clouds[4].active=false; rescue.clouds[4].touched=0; rescue.time=5; rescue.y=-100; rescue.grounded=false;
        rescue.Step(.01f);
        Check(!rescue.lost&&rescue.lives==0&&rescue.standing==4&&rescue.grounded,"One heart revives on last cloud, not checkpoint");
        Check(rescue.clouds[4].active&&rescue.respawnUntil>rescue.time,"Revived breaking cloud is restored for rescue recovery");
        Check(rescue.shieldUntil>rescue.time&&rescue.scaredUntil>rescue.time,"Rescue grants protection and scared expression");
        rescue.grounded=false; rescue.y=rescue.cameraY-100; rescue.Step(.01f); Check(rescue.lost,"Second fall after heart was consumed ends game");
        var health=new ClimbGame(1); var plus=health.pickups.Find(c=>c.kind==PickupKind.Rescue);
        health.x=plus.x; health.y=plus.y; health.grounded=false; health.Step(.001f); Check(health.lives==1&&plus.taken,"Plus adds exactly one heart");
        health.lives=3; plus.taken=false; health.x=plus.x; health.y=plus.y; health.Step(.001f); Check(health.lives==3,"Heart capacity is three");
        int heartCourses=0;
        for(int level=1;level<=30;level++)
        {
            var rareCourse=new ClimbGame(level);
            var hearts=rareCourse.pickups.FindAll(item=>item.kind==PickupKind.Rescue);
            Check(hearts.Count<=1,"At most one rare heart is generated per course");
            if(hearts.Count==0) continue;
            heartCourses++;
            var heart=hearts[0]; int row=(int)Math.Round((heart.y-78-60)/112);
            Check(row>=(int)(rareCourse.clouds.Count*.65f)&&row<rareCourse.clouds.Count-1,"Rare hearts require reaching the upper part of a course");
            var anchor=rareCourse.clouds[row];
            Check(anchor.kind==CloudKind.Soft&&Math.Abs(heart.x-anchor.x)>anchor.width*.3f&&Math.Abs(heart.x-anchor.x)<anchor.width/2,"Rare heart is a reachable edge-jump reward on a safe cloud");
        }
        Check(heartCourses==10,"Only one third of the thirty courses contain a rescue heart");
        var boost=new ClimbGame(1); var star=boost.pickups.Find(c=>c.kind==PickupKind.Boost);
        boost.x=star.x; boost.y=star.y; boost.grounded=false; boost.Step(.001f); Check(boost.boostCharges==1&&star.taken,"Lightning stores one charge");
        boost.grounded=true; boost.standing=0; boost.cameraY=0; boost.x=270; boost.y=81;
        boost.QueueJump(); boost.Step(.001f); Check(boost.vy>ClimbGame.JumpSpeed&&boost.boostCharges==0,"First jump consumes single boost");
        boost.grounded=true; boost.standing=0; boost.cameraY=0; boost.x=270; boost.y=81; boost.QueueJump(); boost.Step(.001f);
        Check(boost.vy<ClimbGame.JumpSpeed&&boost.vy>ClimbGame.JumpSpeed-5,"Following jump has normal velocity");
        var fading=new ClimbGame(11); int f=fading.clouds.FindIndex(c=>c.kind==CloudKind.Fading);
        PlaceOn(fading,f); fading.Step(.01f);
        Check(!fading.clouds[f].active&&fading.clouds[f].kind==CloudKind.Fading&&fading.clouds[f].replacements==0&&!fading.grounded,"Breaking cloud leaves a gap immediately");
        fading.QueueJump(); fading.Step(.01f); Check(fading.vy>0,"Short grace allows a quick jump after breaking");
        float jumpedVy=fading.vy; fading.QueueJump(); fading.Step(.01f); Check(fading.vy<jumpedVy,"Collapse grace cannot be used for a double jump");
        var buffered=new ClimbGame(11); PlaceOn(buffered,f); buffered.QueueJump(); buffered.Step(.01f);
        Check(!buffered.clouds[f].active&&buffered.vy>0,"Buffered jump fires while breaking cloud is absent");
        var late=new ClimbGame(11); PlaceOn(late,f); late.Step(.01f); late.time+=.13f; late.QueueJump(); late.Step(.01f);
        Check(late.vy<0,"Missing the short grace means falling through the gap");
        var still=new ClimbGame(11); PlaceOn(still,8); float oldCloudX=still.clouds[8].x; int cloudCount=still.clouds.Count;
        still.Step(.01f);
        Check(!still.clouds[8].active&&still.clouds[8].respawnAt>=still.time+2.99f,"Replacement is scheduled three seconds after breaking");
        still.y=still.clouds[8].y+400; still.grounded=false; still.vy=0; still.time=still.clouds[8].respawnAt-.002f; still.Step(.001f);
        Check(!still.clouds[8].active,"Cloud remains absent just before three seconds");
        still.time=still.clouds[8].respawnAt; still.Step(.001f);
        fading.y=fading.clouds[f].y+400; fading.grounded=false; fading.vy=0; fading.time=fading.clouds[f].respawnAt; fading.Step(.001f);
        Check(still.clouds[8].active&&still.clouds[8].kind==CloudKind.Soft&&fading.clouds[f].kind==CloudKind.Moving,"After three seconds replacements include still and moving clouds");
        Check(still.clouds[8].x==oldCloudX&&still.clouds.Count==cloudCount,"Replacement keeps the same position and course indices");
        float touchTime=still.clouds[8].replacedAt; still.Step(.01f);
        Check(still.clouds[8].replacements==1&&still.clouds[8].replacedAt==touchTime,"Replacement does not regenerate every frame");
        var ride=new ClimbGame(6); int m=ride.clouds.FindIndex(c=>c.kind==CloudKind.Moving);
        ride.standing=m; ride.x=ride.clouds[m].x; ride.y=ride.clouds[m].y+ClimbGame.Radius;
        ride.Step(.01f); Check(Math.Abs((ride.x-ride.clouds[m].x)-ride.WalkSpeed*.01f)<.01f,"Moving platform carries player while walking");
        var shop=new Progress(); shop.coins=10000;
        int wallet=shop.coins;
        Check(!shop.BuyOrEquipAccessory(1,0,1)&&shop.coins==wallet&&shop.OutfitFor(1)==null,"Locked characters cannot buy or equip accessories");
        Check(shop.BuyOrEquipAccessory(0,0,1)&&shop.coins==wallet-45,"Accessory purchase debits exact price");
        Check(shop.outfits[0].slots[0]==1&&shop.outfits[1].slots[0]==0,"A purchased outfit never transfers to another character");
        wallet=shop.coins; shop.BuyOrEquipAccessory(0,0,0); shop.BuyOrEquipAccessory(0,0,1);
        Check(shop.coins==wallet,"Owned accessory can be removed and reequipped for free");
        shop.EquipOrBuy(1); Check(shop.OutfitFor(1).slots[0]==0&&!shop.OutfitFor(1).purchased[1],"New character starts without another character's paid items");
        wallet=shop.coins; Check(shop.BuyOrEquipAccessory(1,0,1)&&shop.coins==wallet-45,"Accessories are bought separately per character");
        shop.coins=0; Check(!shop.BuyOrEquipAccessory(1,0,2)&&shop.outfits[1].slots[0]==1,"Unaffordable purchase preserves outfit");
        Check(!shop.BuyOrEquipAccessory(1,-1,1)&&!shop.BuyOrEquipAccessory(1,1,9),"Invalid accessory requests fail");
        shop.outfits[2].slots[0]=2; shop.outfits[2].purchased[2]=true; shop.Repair();
        Check(shop.OutfitFor(2)==null&&shop.outfits[2].slots[0]==0,"Save repair removes illegal outfits from locked characters");
        shop.outfits[0].slots[2]=2; shop.outfits[0].purchased[8]=false; shop.Repair();
        Check(shop.outfits[0].slots[2]==0&&shop.outfits[0].purchased[1],"Save repair removes unpaid equips while preserving purchases");
        shop.ResetAdventure(); Check(!shop.outfits[0].purchased[1]&&shop.outfits[0].slots[0]==0,"New Game clears accessory purchases and outfits");
        for(int character=0;character<Progress.Prices.Length;character++)
        {
            var buyer=new Progress(); buyer.coins=50000; buyer.EquipOrBuy(character);
            for(int category=0;category<5;category++) for(int variant=1;variant<3;variant++)
            {
                int before=buyer.coins;
                Check(buyer.BuyOrEquipAccessory(character,category,variant),"All accessory categories can be purchased on an owned character");
                Check(buyer.coins==before-Progress.AccessoryPrices[category*3+variant],"Every variant charges its configured price");
            }
        }
        var previewShop=new Progress(); previewShop.coins=200;
        var preview=new AccessoryPreview(0);
        Check(!preview.Confirm(previewShop)&&previewShop.coins==200,"Buy without a selection does nothing");
        Check(preview.Select(previewShop,0,2),"An unowned crown can be previewed");
        Check(preview.RenderSlots(previewShop)[0]==2&&previewShop.outfits[0].slots[0]==0&&!previewShop.outfits[0].purchased[2]&&previewShop.coins==200,"Preview changes only rendered slots, never balance, ownership, or saved outfit");
        preview.Select(previewShop,4,2);
        Check(preview.RenderSlots(previewShop)[0]==0&&preview.RenderSlots(previewShop)[4]==2,"Selecting another item discards the previous unpaid preview");
        Check(preview.Confirm(previewShop)&&previewShop.coins==50&&previewShop.outfits[0].purchased[14]&&previewShop.outfits[0].slots[4]==2,"Explicit Buy pays for and equips only the selected item");
        preview.Confirm(previewShop); Check(previewShop.coins==50,"Repeated confirmation cannot charge twice");
        preview.Select(previewShop,0,2); Check(!preview.Confirm(previewShop)&&previewShop.coins==50&&previewShop.outfits[0].slots[0]==0,"Unaffordable Buy preserves the saved outfit");
        preview=new AccessoryPreview(0); Check(preview.RenderSlots(previewShop)[0]==0&&preview.RenderSlots(previewShop)[4]==2,"Leaving and reopening a preview keeps only confirmed purchases");
        var lockedPreview=new AccessoryPreview(1); Check(!lockedPreview.Select(previewShop,0,1)&&lockedPreview.RenderSlots(previewShop)==null,"Locked companions cannot preview outfits");
        Check(!preview.Select(previewShop,99,99),"Invalid preview choices fail safely");
        SurvivalTests();
        WindTests();
        Console.WriteLine("PASS: "+checks+" gameplay, purchases, survival, collision, and progression checks.");
    }
}
