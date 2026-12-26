using System.Collections.Generic;
using UnityEngine;

// One opaque mesh, rooted at the origin. Local +X points out over the water.
// The green channel separates foliage from bark in Huishan/Island's canopy ramp.
internal static class WeepingWillow
{
    internal static Mesh Create(float height, int seed)
    {
        return new Tree(seed).Grow(height);
    }

    private sealed class Tree
    {
        private readonly System.Random random;
        private readonly List<Vector3> vertices = new(3600);
        private readonly List<Vector3> normals = new(3600);
        private readonly List<Color> colours = new(3600);
        private readonly List<int> triangles = new(3600);
        private readonly float wind;
        private static readonly Vector3 Up = Vector3.up;

        internal Tree(int seed)
        {
            random = new System.Random(seed);
            wind = Rand(.024f, .070f);
        }

        private float Rand(float lo, float hi) => Mathf.Lerp(lo, hi, (float)random.NextDouble());
        private static Vector3 Radial(float angle) => new(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        private static Color Willow(float green) => new(green * .51f, green, green * .145f, 1);
        private static Color Wood(float light) => new(light, light * .539f, light * .245f, 1);

        // Flat normals keep the trunk facets, creased blades and shaded undersides distinct.
        private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 inside, Color tint)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-16f) return;
            if (Vector3.Dot(n, a - inside) < 0)
            {
                (b, c) = (c, b);
                n = -n;
            }
            n /= Mathf.Sqrt(n.sqrMagnitude);
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            normals.Add(n); normals.Add(n); normals.Add(n);
            colours.Add(tint); colours.Add(tint); colours.Add(tint);
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
        }

        private void Stem(Vector3[] path, float[] radii, int sides)
        {
            var a = new Vector3[sides];
            var b = new Vector3[sides];
            var shade = new float[sides];
            float offset = Rand(0, 3);
            for (int j = 0; j < sides; ++j) shade[j] = Rand(.82f, 1.10f);
            Vector3 right = Vector3.forward;
            for (int i = 0; i < path.Length; ++i)
            {
                Vector3 p = path[i];
                Vector3 axis = i == 0 && p == Vector3.zero ? Up :
                    (path[Mathf.Min(path.Length - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized;
                right = Vector3.ProjectOnPlane(right, axis);
                if (right.sqrMagnitude < .001f) right = Vector3.Cross(axis, Vector3.right);
                right.Normalize();
                Vector3 side = Vector3.Cross(axis, right);
                for (int j = 0; j < sides; ++j)
                {
                    float angle = offset + j * (2 * Mathf.PI / sides);
                    b[j] = p + (right * Mathf.Cos(angle) + side * Mathf.Sin(angle)) * radii[i];
                }
                for (int j = 0; j < sides; ++j)
                {
                    int k = (j + 1) % sides;
                    Color tint = Wood((.173f + .104f * p.y) * shade[j]);
                    if (i == 0 || i == path.Length - 1)
                        Face(p, b[j], b[k], i == 0 ? path[1] : path[i - 1], tint);
                    if (i == 0) continue;
                    Vector3 inside = (path[i - 1] + p) * .5f;
                    Face(a[j], a[k], b[k], inside, tint);
                    Face(a[j], b[k], b[j], inside, tint);
                }
                (a, b) = (b, a);
            }
        }

        // One folded pendant stands for a whole spray of willow leaves.
        // Two triangular sections carry a broad lit shoulder into a tapered tip.
        private void Drape(Vector3 root, float angle, float reach, float fall, float green)
        {
            Vector3 forward = Radial(angle);
            Vector3 across = Radial(angle + Mathf.PI * .5f);
            Vector3 breeze = Vector3.right * wind + across * Rand(-.029f, .029f);
            float width = Rand(.035f, .052f);
            Vector3 elbow = root + forward * (reach * .79f) - Up * .026f;
            Vector3 fold = root + forward * reach + breeze * .27f - Up * (fall * .49f);
            Vector3 tip = root + forward * (reach * .95f) + breeze - Up * fall;

            Vector3 a = elbow - across * width;
            Vector3 b = elbow + across * width;
            Vector3 c = elbow + (forward * .77f + Up * .47f) * width;
            Vector3 d = fold - across * (width * .53f);
            Vector3 e = fold + across * (width * .69f);
            Vector3 f = fold + forward * (width * .52f);
            Vector3 upper = (root + a + b + c) * .25f;
            Vector3 lower = (tip + d + e + f) * .25f;
            Vector3 middle = (a + b + c + d + e + f) / 6f;
            Face(root, a, c, upper, Willow(green * .97f));
            Face(root, c, b, upper, Willow(green * 1.10f));
            Face(root, b, a, upper, Willow(green * .57f));
            Face(a, c, d, middle, Willow(green * .82f));
            Face(c, d, f, middle, Willow(green * .74f));
            Face(b, c, e, middle, Willow(green * .93f));
            Face(c, e, f, middle, Willow(green * .88f));
            Face(a, b, d, middle, Willow(green * .55f));
            Face(b, d, e, middle, Willow(green * .51f));
            Face(tip, d, f, lower, Willow(green * .64f));
            Face(tip, f, e, lower, Willow(green * .77f));
            Face(tip, d, e, lower, Willow(green * .48f));
        }

        // A few low, offset masses bind the sprays together without forming
        // a continuous dome. Each has an irregular belt and a sunlit crest.
        private void Tuft(Vector3 centre, float radius, float value)
        {
            const int count = 5;
            Vector3 peak = centre + Up * (radius * .64f) + Vector3.right * radius * .13f;
            Vector3 basePoint = centre - Up * (radius * .42f);
            var belt = new Vector3[count];
            var top = new Vector3[count];
            float start = Rand(0, 2);
            for (int i = 0; i < count; ++i)
            {
                float angle = start + i * (2 * Mathf.PI / count);
                belt[i] = centre + radius * (Radial(angle) * Rand(.82f, 1.08f) + Up * Rand(-.22f, .08f));
                top[i] = centre + radius * (Radial(angle + .33f) * Rand(.50f, .85f) + Up * Rand(.28f, .51f));
            }
            for (int i = 0; i < count; ++i)
            {
                int j = (i + 1) % count;
                Face(basePoint, belt[i], belt[j], centre, Willow(value * .43f));
                Face(belt[i], belt[j], top[i], centre, Willow(value * Rand(.57f, .85f)));
                Face(top[i], belt[j], top[j], centre, Willow(value * Rand(.74f, 1.03f)));
                Face(peak, top[i], top[j], centre, Willow(value * Rand(.92f, 1.22f)));
            }
        }

        private void Spray(Vector3 fork, Vector3 end, float heading, float fall, int count)
        {
            end += new Vector3(Rand(-.024f, .024f), Rand(-.019f, .019f), Rand(-.024f, .024f));
            Vector3 across = Radial(heading + Mathf.PI * .5f);
            Vector3 outward = Radial(heading);
            Vector3 bend = Vector3.Lerp(fork, end, .52f) + Up * Rand(-.045f, .014f)
                         + across * Rand(-.034f, .034f);
            Stem(new[] {fork, bend, end}, new[] {.016f, .011f, .006f}, 4);
            float radius = Rand(.125f, .148f);
            float green = Rand(.355f, .441f);
            Tuft(end, radius, green);
            if (count == 4)
                Tuft(end - across * (radius * .63f) - outward * .018f + Up * .013f,
                    radius * .67f, green * 1.06f);

            // Long and short sweeps alternate. Wide openings between groups
            // preserve the silhouette of the trunk and the view through the canopy.
            float phase = Rand(-.14f, .14f);
            for (int i = 0; i < count; ++i)
            {
                float u = 2f * i / (count - 1) - 1f;
                float direction = heading + .98f * u + phase + Rand(-.10f, .10f);
                Vector3 root = end + across * (u * radius * .33f) + Up * Rand(.019f, .044f);
                float drop = fall * (i % 2 == 0 ? Rand(.88f, 1.07f) : Rand(.55f, .81f));
                Drape(root, direction, radius * Rand(1.05f, 1.28f), drop, green * Rand(.91f, 1.04f));
            }
        }

        internal Mesh Grow(float height)
        {
            float lean = Rand(.84f, 1.17f), twist = Rand(-.055f, .055f);
            Vector3 bend = new(.110f * lean, .282f, twist);
            Vector3 low = new(.076f * lean, .419f, twist + .013f);
            Vector3 shoulder = new(.117f * lean, .522f, -.012f);
            Vector3 high = new(.123f * lean, .676f, .047f);
            Vector3 crown = new(.173f * lean, .793f, .005f);
            Stem(new[] {Vector3.zero, new Vector3(-.009f, .081f, .006f),
                new Vector3(.051f * lean, .184f, twist), bend, low, shoulder, high, crown},
                new[] {.057f, .042f, .035f, .031f, .028f, .023f, .017f, .011f}, 5);

            Vector3 left = new(-.035f, .578f, .044f + twist);
            Vector3 right = new(.292f * lean, .591f, -.033f + twist);
            Vector3 rear = new(.143f, .652f, .201f);
            Stem(new[] {low, new Vector3(.017f, .49f, twist), left}, new[] {.024f, .019f, .014f}, 4);
            Stem(new[] {shoulder, new Vector3(.207f * lean, .527f, -.041f), right}, new[] {.027f, .022f, .017f}, 4);
            Stem(new[] {shoulder, new Vector3(.142f, .556f, .102f), rear}, new[] {.019f, .014f, .011f}, 4);

            // Unequal tiers leave windows through the fork. The longest
            // sprays are carried by the limbs that lean out above the pond.
            Spray(left,     new(-.142f, .667f,  .082f),  2.92f, .318f, 4);
            Spray(left,     new(-.054f, .704f, -.182f), -2.32f, .244f, 3);
            Spray(rear,     new( .006f, .764f,  .223f),  2.15f, .359f, 3);
            Spray(rear,     new( .272f, .736f,  .257f),  1.19f, .291f, 3);
            Spray(right,    new( .465f, .644f, -.056f),  -.06f, .401f, 4);
            Spray(right,    new( .380f, .707f,  .139f),   .57f, .298f, 3);
            Spray(shoulder, new( .214f, .688f, -.243f), -1.27f, .340f, 4);
            Spray(high,     new( .023f, .824f,  .018f), -2.81f, .201f, 2);
            Spray(high,     new( .308f, .831f, -.100f),  -.56f, .244f, 3);
            Spray(crown,    new( .169f, .904f,  .068f),  1.57f, .184f, 2);

            float top = 0;
            foreach (var v in vertices) top = Mathf.Max(v.y, top);
            float scale = height / top;
            for (int i = 0; i < vertices.Count; ++i) vertices[i] *= scale;
            var mesh = new Mesh { name = "垂柳 · Weeping willow" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
