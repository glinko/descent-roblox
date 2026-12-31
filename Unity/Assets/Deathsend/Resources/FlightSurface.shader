Shader "Deathsend/FlightSurface"
{
    Properties
    {
        _MainTex("Color",2D)="white" {}
        _Orm("Occlusion Roughness Metallic",2D)="white" {}
        _Detail("Normal RGB",2D)="bump" {}
        _Mode("Kind",Float)=0
        _Tint("Tint",Color)=(1,1,1,1)
        _Sector("Station",Vector)=(0,0,0,0)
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
            float4 _Tint, _Sector;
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
                if(_Mode==4) return float4(tex2D(_MainTex,i.uv).rgb*col,1);
                float3 d=_WorldSpaceCameraPos.xyz-i.world;
                float len=length(d);
                float3 v=d/max(len,.0001);
                float3 n=normalize(i.normal);
                float spec=.04,rough=.75;
                float3 emissive=0;
                if(_Mode==1 || _Mode==2) col*=tex2D(_MainTex,i.uv).rgb;
                if(_Mode==6)
                {
                    float2 uv=i.world.xz*.067;
                    float t=_Time.y;
                    float2 warp=tex2D(_MainTex,uv*.73+float2(.028*t,-.18*t)).rg-.5;
                    float crust=tex2D(_MainTex,uv*.31+warp*.32+float2(0,-t*.081)).r;
                    float threads=sin(uv.y*19+warp.y*15+uv.x*5-t*2.7);
                    float heat=smoothstep(.23,.68,crust+warp.x*.28+threads*.037);
                    float3 magma=lerp(float3(.105,.043,.021),float3(.98,.175,.028),smoothstep(.12,.65,heat));
                    magma+=float3(.55,.56,.115)*smoothstep(.66,.96,heat);
                    return float4(lerp(magma,float3(.09,.025,.05),smoothstep(28,184,len)),1);
                }
                if(_Mode==5)
                {
                    // World-space projection across face and cell boundaries. The bedding
                    // plane is tilted so that rolling in a shaft never erases the strata.
                    float3 p=i.world*.034;
                    float3 w=n*n;w*=w;w/=max(.0001,w.x+w.y+w.z);
                    float4 x=tex2D(_MainTex,p.zy),y=tex2D(_MainTex,p.xz),z=tex2D(_MainTex,p.xy);
                    float4 bed=x*w.x+y*w.y+z*w.z;
                    float3 slope=float3((y.r-.5)*w.y+(z.r-.5)*w.z,(x.g-.5)*w.x+(z.g-.5)*w.z,
                        (x.r-.5)*w.x+(y.g-.5)*w.y);
                    n=normalize(n+1.7*slope);
                    float4 grit=tex2D(_MainTex,float2(p.x+p.z*.73,p.y-.43*p.z+.24*p.x)*4.9);
                    float phase=dot(p,float3(1.8,5.7,-1.22))+bed.b*2.1+.13*grit.b;
                    float seam=abs(frac(phase)-.5);
                    float detailFade=1-smoothstep(20,95,len);
                    float groove=(1-smoothstep(.01,.11,seam))*detailFade;
                    float crystal=smoothstep(.50,.78,grit.b)*bed.a;
                    col*=.40+bed.b*.99+grit.b*.40-.38*groove;
                    col=lerp(col,col.bgr*float3(1.1,.95,.91),smoothstep(.49,.64,bed.b)*.48);
                    emissive=lerp(float3(.03,.63,.67),float3(.95,.33,.08),step(col.b,col.r))*crystal*.90;
                    spec=.05+crystal*.5;rough=.65;
                    if(_Sector.w>2.5)
                    {
                        // Keep broad shelves visible beyond the range of the local rock detail.
                        float2 strata=float2(p.x*.21+p.z*.13,p.y*.48-p.x*.16);
                        float ridge=tex2D(_MainTex,strata+bed.bg*.051).b;
                        float ledge=smoothstep(.27,.74,ridge+grit.b*.12);
                        col*=lerp(float3(.54,.56,.67),float3(1.26,1.19,1.08),ledge);
                        emissive*=.4+.5*detailFade;
                    }
                    if(_Sector.x<-.5)
                    {
                        float3 q=i.world;
                        float3 well=q.z>127 ? float3(0,-100,200) :
                            (q.x<0 ? float3(-160,60,20) : float3(160,0,20));
                        float3 band=q.z>127 ? float3(.61,.16,1) :
                            (q.x<0 ? float3(.03,.74,1) : float3(1,.39,.04));
                        float r=length(q-well);
                        float falloff=1-smoothstep(49,94,r);
                        float veins=1-smoothstep(.015,.12,abs(frac(phase*.41+grit.b*.13)-.5));
                        float ripple=pow(saturate(.5+.5*cos(r*.19-5.2*_Sector.y)),5);
                        float3 tint=lerp(band,float3(1,.068,.32),_Sector.w*.45);
                        emissive=lerp(emissive,tint*(.055+.17*crystal+veins*(.16+.43*ripple)
                            +.12*ripple*(_Sector.z+.24)),falloff);
                        col*=1-.24*falloff;
                    }
                }
                if(_Mode==1)
                {
                    float4 grain=tex2D(_Detail,i.uv*float2(3.2,5.3));
                    float2 plate=abs(frac(i.uv*float2(3,2))-.5);
                    float edge=max(plate.x,plate.y);
                    float seal=smoothstep(.477,.497,edge);
                    float bevel=smoothstep(.456,.479,edge)-seal;
                    float stud=1-smoothstep(.012,.020,length((plate-.427)*float2(1,1.5)));
                    float detailFade=1-smoothstep(24,95,len);
                    float3 graphite=tex2D(_MainTex,i.uv.yx*2).rgb;
                    col*=.74+graphite*.45+grain.b*.23;
                    col*=1+detailFade*(bevel*.31-seal*.63-stud*.71);
                    n=normalize(n+float3(grain.rg-.5,grain.b-.5)*.42);
                    spec=.105+detailFade*bevel*.15;rough=.35+.38*grain.b;
                }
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
                // Emergency sweep and red-hot manifold falloff use simulation time,
                // so opening the chart freezes the room as well as the countdown.
                if(_Sector.x>.5 && (_Mode==1 || _Mode==0))
                {
                    float3 p=i.world;
                    float2 lane=p.yz-float2(-80,220);
                    float glow=saturate(1-abs(p.x+105)/140)*saturate(1-dot(lane,lane)*.0035);
                    float wave=.5+.5*sin(p.x*.098-_Sector.y*3);
                    float3 plasma=lerp(float3(.03,.44,.69),float3(1,.145,.018),smoothstep(.2,.42,_Sector.z));
                    result+=plasma*glow*(.30+wave*.36);
                    float3 grid=abs(frac((p+10)*.05)-.5);
                    float stripe=smoothstep(.24,.36,max(grid.x,grid.z));
                    float rim=smoothstep(.27,.48,grid.y)*stripe;
                    float flicker=saturate(.36+.64*sin(dot(p,float3(.07,.12,.09))-_Sector.y*5));
                    result+=rim*lerp(float3(.018,.064,.112),float3(.52,.065,.01),
                        smoothstep(.25,.55,_Sector.z)*flicker);
                    float rail=saturate(1-abs(p.x+220)*.064)*saturate(1-abs(p.y)*.064);
                    result+=float3(.02,.22,.25)*rail*_Sector.w*(.45+.45*sin(p.z*.15-_Sector.y*3.5));
                }
                float3 fog=_Mode==5?float3(.043,.108,.145):float3(.047,.09,.15);
                return float4(lerp(result+emissive,fog,smoothstep(27,176,len/(_Sector.w>2.5?7.5:_Sector.w>1.5?2.55:1))*.94),1);
            }
            ENDCG
        }
    }
}
