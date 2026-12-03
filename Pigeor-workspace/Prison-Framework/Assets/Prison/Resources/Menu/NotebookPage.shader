Shader "Prison/NotebookPage" {
 Properties { _Front("Front",2D)="white"{} _Back("Back",2D)="white"{} _Shadow("Shadow",Float)=0 }
 SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _Front,_Back;float _Shadow;float4 _Offset;
 struct data {float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
 struct output {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
 output vert(data v){output o;o.pos=mul(UNITY_MATRIX_P,float4(v.vertex.xy+_Offset.xy,0,1));o.uv=v.uv;o.color=v.color;return o;}
 fixed4 frag(output i):SV_Target{if(_Shadow>.5)return fixed4(.12,.1,.08,.23);fixed4 c=i.color.a<.5?tex2D(_Back,i.uv):tex2D(_Front,i.uv);return fixed4(c.rgb*i.color.rgb,c.a);}
 ENDCG }
 }
}
