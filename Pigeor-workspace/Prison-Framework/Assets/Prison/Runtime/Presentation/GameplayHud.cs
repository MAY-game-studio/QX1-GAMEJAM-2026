using System.Collections.Generic;
using Prison.Core;
using UnityEngine;
namespace Prison.Runtime
{
    // UI focus belongs to the physical player, independently of the current role.
    public sealed partial class PartyGameUI
    {
        private enum BuildFocus { Offer0, Offer1, Offer2, Refresh, Confirm, Tape, Position, Direction, Erase }
        private readonly BuildFocus[] focus={BuildFocus.Tape,BuildFocus.Offer0};
        private readonly float[] repeatAt=new float[2];
        private int hudRound=-1,hudRevision=-1;
        private readonly bool[] waitForRelease={true,true};
        private Vector2 cursor,lockedAnchor;
        private int mouseToolPlayer;
        private Vector2 previousMouse=new Vector2(-1,-1);
        private TrapActor eraseTarget;
        private Texture2D hudCircle,hudPaper;
        private readonly Color ink=new Color(.22f,.25f,.21f),paperTint=new Color(.97f,.95f,.87f),p1Ink=new Color(.17f,.46f,.43f),p2Ink=new Color(.63f,.29f,.24f);
        public string BuildInteractionMode=>focus[game.Session.Trapper-1].ToString();
        public Vector2 PlacementCursor=>cursor;
        public Vector2 PlacementDirection=>placementFacing;
        public void SetPlacementCursor(Vector2 world){cursor=world;}
        private void ResetHud()
        {
            hudRound=game.Match.RoundNumber;hudRevision=game.Shop.Revision;selection=-1;eraseTarget=null;
            focus[game.Session.Runner-1]=BuildFocus.Tape;focus[game.Session.Trapper-1]=BuildFocus.Offer0;
            placementFacing=Vector2.right;notice="";mouseToolPlayer=0;
            waitForRelease[0]=waitForRelease[1]=true;repeatAt[0]=repeatAt[1]=Time.unscaledTime+.25f;
            cursor=game.CurrentMap==null?new Vector2(40,22):new Vector2(game.CurrentMap.width*.5f,game.CurrentMap.height*.5f)*game.CurrentMap.cellSize;
        }
        private void UpdateHud()
        {
            if(game.Session==null||game.Session.Phase!=RoundPhase.Build||game.Scenes.IsLoading)return;
            if(hudRound!=game.Match.RoundNumber||hudRevision!=game.Shop.Revision)ResetHud();
            for(int player=1;player<=2;player++)
            {
                if(!game.CanEditBuild(player))continue;
                KeyCode left=player==1?KeyCode.A:KeyCode.LeftArrow,right=player==1?KeyCode.D:KeyCode.RightArrow;
                KeyCode up=player==1?KeyCode.W:KeyCode.UpArrow,down=player==1?KeyCode.S:KeyCode.DownArrow;
                if(waitForRelease[player-1]){if(!UnityEngine.Input.GetKey(KeyboardInputSource.ConfirmKey(player))&&!UnityEngine.Input.GetKey(left)&&!UnityEngine.Input.GetKey(right)&&!UnityEngine.Input.GetKey(up)&&!UnityEngine.Input.GetKey(down))waitForRelease[player-1]=false;continue;}
                var delta=Vector2.zero;
                if(UnityEngine.Input.GetKey(left))delta=Vector2.left;else if(UnityEngine.Input.GetKey(right))delta=Vector2.right;
                else if(UnityEngine.Input.GetKey(up))delta=Vector2.up;else if(UnityEngine.Input.GetKey(down))delta=Vector2.down;
                bool pressed=UnityEngine.Input.GetKeyDown(left)||UnityEngine.Input.GetKeyDown(right)||UnityEngine.Input.GetKeyDown(up)||UnityEngine.Input.GetKeyDown(down);
                if(delta!=Vector2.zero&&(pressed||Time.unscaledTime>=repeatAt[player-1]))
                {NavigateBuild(player,delta);repeatAt[player-1]=Time.unscaledTime+(pressed?.25f:focus[player-1]==BuildFocus.Position?.055f:.16f);}
                if(UnityEngine.Input.GetKeyDown(KeyboardInputSource.ConfirmKey(player)))InteractBuild(player);
            }
        }
        private Vector2 FocusPoint(int player,BuildFocus item)
        {
            int index=(int)item;if(index<3)return new Vector2(380+index*260,620);
            if(item==BuildFocus.Refresh)return new Vector2(1150,585);
            if(item==BuildFocus.Tape)return new Vector2(player==1?130:1150,395);
            return new Vector2(player==1?550:730,480);
        }
        private List<BuildFocus> AvailableFocus(int player)
        {
            var result=new List<BuildFocus>{BuildFocus.Confirm};
            if(player==game.Session.Runner)result.Add(BuildFocus.Tape);
            else {if(!game.Shop.ChoiceTaken)for(int i=0;i<Mathf.Min(3,game.Shop.Offers.Count);i++)result.Add((BuildFocus)i);result.Add(BuildFocus.Refresh);}
            return result;
        }
        public void NavigateBuild(int player,Vector2 direction)
        {
            if(player<1||player>2||!game.CanEditBuild(player)||direction==Vector2.zero)return;
            var current=focus[player-1];
            if(current==BuildFocus.Direction){placementFacing=TrapOrientation.Cardinal(direction);return;}
            if(current==BuildFocus.Position)
            {
                float cell=game.CurrentMap.cellSize;var next=cursor+direction*cell;
                // Leaving the lower edge returns focus to the sticker tray.
                if(next.y<0){focus[player-1]=(BuildFocus)Mathf.Max(0,selection);selection=-1;return;}
                cursor=new Vector2(Mathf.Clamp(next.x,0,game.CurrentMap.width*cell),Mathf.Clamp(next.y,0,game.CurrentMap.height*cell));return;
            }
            if(current==BuildFocus.Erase)
            {
                if(eraseTarget==null){focus[player-1]=BuildFocus.Tape;return;}
                var from=eraseTarget.ControlPoint;TrapActor next=null;float best=float.MaxValue;
                foreach(var actor in game.Arena.Traps.Actors)
                {
                    if(actor==null||actor==eraseTarget)continue;var delta=actor.ControlPoint-from;float dot=Vector2.Dot(delta,direction);
                    if(dot<=.01f)continue;float score=delta.sqrMagnitude/dot;if(score<best){best=score;next=actor;}
                }
                if(next!=null)eraseTarget=next;else {focus[player-1]=BuildFocus.Tape;eraseTarget=null;}return;
            }
            var origin=FocusPoint(player,current);float nearest=float.MaxValue;var chosen=current;
            // Coordinates on screen have a downward positive y axis.
            var screenDirection=new Vector2(direction.x,-direction.y);
            foreach(var candidate in AvailableFocus(player))
            {if(candidate==current)continue;var delta=FocusPoint(player,candidate)-origin;float dot=Vector2.Dot(delta,screenDirection);if(dot<=0)continue;float score=delta.sqrMagnitude/dot;if(score<nearest){nearest=score;chosen=candidate;}}
            focus[player-1]=chosen;
        }
        public void InteractBuild(int player)
        {
            if(player<1||player>2||!game.CanEditBuild(player)||game.Arena==null)return;
            GameAudio.Play(SoundCue.Click);
            switch(focus[player-1])
            {
                case BuildFocus.Confirm:game.ConfirmBuild(player);if(player==game.Session.Trapper)selection=-1;break;
                case BuildFocus.Refresh:if(game.TryRefreshShop(out notice))ResetHud();break;
                case BuildFocus.Tape:
                    if(!game.Match.TapePurchased&&!game.TryBuyTape(out notice))return;
                    if(game.Match.TapeUsed){notice="本回合已使用涂改带";return;}
                    focus[player-1]=BuildFocus.Erase;eraseTarget=FirstTrap();notice=eraseTarget==null?"暂时没有陷阱，可等待陷阱方布置":"方向键选择贴纸，确认涂掉";break;
                case BuildFocus.Erase:
                    if(eraseTarget!=null&&game.TryEraseTrap(eraseTarget.ControlPoint,out notice)){eraseTarget=null;focus[player-1]=BuildFocus.Tape;notice="已涂掉陷阱贴纸";}break;
                case BuildFocus.Position:ConfirmPosition();break;
                case BuildFocus.Direction:FinishPlacement();break;
                default:
                    if(game.Shop.ChoiceTaken){notice="本组贴纸已三选一，可刷新新的一组";return;}
                    selection=(int)focus[player-1];if(selection>=game.Shop.Offers.Count)return;
                    if(!game.Match.CanBuy(player,game.Shop.Offers[selection].cost)){notice="金币不足";selection=-1;GameAudio.Play(SoundCue.Invalid);return;}
                    GameAudio.Play(SoundCue.Peel);placementFacing=Vector2.right;focus[player-1]=BuildFocus.Position;notice="方向键移动，确认位置";break;
            }
        }
        private TrapActor FirstTrap(){foreach(var actor in game.Arena.Traps.Actors)if(actor!=null)return actor;return null;}
        private bool Selected(out TrapDefinition definition)
        {definition=selection>=0&&selection<game.Shop.Offers.Count?game.Shop.Offers[selection]:null;return definition!=null;}
        private void ConfirmPosition()
        {
            if(!Selected(out var definition))return;
            if(!game.Arena.Traps.TryGetAnchor(definition,cursor,out lockedAnchor,out notice)){GameAudio.Play(SoundCue.Invalid);return;}
            if(definition.directional)
            {
                bool available=false;
                foreach(var facing in new[]{Vector2.right,Vector2.up,Vector2.left,Vector2.down})
                    if(!game.Arena.Level.IsProtected(lockedAnchor)&&game.Arena.Traps.CanPlace(definition,lockedAnchor,game.Config.placementSpacing,game.Config.manualSpacing,out notice,facing)){available=true;break;}
                if(!available){notice="此处没有可放置的方向，请调整位置";GameAudio.Play(SoundCue.Invalid);return;}
                focus[game.Session.Trapper-1]=BuildFocus.Direction;placementFacing=Vector2.right;notice="位置已确定 · 方向键选择朝向，再次确认放置";
            }
            else FinishPlacement();
        }
        private void FinishPlacement()
        {
            if(!Selected(out var definition))return;
            if(game.PlaceTrap(definition,lockedAnchor,definition.directional?placementFacing:Vector2.up,out notice))
            {game.Shop.Choose(definition);notice=definition.displayName+" 已布置 · 本组已选完";focus[game.Session.Trapper-1]=BuildFocus.Confirm;selection=-1;hudRevision=game.Shop.Revision;}
        }
        private void CancelPlacement(){focus[game.Session.Trapper-1]=(BuildFocus)Mathf.Max(0,selection);selection=-1;notice="已返回选项";}
        private void EnsureHudArt()
        {
            if(hudCircle!=null)return;hudPaper=(Resources.Load<Texture2D>("ArtPack/Menu/Front")??Resources.Load<Texture2D>("Menu/NotebookFront"));
            const int n=128;hudCircle=new Texture2D(n,n,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave};var colors=new Color[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){float d=new Vector2(x+.5f-n*.5f,y+.5f-n*.5f).magnitude/(n*.5f);colors[y*n+x]=new Color(1,1,1,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.96f,.99f,d)));}
            hudCircle.SetPixels(colors);hudCircle.Apply();
        }
        private void DisposeHud(){if(hudCircle!=null)Destroy(hudCircle);}
        private void HudLabel(Rect r,string text,int size=18,Color? color=null,TextAnchor align=TextAnchor.MiddleCenter)
        {GUI.Label(r,text,new GUIStyle(GUI.skin.label){font=font,fontSize=size,alignment=align,wordWrap=true,normal={textColor=color??ink}});}
        private void Paper(Rect r)
        {Box(new Rect(r.x+4,r.y+5,r.width,r.height),new Color(0,0,0,.12f));if(hudPaper!=null)GUI.DrawTexture(r,hudPaper,ScaleMode.StretchToFill);else Box(r,paperTint);HudBorder(r,ink,1);}
        private void HudBorder(Rect r,Color c,float w=2){Box(new Rect(r.x,r.y,r.width,w),c);Box(new Rect(r.x,r.yMax-w,r.width,w),c);Box(new Rect(r.x,r.y,w,r.height),c);Box(new Rect(r.xMax-w,r.y,w,r.height),c);}
        private void Disc(Rect r,Color c){GUI.color=c;GUI.DrawTexture(r,hudCircle);GUI.color=Color.white;}
        private bool HudButton(Rect r,string label,int player,BuildFocus item,bool enabled=true,bool circle=false)
        {
            bool hover=r.Contains(Event.current.mousePosition)&&(!circle||(Event.current.mousePosition-r.center).sqrMagnitude<=r.width*r.width*.25f);
            bool selected=focus[player-1]==item&&!game.BuildTurn.HasConfirmed(player);var c=player==1?p1Ink:p2Ink;
            if(circle){Disc(new Rect(r.x-7,r.y-7,r.width+14,r.height+14),selected?c:ink);Disc(r,hover||selected?new Color(.96f,.88f,.64f):paperTint);}
            else {Paper(r);if(selected){Box(r,new Color(c.r,c.g,c.b,.16f));HudBorder(r,c,5);HudBorder(new Rect(r.x-3,r.y-3,r.width+6,r.height+6),Color.white,2);}if(hover)Box(r,new Color(.85f,.65f,.25f,.12f));}
            if(!enabled)Box(r,new Color(.65f,.65f,.6f,.23f));
            if(selected){PackArt.Draw(player==1?"UI/P1Right":"UI/P2Right",new Rect(r.x-46,r.center.y-15,40,30));HudLabel(new Rect(r.x-2,r.y-22,r.width,22),"▶ P"+player+" 选中",18,c);}
            if(item==BuildFocus.Confirm)PackArt.Draw(player==1?"UI/P1Ready":"UI/P2Ready",new Rect(r.x+3,r.y+3,26,r.height-6));
            if(item==BuildFocus.Tape){PackArt.Draw("UI/CorrectionTape",new Rect(r.x+20,r.y+8,r.width-40,44));HudLabel(new Rect(r.x,r.y+55,r.width,r.height-55),label,16,enabled?ink:new Color(.5f,.5f,.45f));}else HudLabel(r,label,18,enabled?ink:new Color(.5f,.5f,.45f));
            // Mouse clicks are an optional alternative; keyboard confirms are handled per player in Update.
            if(enabled&&hover&&Event.current.type==EventType.MouseDown&&Event.current.button==0){mouseToolPlayer=player;focus[player-1]=item;Event.current.Use();return true;}return false;
        }
        private void DrawGameplayHud()
        {
            EnsureHudArt();float t=Mathf.SmoothStep(0,1,game.BuildViewBlend);
            if(t>.001f)
            {
                // Camera clears only its viewport. Cover the surrounding area with notebook paper.
                var viewport=GameplayHudLayout.CameraViewport(game.BuildViewBlend);
                var map=new Rect(viewport.x*1280,(1-viewport.yMax)*720,viewport.width*1280,viewport.height*720);
                DrawPaperBackground(new Rect(0,0,1280,map.y));DrawPaperBackground(new Rect(0,map.yMax,1280,720-map.yMax));
                DrawPaperBackground(new Rect(0,map.y,map.x,map.height));DrawPaperBackground(new Rect(map.xMax,map.y,1280-map.xMax,map.height));
                HudBorder(map,ink,2);
                var saved=GUI.matrix;GUI.matrix=saved*Matrix4x4.Translate(new Vector3(-260*(1-t),0));DrawSide(1);GUI.matrix=saved*Matrix4x4.Translate(new Vector3(260*(1-t),0));DrawSide(2);GUI.matrix=saved;
                GUI.matrix=saved*Matrix4x4.Translate(new Vector3(0,290*(1-t)));DrawBuildControls();GUI.matrix=saved;
                if(game.Session.Phase==RoundPhase.Build&&t>.95f)DrawBuildMapTools();
                Paper(new Rect(540,-55*(1-t)+8,200,40));HudLabel(new Rect(540,-55*(1-t)+8,200,40),"第 "+game.DisplayRound+" / "+game.Config.matchRounds+" 回合（"+game.AttemptInRound+"/2）",21);
                var timer=new Rect(600,78,80,54);Disc(timer,new Color(.98f,.95f,.83f,.95f));PackArt.Draw("UI/Timer",new Rect(timer.x-32,timer.y+8,32,37));PackArt.Number(Mathf.CeilToInt(game.BuildTurn.Remaining),new Rect(timer.x+10,timer.y+5,60,42));
            }
            else if(game.Session.Phase==RoundPhase.Run||game.Session.Phase==RoundPhase.Pause)
            {
                Box(new Rect(450,8,380,38),new Color(.97f,.95f,.87f,.8f));HudLabel(new Rect(450,8,380,38),"第 "+game.DisplayRound+" / "+game.Config.matchRounds+" 回合   ·   "+game.Arena.Seconds.ToString("0.0")+" 秒",18);
                Box(new Rect(180,682,920,30),new Color(.97f,.95f,.87f,.82f));HudLabel(new Rect(180,682,920,30),"P"+game.Session.Runner+"  "+Keys(game.Session.Runner)+"    /    P"+game.Session.Trapper+"  "+ManualKey()+" 激活手操陷阱    /    Esc 暂停",15);
            }
        }
        private void DrawPaperBackground(Rect r)
        {
            if(r.width<=0||r.height<=0)return;
            if(hudPaper!=null)GUI.DrawTextureWithTexCoords(r,hudPaper,new Rect(r.x/1280,1-r.yMax/720,r.width/1280,r.height/720));else Box(r,paperTint);
        }
        private void DrawSide(int player)
        {
            float x=player==1?25:1045;bool runner=game.Session.Runner==player;var color=player==1?p1Ink:p2Ink;
            var avatar=new Rect(x+36,22,138,138);Disc(new Rect(avatar.x-3,avatar.y-3,144,144),color);Disc(avatar,paperTint);
            Sprite sprite=null;
            sprite=PackArt.Sprite(runner?"UI/RunnerAvatar":"UI/TrapperAvatar");
            if(sprite==null&&runner&&game.Arena!=null){var view=game.Arena.Runner.GetComponentInChildren<RunnerAnimationView>();if(view!=null)sprite=view.GetComponentInChildren<SpriteRenderer>().sprite;}
            if(sprite==null&&!runner)foreach(var d in game.Catalog.definitions)if(d.prefab is PencilTrap){sprite=d.icon;break;}
            DrawSprite(sprite,new Rect(avatar.x+28,avatar.y+10,82,92),Color.white,true);
            HudLabel(new Rect(avatar.x,avatar.y+101,138,28),runner?"小恐龙":"邪恶铅笔头",17,color);
            HudLabel(new Rect(x,169,210,30),"P"+player+" · "+(runner?"角色方":"陷阱方"),21,color);
            var state=game.Match.Player(player);Paper(new Rect(x,212,210,44));HudLabel(new Rect(x,212,210,44),"金币    "+state.Coins,22);PackArt.Draw("UI/Coin",new Rect(x+12,218,30,32));
            Paper(new Rect(x,270,210,44));HudLabel(new Rect(x,270,210,44),"分数    "+state.Score,22);PackArt.Draw("UI/Score",new Rect(x+9,278,42,27));
            if(runner)
            {
                string label=game.Match.TapeUsed?"涂改带\n本回合已用":game.Match.TapePurchased?"涂改带\n选择贴纸":"涂改带\n"+game.Config.correctionTapeCost+" 金币";
                if(HudButton(new Rect(x+48,338,114,114),label,player,BuildFocus.Tape,game.CanEditBuild(player)&&!game.Match.TapeUsed&&(game.Match.TapePurchased||state.Coins>=game.Config.correctionTapeCost),true))InteractBuild(player);
                HudLabel(new Rect(x,460,210,48),"每回合一次\n涂掉场上一个陷阱贴纸",14);
            }
            var keyNames=player==1?new[]{"A","W","S","D","J"}:new[]{"left","up","down","right","space"};for(int k=0;k<keyNames.Length;k++)PackArt.Draw("Keys/"+keyNames[k],new Rect(x+5+k*40,565,36,33));
            HudLabel(new Rect(x,520,210,60),player==1?"WASD 选择\nJ 确认":"方向键选择\n空格确认",16,color);
            if(game.BuildTurn.HasConfirmed(player))HudLabel(new Rect(x,590,210,35),"✓ 已确认",22,color);
        }
        private void DrawBuildControls()
        {
            int trapper=game.Session.Trapper;bool editing=game.CanEditBuild(trapper);
            Paper(new Rect(250,552,780,155));PackArt.Draw("Stickers/TrayBlue",new Rect(255,580,770,120),null,false);HudLabel(new Rect(270,557,740,25),game.Shop.ChoiceTaken?"本组贴纸已选完 · 可付费刷新":"陷阱贴纸三选一   /   P"+trapper+" 先确认贴纸，再选择位置",16,p2Ink);
            int hovered=-1;
            for(int i=0;i<Mathf.Min(3,game.Shop.Offers.Count);i++)
            {
                var d=game.Shop.Offers[i];var r=new Rect(326+i*260,583,108,108);
                if(HudButton(r,"",trapper,(BuildFocus)i,editing&&!game.Shop.ChoiceTaken&&game.Match.CanBuy(trapper,d.cost),true))InteractBuild(trapper);
                DrawSprite(d.icon,new Rect(r.x+20,r.y+8,68,66),game.Shop.ChoiceTaken?new Color(1,1,1,.25f):Color.white,true);HudLabel(new Rect(r.x-60,r.y+73,228,28),d.displayName+" · "+d.cost+" 金币",16);
                if(r.Contains(Event.current.mousePosition))hovered=i;
            }
            if(HudButton(new Rect(1060,555,198,88),"刷新陷阱贴纸\n"+game.Config.refreshCost+" 金币",trapper,BuildFocus.Refresh,editing&&game.Match.CanBuy(trapper,game.Config.refreshCost)))InteractBuild(trapper);
            var ready=new Rect(454,447,372,78);Paper(ready);HudLabel(new Rect(454,449,372,28),"确认结束布置  （"+game.BuildTurn.ConfirmedCount+"/2）",20);
            for(int p=1;p<=2;p++)if(HudButton(new Rect(466+(p-1)*180,485,168,32),"P"+p+" "+(game.BuildTurn.HasConfirmed(p)?"已确认":p==1?"J 确认":"空格确认"),p,BuildFocus.Confirm,game.CanEditBuild(p)))InteractBuild(p);
            if(hovered<0&&(int)focus[trapper-1]<Mathf.Min(3,game.Shop.Offers.Count))hovered=(int)focus[trapper-1];
            if(hovered>=0)
            {
                var d=game.Shop.Offers[hovered];var r=new Rect(254,439,190,105);Box(new Rect(r.x+3,r.y+4,r.width,r.height),new Color(0,0,0,.12f));Box(r,new Color(.98f,.91f,.61f));PackArt.Draw("UI/Note1",r,null,false);
                HudLabel(new Rect(r.x+10,r.y+5,r.width-20,26),d.displayName,18);
                var body=new Rect(r.x+10,r.y+31,r.width-20,70);var style=new GUIStyle(GUI.skin.label){font=font,fontSize=14,wordWrap=true,normal={textColor=ink}};
                while(style.fontSize>10&&style.CalcHeight(new GUIContent(d.description),body.width)>body.height)style.fontSize--;
                GUI.Label(body,d.description,style);
            }
            PackArt.Draw("UI/Refresh",new Rect(1218,525,38,38));
            string status=string.IsNullOrEmpty(notice)?"双方确认或倒计时结束后进入对局":notice;
            HudLabel(new Rect(450,526,590,25),status,14);
        }
        private void DrawBuildMapTools()
        {
            if(game.Arena==null||Camera.main==null)return;int trapper=game.Session.Trapper,runner=game.Session.Runner;
            bool inside=GameplayHudLayout.BuildMap.Contains(Event.current.mousePosition);
            // Runtime IMGUI need not deliver MouseMove; repaint events still carry the current pointer.
            bool mouseMoved=previousMouse!=Event.current.mousePosition;previousMouse=Event.current.mousePosition;
            if(Selected(out var d)&&game.CanEditBuild(trapper))
            {
                bool choosing=focus[trapper-1]==BuildFocus.Direction;
                if(mouseToolPlayer==trapper&&!choosing&&inside&&(mouseMoved||Event.current.type==EventType.MouseDown))
                {cursor=Camera.main.ScreenToWorldPoint(new Vector3(UnityEngine.Input.mousePosition.x,UnityEngine.Input.mousePosition.y,10));}
                var facing=d.directional?placementFacing:Vector2.up;
                bool valid=true;Vector2 anchor=lockedAnchor;string reason="";
                if(!choosing)valid=game.Arena.Traps.TryGetAnchor(d,cursor,out anchor,out reason);
                if(valid)valid=game.Arena.Traps.CanPlace(d,anchor,game.Config.placementSpacing,game.Config.manualSpacing,out reason,facing);
                if(valid&&game.Arena.Level.IsProtected(anchor)){valid=false;reason="出生点与终点附近不能布置";}
                var color=valid?new Color(.2f,.7f,.4f):new Color(.85f,.2f,.2f);
                foreach(var a in game.Arena.Traps.Actors)if(a!=null)Outline(TrapPlacementService.FootprintBounds(a.Definition,a.transform.position,a.Facing),new Color(.2f,.5f,.7f,.6f),false);
                Outline(TrapPlacementService.BoundsFor(d,anchor,true,facing),color);
                if(d.collisionArea.IsValid)Outline(TrapPlacementService.CollisionBounds(d,anchor,facing),new Color(.9f,.6f,.15f),false);
                var image=WorldRect(d.prefab is AdhesiveTapeTrap?TrapPlacementService.FootprintBounds(d,anchor,facing):TrapPlacementService.CollisionBounds(d,anchor,facing));
                if(d.prefab is TapePendulumTrap&&TapePendulumTrap.TrySupport(d,anchor,out var pivot,out _,out _)){var a=WorldRect(new Rect(anchor,Vector2.zero)).position;var b=WorldRect(new Rect(pivot,Vector2.zero)).position;var old=GUI.matrix;GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);Box(new Rect(a.x,a.y,Vector2.Distance(a,b),2),ink);GUI.matrix=old;}
                if(d.directional)
                {var center=image.center;var unrotated=WorldRect(new Rect(TrapPlacementService.CollisionBounds(d,anchor,facing).center-d.collisionArea.size*.5f,d.collisionArea.size));var matrix=GUI.matrix;float sx=(float)Screen.width/1280,sy=(float)Screen.height/720;
                    GUI.matrix=Matrix4x4.Translate(new Vector3(center.x*sx,center.y*sy))*Matrix4x4.Rotate(Quaternion.Euler(0,0,-TrapOrientation.Angle(facing)))*Matrix4x4.Scale(new Vector3(sx,sy,1));
                    DrawSprite(d.icon,new Rect(-unrotated.width*.5f,-unrotated.height*.5f,unrotated.width,unrotated.height),new Color(1,1,1,.65f),true,true);GUI.matrix=matrix;}
                else
                {
                    if(d.prefab is EraserDropTrap eraser)
                    {var size=new Vector2(d.supportWidth,d.supportHeight);DrawSprite(eraser.SupportSprite,WorldRect(new Rect(anchor+new Vector2(-size.x*.5f,-size.y),size)),new Color(1,1,1,.65f));}
                    DrawSprite(d.icon,image,new Color(1,1,1,.65f),!(d.prefab is AdhesiveTapeTrap));
                }
                if(d.prefab is BlackHoleTrap)Outline(new Rect(TrapPlacementService.CollisionBounds(d,anchor).center-d.influenceSize*.5f,d.influenceSize),new Color(.6f,.3f,.8f,.6f),false);
                var hint=new Rect(380,386,520,30);Box(hint,new Color(.97f,.95f,.87f,.92f));HudLabel(hint,choosing?"选择方向  "+TrapOrientation.Symbol(facing)+"  ·  再次确认放置":valid?"方向键移动 · 确认位置 · 移出地图下沿返回":reason,14,choosing?ink:color);
                if(choosing)
                {
                    var center=WorldRect(new Rect(anchor,Vector2.zero)).position;
                    var dirs=new[]{Vector2.right,Vector2.up,Vector2.left,Vector2.down};
                    foreach(var direction in dirs){var point=center+new Vector2(direction.x,-direction.y)*38;var r=new Rect(point.x-17,point.y-17,34,34);Disc(r,paperTint);HudLabel(r,TrapOrientation.Symbol(direction),22,direction==facing?p2Ink:ink);if(mouseToolPlayer==trapper&&Event.current.type==EventType.MouseDown&&Event.current.button==0&&r.Contains(Event.current.mousePosition)){placementFacing=direction;Event.current.Use();}}
                }
                if(mouseToolPlayer==trapper&&inside&&Event.current.type==EventType.MouseDown&&Event.current.button==0){if(choosing)FinishPlacement();else ConfirmPosition();Event.current.Use();}
                if(Event.current.type==EventType.MouseDown&&Event.current.button==1){CancelPlacement();Event.current.Use();}
                if(HudButton(new Rect(840,446,180,36),"返回贴纸选项",trapper,BuildFocus.Position)){CancelPlacement();}
            }
            if(focus[runner-1]==BuildFocus.Erase&&game.CanEditBuild(runner))
            {
                if(eraseTarget==null)eraseTarget=FirstTrap();
                if(mouseToolPlayer==runner&&inside&&(mouseMoved||Event.current.type==EventType.MouseDown))
                {var point=(Vector2)Camera.main.ScreenToWorldPoint(new Vector3(UnityEngine.Input.mousePosition.x,UnityEngine.Input.mousePosition.y,10));eraseTarget=game.Arena.Traps.TrapAt(point);}
                if(eraseTarget!=null)Outline(TrapPlacementService.FootprintBounds(eraseTarget.Definition,eraseTarget.transform.position,eraseTarget.Facing),p1Ink);
                if(mouseToolPlayer==runner&&inside&&Event.current.type==EventType.MouseDown&&Event.current.button==0){InteractBuild(runner);Event.current.Use();}
            }
        }
    }
}
