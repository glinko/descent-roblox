using System.Numerics;
using static Deathsend.V;

namespace Deathsend
{
    public static partial class Stage
    {
        public static string Chassis(GuardRole role)=>role==GuardRole.Hunter?"lance":role==GuardRole.Flanker?"kite":"bastion";
        public static uint Signal(GuardRole role)=>role==GuardRole.Hunter?0xff5143u:role==GuardRole.Flanker?0xff72ddu:0xffb039u;

        // Shared low-poly, nose along +Z. Split forks, swept fins and a rotating shield drum.
        public static Geometry Drone(GuardRole role)
        {
            var g=new Geometry();
            const uint dark=0x25344a,edge=0xc6d6e3;
            uint paint=Signal(role);
            g.Rod(-Z*.88f,-Z*.14f,.22f,dark,8,.59f);
            g.Rod(-Z*.14f,Z*.34f,.59f,edge,8,.5f);
            g.Rod(Z*.34f,Z*.56f,.51f,dark,8,.4f);
            g.Ring(Z*.51f,Z,.41f,.06f,paint,12);
            if(role==GuardRole.Warden)
            {
                for(int i=0;i<6;i++)
                {
                    var outwards=Rot(Z,i*60).Apply(X);
                    var foot=outwards*.69f;
                    g.Rod(foot-Z*.61f,foot-Z*.27f,.22f,dark,6,.39f);
                    g.Rod(foot-Z*.27f,foot+Z*.29f,.39f,paint,6,.36f);
                    g.Rod(foot+Z*.29f,foot+Z*.48f,.36f,edge,6,.29f);
                    g.Rod(foot+Z*.48f,foot+Z*.55f,.29f,dark,6,0);
                }
                g.Ring(-Z*.45f,Z,.99f,.075f,dark);
            }
            else if(role==GuardRole.Hunter)
            {
                for(int i=0;i<3;i++)
                {
                    var spike=Rot(Z,90+i*120).Apply(X);
                    Vector3 a=spike*.41f-Z*.52f,b=spike*.82f-Z*.13f,c=spike*.7f+Z*.54f;
                    g.Rod(a,b,.19f,dark,5,.33f);
                    g.Rod(b,c,.335f,paint,5,.17f);
                    g.Rod(c,spike*.41f+Z*1.02f,.17f,edge,5,0);
                }
            }
            else
            {
                foreach(int sign in new[]{-1,1})
                {
                    Vector3 a=X*sign;
                    g.Rod(a*.25f,a*.87f,.32f,paint,4,.22f);
                    g.Rod(a*.84f-Z*.64f,a*.84f+Z*.56f,.22f,dark,6,.16f);
                    g.Rod(a*.84f+Z*.56f,a*.84f+Z*.66f,.16f,edge,6,0);
                    foreach(int tip in new[]{-1,1})
                    {
                        Vector3 end=a*.75f+Y*(tip*.77f)-Z*.44f;
                        g.Rod(a*.68f,end,.23f,edge,4,.105f);
                        g.Rod(end,end-a*.42f-Z*.31f,.13f,paint,4,0);
                    }
                }
            }
            return g;
        }
    }
}
