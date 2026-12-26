using System.Collections.Generic;
using UnityEngine;

// The two plants use the island's unmasked vertex-colour material. Each plant
// owns one mesh, including the small shoots which are visible in a close orbit.
internal static class PoetryBamboo
{
    private static readonly Vector3 Up = Vector3.up;
    private const float Tau = 2f * Mathf.PI;

    internal static Mesh Grove(float height, int seed)
    {
        var plant = new Plant(seed);
        // A high core, two secondary culms and a looser ring of young shoots.
        // Golden-angle spacing keeps the roots separate from every orbit.
        int count = plant.random.Next(6, 10);
        float phase = plant.Range(0, Tau);
        Vector3 breeze = Radial(phase + .7f) * .035f;
        for (int i = 0; i < count; i++)
        {
            float angle = phase + i * 2.39996f + plant.Range(-.08f,.08f);
            Vector3 outwards = Radial(angle);
            float length = i == 0 ? .955f : i < 3 ? plant.Range(.81f,.93f)
                         : i % 2 == 0 ? plant.Range(.58f,.73f) : plant.Range(.69f,.85f);
            float spread = i == 0 ? 0 : .137f * Mathf.Sqrt(i / (count - 1f));
            Vector3 root = outwards * spread;
            Vector3 lean = outwards * (.016f + spread * plant.Range(.26f,.56f));
            plant.Cane(root, lean, breeze, length, angle);
        }
        return plant.Finish("尋詩徑 · 風竹", height, .58f);
    }

    internal static Mesh Tree(float height, int seed)
    {
        var plant = new Plant(seed);
        plant.Maple();
        return plant.Finish("尋詩徑 · 山楓", height, plant.Range(.96f, 1.08f));
    }

    private static Vector3 Radial(float a) => new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
    private static Color Tone(Color c, float light) =>
        new Color(c.r * light, c.g * light, c.b * light, 1);

    private readonly struct Ring
    {
        internal readonly Vector3 centre;
        internal readonly float radius;
        internal readonly Color colour;
        internal Ring(Vector3 p, float r, Color c) { centre = p; radius = r; colour = c; }
    }

    private sealed class Plant
    {
        internal readonly System.Random random;
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<Color> pigments = new List<Color>();
        private readonly List<int> indices = new List<int>();
        internal Plant(int seed) { random = new System.Random(seed); }
        internal float Range(float a, float b) => a + (b-a) * (float)random.NextDouble();

