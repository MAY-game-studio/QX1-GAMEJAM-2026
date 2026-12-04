using Prison.Core;
using UnityEngine;
namespace Prison.Runtime
{
    public sealed class GoalZone : MonoBehaviour
    {
        private static Sprite cookie;
        public static Sprite CookieSprite
        {
            get
            {
                var supplied=PackArt.Sprite("Traps/Cookie");if(supplied!=null)return supplied;
                if(cookie!=null)return cookie;
                const int n=128;var texture=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Chocolate chip cookie",filterMode=FilterMode.Bilinear};var pixels=new Color[n*n];
                var chips=new[]{new Vector2(-.35f,.4f),new Vector2(.32f,.48f),new Vector2(.02f,.04f),new Vector2(-.5f,-.18f),new Vector2(.48f,-.15f),new Vector2(-.05f,-.5f),new Vector2(.35f,-.53f)};
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                {
                    var p=new Vector2((x-63.5f)/64,(y-63.5f)/64);float angle=Mathf.Atan2(p.y,p.x),edge=.9f+.025f*Mathf.Sin(angle*11)+.015f*Mathf.Cos(angle*7);float d=p.magnitude;
                    Color c=d>edge?Color.clear:d>edge-.055f?new Color(.46f,.27f,.12f):new Color(.86f,.65f,.36f);
                    if(d<edge-.055f){float shade=.025f*Mathf.Sin(x*.8f+y*1.4f);c+=new Color(shade,shade,shade,0);foreach(var chip in chips)if((p-chip).sqrMagnitude<.011f){c=new Color(.29f,.16f,.10f);break;}}
                    pixels[y*n+x]=c;
                }
                texture.SetPixels(pixels);texture.Apply();cookie=Sprite.Create(texture,new Rect(0,0,n,n),Vector2.one*.5f,100);cookie.name="Cookie goal";return cookie;
            }
        }
        private System.Collections.IEnumerator Start()
        {
            yield return null;
            var old=transform.Find("Finish Gate");if(old!=null)old.gameObject.SetActive(false);
            if(GameObject.Find("Cookie goal")!=null)yield break;
            var drawing=new GameObject("Cookie goal");drawing.transform.SetParent(transform,false);var renderer=drawing.AddComponent<SpriteRenderer>();renderer.sprite=CookieSprite;renderer.sortingOrder=3;drawing.transform.localScale=Vector3.one*2.7f;
        }
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<RunnerMotor>() != null && GameBootstrap.Instance != null && GameBootstrap.Instance.Arena != null)
                GameBootstrap.Instance.Arena.End(AttemptOutcome.Arrived);
        }
    }
}
