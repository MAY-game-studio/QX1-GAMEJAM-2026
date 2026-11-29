#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System;
using System.IO;
public partial class PrisonGame {
    [MenuItem("画地为牢/验证派对黑盒规则")]
    public static void ValidatePartyPrototype(){
        if(EditorApplication.isPlaying){Debug.LogWarning("请停止 Play 后运行规则检查。");return;}
        GameObject go=new GameObject("Prototype validation");go.hideFlags=HideFlags.HideAndDontSave;
        int count=0;
        try{
            var g=go.AddComponent<PrisonGame>();g.BuildMap();g.ResetAttempt();
            Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);count++;};
            var fan=new Trap{kind=Kind.Fan,p=new Vector2(6,1.45f),direction=0};
            check(g.InFan(fan,new Vector2(9,1.45f)),"fan forward volume");
            check(!g.InFan(fan,new Vector2(3,1.45f)),"fan excludes rear");
            fan.direction=1;check(g.InFan(fan,new Vector2(6,4)),"fan rotation");
            g.selected=2;g.traps.Add(new Trap{kind=Kind.Manual,p=new Vector2(6,1.45f)});
            Vector2 anchor;string reason;
            check(!g.Placement(new Vector2(9,1.5f),out anchor,out reason),"manual spacing rejection");
            check(g.Placement(new Vector2(12,1.5f),out anchor,out reason),"manual spacing acceptance");
            check(!g.Placement(new Vector2(2,1.5f),out anchor,out reason),"spawn protection");
            var farther=new Trap{kind=Kind.Manual,p=new Vector2(20,1.45f)};g.traps.Add(farther);
            check(g.NearestManual()==g.traps[0],"nearest selection");
            g.ActivateNearest();check(g.traps[0].clock==0&&farther.clock<0,"only nearest activation");
            g.traps[0].clock=-1;g.ActivateNearest();check(farther.clock<0&&g.traps[0].clock<0,"cooldown never falls through");
            g.pos=new Vector2(25,1);check(g.NearestManual()==farther,"nearest changes with player");
            g.ResetAttempt();check(g.traps[0].clock<0&&g.traps[0].cooldown==0,"retry resets traps");
            g.traps.Clear();var bomb=new Trap{kind=Kind.Bomb,p=new Vector2(2.4f,1.45f)};g.traps.Add(bomb);g.phase=Phase.Run;g.Tick();
            check(bomb.clock>=0&&g.phase==Phase.Run,"bomb arms without instant damage");
            for(int i=0;i<130&&g.phase==Phase.Run;i++)g.Tick();
            check(g.phase==Phase.Result&&g.failures==1,"bomb delayed damage");
            g.ResetAttempt();check(!bomb.spent&&bomb.clock<0,"bomb reset");
            g.traps.Clear();g.phase=Phase.Run;g.pos=new Vector2(43.2f,1.1f);g.Tick();check(g.arrivals==1,"goal result");
            g.phase=Phase.Run;g.pos=new Vector2(15,-3.5f);g.Tick();check(g.failures==2,"fall result");
            g.ResetAttempt();g.traps.Clear();g.traps.Add(new Trap{kind=Kind.Fan,p=new Vector2(1.5f,1.45f),direction=0});g.phase=Phase.Run;for(int i=0;i<90;i++)g.Tick();check(g.pos.x>2.5f,"fan horizontal displacement");g.ResetAttempt();g.traps.Clear();g.traps.Add(new Trap{kind=Kind.Fan,p=new Vector2(2,1.45f),direction=1});g.phase=Phase.Run;for(int i=0;i<90;i++)g.Tick();check(g.pos.y>1.5f,"fan updraft overcomes gravity");string result="PASS: "+count+" party prototype rule checks. "+DateTime.Now.ToString("s");
            File.WriteAllText(Path.Combine(Application.dataPath,"../party-validation.txt"),result);Debug.Log(result);
        }catch(Exception e){Debug.LogException(e);File.WriteAllText(Path.Combine(Application.dataPath,"../party-validation.txt"),"FAIL: "+e.Message);throw;}
        finally{DestroyImmediate(go);}
    }
}
#endif

