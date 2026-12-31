Shader "Deathsend/Sonar"
{
    Properties
    {
        _Sound("Buoy and elapsed time",Vector)=(0,0,0,30)
        _Pilot("Position and clock",Vector)=(0,0,0,0)
        _Pulse("Speed, radius, sync, release",Vector)=(96,220,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Back ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Sound,_Pilot,_Pulse;
            struct InputVertex { float4 pos:POSITION; float3 normal:NORMAL; };
            struct Fragment { float4 pos:SV_POSITION; float3 p:TEXCOORD0;float3 n:TEXCOORD1; };
            Fragment vert(InputVertex v)
            {
                Fragment o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.p=mul(unity_ObjectToWorld,v.pos).xyz;
                o.n=abs(v.normal);
                return o;
            }
            float hash(float2 x)
            {
                float3 a=frac(x.xyx*float3(.1031,.1071,.0973));
                a+=dot(a,a.yzx+33.33);
                return frac((a.x+a.y)*a.z);
            }
            float noise(float2 p)
            {
                float2 i=floor(p),f=frac(p);
                f=f*f*(3.-2.*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                    lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            float4 frag(Fragment i):SV_Target
            {
                float3 p=i.p;
                float t=_Pilot.w;
                float2 x=p.zy*i.n.x+p.xz*i.n.y+p.xy*i.n.z;
                float d=distance(p,_Pilot.xyz);
                float r=distance(p,_Sound.xyz);
                float lag=_Sound.w-r/_Pulse.x;
                float envelope=1.-smoothstep(_Pulse.y-22.,_Pulse.y,r);
                float front=exp(-abs(lag)*30.)*envelope;
                float scanned=smoothstep(-.01,.17,lag)*(1.-smoothstep(2.1,4.5,lag))*envelope;
                float head=1.-smoothstep(6.,46.,d);
                float distanceTint=smoothstep(336.,392.,p.z);
                float depth=length(p-_WorldSpaceCameraPos);
                // Folded triangular quarried slabs, lapis seams and fractured inclusions.
                float2 tile=float2(x.x+x.y*.53,x.y*1.06)*.16;
                float2 delta=frac(tile);
                float diag=step(1.,delta.x+delta.y);
                float seed=hash(floor(tile)+73.*diag);
                float grit=noise(x*1.4)*.63+noise(x*4.1)*.37;
                float edge=min(abs(delta.x+delta.y-1),min(min(delta.x,1.-delta.x),min(delta.y,1.-delta.y)));
                float seamEdge=1.-smoothstep(.001,.009+min(.04,fwidth(edge)),edge);
                float n=noise(x*.13);
                float split=abs(n-.54+(noise(x*.63)-.5)*.158+(grit-.5)*.073);
                float vein=exp(-split*103.)+.23*exp(-split*26.);
                float band=sin(dot(p,float3(.05,.074,.16))-t*1.9+n*3.);
                float arc=pow(saturate(band),7.);
                float pulse=.28+.72*arc;
                float ridges=.24+.57*seed+grit*.27;
                float3 rock=float3(.028,.055,.104)+float3(.054,.112,.21)*head+float3(.11,.074,.19)*distanceTint;
                float3 col=rock*ridges*(1.-seamEdge*.38);
                col+=float3(.062,.29,1.)*vein*(.18+.6*pulse+.36*distanceTint);
                col+=float3(.04,.086,.32)*arc*exp(-split*9.)*(.35+distanceTint);
                col+=float3(.16,.33,.78)*seamEdge*(distanceTint*.4+.36*head)*seed;
                // Range contours travel with the front and then decay in place.
                float contour=abs(frac(r*.22-.05)-.5);
                float trace=1.-smoothstep(.008,.025+min(.05,fwidth(contour)),contour);
                float3 cyan=float3(.10,.86,.99);
                col+=cyan*scanned*(.068+seed*.15+seamEdge*.48+vein*.54+trace*.28);
                col+=front*(cyan*1.1+float3(.7,.43,.26)*exp(-148.*abs(lag)));
                col+=cyan*.22*envelope*exp(-abs(lag+.03)*7.);
                col+=distanceTint*float3(.23,.11,.39)*exp(-.00078*dot(p.xy,p.xy));
                float backdrop=smoothstep(428.,476.,p.z);
                float iris=length((p.xy-float2(11.,4.))*.026);
                float halo=exp(-iris*iris*1.6)*(.43+.18*_Pulse.z);
                col=lerp(col,col*.22+float3(.15,.055,.31)*halo,backdrop);
                return float4(lerp(col,float3(.026,.050,.104),.82*smoothstep(56.,192.,depth)),1);
            }
            ENDCG
        }
    }
}
