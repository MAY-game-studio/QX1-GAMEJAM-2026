using System;
using System.Collections.Generic;
using UnityEngine;
namespace Prison.Runtime
{
    // Clicks use the unchanged layout rect. Only the subsequent drawing is animated.
    public static class ButtonHover
    {
        private sealed class State
        {
            public float amount,velocity,focusAmount,focusVelocity;
            public int seenFrame=-1,updatedFrame=-1;
        }
        private static readonly Dictionary<int,State> states=new Dictionary<int,State>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset(){states.Clear();}

        public static Scope Begin(string key,Rect bounds,bool enabled=true,bool? hovered=null,bool focused=false)
        {
            int id=GUIUtility.GetControlID(key.GetHashCode(),FocusType.Passive,bounds);
            if(!states.TryGetValue(id,out var state)){state=new State();states.Add(id,state);}
            int frame=Time.frameCount;
            if(state.seenFrame>=0&&frame-state.seenFrame>1){state.amount=state.velocity=state.focusAmount=state.focusVelocity=0;}
            state.seenFrame=frame;
            if(!GUI.enabled){state.amount=state.velocity=state.focusAmount=state.focusVelocity=0;}
            else if(Event.current.type==EventType.Repaint&&state.updatedFrame!=frame)
            {
                state.updatedFrame=frame;
                bool inside=enabled&&(hovered??bounds.Contains(Event.current.mousePosition));
                state.amount=Mathf.SmoothDamp(state.amount,inside?1:0,ref state.velocity,.09f,Mathf.Infinity,Mathf.Min(Time.unscaledDeltaTime,.05f));
                state.focusAmount=Mathf.SmoothDamp(state.focusAmount,focused?1:0,ref state.focusVelocity,.09f,Mathf.Infinity,Mathf.Min(Time.unscaledDeltaTime,.05f));
                if(!inside&&state.amount<.0001f){state.amount=0;state.velocity=0;}
            }
            return new Scope(bounds.center,state.amount,state.focusAmount);
        }
        public readonly struct Scope:IDisposable
        {
            private readonly Matrix4x4 previous;
            public Scope(Vector2 center,float amount,float focusedAmount=0)
            {
                previous=GUI.matrix;
                float breath=.5f-.5f*Mathf.Cos(Time.unscaledTime*Mathf.PI*2/1.45f);
                float scale=1+Mathf.Max(.07f*amount,(.04f+.05f*breath)*focusedAmount);
                float strength=Mathf.Max(amount,focusedAmount),phase=Time.unscaledTime*13.5f;
                float wobble=Mathf.Sin(phase)*.85f*strength;
                var offset=new Vector3(center.x+Mathf.Sin(phase*.73f)*.6f*strength,center.y-2*amount+Mathf.Cos(phase*.87f)*.4f*strength,0);
                GUI.matrix=previous*Matrix4x4.TRS(offset,Quaternion.Euler(0,0,wobble),new Vector3(scale,scale,1))*Matrix4x4.Translate(new Vector3(-center.x,-center.y,0));
            }
            public void Dispose(){GUI.matrix=previous;}
        }
        public static bool TextButton(Rect r,string text,GUIStyle style,string key=null)
        {
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            using(Begin(key??("Text/"+text),r))GUI.Box(r,text,style);
            return hit;
        }
        public static bool LayoutButton(string text,params GUILayoutOption[] options)
        {
            var style=NotebookUiStyle.Button();
            var r=GUILayoutUtility.GetRect(new GUIContent(text),style,options);
            return TextButton(r,text,style,"Debug/"+text);
        }
    }
}
