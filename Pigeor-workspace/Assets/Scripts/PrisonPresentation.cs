using UnityEngine;
public partial class PrisonGame {
    const float VW=1280,VH=720;
    Color cyan=new Color(.25f,.85f,.9f), muted=new Color(.48f,.57f,.68f), panel=new Color(.075f,.1f,.15f);
    float Unit {get{return 1216f/WorldWidth;}}
    Vector2 Mouse {get{return new Vector2(Input.mousePosition.x/Screen.width*VW,(1-Input.mousePosition.y/Screen.height)*VH);}}
    Vector2 WorldMouse {get{return new Vector2((Mouse.x-32)/Unit,(560-Mouse.y)/Unit);}}
    Vector2 SP(Vector2 p){return new Vector2(32+p.x*Unit,560-p.y*Unit);}
    Rect SR(Rect r){Vector2 p=SP(new Vector2(r.x,r.yMax));return new Rect(p.x,p.y,r.width*Unit,r.height*Unit);}
    Color Tint(Kind kind){return kind==Kind.Fan?cyan:kind==Kind.Bomb?new Color(1,.61f,.24f):new Color(.83f,.49f,1);}
    void Box(Rect r,Color c){GUI.color=c;GUI.DrawTexture(r,pixel);GUI.color=Color.white;}
    void Text(Rect r,string text,int size=16,Color? color=null){GUI.Label(r,text,new GUIStyle(GUI.skin.label){font=font,fontSize=size,wordWrap=true,normal={textColor=color??Color.white}});}
    bool Button(Rect r,string text){return GUI.Button(r,text);}
    void Line(Vector2 a,Vector2 b,Color color,float width=2){Matrix4x4 before=GUI.matrix;Vector2 d=b-a;GUI.matrix=before*Matrix4x4.TRS(new Vector3(a.x,a.y,0),Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);Box(new Rect(0,0,d.magnitude,width),color);GUI.matrix=before;}
    void Circle(Vector2 p,float radius,Color color,float width=1){Vector2 center=SP(p);float r=radius*Unit;for(int i=0;i<48;i++){float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;Line(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*r,color,width);}}
    void Arrow(Vector2 p,Vector2 direction,Color color){Vector2 a=SP(p),b=SP(p+direction*.8f);Line(a,b,color,3);Vector2 d=(b-a).normalized;Vector2 n=new Vector2(-d.y,d.x);Line(b,b-d*9+n*5,color,3);Line(b,b-d*9-n*5,color,3);}
    void OnGUI(){if(pixel==null)return;Matrix4x4 previous=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/VW,Screen.height/VH,1));GUI.skin.font=font;GUI.skin.button.fontSize=16;
        Box(new Rect(0,0,VW,VH),new Color(.035f,.045f,.07f));Box(new Rect(0,0,VW,112),panel);
        Text(new Rect(28,14,650,42),"画地为牢  /  双人派对黑盒",26);
        Text(new Rect(28,58,900,30),"角色方 P"+runner+"：WASD    陷阱方 P"+(3-runner)+"：鼠标布置 / SPACE 激活最近机关",17,cyan);
        Text(new Rect(950,20,310,30),"测试 "+attempts+"   抵达 "+arrivals+"   失败 "+failures,16);
        Text(new Rect(950,54,310,30),"胜负规则待定 · ESC 暂停",14,muted);
        DrawWorld();
        if(phase==Phase.Build)DrawBuild();else DrawRunBar();
        Text(new Rect(28,116,1220,35),message,16,cyan);
        if(phase==Phase.Ready)Overlay("准备交接", "角色方 P"+runner+" 使用 WASD；陷阱方 P"+(3-runner)+" 使用空格。\nW 跳跃，S 加速下落；两人准备好后开始。",true);
        if(phase==Phase.Result)Overlay(outcome,"本次用时 "+elapsed.ToString("0.0")+" 秒。结果仅供验证，不计比赛胜负。",false);
        if(paused){Box(new Rect(0,0,VW,VH),new Color(0,0,0,.8f));Text(new Rect(470,270,400,50),"已暂停 · ESC 继续",30);}
        GUI.matrix=previous;
    }
    void DrawWorld(){
        for(int x=0;x<=46;x++)Line(SP(new Vector2(x,-2)),SP(new Vector2(x,14)),new Color(.075f,.1f,.14f),1);
        foreach(var b in blocks){Box(SR(b),new Color(.18f,.24f,.32f));Box(SR(new Rect(b.x,b.yMax-.08f,b.width,.08f)),new Color(.43f,.55f,.65f));}
        Box(SR(Goal),new Color(.1f,.55f,.48f,.3f));Text(SR(new Rect(42.4f,5,4,1)),"EXIT →",18,cyan);
        Text(SR(new Rect(1,3,4,1)),"START",13,muted);
        for(int i=1;i<trail.Count;i+=2)Line(SP(trail[i-1]),SP(trail[i]),new Color(.2f,.6f,.7f,.35f),2);
        Trap nearest=NearestManual();
        foreach(var t in traps)DrawTrap(t,phase==Phase.Run&&nearest==t);
        Color pc=phase==Phase.Build?new Color(.7f,.85f,1,.3f):Color.white;
        Box(SR(new Rect(pos.x+.08f,pos.y+.35f,.54f,.73f)),pc);Box(SR(new Rect(pos.x+.1f,pos.y+.72f,.5f,.13f)),panel);
        Box(SR(new Rect(pos.x+.08f,pos.y,.18f,.4f)),pc);Box(SR(new Rect(pos.x+.43f,pos.y,.18f,.4f)),pc);
        if(phase==Phase.Run&&nearest!=null){Line(SP(Center),SP(nearest.p),new Color(.83f,.49f,1,.4f),1);Text(new Rect(900,152,345,35),"SPACE → 最近机关 #"+(traps.IndexOf(nearest)+1),17,Tint(Kind.Manual));}
    }
    void DrawTrap(Trap t,bool nearest){Color c=Tint(t.kind);if(t.spent)c=muted;Vector2 p=t.p;Box(SR(new Rect(p.x-.4f,p.y-.4f,.8f,.8f)),panel);
        if(t.kind==Kind.Fan){for(int i=0;i<4;i++){float a=Time.realtimeSinceStartup*5+i*Mathf.PI/2;Line(SP(p),SP(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.36f),c,3);}Arrow(p+Directions[t.direction]*.6f,Directions[t.direction],c);if(phase==Phase.Build||InFan(t,Center)){Vector2 d=Directions[t.direction],n=new Vector2(-d.y,d.x);Line(SP(p+n),SP(p+n+d*fanRange),new Color(c.r,c.g,c.b,.35f));Line(SP(p-n),SP(p-n+d*fanRange),new Color(c.r,c.g,c.b,.35f));}}
        else if(t.kind==Kind.Bomb){Circle(p,.34f,c,3);if(!t.spent&&(phase==Phase.Build||t.clock>=0))Circle(p,t.clock>=0?bombRadius:bombSense,new Color(c.r,c.g,c.b,.45f));if(t.clock>=0){Text(SR(new Rect(p.x-.7f,p.y+1.7f,3,1)),Mathf.Max(0,bombDelay-t.clock).ToString("0.0"),17,c);}}
        else {Box(SR(new Rect(p.x-.3f,p.y-.2f,.6f,.4f)),c);if(phase==Phase.Build)Circle(p,manualSpacing,new Color(c.r,c.g,c.b,.18f));if(nearest){Circle(p,.65f,c,3);Text(SR(new Rect(p.x-1.2f,p.y+1.9f,4,1)),t.cooldown>0?t.cooldown.ToString("0.0")+"s":"SPACE",14,c);}}
        if(t.clock>=0){float delay=t.kind==Kind.Bomb?bombDelay:manualDelay;if(t.clock>=delay){Circle(p,t.kind==Kind.Bomb?bombRadius:manualRadius,Color.red,5);}else if(t.kind==Kind.Manual)Circle(p,manualRadius,Color.yellow,2);}
        Text(SR(new Rect(p.x-.3f,p.y-.6f,2,.6f)),"#"+(traps.IndexOf(t)+1),10,c);
    }
    void DrawBuild(){
        Box(new Rect(0,596,VW,124),panel);
        string[] hints={"持续施力 · R 切换风向","靠近后倒计时爆炸","空格激活最近的一个"};
        for(int i=0;i<3;i++){Rect r=new Rect(28+i*258,610,246,74);if(Button(r,""))selected=i;Box(new Rect(r.x,r.y,r.width,3),i==selected?Tint((Kind)i):muted);Text(new Rect(r.x+12,r.y+9,230,24),(i+1)+"  "+Names[i],18,Tint((Kind)i));Text(new Rect(r.x+12,r.y+39,230,26),hints[i],13);}
        if(Button(new Rect(820,610,150,36),"风向："+DirectionNames[direction]))direction=(direction+1)%4;
        if(Button(new Rect(986,610,260,74),"准备跑图 →")){phase=Phase.Ready;message="交接控制权；确认后才开始模拟。";}
        if(Button(new Rect(820,652,150,32),"清空陷阱"))traps.Clear();
        Text(new Rect(28,690,1180,25),"左键放置 · 右键删除 · 1/2/3 选类型 · R 旋转风扇 · 可空场开跑 · 手操间距 "+manualSpacing.ToString("0.0")+" 格",13,muted);
        if(paused)return;if(Mouse.y<155||Mouse.y>586||Mouse.x<32||Mouse.x>1248)return;
        Vector2 anchor;string reason;bool valid=Placement(WorldMouse,out anchor,out reason);
        if(valid){Box(SR(new Rect(anchor.x-.4f,anchor.y-.4f,.8f,.8f)),new Color(.3f,1,.6f,.6f));if(selected==0)Arrow(anchor,Directions[direction],Color.green);}else Box(new Rect(Mouse.x-8,Mouse.y-8,16,16),Color.red);
        Text(new Rect(Mathf.Clamp(Mouse.x+15,40,980),Mathf.Clamp(Mouse.y-32,165,550),280,34),reason,13,valid?Color.green:Color.red);
        if(Event.current.type==EventType.MouseDown){if(Event.current.button==0){if(valid){traps.Add(new Trap{kind=(Kind)selected,p=anchor,direction=direction});message=Names[selected]+" 已放置。";}else message=reason;Event.current.Use();}else if(Event.current.button==1){for(int i=traps.Count-1;i>=0;i--)if(Vector2.Distance(traps[i].p,WorldMouse)<1){traps.RemoveAt(i);message="已删除机关。";break;}Event.current.Use();}}
    }
    void DrawRunBar(){Box(new Rect(0,596,VW,124),panel);Text(new Rect(28,615,1000,35),phase==Phase.Run?"正在验证  /  "+elapsed.ToString("0.0")+" 秒":"等待下一次测试",22);Text(new Rect(28,660,1100,35),"风扇持续施力；炸弹感应启动；紫色连线指向唯一可操作机关，冷却时也不能操作其他机关。",16,muted);if(phase==Phase.Run&&Button(new Rect(1070,610,174,42),"结束本次测试")){phase=Phase.Build;ResetAttempt();message="已返回布置，本次测试未判定结果。";}}
    void Overlay(string title,string subtitle,bool ready){Box(new Rect(0,0,VW,VH),new Color(0,0,0,.72f));Box(new Rect(280,218,720,265),panel);Text(new Rect(312,240,650,48),title,32,cyan);Text(new Rect(312,300,650,80),subtitle,18);
        if(ready){if(Button(new Rect(312,398,310,52),"双方就绪 · 开始"))StartRun();if(Button(new Rect(646,398,310,52),"返回布置"))phase=Phase.Build;}
        else {if(Button(new Rect(308,398,202,52),"同场重试"))StartRun();if(Button(new Rect(535,398,202,52),"继续布置")){phase=Phase.Build;ResetAttempt();}if(Button(new Rect(762,398,202,52),"手动换边")){runner=3-runner;phase=Phase.Build;ResetAttempt();message="已手动换边；机关保留，可删除或清空。";}}
    }
}


