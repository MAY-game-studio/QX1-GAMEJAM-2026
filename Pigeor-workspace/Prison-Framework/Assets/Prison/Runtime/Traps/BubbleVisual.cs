using UnityEngine;
namespace Prison.Runtime
{
    public static class BubbleVisual
    {
        private static Material material;
        public static GameObject Create(Transform parent,float radius,Color color,string name="Bubble")
        {
            var root=new GameObject(name);root.transform.SetParent(parent,false);
            var sprite=PackArt.Sprite(name=="CaptureBubble"?"Traps/Bubble1":"Traps/Bubble2");
            if(sprite!=null){var renderer=root.AddComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.sortingOrder=25;root.transform.localScale=new Vector3(radius*2/sprite.bounds.size.x,radius*2/sprite.bounds.size.y,1);return root;}
            Ring(root.transform,radius,color,0,360,40,.07f);
            Ring(root.transform,radius*.72f,new Color(1,1,1,.9f),60,125,10,.055f);
            return root;
        }
        private static void Ring(Transform parent,float radius,Color color,float from,float to,int segments,float width)
        {
            if(material==null)material=new Material(Shader.Find("Sprites/Default")){hideFlags=HideFlags.DontSave};
            var child=new GameObject("Ring");child.transform.SetParent(parent,false);var line=child.AddComponent<LineRenderer>();
            line.sharedMaterial=material;line.useWorldSpace=false;line.positionCount=segments+1;line.startWidth=line.endWidth=width;
            line.startColor=line.endColor=color;line.sortingOrder=25;line.numCapVertices=3;
            for(int i=0;i<=segments;i++){float a=Mathf.Lerp(from,to,(float)i/segments)*Mathf.Deg2Rad;line.SetPosition(i,new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,-.2f));}
        }
    }
}
