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
            public float amount,velocity;
            public int seenFrame=-1,updatedFrame=-1;
        }
        private static readonly Dictionary<int,State> states=new Dictionary<int,State>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset(){states.Clear();}

        public static Scope Begin(string key,Rect bounds,bool enabled=true,bool? hovered=null)
        {
            int id=GUIUtility.GetControlID(key.GetHashCode(),FocusType.Passive,bounds);
            if(!states.TryGetValue(id,out var state)){state=new State();states.Add(id,state);}
            int frame=Time.frameCount;
            if(state.seenFrame>=0&&frame-state.seenFrame>1){state.amount=0;state.velocity=0;}
            state.seenFrame=frame;
            enabled&=GUI.enabled;
            if(!enabled){state.amount=0;state.velocity=0;}
            else if(Event.current.type==EventType.Repaint&&state.updatedFrame!=frame)
            {
                state.updatedFrame=frame;
                bool inside=hovered??bounds.Contains(Event.current.mousePosition);
                state.amount=Mathf.SmoothDamp(state.amount,inside?1:0,ref state.velocity,.09f,Mathf.Infinity,Mathf.Min(Time.unscaledDeltaTime,.05f));
                if(!inside&&state.amount<.0001f){state.amount=0;state.velocity=0;}
            }
            return new Scope(bounds.center,state.amount);
        }
        public readonly struct Scope:IDisposable
        {
            private readonly Matrix4x4 previous;
            public Scope(Vector2 center,float amount)
            {
                previous=GUI.matrix;
                float scale=1+.07f*amount;
                GUI.matrix=previous*Matrix4x4.Translate(new Vector3(center.x,center.y-2*amount,0))*Matrix4x4.Scale(new Vector3(scale,scale,1))*Matrix4x4.Translate(new Vector3(-center.x,-center.y,0));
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
