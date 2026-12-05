Shader "Hidden/Prison/StickerPeel"
{
    Properties { _MainTex ("Sticker alpha",2D)="white" {} _Paper ("Yellow paper",2D)="white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex,_Paper;
            float4 _StickerUV,_PaperUV;
            fixed4 frag(v2f_img input):SV_Target
            {
                fixed alpha=tex2D(_MainTex,_StickerUV.xy+input.uv*_StickerUV.zw).a;
                fixed3 paper=tex2D(_Paper,_PaperUV.xy+input.uv*_PaperUV.zw).rgb;
                return fixed4(paper,alpha);
            }
            ENDCG
        }
    }
}
