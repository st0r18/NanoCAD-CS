using CadDustLab;

static class ControlChecks
{
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static V Forward(CameraPose view)=>new(Math.Sin(view.Yaw)*Math.Cos(view.Pitch),Math.Cos(view.Yaw)*Math.Cos(view.Pitch),Math.Sin(view.Pitch));
    public static void Run()
    {
        var scene=new Scene(File.ReadAllText("../../assets/scene.json"),true);
        var player=new Player(scene){MouseSensitivity=.0008};
        double yaw=player.Yaw;player.Look(100,50);
        Check(Math.Abs(Math.IEEERemainder(player.Yaw-yaw,2*Math.PI)-.08)<1e-10&&Math.Abs(player.Pitch+.04)<1e-10,"Reduced mouse sensitivity not applied to both axes");
        player.Look(-100,-50);Check(Math.Abs(player.Pitch)<1e-10,"Mouse motion does not reverse");
        var game=new Combat(scene);game.Bots.Clear();
        var originalEye=player.Eye;
        foreach(double pitch in new[]{1.45,-1.45})
        {
            player.SetAim(yaw,pitch);
            game.Step(0,player,new(Actions:new[]{KeyActions.CenterView}));
            Check(Math.Abs(game.RenderCamera(player).Pitch)<1e-10&&player.Yaw==yaw&&player.Eye==originalEye,"Home did not level the camera while preserving heading and position");
        }
        player.SetAim(yaw,.7);game.Step(0,player,new());
        Check(player.Pitch==.7&&game.ViewResets==2,"Home reset repeated without a new press");
        game.Handle(0x42);game.Step(0,player,new(Actions:new[]{KeyActions.CenterView}));
        Check(player.Pitch==.7&&game.ViewResets==2,"Home reset active in menu");game.CloseMenu();
        player.SetAim(yaw,0);
        var forward=Forward(player.Camera);var right=new V(Math.Cos(player.Yaw),-Math.Sin(player.Yaw),0);
        V Chest(double side,double distance)=>player.Eye+forward*distance+right*side;
        var near=new Combat.Bot{Id=1,Enemy=true,Eye=Chest(4,100)+new V(0,0,24),Speed=160};
        var off=new Combat.Bot{Id=2,Enemy=true,Eye=Chest(30,100)+new V(0,0,24),Speed=180};
        Check(scene.Trace(player.Eye,near.Eye-new V(0,0,24))>=.999,"Aim fixture occluded");
        game.Bots.Add(off);game.Bots.Add(near);
        game.Bots.Add(new Combat.Bot{Id=3,Enemy=false,Eye=Chest(0,80)+new V(0,0,24)});
        game.Bots.Add(new Combat.Bot{Id=4,Enemy=true,Health=0,Eye=Chest(0,80)+new V(0,0,24)});
        game.Step(0,player,new(Actions:new[]{KeyActions.CenterAim}));
        Check(game.AimTargetId==1&&game.AimSnaps==1,"Middle action did not choose nearest visible enemy to crosshair");
        Check(Forward(game.RenderCamera(player)).Dot((near.Eye-new V(0,0,24)-player.Eye).Unit)>.999999,"Crosshair not centered on chest");
        var snapped=player.Camera;near.Eye+=right*6;
        game.Step(0,player,new());Check(player.Camera==snapped&&game.AimSnaps==1,"Aim became continuous tracking");
        game.Step(0,player,new(Actions:new[]{KeyActions.CenterAim}));
        Check(game.AimSnaps==2&&player.Camera!=snapped,"Second click did not reacquire moving target");
        game.Handle(0x42);snapped=player.Camera;
        game.Step(0,player,new(Actions:new[]{KeyActions.CenterAim}));
        Check(game.AimSnaps==2&&player.Camera==snapped,"Aim active in buy menu");game.CloseMenu();
        game.Bots.Clear();
        game.Bots.Add(new Combat.Bot{Id=5,Enemy=true,Eye=player.Eye-Forward(player.Camera)*100+new V(0,0,24)});
        Check(!game.CenterAim(player)&&player.Camera==snapped,"Aim selected enemy behind camera");
        game.Bots.Clear();
        var wall=player.Eye+Forward(player.Camera)*6000;
        Check(scene.Trace(player.Eye,wall)<.999,"Wall fixture not occluded");
        game.Bots.Add(new Combat.Bot{Id=6,Enemy=true,Eye=wall+new V(0,0,24)});
        Check(!game.CenterAim(player)&&player.Camera==snapped,"Aim passed through wall");
        game.Bots.Clear();Check(!game.CenterAim(player)&&player.Camera==snapped,"No-target click moved camera");
        game.Bots.Add(near);game.HurtPlayer(500,player);
        Check(!game.CenterAim(player)&&player.Camera==snapped,"Dead player acquired target");
        game.Step(0,player,new(Actions:new[]{KeyActions.CenterView}));
        Check(player.Camera==snapped&&game.ViewResets==2,"Home changed death camera");
        var scoped=new Combat(scene);scoped.Bots.Clear();scoped.Buy(Combat.Catalog.Single(w=>w.Id=="awp"));scoped.ToggleScope();
        Check(scoped.MouseScale<1,"Scope sensitivity scaling lost");
        player.Reset(scene);var view=player.Camera;var f=Forward(view);var r=new V(Math.Cos(view.Yaw),-Math.Sin(view.Yaw),0);
        scoped.Bots.Add(new Combat.Bot{Id=7,Enemy=true,Eye=player.Eye+f*100+r*70+new V(0,0,24)});
        Check(!scoped.CenterAim(player),"Aim selected a target outside scoped view");
        player.SetAim(player.Yaw,-1);scoped.Step(0,player,new(Actions:new[]{KeyActions.CenterView}));
        Check(Math.Abs(scoped.RenderCamera(player).Pitch)<1e-10&&scoped.Scoped,"Home failed while scoped");
        Console.WriteLine("CONTROL CHECKS PASSED: 3x lower nanoCAD mouse scale, middle-click edge, visible enemy selection, moving target reacquisition, no auto-tracking, no teammate/dead/wall/rear/menu/death/scoped-offscreen target.");
    }
}
