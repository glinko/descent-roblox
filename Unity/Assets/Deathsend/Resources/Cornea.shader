Shader "Deathsend/Cornea"
{
    Properties { _Tint("Pigment",Color)=(1,1,1,1) _Clock("Flight time",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Back ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct Io { float4 pos:SV_POSITION; float3 local:TEXCOORD0; };
            float4 _Tint;
            float _Clock;
            Io vert(float4 vertex:POSITION)
            {
                Io o;
                o.pos=UnityObjectToClipPos(vertex);
                o.local=vertex.xyz;
                return o;
            }
            float4 frag(Io i):SV_Target
            {
                float2 p=i.local.xy;
                float r=length(p);
                float a=atan2(p.y,p.x+.0001);
                float rad=.62+.16*cos(a*32+sin(a*15)*2+r*9)+.18*cos(a*65+3*sin(21*a)+r*7);
                float wave=.5+.5*sin(22*r+3*sin(a*6)+2*_Clock);
                float3 pigment=_Tint.rgb;
                float3 inner=lerp(pigment,pigment.brg,.21*(1-r)+.18*wave);
                float3 col=inner*(.25+1.15*rad)*(.45+.75*saturate(i.local.z));
                col+=inner*.52*exp2(-73*abs(r-.88));
                float2 slit=p*float2(3.7+.3*sin(3*_Clock),1.45);
                float f=length(slit);
                col+=float3(.79,.53,.23)*exp2(-9*abs(f-1));
                col=lerp(float3(.013,.003,.046),col,smoothstep(.87,1,f));
                col+=float3(.48,.21,.78)*exp2(-18*abs(f-.63));
                col*=1-smoothstep(.91,1,r);
                col+=1.6*exp2(-103*dot(p+float2(.24,-.30),p+float2(.24,-.30)));
                col+=.78*exp2(-320*dot(p+float2(.06,-.42),p+float2(.06,-.42)));
                col+=float3(.17,.20,.29)*smoothstep(.52,.74,p.y);
                return float4(col,1);
            }
            ENDCG
        }
    }
}
