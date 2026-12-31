Shader "Deathsend/CoolantMist"
{
    Properties
    {
        _Tint("Vapour",Color)=(1,1,1,1)
        _Clock("Simulation",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Tint;
            float _Clock;
            struct OutData { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float dist:TEXCOORD1; };
            OutData vert(appdata_base i)
            {
                OutData o;
                o.pos=UnityObjectToClipPos(i.vertex);
                o.uv=float2(i.texcoord.x*2-1,1-i.texcoord.y);
                o.dist=-UnityObjectToViewPos(i.vertex).z;
                return o;
            }
            float hash(float2 p)
            {
                float3 a=frac(p.xyx*float3(.1031,.11369,.13787));
                a+=dot(a,a.yzx+19.19);
                return frac((a.x+a.y)*a.z);
            }
            float noise2d(float2 p)
            {
                float2 cell=floor(p), f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(hash(cell),hash(cell+float2(1,0)),f.x),
                    lerp(hash(cell+float2(0,1)),hash(cell+1),f.x),f.y);
            }
            float4 frag(OutData i):SV_Target
            {
                float2 uv=i.uv;
                float2 p=float2(uv.x*2.7,uv.y*7-_Clock*5);
                float density=.64*noise2d(p)+.36*noise2d(p*2.47+_Clock*.71);
                float width=lerp(.22,.98,uv.y);
                float x=(uv.x+.08*sin(p.y*1.7)*uv.y)/width;
                float vapor=saturate(.76+1.2*density-x*x)*smoothstep(0,.09,uv.y)*(1-smoothstep(.46,1,uv.y));
                float alpha=vapor*smoothstep(1,5,i.dist)*(1-smoothstep(45,112,i.dist));
                return float4(_Tint.rgb*(.72+.42*density),alpha*(.34+.48*density));
            }
            ENDCG
        }
    }
}
