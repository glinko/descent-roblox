using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public static partial class Stage
    {
        // Open cargo cradle between ceramic nacelles. The quartz remains visible
        // from behind the transport. Only the two exhausts scale with speed.
        static void Tender(Geometry g,Geometry lit)
        {
            const uint Teal=0x148f90, Mint=0x68ffd3, Brass=0xffae45;
            Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
            g.Plate(new[]{P(-1.35f,.18f,.28f),P(1.35f,.18f,.28f),P(.76f,.18f,1.44f),
                P(0,.18f,1.89f),P(-.76f,.18f,1.44f)},.68f,Teal);
            g.Plate(new[]{P(-.8f,.45f,.43f),P(.8f,.45f,.43f),P(.58f,.45f,1.27f),
                P(0,.45f,1.64f),P(-.58f,.45f,1.27f)},.35f,Ice);
            g.Plate(new[]{P(-.55f,.65f,.57f),P(.55f,.65f,.57f),P(.27f,.65f,1.26f),
                P(-.27f,.65f,1.26f)},.23f,Rubber);
            lit.Rod(P(-.33f,.67f,1.07f),P(.33f,.67f,1.07f),.055f,Mint);
            g.Rod(P(-1.2f,0,-.52f),P(1.2f,0,-.52f),.17f,Steel,8);
            g.Ring(P(0,.03f,-.5f),Z,.78f,.12f,Brass,10);
            lit.Ring(P(0,.03f,-.59f),Z,.735f,.038f,Mint,10);
            for(int i=-1;i<=1;i+=2)
            {
                Vector3 S(float x,float y,float z)=>P(i*x,y,z);
                var aft=S(1.16f,-.06f,-1.57f);
                g.Rod(aft,S(1.16f,-.06f,1.08f),.45f,Graphite,8,.53f);
                g.Rod(aft+Z*.08f,aft+Z*.35f,.51f,Silver,8,.56f);
                g.Ring(aft,Z,.405f,.083f,Steel,10);
                lit.Ring(aft-Z*.037f,Z,.30f,.06f,Mint,10);
                g.Plate(new[]{S(.76f,.43f,-1.04f),S(1.57f,.43f,-1.04f),S(1.83f,.43f,-.51f),
                    S(1.65f,.43f,.91f),S(1.08f,.43f,1.39f),S(.76f,.43f,1.17f)},.64f,Ice);
                g.Plate(new[]{S(.8f,.51f,-1.1f),S(1.59f,.51f,-1.1f),S(1.68f,.51f,-.68f),
                    S(.8f,.51f,-.68f)},.23f,Teal);
                g.Rod(S(1.18f,.47f,-.5f),S(1.18f,.47f,.86f),.115f,Brass,6);
                lit.Rod(S(1.52f,.445f,-.49f),S(1.52f,.445f,.8f),.045f,Mint);
                g.Rod(S(1.48f,.25f,-.02f),S(1.92f,.8f,-.42f),.19f,Teal,5,.11f);
                lit.Rod(S(1.92f,.8f,-.42f),S(2,.9f,-.48f),.12f,Mint,5,.075f);
            }
        }
        static void DrawCourier(Sortie game,IStage view)
        {
            var q=game.CourierRotation;
            var center=game.Courier+Y*(.045f*Sin(game.Time*3));
            view.Mesh("courier",center,q,Vector3.One,game.CourierFlash>0?0xff9679u:0xffffffu);
            view.Mesh("courier-light",center,q,Vector3.One);
            float jet=.20f+Sat(game.CourierVelocity.Length()/40)*1.05f;
            for(int i=-1;i<=1;i+=2)
                view.Mesh("orb",center+q.Apply(i*X*1.16f-Y*.06f-Z*(1.54f+jet*.58f)),
                    q,new Vector3(.215f,.215f,jet),0x75ffe0);
            if(!game.HasQuartz)return;
            var payload=center+q.Apply(Y*.03f-Z*.67f);
            var spin=q*Rot(Z,game.Time*48);
            view.Mesh("orb",payload,spin,new Vector3(.55f,.64f,.92f),0xb67aff);
            view.Mesh("ring",payload,spin*Rot(X,60),new Vector3(.86f),0xffd8ff);
        }
    }

    public static partial class Interface
    {
        static void EscortHud(Session s,IOverlay ui)
        {
            var g=s.Game;
            const uint Mint=0x76ffc4;
            float x=25,y=s.Height-282;
            bool threatened=false;
            foreach(var target in g.Targets)
                if(target.Alive && target.Guard.OnCourier){threatened=true;break;}
            uint health=g.CourierHP<34 || g.CourierFlash>0 || threatened?Red:Mint;
            ui.Rect(x,y,279,93,Ink,.92f);
            ui.Rect(x,y,3,93,health);
            ui.Text(g.Callsign,x+14,y+8,15,health,0,true);
            ui.Text(threatened?"ПОД ОГНЁМ":g.OrderText,x+260,y+8,15,threatened?Red:g.Holding?Gold:White,1,true);
            ui.Text($"Броня   {g.CourierHP} / {Sortie.CourierMax}",x+14,y+31,14,Ice);
            ui.Text($"{g.Separation:F0} м",x+260,y+30,15,White,1,true);
            ui.Rect(x+14,y+53,246,3,0x36515b);
            ui.Rect(x+14,y+53,246*g.CourierHP/Sortie.CourierMax,3,health);
            ui.Text("1   ЗА МНОЙ",x+14,y+64,15,g.Holding?White:Mint,0,true);
            ui.Text("2   ЖДАТЬ",x+260,y+64,15,g.Holding?Gold:White,1,true);
            var p=s.Pixel(g.Courier,out float z);
            if(z<=3 || p.X<66 || p.X>s.Width-66 || !g.Map.Visible(g.P.Pos,g.Courier))return;
            float top=p.Y-Min(120,s.Height*1.55f/z+16);
            if(top<178 || top>s.Height-152 || (p.X<365 && top>y-22) ||
                (Abs(p.X-s.Width*.5f)<76 && Abs(top-s.Height*.5f)<67))return;
            ui.Rect(p.X-48,top-25,96,22,Ink,.88f);
            ui.Text(g.Callsign,p.X,top-23,14,health,.5f,true);
            ui.Line(p.X-8,top,p.X,top+6,2,health);
            ui.Line(p.X+8,top,p.X,top+6,2,health);
        }
    }
}
