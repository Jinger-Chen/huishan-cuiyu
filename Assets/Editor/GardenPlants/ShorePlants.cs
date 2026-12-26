using System.Collections.Generic;
using UnityEngine;

// Folded surfaces built in local space with linear, per-corner colour.
// Waterline is y = 0. The mesh is an editable scene asset after baking.
internal sealed class ShorePlants
{
    private static readonly Vector3 Y = Vector3.up;
    private const float Tau = Mathf.PI*2;
    private readonly List<Vector3> v = new();
    private readonly List<Color> tint = new();
    private readonly List<int> tris = new();
    private readonly System.Random rng;
    internal ShorePlants(int seed) { rng=new System.Random(seed); }
    private float R(float a,float b) => Mathf.Lerp(a,b,(float)rng.NextDouble());
    private Vector3 Axis(float a) => new(Mathf.Cos(a),0,Mathf.Sin(a));
    private static Color C(int rgb) => new Color((rgb>>16)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f).linear;
    private void Triangle(Vector3 a,Vector3 b,Vector3 c,Color ca,Color cb,Color cc,bool two=false)
    {
        int k=v.Count;
        v.Add(a);v.Add(b);v.Add(c);tint.Add(ca);tint.Add(cb);tint.Add(cc);
        tris.Add(k);tris.Add(k+1);tris.Add(k+2);
        if(two) Triangle(c,b,a,cc*.8f,cb*.8f,ca*.8f);
    }
    private void Stem(Vector3 a,Vector3 b,float radius,Color baseC,Color tipC)
    {
        Vector3 t=(b-a).normalized;
        Vector3 x=Vector3.Cross(t,Mathf.Abs(t.z)<.96f ? Vector3.forward : Vector3.right).normalized;
        Vector3 z=Vector3.Cross(t,x);
        Vector3 Off(int k) => radius*(x*Mathf.Cos(Tau*k/5)+z*Mathf.Sin(Tau*k/5));
        for(int k=0;k<5;k++)
        {
            var m=Off(k);var n=Off(k+1);
            Triangle(a+m,a+n,b+n*.72f,baseC,baseC,tipC);
            Triangle(a+m,b+n*.72f,b+m*.72f,baseC,tipC,tipC);
        }
    }
    private void Pebble(Vector3 p,Vector3 size,Color c,int sides=7,bool crag=false)
    {
        var edge=new Vector3[sides];var ring=new Vector3[sides];
        var h=Y*size.y;
        for(int j=0;j<sides;j++)
        {
            Vector3 radial=Vector3.Scale(Axis(Tau*j/sides+.18f),size)*R(.85f,1.12f);
            edge[j]=p+radial+h*R(-.14f,.11f);
            ring[j]=p+radial*R(.63f,.88f)+h*R(.58f,.91f);
        }
        for(int j=0;j<sides;j++)
        {
            int k=(j+1)%sides;
            Color top=c*R(.82f,1.15f), shade=(crag?C(0x77745b):c*.58f)*R(.84f,1.13f);
            Triangle(p+h,ring[k],ring[j],top,top,top);
            Triangle(edge[j],ring[j],ring[k],shade,top,top);
            Triangle(edge[j],ring[k],edge[k],shade,top,shade);
            Triangle(edge[j],edge[k],p-h*1.45f,shade,shade,shade*.72f);
        }
    }
    private void Leaf(Vector3 p,float r,float rise,bool tiny=false)
    {
        float phase=R(0,Tau);
        Color baseC=Color.Lerp(C(0x197465),C(0x549a57),R(0,1));
        Color edgeC=Color.Lerp(C(0x69b466),C(0xb5d35c),R(0,.71f));
        if(tiny){baseC=C(0x69aa5a);edgeC=Color.Lerp(C(0x88cb69),C(0xd0e970),R(0,1));}
        if(rise>.05f)Stem(p-Y*.12f,p+Y*rise,.011f,C(0x356634),C(0x91c25a));
        p+=Y*rise;
        int n=tiny?5:10;
        Vector3 Rim(int j)
        {
            float t=j/(float)n;
            float a=phase+.12f+t*(Tau-.24f);
            float dip=Mathf.Sin(3*a+.6f)*.07f+.09f+.04f*Mathf.Cos(a*5);
            float radius=r*(.967f+.045f*Mathf.Cos(j*2.67f));
            return p+Axis(a)*radius+Y*r*dip;
        }
        for(int j=0;j<n;j++)
        {
            float f=R(.82f,1.06f);
            Vector3 a=Rim(j),b=Rim(j+1);
            Triangle(p,b,a,baseC,edgeC*f,edgeC*(f+.041f),true);
            if(!tiny && j%2==0)
            {
                Vector3 mid=Vector3.Lerp(p,a,.84f)+Y*.002f;
                var vein=C(0xa6d973);
                Triangle(p+Y*.0025f,Vector3.Lerp(mid,b,.026f)+Y*.0005f,mid,baseC,vein,vein,true);
            }
        }
    }
    private void Bloom(Vector3 p,float height,float size,bool bud)
    {
        var baseC=C(0x819e41);
        var stem=p-Y*.14f;
        p+=Y*height+new Vector3(size*.19f,0,size*.15f);
        Stem(stem,p,.014f,C(0x347358),baseC);
        int layers=bud?1:3;
        for(int l=0;l<layers;l++)
        {
            int count=bud?5:7-l;
            for(int j=0;j<count;j++)
            {
                float a=Tau*j/count+.358f*l+.44f;
                var d=Axis(a);
                var w=Axis(a+Mathf.PI*.5f);
                float span=(bud?.22f:1-l*.27f)*size;
                float width=(bud?.22f:.41f-l*.055f)*size;
                float up=size*(bud?1.03f:.41f+l*.21f)*R(.91f,1.12f);
                var start=p+d*size*.045f+Y*.004f*l;
                var mid=start+d*span*(bud?1.3f:.57f)+Y*up*.34f;
                var ridge=mid-Y*.067f*size+d*.08f*size;
                var tip=start+d*span+Y*up;
                Color petal=Color.Lerp(C(0xff9eb5),C(0xffeee7),.22f+l*.33f);
                Color rim=bud?C(0xed547b):Color.Lerp(C(0xf45678),C(0xff9bbf),l*.37f);
                var foot=bud?C(0x79a23a):C(0xffced4);
                foreach (int sign in new[]{-1,1})
                {
                    var side=mid+sign*width*w;
                    var shoulder=Vector3.Lerp(mid,tip,.51f)+sign*width*.73f*w;
                    Triangle(start,ridge,side,foot,petal,petal,true);
                    Triangle(ridge,side,shoulder,petal,petal,rim,true);
                    Triangle(ridge,shoulder,tip,petal,rim,rim,true);
                }
            }
        }
        if(bud)return;
        var heart=p+Y*(size*.39f);
        Pebble(heart,Vector3.one*size*.24f,C(0xffc539));
        for(int i=0;i<8;i++)Pebble(heart+size*.235f*Axis(Tau*i/8f),Vector3.one*size*.082f,C(0xffea75),5);
    }
    internal Mesh Lotus(bool flower=true)
    {
        Leaf(new(-.23f,.021f, .09f),.284f,.035f);
        Leaf(new(.165f,.021f,-.21f),.225f,.016f);
        Leaf(new(.34f,.022f,.133f),.20f,.132f);
        Leaf(new(-.08f,.022f,.35f),.165f,.086f);
        Leaf(new(-.367f,.021f,-.212f),.123f,.016f);
        if(flower)
        {
            Bloom(new(-.024f,0,-.058f),.313f,.204f,false);
            Bloom(new(.257f,0,.19f),.408f,.147f,true);
        }
        return Finish("荷葉與芙蕖");
    }
    internal Mesh Duckweed()
    {
        for(int i=0;i<36;i++)
        {
            float t=R(-1,1);
            float x=t*.865f,z=.133f*Mathf.Cos(t*4)+R(-.18f,.18f);
            Leaf(new(x,.016f+R(0,.008f),z),R(.028f,.075f),0,true);
        }
        return Finish("浮萍");
    }
    internal Mesh Bank()
    {
        Pebble(new(0,-.52f,0),new(.41f,.56f,.68f),C(0x9FBE49),8,true);
        Pebble(new(.02f,-.79f,-.44f),new(.34f,.60f,.51f),C(0xbcc850),7,true);
        Pebble(new(-.05f,-.65f,.54f),new(.29f,.44f,.39f),C(0xa7bc4d),7,true);
        return Finish("柳根岸石");
    }
    private void Frond(Vector3 p,float a,float length,float rise,bool hanging)
    {
        Vector3 d=Axis(a),w=Axis(a+Mathf.PI*.5f);
        Vector3 At(float t) => p+(d*(t*(hanging?.50f:1))+
            Y*(t*rise+(.42f*t-.42f*t*t)*(hanging?2f:1.8f)-(hanging?.95f*t*t:0)))*length;
        var baseC=C(0x185445);var light=Color.Lerp(C(0x4db581),C(0xa2cf57),R(.12f,.96f));
        for(int j=0;j<6;j++)
        {
            float t=(j+1)/6f;
            var b=At(t);
            Stem(At(j/6f),b,.013f*length,baseC,light);
            if(j==0)continue;
            var mid=Color.Lerp(baseC,light,t*.95f);
            float breadth=Mathf.Sin(t*2.9f)*.194f+.02f;
            for(int h=-1;h<=1;h+=2)
            {
                var tip=At(t+.12f)+length*(w*(h*breadth)+Y*.049f);
                var near=At(t-.108f);
                var ridge=Vector3.Lerp(b,tip,.44f)+Y*.041f*length;
                Triangle(near,tip,ridge,baseC,light,mid,true);
                Triangle(ridge,tip,At(t+.081f),mid,light,mid,true);
            }
        }
    }
    internal Mesh Moss(bool ferns,bool spill=false)
    {
        Color dark=C(0x38704b),fresh=C(0x86ac46);
        for(int i=0;i<16;i++)
        {
            float r=R(.066f,.176f);
            Vector3 p=new(R(-.58f,.56f),-.009f,R(-.205f,.19f));
            float h=R(.42f,.71f);
            Pebble(p,new(r*1.22f,h*r,r),Color.Lerp(dark,fresh,R(.09f,.91f)),5);
        }
        if(ferns)
        {
            for(int i=0;i<7;i++)
                Frond(new(0,.026f,0),i*2.4f,R(.45f,.95f),R(.18f,.85f),false);
            if(spill) for(int i=0;i<4;i++)
                Frond(new(R(-.26f,.31f),.02f,-.06f),-1.55f+R(-.72f,.72f),R(.69f,1.22f),.12f,true);
        }
        return Finish(ferns?"岩蕨與苔":"石縫青苔");
    }
    private Mesh Finish(string name)
    {
        var m=new Mesh {name=name};
        m.SetVertices(v);m.SetColors(tint);m.SetTriangles(tris,0);m.RecalculateNormals();m.RecalculateBounds();
        return m;
    }
}
