using System;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class GardenRiceGrain : MonoBehaviour
{
    private const float GatherSeconds = .34f;
    private static Mesh grainMesh;
    private static Mesh haloMesh;
    private Camera view;
    private Material goldMaterial, haloMaterial;
    private Transform body, halo;
    private Vector3 restPosition, gatherStart;
    private Transform gatherTarget;
    private float phase;
    private float gatheredAt = float.PositiveInfinity;
    private Func<bool> visibleRule;

    internal int Index { get; private set; }
    internal Vector3 Position => body ? body.position : transform.position;
    internal bool Collected => !float.IsPositiveInfinity(gatheredAt);
    internal bool CanCollect => !Collected && body && body.gameObject.activeInHierarchy && (visibleRule == null || visibleRule());

    internal static GardenRiceGrain Spawn(Transform parent, Camera camera, int index, string label,
        Vector3 worldPosition, Func<bool> visibleRule)
    {
        var holder = new GameObject(label) { layer = 2 };
        holder.transform.SetParent(parent, false);
        holder.transform.position = worldPosition;
        var grain = holder.AddComponent<GardenRiceGrain>();
        grain.Bind(camera, index, worldPosition, visibleRule);
        return grain;
    }

    private void Bind(Camera camera, int index, Vector3 worldPosition, Func<bool> visible)
    {
        view = camera;
        Index = index;
        restPosition = worldPosition;
        visibleRule = visible;
        phase = index * 1.93f;

        if (!grainMesh) grainMesh = BuildRiceGrainMesh();
        if (!haloMesh) haloMesh = BuildQuadMesh();

        Shader grainShader = Resources.Load<Shader>("RiceGrainSurface");
        if (!grainShader) grainShader = Shader.Find("Standard");
        goldMaterial = new Material(grainShader)
        {
            name = "米粒 · 暖金切面",
            color = new Color(1f, .71f, .16f, 1f)
        };
        if (goldMaterial.HasProperty("_Glow"))
            goldMaterial.SetFloat("_Glow", 1.04f);
        else
        {
            goldMaterial.SetFloat("_Glossiness", .46f);
            goldMaterial.SetFloat("_Metallic", .08f);
            goldMaterial.EnableKeyword("_EMISSION");
            goldMaterial.SetColor("_EmissionColor", new Color(1.08f, .72f, .18f));
        }

        var bodyNode = new GameObject("米粒 · 晶體") { layer = 2 };
        body = bodyNode.transform;
        body.SetParent(transform, false);
        bodyNode.AddComponent<MeshFilter>().sharedMesh = grainMesh;
        var renderer = bodyNode.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = goldMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

        Shader dotShader = Shader.Find("Huishan/Wayfinding Dot");
        if (dotShader)
        {
            haloMaterial = new Material(dotShader) { name = "米粒 · 柔光暈" };
            haloMaterial.SetColor("_Tint", new Color(1f, .76f, .22f, 1f));
            haloMaterial.SetFloat("_Base", .30f);
            haloMaterial.SetFloat("_Pulse", .12f);
            var haloNode = new GameObject("米粒 · 光暈") { layer = 2 };
            halo = haloNode.transform;
            halo.SetParent(body, false);
            halo.localPosition = new Vector3(0, 0, .035f);
            halo.localScale = new Vector3(.42f, .52f, 1f);
            haloNode.AddComponent<MeshFilter>().sharedMesh = haloMesh;
            var haloRenderer = haloNode.AddComponent<MeshRenderer>();
            haloRenderer.sharedMaterial = haloMaterial;
            haloRenderer.shadowCastingMode = ShadowCastingMode.Off;
            haloRenderer.receiveShadows = false;
        }

        Animate();
    }

    internal bool Hit(Camera camera, Vector2 screen)
    {
        if (!CanCollect || !camera || !camera.pixelRect.Contains(screen)) return false;
        Vector3 projected = camera.WorldToScreenPoint(Position);
        float radius = Mathf.Max(18f, camera.pixelHeight * .33f / (2f * Mathf.Max(.5f, camera.orthographicSize)));
        if (projected.z <= camera.nearClipPlane || (screen - (Vector2)projected).sqrMagnitude > radius * radius)
            return false;
        Ray ray = camera.ScreenPointToRay(projected);
        float depth = Vector3.Dot(Position - ray.origin, ray.direction);
        return !Physics.Raycast(ray, Mathf.Max(0f, depth - .14f), 1, QueryTriggerInteraction.Ignore);
    }

    internal void Gather(Transform target)
    {
        if (Collected) return;
        gatherStart = Position;
        gatherTarget = target;
        gatheredAt = Time.unscaledTime;
    }

    private void LateUpdate() => Animate();

    private void Animate()
    {
        bool show = visibleRule == null || visibleRule();
        if (!Collected && body.gameObject.activeSelf != show)
            body.gameObject.SetActive(show);
        if (!body.gameObject.activeInHierarchy) return;

        float clock = Time.unscaledTime;
        if (Collected)
        {
            float t = Mathf.Clamp01((clock - gatheredAt) / GatherSeconds);
            float ease = Mathf.SmoothStep(0f, 1f, t);
            Vector3 destination = gatherTarget ? gatherTarget.position + Vector3.up * .54f : gatherStart + Vector3.up * .45f;
            transform.position = Vector3.Lerp(gatherStart, destination, ease) + Vector3.up * (.24f * Mathf.Sin(Mathf.PI * t));
            body.localScale = Vector3.one * (1f - ease);
            if (view)
            {
                body.rotation = view.transform.rotation * Quaternion.Euler(-8f, clock * 320f, -31f);
            }
            if (t >= 1f) Destroy(gameObject);
            return;
        }

        float bob = Mathf.Sin(clock * 2.6f + phase) * .048f;
        float sway = Mathf.Cos(clock * 1.7f + phase) * .016f;
        transform.position = restPosition + new Vector3(sway, bob, 0f);
        float breathe = 1f + .045f * Mathf.Sin(clock * 3.2f + phase);
        body.localScale = Vector3.one * breathe;

        if (view)
        {
            float yaw = 22f * Mathf.Sin(clock * 1.85f + phase);
            float pitch = -7f + 5f * Mathf.Cos(clock * 1.4f + phase);
            body.rotation = view.transform.rotation * Quaternion.Euler(pitch, yaw, -31f);
            if (halo) halo.rotation = view.transform.rotation;
        }

        if (goldMaterial)
        {
            float pulse = 1.02f + .08f * Mathf.Sin(clock * 3.1f + phase);
            if (goldMaterial.HasProperty("_Glow"))
                goldMaterial.SetFloat("_Glow", pulse);
            else
                goldMaterial.SetColor("_EmissionColor", new Color(1f, .68f, .17f) * pulse);
        }
    }

    // Build a low-poly faceted rice-grain mesh matching the reference illustration:
    // tapered tips, plump faceted belly rings, slight organic rice-grain asymmetry,
    // and flat-shaded triangles with crisp vertex colors (ivory-gold crown to amber base).
    private static Mesh BuildRiceGrainMesh()
    {
        const int segments = 8;
        float[] ringY = { -.225f, -.155f, -.055f, .055f, .155f, .225f };
        float[] ringRx = { 0f, .056f, .086f, .084f, .052f, 0f };
        float[] ringRz = { 0f, .044f, .068f, .066f, .041f, 0f };
        float[] ringSkewX = { -.008f, -.005f, .003f, .006f, .004f, .009f };
        float[] ringTwist = { 0f, 8f, 22f, 38f, 52f, 0f };

        Vector3 RingPoint(int r, int s)
        {
            if (r == 0) return new Vector3(ringSkewX[0], ringY[0], 0f);
            if (r == ringY.Length - 1) return new Vector3(ringSkewX[^1], ringY[^1], 0f);
            float angle = (s % segments) * (Mathf.PI * 2f / segments) + ringTwist[r] * Mathf.Deg2Rad;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);
            // Slight rice-grain crease on one flank and fuller curve on the dorsal edge.
            float dorsal = cos > 0f ? 1.06f : .92f;
            float x = ringSkewX[r] + cos * ringRx[r] * dorsal;
            float z = sin * ringRz[r] * (1f - .06f * Mathf.Abs(cos));
            return new Vector3(x, ringY[r], z);
        }

        Color FacetTint(Vector3 normal, float y, int faceSeed)
        {
            float height = Mathf.InverseLerp(-.225f, .225f, y);
            float highlight = Mathf.Clamp01(normal.x * -.45f + normal.y * .45f + normal.z * -.60f);
            // Encode a deterministic per-facet step in the red channel so adjacent triangles
            // always show crisp geometric facet boundaries like the reference image.
            float stepVariation = ((faceSeed * 37) % 7) / 6f;
            float facetValue = Mathf.Clamp01(highlight * .62f + height * .22f + stepVariation * .24f);
            return new Color(facetValue, height, highlight, 1f);
        }

        var positions = new System.Collections.Generic.List<Vector3>(192);
        var normals = new System.Collections.Generic.List<Vector3>(192);
        var colors = new System.Collections.Generic.List<Color>(192);
        var indices = new System.Collections.Generic.List<int>(192);
        int faceCounter = 0;

        void AddFace(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            Vector3 center = (a + b + c) / 3f;
            if (Vector3.Dot(normal, center) < 0f)
            {
                (b, c) = (c, b);
                normal = -normal;
            }
            Color tint = FacetTint(normal, center.y, faceCounter++);
            int start = positions.Count;
            positions.Add(a); positions.Add(b); positions.Add(c);
            normals.Add(normal); normals.Add(normal); normals.Add(normal);
            colors.Add(tint); colors.Add(tint); colors.Add(tint);
            indices.Add(start); indices.Add(start + 1); indices.Add(start + 2);
        }

        // Bottom tip cap
        for (int s = 0; s < segments; s++)
            AddFace(RingPoint(0, 0), RingPoint(1, s + 1), RingPoint(1, s));

        // Middle faceted bands
        for (int r = 1; r < ringY.Length - 2; r++)
        {
            for (int s = 0; s < segments; s++)
            {
                Vector3 a0 = RingPoint(r, s);
                Vector3 a1 = RingPoint(r, s + 1);
                Vector3 b0 = RingPoint(r + 1, s);
                Vector3 b1 = RingPoint(r + 1, s + 1);
                if ((r + s) % 2 == 0)
                {
                    AddFace(a0, a1, b1);
                    AddFace(a0, b1, b0);
                }
                else
                {
                    AddFace(a0, a1, b0);
                    AddFace(a1, b1, b0);
                }
            }
        }

        // Top tip cap
        int lastRing = ringY.Length - 2;
        int topTip = ringY.Length - 1;
        for (int s = 0; s < segments; s++)
            AddFace(RingPoint(lastRing, s), RingPoint(lastRing, s + 1), RingPoint(topTip, 0));

        var mesh = new Mesh
        {
            name = "幻境米粒 · 晶體切面",
            vertices = positions.ToArray(),
            normals = normals.ToArray(),
            colors = colors.ToArray(),
            triangles = indices.ToArray()
        };
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh BuildQuadMesh()
    {
        return new Mesh
        {
            name = "米粒光暈平面",
            vertices = new Vector3[] { new(-.5f, -.5f, 0), new(-.5f, .5f, 0), new(.5f, .5f, 0), new(.5f, -.5f, 0) },
            uv = new Vector2[] { new(0, 0), new(0, 1), new(1, 1), new(1, 0) },
            triangles = new[] { 0, 1, 2, 0, 2, 3 }
        };
    }

    private void OnDestroy()
    {
        if (goldMaterial) Destroy(goldMaterial);
        if (haloMaterial) Destroy(haloMaterial);
    }
}
