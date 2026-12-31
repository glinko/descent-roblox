Shader "Deathsend/SolarWind"
{
    Properties
    {
        _Tint("Light",Color)=(1,1,1,1)
        _Clock("Mission seconds",Float)=0
        _Curve("Satellite",Float)=1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Tint;
            float _Clock, _Curve;
            struct Wave { float4 pos:SV_POSITION; float2 coord:TEXCOORD0; float2 edge:TEXCOORD1; };
            Wave vert(appdata_base v)
            {
                Wave o;
                float z=v.vertex.z;
                // Same deformed centre as SolarWind.Spine. Vertex xy is the rest offset.
                float k=sin(3.14159265*saturate((z-205)/480)); k*=_Curve*k;
                v.vertex.xy+=k*float2(132+18*sin(_Clock*.53-z*.009),47*sin((z-430)*.016)+17*cos(_Clock*.62-z*.011));
                o.pos=UnityObjectToClipPos(v.vertex);
                o.coord=float2(v.texcoord.x*6.2831853,z*.027);
                float3 eye=ObjSpaceViewDir(v.vertex);
                o.edge=float2(abs(dot(normalize(eye),v.normal)),length(eye));
                return o;
            }
            float4 frag(Wave i):SV_Target
            {
                float z=i.coord.y, t=_Clock;
                float a=i.coord.x+.12*sin(z*.87+t*.45)+.07*cos(z*.41-t*.39);
                float v=z+t*1.68;
                float n=sin(7*a+.65*sin(2*v))+sin(13*a-.4*v)+.6*sin(25*a+v);
                float ribbon=.5+.5*sin(11*a+.67*n+.42*v);
                float thread=saturate(.5+.5*cos(111*a+n+v*2.3));
                float flow=.5+.5*sin(v*1.79+4*a+1.67*n);
                float nearSide=1-smoothstep(14,84,i.edge.y);
                float rim=1-saturate(i.edge.x);
                float w=.075+.15*rim+.16*nearSide;
                w+=(.14+.26*flow)*ribbon*ribbon*ribbon;
                w+=.24*thread*thread*thread*flow;
                float3 c=lerp(float3(.16,.24,.88),float3(.12,1,.90),.5+.5*sin(5*a+.6*v+n*.3));
                c=lerp(c,float3(1,.31,.07),.86*nearSide);
                return float4(c*_Tint.rgb,w*smoothstep(.3,5,i.edge.y)*(.53+.42*rim+.34*nearSide));
            }
            ENDCG
        }
    }
}
