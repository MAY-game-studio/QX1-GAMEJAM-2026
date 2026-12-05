Shader "Prison/HomeMotion"
{
    Properties
    {
        _MainTex("Original cover",2D)="white"{}
        _PaperTex("Restored paper",2D)="white"{}
        _StartTex("Start ticket",2D)="black"{}
        _SettingsTex("Gear icon",2D)="black"{}
        _HelpTex("Notebook icon",2D)="black"{}
        _CreditsTex("Crew icon",2D)="black"{}
        _ExitTex("Exit icon",2D)="black"{}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex,_PaperTex,_StartTex,_HelpTex,_SettingsTex,_CreditsTex,_ExitTex;
            float4 _MainTex_TexelSize,_ArtRect;
            float4 _Icons[5],_Motion[5],_Restore[5];
            fixed4 iconOver(fixed4 paper,sampler2D icon,int index,float2 canvas)
            {
                float2 local=(canvas-_Icons[index].xy-_Motion[index].xy)*float2(1280,720);
                float angle=_Motion[index].z,s=sin(angle),c=cos(angle);
                local=float2(c*local.x+s*local.y,-s*local.x+c*local.y);
                float2 uv=local/(_Icons[index].zw*float2(1280,720)*(1+_Motion[index].w))+.5;
                if(all(uv>=0)&&all(uv<=1)){fixed4 ink=tex2D(icon,uv);paper.rgb=lerp(paper.rgb,ink.rgb,ink.a);}
                return paper;
            }
            fixed4 frag(v2f_img input):SV_Target
            {
                float2 source=(input.uv-_ArtRect.xy)/_ArtRect.zw;
                source.x=abs(1-abs(1-source.x));
                source=clamp(source,abs(_MainTex_TexelSize.xy)*3,1-abs(_MainTex_TexelSize.xy)*3);
                fixed4 color=tex2D(_MainTex,source);
                fixed4 clean=tex2D(_PaperTex,source);
                [unroll]for(int i=0;i<5;i++)
                {
                    float2 local=(source-_Restore[i].xy)/_Restore[i].zw;
                    float edge=min(min(local.x,1-local.x),min(local.y,1-local.y));
                    color.rgb=lerp(color.rgb,clean.rgb,smoothstep(0,.035,edge));
                }
                color=iconOver(color,_StartTex,0,input.uv);
                color=iconOver(color,_SettingsTex,1,input.uv);
                color=iconOver(color,_HelpTex,2,input.uv);
                color=iconOver(color,_CreditsTex,3,input.uv);
                color=iconOver(color,_ExitTex,4,input.uv);
                color.a=1;return color;
            }
            ENDCG
        }
    }
}
