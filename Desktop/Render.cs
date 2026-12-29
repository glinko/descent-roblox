using System;
using System.Numerics;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Raylib_cs;
using static Raylib_cs.Raylib;
using static System.MathF;

namespace RiftRun
{
    internal unsafe sealed class Render : IStage,IOverlay
    {
        const string PathArt="Content";
        readonly Dictionary<string,List<Batch>> groups=new Dictionary<string,List<Batch>>();
        readonly Dictionary<string,Texture2D> surfaces=new Dictionary<string,Texture2D>();
        readonly Shader shader;
        readonly int mode,eye;
        readonly Texture2D background;
        readonly Font normal,bold;
        readonly Session session;
        int previous=-1;
        sealed class Batch {public Mesh Mesh; public Material Material; public int Type;}
        static Vector3 D(Vector3 p)=>new Vector3(p.X,p.Y,-p.Z);
        static Color C(uint c,float alpha=1)=>new Color((byte)(c>>16),(byte)(c>>8),(byte)c,(byte)(255*alpha));
        static Font Load(string name)
        {
            int[] codes=Enumerable.Range(32,96).Concat(Enumerable.Range(1024,128)).Concat(new[]{176,8212,8211,183}).ToArray();
            var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),name);
            var f=LoadFontEx(path,48,codes,codes.Length);
            SetTextureFilter(f.Texture,TextureFilter.Bilinear);
            return f;
        }
        public Render(Session s)
        {
            session=s;
            normal=Load("segoeui.ttf"); bold=Load("segoeuib.ttf");
            background=Surface("Hangar-original");
            shader=LoadShader("Shaders/sector.vs","Shaders/sector.fs");
            if(shader.Id<=1) throw new Exception("Cannot compile sector shaders");
            mode=GetShaderLocation(shader,"mode");eye=GetShaderLocation(shader,"eye");
            if(eye<0 || mode<0)throw new Exception("Shader uniforms missing");
            shader.Locs[(int)ShaderLocationIndex.MapMetalness]=GetShaderLocation(shader,"texture1");
            shader.Locs[(int)ShaderLocationIndex.MapNormal]=GetShaderLocation(shader,"texture2");
            foreach(var g in Geometry.Build(new Level())) Add("station",g);
            foreach(var g in Geometry.Read(PathArt,"Reactor")) Add("Reactor",g);
            Add("drone",Stage.Drone());Add("orb",Stage.Orb());Add("ring",Stage.Loop());
        }
        Texture2D Surface(string key)
        {
            if(surfaces.TryGetValue(key,out var result))return result;
            string path=Path.Combine(PathArt,key);
            result=LoadTexture(path+(File.Exists(path+".png")?".png":".jpg"));
            if(result.Id==0)throw new FileNotFoundException(path);
            GenTextureMipmaps(ref result);
            SetTextureFilter(result,TextureFilter.Trilinear);surfaces.Add(key,result);
            return result;
        }
        void Add(string key,Geometry g)
        {
            int n=g.Vertices.Count,m=g.Indices.Count;
            Mesh mesh=new Mesh{VertexCount=n,TriangleCount=m/3,Vertices=(float*)MemAlloc((uint)n*12),
                TexCoords=(float*)MemAlloc((uint)n*8),Normals=(float*)MemAlloc((uint)n*12),
                Colors=(byte*)MemAlloc((uint)n*4),Indices=(ushort*)MemAlloc((uint)m*2)};
            for(int i=0;i<n;i++)
            {
                ((Vector3*)mesh.Vertices)[i]=D(g.Vertices[i]);
                ((Vector3*)mesh.Normals)[i]=D(g.Normals[i]);
                ((Vector2*)mesh.TexCoords)[i]=g.UV[i];
                ((Color*)mesh.Colors)[i]=C(g.Tint[i]);
            }
            for(int i=0;i<m;i+=3)
            {
                mesh.Indices[i]=g.Indices[i];mesh.Indices[i+1]=g.Indices[i+2];mesh.Indices[i+2]=g.Indices[i+1];
            }
            UploadMesh(ref mesh,false);
            var mat=LoadMaterialDefault();mat.Shader=shader;
            int type=0;
            if(g.Glow)type=3;
            else if(g.Texture.StartsWith("steel"))
            {type=1;mat.Maps[0].Texture=Surface(g.Texture);}
            else if(g.Texture.Length>0)
            {
                type=2;
                mat.Maps[0].Texture=Surface(g.Texture+"_base");
                mat.Maps[1].Texture=Surface(g.Texture+"_orm");
                mat.Maps[2].Texture=Surface(g.Texture+"_normal");
            }
            if(!groups.ContainsKey(key))groups.Add(key,new List<Batch>());
            groups[key].Add(new Batch{Mesh=mesh,Material=mat,Type=type});
        }
        public void Mesh(string key,Vector3 pos,Quaternion q,Vector3 scale,uint color)
        {
            if(!groups.ContainsKey(key))foreach(var g in Geometry.Read(PathArt,key))Add(key,g);
            var matrix=Matrix4x4.CreateScale(scale)*Matrix4x4.CreateFromQuaternion(new Quaternion(-q.X,-q.Y,q.Z,q.W))*Matrix4x4.CreateTranslation(D(pos));
            foreach(var b in groups[key])
            {
                if(previous!=b.Type) { SetShaderValue(shader,mode,b.Type,ShaderUniformDataType.Int); previous=b.Type; }
                b.Material.Maps[0].Color=C(color);
                DrawMesh(b.Mesh,b.Material,Matrix4x4.Transpose(matrix));
            }
        }
        public void Draw()
        {
            var s=session;
            BeginDrawing();
            ClearBackground(C(0x081320));
            if(s.Bay)
            {
                float ratio=Max(GetScreenWidth()/(float)background.Width,GetScreenHeight()/(float)background.Height);
                float w=background.Width*ratio,h=background.Height*ratio;
                DrawTexturePro(background,new Rectangle(0,0,background.Width,background.Height),
                    new Rectangle((GetScreenWidth()-w)*.5f,(GetScreenHeight()-h)*.5f,w,h),Vector2.Zero,0,C(0xbacbe0));
            }
            BeginMode3D(new Camera3D{Position=D(s.Eye),Target=D(s.Eye+s.Forward),Up=D(s.Up),FovY=s.Lens,Projection=CameraProjection.Perspective});
            SetShaderValue(shader,eye,D(s.Eye),ShaderUniformDataType.Vec3);
            Stage.Draw(s,this);
            EndMode3D();
            Interface.Draw(s,this);
            EndDrawing();
        }
        public void Text(string value,float x,float y,float size,uint color,float anchor,bool heavy)
        {
            var font=heavy?bold:normal;
            float k=session.Scale,pt=size*1.22f*k;
            float width=anchor>0 ? MeasureTextEx(font,value,pt,0).X:0;
            DrawTextEx(font,value,new Vector2(Round(x*k-anchor*width),Round((y-size*.09f)*k)),pt,0,C(color));
        }
        public void Line(float x,float y,float ex,float ey,float width,uint color)
        {
            float k=session.Scale;
            DrawLineEx(new Vector2(x,y)*k,new Vector2(ex,ey)*k,Max(1,width*k),C(color));
        }
        public void Rect(float x,float y,float w,float h,uint color,float alpha)
        {
            float k=session.Scale;
            DrawRectangleRec(new Rectangle(x*k,y*k,w*k,Max(1,h*k)),C(color,alpha));
        }
    }
}
