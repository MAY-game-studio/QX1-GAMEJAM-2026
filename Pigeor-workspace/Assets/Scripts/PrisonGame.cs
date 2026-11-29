using UnityEngine;
using System.Collections.Generic;

// Feasibility prototype. No scoring or automatic role-switch policy is implied.
public partial class PrisonGame : MonoBehaviour {
    public float moveSpeed=7, jumpSpeed=13, gravity=30;
    public float manualSpacing=4.5f, manualCooldown=1.8f;
    public float fanForce=42, fanRange=5, bombSense=2.4f, bombDelay=.9f, bombRadius=2;
    public float manualDelay=.18f, manualRadius=2;
    enum Phase { Build, Ready, Run, Result }
    enum Kind { Fan, Bomb, Manual }
    class Trap {
        public Kind kind; public Vector2 p; public int direction; public float clock=-1, cooldown;
        public bool spent;
    }
    readonly List<Rect> blocks=new List<Rect>();
    readonly List<Trap> traps=new List<Trap>();
    readonly List<Vector2> trail=new List<Vector2>();
    Phase phase=Phase.Build;
    Vector2 pos, velocity;
    int selected, direction, attempts, arrivals, failures, runner=1;
    bool grounded, jumpQueued, paused;
    float accumulator, jumpBuffer, coyote, elapsed, flash, windX;
    string message="选择陷阱后在地图表面点击放置；右键删除。", outcome="";
    Texture2D pixel; Font font;
    const float Step=1f/120f;
    const float WorldWidth=46;
    static readonly Vector2 Spawn=new Vector2(2,1.01f);
    static readonly Rect Goal=new Rect(43,1,1.5f,3);
    static readonly Vector2[] Directions={Vector2.right,Vector2.up,Vector2.left,Vector2.down};
    static readonly string[] DirectionNames={"向右","向上","向左","向下"};
    static readonly string[] Names={"固定 · 电风扇","自动 · 感应炸弹","手操 · 脉冲机关"};
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){if(FindObjectOfType<PrisonGame>()==null)new GameObject("Prison Game").AddComponent<PrisonGame>();}
    public static void EnsureCamera(){if(Camera.main!=null)return;var go=new GameObject("Main Camera");go.tag="MainCamera";go.transform.position=new Vector3(0,0,-10);var cam=go.AddComponent<Camera>();cam.orthographic=true;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.04f,.05f,.08f);}
    void Awake(){EnsureCamera();pixel=Texture2D.whiteTexture;font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},16);BuildMap();ResetAttempt();}
    void BuildMap(){blocks.Clear();blocks.Add(new Rect(0,0,14,1));blocks.Add(new Rect(17,0,14,1));blocks.Add(new Rect(34,0,12,1));blocks.Add(new Rect(8,1,3,1));blocks.Add(new Rect(22,1,3,1.5f));blocks.Add(new Rect(37,1,2,1));blocks.Add(new Rect(12,4.5f,7,.5f));blocks.Add(new Rect(28,4.5f,7,.5f));}
    void ResetAttempt(){pos=Spawn;velocity=Vector2.zero;grounded=false;jumpQueued=false;jumpBuffer=0;coyote=0;accumulator=0;elapsed=0;flash=0;windX=0;trail.Clear();foreach(var t in traps){t.clock=-1;t.cooldown=0;t.spent=false;}}
    void StartRun(){ResetAttempt();attempts++;phase=Phase.Run;message="角色方 WASD · 陷阱方 SPACE；只有高亮的最近手操机关可激活。";}
    void Update(){
        if(Input.GetKeyDown(KeyCode.Escape)){paused=!paused;accumulator=0;}
        if(paused)return;
        flash=Mathf.Max(0,flash-Time.deltaTime);
        if(phase==Phase.Build){if(Input.GetKeyDown(KeyCode.Alpha1))selected=0;if(Input.GetKeyDown(KeyCode.Alpha2))selected=1;if(Input.GetKeyDown(KeyCode.Alpha3))selected=2;if(Input.GetKeyDown(KeyCode.R))direction=(direction+1)%4;return;}
        if(phase!=Phase.Run)return;
        if(Input.GetKeyDown(KeyCode.W))jumpQueued=true;
        if(Input.GetKeyDown(KeyCode.Space))ActivateNearest();
        accumulator+=Mathf.Min(Time.deltaTime,.1f);
        while(accumulator>=Step&&phase==Phase.Run){accumulator-=Step;Tick();}
    }
    Rect Body(Vector2 p){return new Rect(p.x,p.y,.7f,1.1f);}
    Vector2 Center { get{return pos+new Vector2(.35f,.55f);} }
    void Tick(){
        elapsed+=Step;
        if(jumpQueued){jumpBuffer=.13f;jumpQueued=false;}
        jumpBuffer=Mathf.Max(0,jumpBuffer-Step);coyote=grounded?.1f:Mathf.Max(0,coyote-Step);
        if(jumpBuffer>0&&coyote>0){velocity.y=jumpSpeed;grounded=false;coyote=0;jumpBuffer=0;}
        float horizontal=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
        velocity.x=Mathf.MoveTowards(velocity.x,horizontal*moveSpeed,(grounded?50:24)*Step);
        velocity.y=Mathf.Max(-26,velocity.y-gravity*Step);
        if(Input.GetKey(KeyCode.S))velocity.y=Mathf.Max(-30,velocity.y-gravity*1.5f*Step);
        windX=Mathf.MoveTowards(windX,0,14*Step);foreach(var t in traps)if(t.kind==Kind.Fan&&InFan(t,Center)){windX+=Directions[t.direction].x*fanForce*Step;velocity.y+=Directions[t.direction].y*fanForce*Step;}windX=Mathf.Clamp(windX,-12,12);
        velocity.x=Mathf.Clamp(velocity.x,-16,16);velocity.y=Mathf.Clamp(velocity.y,-30,18);
        float horizontalSpeed=velocity.x+windX;pos.x+=horizontalSpeed*Step;
        foreach(var b in blocks)if(Body(pos).Overlaps(b)){pos.x=horizontalSpeed>=0?b.xMin-.7f:b.xMax;velocity.x=0;windX=0;}
        pos.x=Mathf.Clamp(pos.x,0,WorldWidth-.7f);
        pos.y+=velocity.y*Step;grounded=false;
        foreach(var b in blocks)if(Body(pos).Overlaps(b)){if(velocity.y<=0){pos.y=b.yMax;grounded=true;}else pos.y=b.yMin-1.1f;velocity.y=0;}
        foreach(var t in traps){
            t.cooldown=Mathf.Max(0,t.cooldown-Step);
            if(t.kind==Kind.Bomb&&!t.spent&&t.clock<0&&Vector2.Distance(Center,t.p)<bombSense){t.clock=0;message="感应炸弹已锁定，离开红色爆炸范围！";}
            if(t.clock<0)continue;
            t.clock+=Step;
            float delay=t.kind==Kind.Bomb?bombDelay:manualDelay;
            if(t.clock>=delay&&t.clock<delay+.24f&&Vector2.Distance(Center,t.p)<(t.kind==Kind.Bomb?bombRadius:manualRadius)){Finish(false,t.kind==Kind.Bomb?"感应炸弹命中":"手操机关命中");return;}
            if(t.clock>=delay+.24f){t.clock=-1;if(t.kind==Kind.Bomb)t.spent=true;}
        }
        if(trail.Count==0||Vector2.Distance(trail[trail.Count-1],Center)>.18f)trail.Add(Center);
        if(pos.y< -3){Finish(false,"跌出场地");return;}
        if(Body(pos).Overlaps(Goal))Finish(true,"抵达出口");
    }
    void Finish(bool arrived,string reason){phase=Phase.Result;outcome=reason;if(arrived)arrivals++;else failures++;flash=.3f;message="仅记录测试结果，不判定比赛胜负；可重试、继续布置或手动换边。";}
    bool InFan(Trap t,Vector2 point){Vector2 delta=point-t.p;Vector2 dir=Directions[t.direction];float along=Vector2.Dot(delta,dir);float across=Mathf.Abs(delta.x*dir.y-delta.y*dir.x);return along>0&&along<fanRange&&across<1;}
    Trap NearestManual(){Trap best=null;float distance=float.MaxValue;foreach(var t in traps){if(t.kind!=Kind.Manual)continue;float d=(t.p-Center).sqrMagnitude;if(d<distance){distance=d;best=t;}}return best;}
    void ActivateNearest(){Trap t=NearestManual();if(t==null){message="尚未放置手操机关。";return;}if(t.cooldown>0||t.clock>=0){message="最近的手操机关冷却中；不能改为激活更远的机关。";return;}t.clock=0;t.cooldown=manualCooldown;message="最近手操机关已激活！";}
    bool Placement(Vector2 cursor,out Vector2 anchor,out string reason){
        anchor=Vector2.zero;reason="请靠近平台上表面";float distance=1.3f;bool found=false;
        foreach(var b in blocks){if(cursor.x<b.xMin||cursor.x>b.xMax)continue;float d=Mathf.Abs(cursor.y-b.yMax);if(d<distance){distance=d;anchor=new Vector2(Mathf.Round(cursor.x*2)/2,b.yMax+.45f);found=true;}}
        if(!found)return false;
        if(anchor.x<5||anchor.x>41){reason="出生点和出口为保护区域";return false;}
        foreach(var b in blocks)if(b.Overlaps(new Rect(anchor.x-.4f,anchor.y-.4f,.8f,.8f))){reason="机关不能嵌入地形";return false;}
        foreach(var t in traps){if(Vector2.Distance(t.p,anchor)<1.2f){reason="与已有机关重叠";return false;}if(selected==2&&t.kind==Kind.Manual&&Vector2.Distance(t.p,anchor)<manualSpacing){reason="手操机关间距至少 "+manualSpacing.ToString("0.0")+" 格";return false;}}
        reason="可放置";return true;
    }
}

