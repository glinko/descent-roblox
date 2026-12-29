#version 330
in vec3 world,normal;
in vec2 uv;
in vec4 hue;
out vec4 frag;
uniform sampler2D texture0;
uniform sampler2D texture1;
uniform sampler2D texture2;
uniform vec4 colDiffuse;
uniform vec3 eye;
uniform int mode;
void main(){
    vec3 d=eye-world;
    float len=length(d);
    vec3 v=d/max(.0001,len);
    vec3 n=normalize(normal);
    vec3 c=hue.rgb*colDiffuse.rgb;
    float spec=.04, rough=.75;
    if(mode==1 || mode==2) c*=texture(texture0,uv).rgb;
    if(mode==2){
        vec3 s=texture(texture1,uv).rgb;
        vec3 dp1=dFdx(world),dp2=dFdy(world);
        vec2 du=dFdx(uv),dv=dFdy(uv);
        vec3 a=cross(dp2,n),b=cross(n,dp1);
        vec3 T=a*du.x+b*dv.x, B=a*du.y+b*dv.y;
        float scale=inversesqrt(max(.000000001,max(dot(T,T),dot(B,B))));
        vec3 tex=texture(texture2,uv).rgb*2.-1.;
        n=normalize(n*max(.3,tex.z)+(T*tex.x+B*tex.y)*scale*.35);
        spec=.12+.14*s.b;rough=clamp(s.g,.15,.95);
        c*=.8+.2*s.r;
    }
    vec3 light=normalize(vec3(-.43,.94,.52));
    float key=max(dot(light,n),0.);
    float head=max(dot(n,v),0.);
    float rim=pow(1.-head,3.);
    float falloff=1./(1.+len*len*.00048);
    vec3 fill=vec3(.26,.32,.42)+vec3(.42,.4,.36)*key+vec3(.62,.73,.82)*head*falloff;
    if(mode==2) fill+=vec3(.22,.21,.2);
    vec3 result=c*fill;
    result+=vec3(.91,.95,1.)*spec*pow(max(dot(n,normalize(v+light)),0.),mix(76.,9.,rough));
    result+=vec3(.28,.67,1.)*rim*(mode==2?.43:.075);
    if(mode==2) result=result/(1.+max(result-.68,vec3(0.))*.93);
    if(mode==3) result=c*1.22;
    if(mode==1){
        float f=abs(uv.y-.881);
        result+=vec3(.06,.18,.27)*exp(-14.*f);
    }
    float mist=smoothstep(24.,175.,len);
    frag=vec4(mix(result,vec3(.047,.09,.15),mist*.92),1.);
}
