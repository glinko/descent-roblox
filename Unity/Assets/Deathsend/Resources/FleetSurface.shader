Shader "Deathsend/FleetSurface"
{
    Properties
    {
        _MainTex("Paint",2D)="white" {}
        _Orm("Occlusion, roughness, metal",2D)="white" {}
        _Detail("Tangent normal",2D)="bump" {}
        _Skin("Surface",Float)=1
        _Hull("Hull",Float)=0
        _Tint("Tint",Color)=(1,1,1,1)
        [HideInInspector] _Joint0("A",Vector)=(0,0,0,0)
        [HideInInspector] _Joint1("B",Vector)=(0,0,0,0)
        [HideInInspector] _Joint2("C",Vector)=(0,0,0,0)
        [HideInInspector] _Joint3("D",Vector)=(0,0,0,0)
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
            sampler2D _MainTex,_Orm,_Detail;
            float4 _Tint,_Joint0,_Joint1,_Joint2,_Joint3;
            float _Skin,_Hull;
            struct InputData
            {
                float4 vertex:POSITION;
                float3 normal:NORMAL;
                float4 tangent:TANGENT;
                float2 uv:TEXCOORD0;
                float4 color:COLOR;
            };
            struct Varying
            {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 n:TEXCOORD1;
                float4 t:TEXCOORD2;
                float2 uv:TEXCOORD3;
                float3 local:TEXCOORD4;
                float3 color:COLOR;
            };
            float2 bend(float2 yz,float2 cs)
            {
                return float2(dot(cs,yz),cs.x*yz.y-cs.y*yz.x);
            }
            Varying vert(InputData i)
            {
                Varying o;
                o.local=i.vertex.xyz;
                if(_Joint0.x>.5)
                {
                    // Match TailPose.Bend. Adjacent segments share a pivot and overlap by one link.
                    float t=(i.vertex.z-.34)/.56;
                    float4 w=smoothstep(0,1,t+float4(.5,-.5,-1.5,-2.5));
                    float4 joint=lerp(float4(1,0,0,0),_Joint0,w.x);
                    joint=lerp(joint,_Joint1,w.y);
                    joint=lerp(joint,_Joint2,w.z);
                    joint=lerp(joint,_Joint3,w.w);
                    i.vertex.yz=bend(i.vertex.yz,joint.xy)+joint.zw;
                    i.normal.yz=bend(i.normal.yz,joint.xy);
                    i.tangent.yz=bend(i.tangent.yz,joint.xy);
                }
                o.pos=UnityObjectToClipPos(i.vertex);
                o.world=mul(unity_ObjectToWorld,i.vertex).xyz;
                o.n=UnityObjectToWorldNormal(i.normal);
                o.t=float4(mul((float3x3)unity_ObjectToWorld,i.tangent.xyz),i.tangent.w);
                o.uv=i.uv;
                o.color=i.color.rgb;
                return o;
            }
            float luma(float3 a){return dot(a,float3(.24,.67,.09));}
            // Millimetre-scale panel lines are filtered analytically. Recesses and
            // enamel are applied in airframe space to avoid a second set of UV seams.
            float seam(float2 plane,float width)
            {
                float2 d=abs(frac(plane+.5)-.5);
                float2 fw=max(fwidth(plane),.0002);
                float2 edge=(1-smoothstep(width-fw*.5,width+fw*.5,d))*(1-smoothstep(.05,.12,fw));
                return max(edge.x,edge.y);
            }
            float4 frag(Varying i):SV_Target
            {
                float3 toEye=_WorldSpaceCameraPos.xyz-i.world;
                float range=length(toEye);
                float3 v=toEye/max(range,.0001);
                float3 n=normalize(i.n);
                float3 paint=i.color;
                float roughness=.39,metal=.42,ao=1;
                float3 emit=0;
                if(_Skin==1)
                {
                    float3 albedo=tex2D(_MainTex,i.uv).rgb;
                    // Subtract just the next broader mip, with a bounded edge response.
                    // This preserves painted stripes while avoiding bright seam fringes.
                    float3 wide=tex2Dbias(_MainTex,float4(i.uv,0,1.32)).rgb;
                    float nearDetail=1-smoothstep(19,48,range);
                    albedo=saturate(albedo+clamp((albedo-wide)*.72,-.079,.079)*nearDetail);
                    float3 orm=tex2D(_Orm,i.uv).rgb;
                    float3 map=tex2D(_Detail,i.uv).rgb*2-1;
                    float3 T=i.t.xyz-n*dot(n,i.t.xyz);
                    T*=rsqrt(max(dot(T,T),.00001));
                    // Mesh UVs were flipped from top-left with V=1-v. The glTF normal
                    // texture still encodes positive Y along the original bitangent.
                    float3 B=-cross(n,T)*i.t.w;
                    n=normalize(n*max(.58,map.z)+(.46+.24*nearDetail)*(map.x*T+map.y*B));
                    float lightness=luma(albedo);
                    float saturated=max(albedo.r,max(albedo.g,albedo.b))-min(albedo.r,min(albedo.g,albedo.b));
                    paint=saturate((lerp(lightness.xxx,albedo,1.18)-.32)*1.095+.324);
                    ao=.69+.31*orm.r;
                    roughness=.22+.53*orm.g;
                    metal=.14+.68*orm.b;
                    // Luminous cores and lacquer retain their own colours in shadow.
                    if(_Hull==5)emit=float3(.03,.19,.44)*smoothstep(.18,.60,albedo.b-albedo.r);
                    if(_Hull==3)emit=float3(0,.19,.24)*smoothstep(.17,.42,albedo.g-albedo.r);
                    if(_Hull==4)emit=float3(.06,.125,.01)*smoothstep(.06,.3,albedo.g-albedo.r);
                    if(_Hull==6 || _Hull==1)
                    {
                        float enamel=smoothstep(.12,.4,albedo.r-albedo.g);
                        paint=lerp(paint,float3(1,.063,.052),enamel*.34);
                        roughness=lerp(roughness,.315,enamel);
                        if(_Hull==6)emit=float3(.21,.008,0)*enamel;
                    }
                    if(_Hull==2)roughness=lerp(roughness,.34,smoothstep(.12,.45,saturated));
                }
                if(_Skin==2 || (_Skin==1 && _Hull==6))
                {
                    float3 p=i.local;
                    float2 uv=float2(abs(p.x)*1.45-.42*p.z+.24,p.z*1.27+.20*p.y+.21);
                    float groove=seam(uv,.0095);
                    float trim=seam(uv+.018,.006);
                    float2 q=abs(frac(uv+.5)-.5);
                    float rivet=(1-smoothstep(.008,.023,length(q-.06)))*(1-smoothstep(.025,.052,fwidth(uv.x)));
                    float weather=sin((p.z*.91+p.y*.38)*131.0+sin(p.x*31.0))*.013;
                    float mask=smoothstep(.13,.48,luma(paint));
                    if(_Hull==6)mask=.48;
                    paint*=1-mask*(groove*.66+rivet*.66+weather);
                    paint+=mask*.095*trim;
                    if(_Skin==2)
                    {
                        float crimson=saturate((paint.r-paint.g)*2.2);
                        paint*=.86-crimson*.19;
                        metal=.34;
                        roughness=.48;
                    }
                }
                if(_Skin==3){roughness=.12;metal=.85;}
                float facing=saturate(dot(n,v));
                float3 key=normalize(float3(-.64,.88,-.47));
                float3 edge=normalize(float3(.44,.62,.85));
                float3 bounce=normalize(float3(.85,-.44,-.52));
                float3 r=reflect(-v,n);
                // Analytic light cards for cool overhead gantries and amber work lights.
                float3 sky=lerp(float3(.09,.14,.21),float3(.55,.72,.92),smoothstep(-.2,1,r.y));
                float broad=roughness*.18;
                float rail=1-smoothstep(.031,.041+broad,abs(r.y-.57+.19*r.x));
                float rim=pow(1-facing,3.5);
                float sun=pow(saturate(dot(n,normalize(v+key))),lerp(144,16,roughness));
                float kick=pow(saturate(dot(n,edge)),5);
                float3 env=sky*(.37+.37*metal)+rail*float3(.68,.92,1.05)
                    +pow(saturate(dot(r,bounce)),10)*float3(1,.5,.23);
                float3 diffuse=float3(.345,.40,.50)+float3(.77,.745,.67)*saturate(dot(n,key))
                    +.405*facing+float3(.58,.71,.78)*kick+float3(.37,.20,.14)*saturate(dot(n,bounce));
                float3 result=paint*diffuse*ao;
                result+=env*(.13+.26*metal+.42*rim)*(1-.86*roughness)*ao;
                result+=float3(1,.965,.91)*sun*(1-roughness)*(.24+.32*metal);
                result+=float3(.27,.59,.81)*(rim*.29+kick*.30)+emit;
                if(_Skin==2)
                {
                    // Reduce skylight on the undertray and add a soft reflection near the canopy.
                    result*=.81+.17*smoothstep(-.62,.52,i.local.y);
                    result*=1-.28*(1-smoothstep(.2,.68,abs(i.local.x)))*smoothstep(.15,.44,i.local.y);
                }
                if(_Skin==3)
                {
                    result=float3(.003,.009,.029)+float3(.013,.051,.084)*saturate(i.local.y)
                        +env*float3(.26,.46,.58)*(.41+.74*rim)+sun*.63+kick*.12;
                    float strip=abs(r.y-.26+r.x*.32);
                    result+=float3(.38,.65,.80)*(1-smoothstep(.01,.061,strip));
                    result+=float3(.16,.34,.51)*(1-smoothstep(.009,.032,abs(strip-.092)));
                }
                result=result/(1+.79*max(result-.78,0));
                if(_Skin==4)result=paint*1.18;
                return float4(lerp(result*_Tint.rgb,float3(.047,.09,.15),smoothstep(27,176,range)*.94),1);
            }
            ENDCG
        }
    }
}
