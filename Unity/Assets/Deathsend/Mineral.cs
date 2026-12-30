using System;
using UnityEngine;

namespace Deathsend
{
    public sealed partial class FlightHost
    {
        // One seamless tile for both the mine and the rolled-metal microfinish.
        // Red/green = local slope, blue = height, alpha = mineral inclusions.
        Texture2D Mineral()
        {
            const string key="A17-strata";
            if(textures.TryGetValue(key,out var found))return found;
            const int size=256;
            var field=new float[size*size];
            var random=new System.Random(1701);
            var values=new float[size*size];
            for(int i=0;i<values.Length;i++)values[i]=(float)random.NextDouble()-.5f;
            int At(int x,int y)=>(x&255)+((y&255)<<8);
            float Smooth(float f)=>f*f*(3-2*f);
            float Sample(int x,int y,int octave)
            {
                int ix=x>>octave,iy=y>>octave,mask=255>>octave;
                float a=Smooth((float)x/(1<<octave)-ix),b=Smooth((float)y/(1<<octave)-iy);
                float J(int X,int Y)=>values[At((X&mask)+octave*17,(Y&mask)+octave*41)];
                return (1-b)*((1-a)*J(ix,iy)+a*J(ix+1,iy))+b*((1-a)*J(ix,iy+1)+a*J(ix+1,iy+1));
            }
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float value=0,weight=.42f;
                for(int k=6;k>=0;k--){value+=weight*Sample(x,y,k);weight*=.74f;}
                field[At(x,y)]=value;
            }
            var data=new Color32[field.Length];
            byte Pack(float f)=>(byte)Math.Max(0,Math.Min(255,(int)(f*255)));
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                int id=At(x,y);
                float dx=field[At(x-1,y)]-field[At(x+1,y)],dy=field[At(x,y-1)]-field[At(x,y+1)];
                float vein=1-Math.Abs(field[id]-.03f)*23;
                data[id]=new Color32(Pack(.5f+dx*3),Pack(.5f+dy*3),Pack(.5f+field[id]),Pack(vein));
            }
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,true,true){
                name=key,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
            tex.SetPixels32(data);tex.Apply(true,true);
            textures.Add(key,tex);return tex;
        }
    }
}