        // Keep separate face corners to retain the folds of the leaves and bark.
        private void Face(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
        {
            int k = points.Count;
            points.Add(a); points.Add(b); points.Add(c);
            pigments.Add(ca); pigments.Add(cb); pigments.Add(cc);
            indices.Add(k); indices.Add(k+1); indices.Add(k+2);
        }

        private void Band(Vector3[] lower, Vector3[] upper, Color low, Color high)
        {
            for (int i = 0; i < lower.Length; ++i)
            {
                int j = (i+1) % lower.Length;
                Face(lower[i], upper[i], upper[j], low, high, high);
                Face(lower[i], upper[j], lower[j], low, high, low);
            }
        }

        // Parallel transport keeps the polygons aligned as a branch bends.
        private void Stem(int sides, params Ring[] path)
        {
            Vector3[] lower = null;
            Vector3[] upper = new Vector3[sides];
            Vector3 side = Vector3.right;
            for (int n = 0; n < path.Length; ++n)
            {
                Ring section = path[n];
                Vector3 axis = (path[Mathf.Min(n+1, path.Length-1)].centre -
                                path[Mathf.Max(0, n-1)].centre).normalized;
                if (n == 0 && section.centre.y == 0) axis = Up;
                if (Mathf.Abs(Vector3.Dot(side, axis)) > .97f)
                    side = Mathf.Abs(axis.z) < .85f ? Vector3.forward : Up;
                Vector3 tangent = Vector3.Cross(side, axis).normalized;
                side = Vector3.Cross(axis, tangent);
                for (int i = 0; i < sides; ++i)
                {
                    float angle = Tau * i / sides;
                    upper[i] = section.centre + section.radius *
                        (side * Mathf.Cos(angle) + tangent * Mathf.Sin(angle));
                }
                if (n > 0) Band(lower, upper, path[n-1].colour, section.colour);
                if (n == 0 || n == path.Length-1)
                    for (int i = 1; i < sides-1; ++i)
                        Face(upper[0], upper[n == 0 ? i : i+1], upper[n == 0 ? i+1 : i],
                            section.colour, section.colour, section.colour);
                var previous = lower;
                lower = upper;
                upper = previous ?? new Vector3[sides];
            }
        }

        internal void Cane(Vector3 root, Vector3 lean, Vector3 breeze, float length, float angle)
        {
            int joints = Mathf.RoundToInt(length * 6f) + 2;
            float radius = Range(.015f,.021f) * Mathf.Sqrt(length);
            Color stem = Tone(new Color(.047f,.189f,.103f), Range(.76f,1.23f));
            Color shoot = new Color(.248f,.439f,.103f);
            Color rim = new Color(.437f,.579f,.214f);
            Vector3 Centre(float t) => root + (Up * length + lean) * t + breeze * (t*t*t);

            // Five planes per shaft. A wider lip marks each joint, with a hard
            // colour break on the lower edge instead of extra concentric rings.
            const int sides = 5;
            var radial = new Vector3[sides];
            var low = new Vector3[sides];
            var lip = new Vector3[sides];
            for (int j = 0; j < sides; j++)
            {
                radial[j] = Radial(angle + Tau*j/sides);
                low[j] = root + radial[j]*radius;
            }
            for (int j = 1; j < sides-1; j++)
                Face(low[0],low[j],low[j+1],stem,stem,stem);
            Color last = stem;
            float phase = angle + Range(-.36f,.36f);
            int firstLeaf = random.Next(2,4);
            for (int i = 1; i < joints; i++)
            {
                float f = i / (float)joints;
                float t = f + .18f*f*(1-f);
                float r = radius * (1-.61f*t*t);
                Color c = Color.Lerp(stem, shoot, t);
                Vector3 node = Centre(t);
                for (int j = 0; j < sides; j++)
                    lip[j] = node + radial[j]*(r*1.17f);
                Band(low,lip,last,Tone(c,.69f));
                Vector3 top = Centre(t+.016f);
                for (int j = 0; j < sides; j++)
                    low[j] = top + radial[j]*(r*.94f);
                Band(lip,low,Color.Lerp(c,rim,.79f),Color.Lerp(c,rim,.38f));
                last = c;
                if (i < firstLeaf) continue;

                // Alternate broad fans. A smaller companion fan sits higher
                // on the sunny side; the lower part of the shaft stays open.
                phase += Mathf.PI + Range(-.49f,.49f);
                float size = (.98f + .17f*length - .16f*t) * Range(.88f,1.08f);
                Vector3 stemEnd = node + (Radial(phase)*Range(.066f,.094f)
                                           + Up*Range(.040f,.066f))*size;
                Stem(3, new Ring(node,.0054f*size,c), new Ring(stemEnd,.0028f*size,shoot));
                Spray(stemEnd, phase, size, 6, -.20f, t);
                if ((i-firstLeaf)%2 == 0)
                {
                    float side = phase + Range(.95f,1.28f);
                    Vector3 fork = Vector3.Lerp(node,stemEnd,.56f);
                    Vector3 bud = fork + (Radial(side)*.043f + Up*.037f)*size;
                    Stem(3, new Ring(fork,.0039f,c), new Ring(bud,.0024f,shoot));
                    Spray(bud, side, size*.75f, 4, .07f, t);
                }
            }
            Vector3 apex = Centre(1);
            for (int j = 0; j < sides; j++)
                Face(low[j],apex,low[(j+1)%sides],last,shoot,last);
            Spray(apex, angle, .80f, 6, .43f, 1);
        }

        // Each broad, folded diamond uses two triangles per side. The crease
        // runs from the shared petiole to the tip and stays legible at a distance.
        private void Spray(Vector3 origin, float direction, float scale, int blades, float lift, float level)
        {
            Color ink = new Color(.020f,.132f,.086f);
            Color jade = new Color(.256f,.516f,.119f);
            float shade = .51f*level + Range(-.14f,.36f);
            float fan = Range(.94f,1.18f);
            float roll = Range(-.25f,.25f);
            for (int i = 0; i < blades; ++i)
            {
                float spread = 2f*i/(blades-1)-1;
                Vector3 dir = Radial(direction + spread*fan + Range(-.06f,.06f));
                float len = Range(.119f,.159f)*scale*(1-.22f*Mathf.Abs(spread));
                float pitch = lift + Range(-.20f,.17f) + (i%2 == 0 ? .13f : -.13f);
                Vector3 tip = origin + (dir + Up*pitch)*len;
                Vector3 fold = Vector3.Lerp(origin,tip,.37f) - Up*(len*.065f);
                Vector3 edge = (Vector3.Cross(dir,Up) + Up*(roll + spread*.39f)) * (len*Range(.152f,.207f));
                Vector3 left = fold+edge, right = fold-edge;
                Color leaf = Color.Lerp(ink,jade,shade + Range(-.12f,.15f));
                Color sun = Tone(leaf,1.14f), shadow = Tone(leaf,.78f);
                Face(origin,left,tip,leaf,sun,sun);
                Face(origin,tip,right,shadow,leaf,shadow);
                Face(origin,tip,left,shadow,leaf,shadow);
                Face(origin,right,tip,shadow,shadow,leaf);
            }
        }

        private readonly Color bark = new Color(.164f,.082f,.055f);
        private readonly Color twig = new Color(.296f,.123f,.065f);

        internal void Maple()
        {
            // A double bend and unequal scaffold branches leave windows between
            // the fans of foliage. Mirror the silhouette for neighbouring trees.
            float phase = Range(-.47f,.47f) + (random.Next(2) == 0 ? 0 : Mathf.PI);
            Vector3 along = Radial(phase), across = Radial(phase + Mathf.PI*.5f);
            Vector3 P(float x,float y,float z) => along*x + Up*y + across*z;
            Vector3 foot = P(.012f,.083f,0);
            Vector3 knee = P(Range(-.095f,-.054f),.266f,.025f);
            Vector3 fork = P(.019f,.413f,-.013f);
            Vector3 elbow = P(Range(.07f,.117f),.542f,.037f);
            Vector3 neck = P(-.012f,.691f,0);
            Color shadow = Tone(bark,.55f);
            Stem(6, new Ring(Vector3.zero,.077f,shadow), new Ring(foot,.052f,bark),
                new Ring(knee,.043f,bark), new Ring(fork,.037f,shadow),
                new Ring(elbow,.032f,bark), new Ring(neck,.020f,twig));
            for (int i = 0; i < 5; i++)
            {
                Vector3 d = Radial(phase + i*Tau/5);
                Stem(4, new Ring(foot,.029f,bark),new Ring(d*.077f+Up*.024f,.021f,shadow),
                    new Ring(d*Range(.109f,.168f)+Up*.004f,.004f,shadow));
            }
            float season = Range(-.15f,.18f);
            Vector3 low = P(-.166f,.405f,-.005f);
            Stem(6, new Ring(knee,.032f,bark), new Ring(low,.024f,twig));
            Limb(low, P(-.369f,.508f,-.062f), .157f, .22f+season);
            Limb(low, P(-.266f,.604f,.222f), .177f, .51f+season);
            Limb(fork, P(.118f,.564f,-.319f), .164f, .30f+season);
            Limb(fork, P(.318f,.626f,-.070f), .19f, .65f+season);
            Limb(elbow, P(.218f,.733f,.242f), .165f, .35f+season);
            Limb(elbow, P(-.054f,.699f,.332f), .148f, .61f+season);
            Limb(neck, P(-.209f,.778f,-.127f), .19f, .48f+season);
            Limb(neck, P(.087f,.870f,-.028f), .227f, .81f+season);
        }

        private void Limb(Vector3 joint, Vector3 target, float size, float gold)
        {
            target += Up*Range(-.034f,.036f);
            Vector3 dir = Vector3.ProjectOnPlane(target-joint, Up).normalized;
            Vector3 side = Vector3.Cross(dir,Up);
            Vector3 first = Vector3.Lerp(joint,target,.38f) + Up*.038f + side*Range(-.043f,.041f);
            Vector3 second = Vector3.Lerp(joint,target,.80f) - Up*.033f;
            Stem(5, new Ring(joint,.021f,bark), new Ring(first,.015f,bark),
                new Ring(second,.010f,twig), new Ring(target,.005f,twig));
            Crown(target, size*.82f, gold);
            float phase = Range(0,Tau);
            for (int j = 0; j < 4; ++j)
            {
                float a = phase + Tau*j/4 + Range(-.28f,.28f);
                Vector3 offset = (Radial(a)*Range(.53f,.84f) + Up*Range(-.21f,.15f))*size;
                Vector3 bud = target + offset;
                Vector3 start = j == 0 ? first : second;
                Stem(3, new Ring(start,.008f,bark), new Ring(bud-Up*(size*.22f)-offset*.14f,.0055f,twig),
                    new Ring(bud,.0028f,twig));
                Crown(bud, size*Range(.39f,.62f), gold+Range(-.19f,.21f));
            }
        }

        // Interlocking, wind-flattened clumps. Cooler underplanes and sunlit
        // tips give the terraces a distinct outline even at the overview scale.
        private void Crown(Vector3 p, float radius, float gold)
        {
            int count = random.Next(6,9);
            float phase = Range(0,Tau);
            Vector3 lean = Radial(phase) * (.19f*radius);
            Vector3[] underside = new Vector3[count], rim = new Vector3[count], top = new Vector3[count];
            Vector3 basePoint = p - Up*(.294f*radius);
            Vector3 summit = p + Up*(.56f*radius) + lean;
            Color shade = Color.Lerp(new Color(.405f,.044f,.041f), new Color(.671f,.193f,.029f),gold);
            Color leaf = Color.Lerp(new Color(.822f,.099f,.053f), new Color(.961f,.475f,.053f),gold);
            Color tip = Color.Lerp(new Color(.991f,.235f,.114f), new Color(1,.663f,.118f),gold);
            for (int i = 0; i < count; i++)
            {
                float a = phase + Tau*i/count + Range(-.12f,.12f);
                Vector3 direction = Radial(a) * radius;
                underside[i] = p + direction*Range(.58f,.75f) - Up*(radius*Range(.122f,.188f));
                rim[i] = p + direction*Range(.86f,1.14f) + Up*(radius*Range(-.039f,.106f));
                top[i] = p + direction*Range(.49f,.76f) + Up*(radius*Range(.27f,.428f)) + lean*.57f;
            }
            Band(underside,rim,shade,leaf);
            Band(rim,top,leaf,tip);
            for (int i = 0; i < count; i++)
            {
                int j = (i+1) % count;
                Face(basePoint,underside[i],underside[j],Tone(shade,.71f),shade,shade);
                Face(summit,top[j],top[i],tip,tip,tip);
            }
        }

        internal Mesh Finish(string name, float height, float width)
        {
            var bounds = new Bounds(points[0],Vector3.zero);
            foreach (Vector3 p in points) bounds.Encapsulate(p);
            Vector3 span = bounds.size;
            Vector3 scale = new Vector3(width/span.x,1/span.y,width/span.z) * height;
            for (int i = 0; i < points.Count; ++i)
                points[i] = Vector3.Scale(points[i] - Up*bounds.min.y,scale);
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetColors(pigments);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
