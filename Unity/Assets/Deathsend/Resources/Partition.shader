Shader "Deathsend/Partition"
{
    Properties { _Pilot("Position and clock",Vector)=(0,0,0,0) _Pulse("Sync",Vector)=(0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Back ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Pilot,_Pulse;
            struct Fragment {float4 pos:SV_POSITION;float2 xy:TEXCOORD0;};
            Fragment vert(float4 pos:POSITION)
            {
                Fragment o;
                o.pos=UnityObjectToClipPos(pos);
                o.xy=pos.xy;return o;
            }
            float4 frag(Fragment i):SV_Target
            {
                float2 p=i.xy;
                float r=length(p);
                float f=abs(frac((p.x-p.y*.62)*.014)-.47);
                float shine=exp(-12.*f)+.44*exp(-96.*abs(f-.17));
                float2 b=abs(frac(p*.08+.5)-.5);
                float tick=(1.-smoothstep(.001,.007,min(b.x,b.y)))*(1.-smoothstep(.01,.048,max(b.x,b.y)));
                float arc=exp(-abs(r-23.)*14.)*step(.5,frac(atan2(p.y,p.x)*6.3662));
                float sweep=exp(-abs(r-35.*_Pulse.z)*1.1)*step(.01,_Pulse.z);
                float a=.035+.23*shine+.34*smoothstep(22.,50.,r)+tick*.72+arc*.84+sweep*.37;
                return float4(lerp(float3(.37,.68,1),float3(.75,.85,1),shine+tick),saturate(a));
            }
            ENDCG
        }
    }
}
