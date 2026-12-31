Shader "Deathsend/Atlas"
{
    Properties { _Body("Body",Float)=0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Body;
            struct input { float4 pos:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct output { float4 pos:SV_POSITION; float3 local:TEXCOORD0; float3 world:TEXCOORD1; float4 color:COLOR; float2 uv:TEXCOORD2; };
            output vert(input v)
            {
                output o;o.pos=UnityObjectToClipPos(v.pos);o.local=v.pos.xyz;
                o.world=mul(unity_ObjectToWorld,v.pos).xyz;o.color=v.color;o.uv=v.uv;return o;
            }
            float hash(float3 p)
            {
                p=frac(p*.1031);p+=dot(p,p.zyx+33.33);
                return frac((p.x+p.y)*p.z);
            }
            float cloud(float3 p)
            {
                float3 i=floor(p),f=frac(p); f=f*f*(3-2*f);
                float4 a=float4(hash(i),hash(i+float3(1,0,0)),hash(i+float3(0,1,0)),hash(i+float3(1,1,0)));
                i.z+=1;
                float4 b=float4(hash(i),hash(i+float3(1,0,0)),hash(i+float3(0,1,0)),hash(i+float3(1,1,0)));
                a=lerp(a,b,f.z);return lerp(lerp(a.x,a.y,f.x),lerp(a.z,a.w,f.x),f.y);
            }
            float mist(float3 p){return cloud(p)*.54+cloud(2.1*p)*.27+cloud(4.2*p)*.13+cloud(8.7*p)*.06;}
            float4 frag(output i):SV_Target
            {
                if(_Body<-1.5)
                {
                    float2 p=i.local.xy;
                    float f=mist(float3(p*.052,7));
                    float band=exp(-abs(p.y+.36*p.x+30*f-12)*.071);
                    float filaments=saturate(mist(float3(.14*p,1+f*3))*2-.55);
                    float3 tint=lerp(float3(.046,.169,.222),float3(.138,.087,.244),smoothstep(-25,10,p.x));
                    return float4(float3(.018,.044,.084)+tint*(band*(.24+filaments)*.94+f*.18),1);
                }
                if(_Body<0)return i.color;
                float3 local=normalize(i.local);
                float3 n=normalize(mul((float3x3)unity_ObjectToWorld,local));
                float3 eye=normalize(_WorldSpaceCameraPos-i.world);
                float rim=1-saturate(dot(n,eye));
                float sun=dot(n,normalize(float3(-.75,1,-.29)));
                float land=mist(local*3+_Body*10);
                float grain=cloud(local*20);
                if(_Body>5.5)
                {
                    // A sunlit cloud deck on the far side of A-17, distinct from the chart icons.
                    float lat=local.y+.023*(grain-.5)+.058*(land-.5);
                    float storm=cloud(local*float3(7,42,7)+land*3.8);
                    float stripes=.5+.5*sin(lat*58+storm*2.6+land);
                    float3 deep=lerp(float3(.102,.245,.41),float3(.31,.67,.81),land);
                    float3 band=lerp(deep,float3(.97,.69,.45),smoothstep(.15,.30,abs(lat))*(.57+.31*stripes));
                    float wisps=smoothstep(.54,.83,storm+.084*stripes+.11*sin(lat*19));
                    float3 gas=lerp(band,float3(.98,.91,.81),wisps*.77);
                    float day=smoothstep(-.19,.73,sun);
                    float air=pow(rim,3)*(.24+.84*day);
                    return float4(gas*(.09+.98*day)+float3(.19,.66,1)*air+float3(.012,.025,.062),1);
                }
                float3 c=i.color.rgb;
                float albedo=.29+land*.65+grain*.19;
                float3 hot=0;
                if(_Body<.5 || _Body>4.5)
                {
                    float s=mist(local*float3(6,13,6)+land*3.4);
                    albedo=lerp(.34,.83,smoothstep(.48,.51,land))+.18*grain;
                    c=lerp(c,float3(.88,.96,1),smoothstep(.51,.74,s));
                }
                else if(_Body<1.5 || _Body>3.5)
                {
                    float2 coords=float2(atan2(local.x,local.z)*3.1831,local.y*7);
                    float2 seam=abs(frac(coords)-.5);
                    float grid=smoothstep(.42,.5,max(seam.x,seam.y));
                    albedo=.24+grain*.5-grid*.28;
                    float equator=1-smoothstep(.017,.052,abs(local.y));
                    hot=c*(equator*.93+grid*.47*step(.51,land+grain*.06)+.38*step(.83,grain));
                }
                else
                {
                    sun+=.61*(grain-.47)+land*.72-.33;
                    albedo=.15+land*.86+grain*.28;
                    hot=c*pow(saturate(1-abs(land-.45)*24),3)*.56;
                }
                float3 lit=c*(albedo*(.17+1.06*saturate(sun+.12)))+hot;
                return float4(lit+pow(rim,3)*(.24+saturate(sun+.41))*c+float3(.015,.03,.065),1);
            }
            ENDCG
        }
    }
}
