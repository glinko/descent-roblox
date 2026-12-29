Shader "Deathsend/FlightSurface"
{
    Properties
    {
        _MainTex("Color",2D)="white" {}
        _Orm("Occlusion Roughness Metallic",2D)="white" {}
        _Detail("Normal RGB",2D)="bump" {}
        _Mode("Kind",Float)=0
        _Tint("Tint",Color)=(1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Back ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Orm, _Detail;
            float4 _Tint;
            float _Mode;
            struct appdata {
                float4 vertex:POSITION;
                float3 normal:NORMAL;
                float2 uv:TEXCOORD0;
                float4 color:COLOR;
            };
            struct vertexOut {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 normal:TEXCOORD1;
                float2 uv:TEXCOORD2;
                float4 color:COLOR;
            };
            vertexOut vert(appdata v)
            {
                vertexOut o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.uv=v.uv;
                o.color=v.color*_Tint;
                return o;
            }
            float4 frag(vertexOut i):SV_Target
            {
                float3 col=i.color.rgb;
                if(_Mode>3.5) return float4(tex2D(_MainTex,i.uv).rgb*col,1);
                float3 d=_WorldSpaceCameraPos.xyz-i.world;
                float len=length(d);
                float3 v=d/max(len,.0001);
                float3 n=normalize(i.normal);
                float spec=.04,rough=.75;
                if(_Mode>.5 && _Mode<2.5) col*=tex2D(_MainTex,i.uv).rgb;
                if(_Mode==2)
                {
                    float3 orm=tex2D(_Orm,i.uv).rgb;
                    float3 a=cross(ddy(i.world),n),b=cross(n,ddx(i.world));
                    float2 du=ddx(i.uv),dv=ddy(i.uv);
                    float3 t=a*du.x+b*dv.x,bitan=a*du.y+b*dv.y;
                    float scale=rsqrt(max(.000000001,max(dot(t,t),dot(bitan,bitan))));
                    float3 val=tex2D(_Detail,i.uv).xyz*2-1;
                    n=normalize(n*max(.3,val.z)+(t*val.x+bitan*val.y)*scale*.35);
                    spec=.12+.14*orm.b;
                    rough=clamp(orm.g,.15,.95);
                    col*=.8+.2*orm.r;
                }
                float3 light=normalize(float3(-.43,.94,-.52));
                float head=saturate(dot(n,v));
                float3 fill=float3(.26,.32,.42)+float3(.42,.4,.36)*saturate(dot(light,n))
                    +float3(.62,.73,.82)*head/(1+len*len*.00048);
                if(_Mode==2)fill+=float3(.22,.21,.2);
                float3 result=col*fill+float3(.91,.95,1)*spec*pow(saturate(dot(n,normalize(v+light))),lerp(76,9,rough));
                result+=float3(.28,.67,1)*pow(1-head,3)*(_Mode==2?.43:.075);
                if(_Mode==2)result=result/(1+max(result-.68,0)*.93);
                if(_Mode==3)result=col*1.22;
                if(_Mode==1)result+=float3(.06,.18,.27)*exp(-14*abs(i.uv.y-.119));
                return float4(lerp(result,float3(.047,.09,.15),smoothstep(24,175,len)*.92),1);
            }
            ENDCG
        }
    }
}
