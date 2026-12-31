Shader "Deathsend/Vitreous"
{
    Properties { _Iris("Time, intensity, combat, silence",Vector)=(0,1,0,0) }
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
            float4 _Iris;
            struct VIn { float4 pos:POSITION;float2 uv:TEXCOORD0;float4 tint:COLOR; };
            struct VOut { float4 pos:SV_POSITION;float3 world:TEXCOORD0;float2 uv:TEXCOORD1;float shaft:TEXCOORD2; };
            VOut vert(VIn p)
            {
                VOut o;
                o.pos=UnityObjectToClipPos(p.pos);
                o.world=mul(unity_ObjectToWorld,p.pos).xyz;
                o.uv=p.uv;
                o.shaft=saturate((p.tint.r-.48)*2.1);
                return o;
            }
            // One mirrored segment per half-face. Counter-propagating pigment waves
            // illuminate the cells in place so the ship's motion provides the parallax.
            float3 pigment(float t)
            {
                float3 s=.5+.5*cos(t+float3(0,4.18879,2.094395));
                return .055+.99*s*s;
            }
            float lamp(float2 q,float size,float blur)
            {
                float r2=dot(q,q);
                float s=size*size;
                float radius=s+blur*blur;
                float halo=.115*exp2(-r2/(.066+radius))+.44*exp2(-r2/(.009+radius));
                return halo+1.5*exp2(-r2/radius)*(s/radius);
            }
            float4 frag(VOut i):SV_Target
            {
                float t=_Iris.x;
                float d=distance(i.world,_WorldSpaceCameraPos);
                float hall=1-i.shaft;
                float x=abs(i.uv.x-.5)*2;
                float z=1-i.uv.y;
                float2 scale=float2(x*8,z*16);
                float2 dd=fwidth(scale);
                float aa=clamp(.45*max(dd.x,dd.y),.002,.8);
                float fade=1-smoothstep(.14,1,aa);
                float arch=cos(x*6.283185);
                float curl=sin(z*3.141593+.36*arch);
                float twist=sin(z*6.283185+.8*arch);
                float2 grid=scale+float2((1-cos(6.283185*x))*.42*curl, .59*arch+.32*twist);
                float2 k=floor(grid);
                float2 f=frac(grid)-.5;
                float phase=k.y*.225+.66*k.x+.57*sin(k.y*.51-k.x*.77)-t*1.27;
                float pulse=.5+.5*cos(phase*1.65+t*.66);
                float cluster=.5+.5*cos((k.y-k.x*1.85)*1.0472);
                float3 ink=pigment(phase+1.36*sin(k.x*.77+k.y*.13));
                float2 diamond=float2(f.x+f.y,f.y-f.x);
                float edge=abs(abs(f.x)+abs(f.y)-.46);
                float film=exp2(-32*edge);
                float3 black=float3(.011,.014,.036)+float3(.015,.023,.042)*(.51+.49*curl);
                black+=float3(.018,.022,.05)*(film+.24*arch)*fade;
                float lamps=lamp(f,.041+.041*cluster,aa)*(.30+.76*pulse)*(.56+.52*cluster);
                float2 seeds=abs(diamond)-float2(.32,.32);
                lamps+=.32*lamp(seeds,.033,aa*1.45)*(.2+.8*(1-pulse));
                float3 c=ink*lamps+.28*pow(saturate(lamps*.93),3);
                // A second scale of branching filaments and larger travelling pearls.
                float2 wings=float2(x*2.0+.22*twist*(1-arch),z*3+.33*arch);
                float2 petal=frac(wings)-.5;
                float vein=abs(abs(petal.x)+.48*cos(6.283185*petal.y)-.25);
                float glow=exp2(-vein*32)+.2*exp2(-vein*8);
                float3 silk=pigment(3.5+x*3.7+z*2.2+t*.88);
                float wave=.54+.46*cos(z*4.71239+.6*arch-t*1.86);
                float bead=lamp(petal,.024,aa*.32);
                c+=silk*(.24*glow+.82*bead)*(.21+.79*wave)+.22*bead*bead;
                float bright=_Iris.y*lerp(1.0,.39,hall)*(1-.41*_Iris.z);
                c*=bright*lerp(1,.22,_Iris.w);
                float3 result=black+c*fade;
                result=lerp(result,float3(.055,.042,.108),smoothstep(37,202,d)*.9);
                return float4(result,1);
            }
            ENDCG
        }
    }
}
