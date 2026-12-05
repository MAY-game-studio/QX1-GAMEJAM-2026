Shader "Prison/HomeMotion"
{
    Properties
    {
        _MainTex("Finished cover",2D)="white"{}
        _HelpTex("Notebook icon",2D)="black"{}
        _SettingsTex("Gear icon",2D)="black"{}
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
            sampler2D _MainTex,_HelpTex,_SettingsTex,_ExitTex;
            float4 _MainTex_TexelSize,_ArtRect;
            float4 _HelpRect,_SettingsRect,_ExitRect;
            float4 _Zones[5],_Motion[5];
            fixed4 iconOver(fixed4 paper,sampler2D icon,float4 area,float2 source)
            {
                if(area.z<=0||area.w<=0)return paper;
                float2 uv=(source-area.xy)/area.zw;
                if(all(uv>=0)&&all(uv<=1)){fixed4 ink=tex2D(icon,uv);paper.rgb=lerp(paper.rgb,ink.rgb,ink.a);}
                return paper;
            }
            fixed4 frag(v2f_img input):SV_Target
            {
                float2 uv=input.uv;
                // Warp only the selected drawing, with the edge fixed to the paper.
                [unroll]for(int i=0;i<5;i++)
                {
                    float2 delta=input.uv-_Zones[i].xy;
                    float edge=max(abs(delta.x/_Zones[i].z),abs(delta.y/_Zones[i].w));
                    float weight=1-smoothstep(.74,1.12,edge);
                    float2 local=delta*float2(1280,720)-_Motion[i].xy*float2(1280,720);
                    float s=sin(_Motion[i].z),c=cos(_Motion[i].z);
                    float2 rotated=float2(c*local.x+s*local.y,-s*local.x+c*local.y)/(1+_Motion[i].w);
                    uv+=(rotated/float2(1280,720)-delta)*weight;
                }
                float2 source=(uv-_ArtRect.xy)/_ArtRect.zw;
                // Continue the clean wooden margins across a widescreen display.
                source.x=1-abs(1-source.x);
                source.x=abs(source.x);
                source=clamp(source,abs(_MainTex_TexelSize.xy)*3,1-abs(_MainTex_TexelSize.xy)*3);
                fixed4 color=tex2D(_MainTex,source);
                color=iconOver(color,_HelpTex,_HelpRect,source);
                color=iconOver(color,_SettingsTex,_SettingsRect,source);
                color=iconOver(color,_ExitTex,_ExitRect,source);
                color.a=1;return color;
            }
            ENDCG
        }
    }
}
