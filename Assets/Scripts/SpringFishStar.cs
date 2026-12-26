using UnityEngine;
using UnityEngine.Rendering;

public sealed class SpringFishStar : MonoBehaviour
{
    private const float FlightSeconds = .60f;
    private const float GatherSeconds = .27f;
    private Camera view;
    private Mesh mesh;
    private Material gold;
    private Vector3 launch, hover, gatherStart, gatherTarget;
    private float launchedAt;
    private float gatheredAt = float.PositiveInfinity;

    internal Vector3 Target => transform.position;
    internal bool CanCollect => float.IsPositiveInfinity(gatheredAt) && Time.unscaledTime >= launchedAt + FlightSeconds;

    internal void Launch(Transform parent, Camera camera, Vector3 from, Vector3 to)
    {
        transform.SetParent(parent, false);
        view = camera;
        launch = from;
        hover = to;
        launchedAt = Time.unscaledTime;
        mesh = CutStar();
        gold = new Material(Shader.Find("Standard")) { name = "泉星 · 暖金", color = new Color(1f, .65f, .13f) };
        gold.SetFloat("_Glossiness", .35f);
        gold.EnableKeyword("_EMISSION");
        gold.SetColor("_EmissionColor", new Color(1f, .61f, .14f) * .86f);
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = gold;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Animate();
    }

    internal bool Hit(Camera camera, Vector2 screen)
    {
        if (!CanCollect || !camera.pixelRect.Contains(screen)) return false;
        Vector3 projected = camera.WorldToScreenPoint(Target);
        float radius = Mathf.Max(16f, camera.pixelHeight * .32f / (2f * camera.orthographicSize));
        if (projected.z <= camera.nearClipPlane || (screen - (Vector2)projected).sqrMagnitude > radius * radius)
            return false;
        Ray ray = camera.ScreenPointToRay(projected);
        float depth = Vector3.Dot(Target - ray.origin, ray.direction);
        return !Physics.Raycast(ray, Mathf.Max(0, depth - .08f), 1, QueryTriggerInteraction.Ignore);
    }

    internal void Gather(Vector3 target)
    {
        gatherStart = Target;
        gatherTarget = target;
        gatheredAt = Time.unscaledTime;
    }

    private void LateUpdate() => Animate();

    private void Animate()
    {
        float elapsed = Time.unscaledTime - launchedAt;
        if (!float.IsPositiveInfinity(gatheredAt))
        {
            float t = Mathf.Clamp01((Time.unscaledTime - gatheredAt) / GatherSeconds);
            transform.position = Vector3.Lerp(gatherStart, gatherTarget, t) + Vector3.up * (.20f * Mathf.Sin(Mathf.PI * t));
            transform.localScale = Vector3.one * (1f - t);
            if (t >= 1) Destroy(gameObject);
        }
        else if (elapsed < FlightSeconds)
        {
            float t = Mathf.Clamp01(elapsed / FlightSeconds);
            float progress = Mathf.SmoothStep(0, 1, t);
            transform.position = Vector3.Lerp(launch, hover, progress) + Vector3.up * (.67f * Mathf.Sin(Mathf.PI * t));
            transform.localScale = Vector3.one * Mathf.Lerp(.36f, 1, progress);
        }
        else
        {
            float bob = Mathf.Sin((elapsed - FlightSeconds) * 4f) * .055f;
            transform.position = hover + Vector3.up * bob;
            transform.localScale = Vector3.one;
        }
        if (view)
        {
            float yaw = 24f * Mathf.Sin(elapsed * 2.5f);
            float twist = elapsed < FlightSeconds ? 72f * (1 - elapsed / FlightSeconds) : 0;
            transform.rotation = view.transform.rotation * Quaternion.Euler(-8f, yaw, twist);
        }
    }

    private static Mesh CutStar()
    {
        var points = new Vector3[10];
        for (int i = 0; i < points.Length; i++)
        {
            float angle = i * Mathf.PI * .2f;
            float radius = i % 2 == 0 ? .255f : .117f;
            points[i] = new Vector3(radius * Mathf.Sin(angle), radius * Mathf.Cos(angle), 0);
        }

        var vertices = new Vector3[points.Length * 6];
        var triangles = new int[vertices.Length];
        for (int i = 0; i < points.Length; i++)
        {
            Vector3 a = points[i], b = points[(i + 1) % points.Length];
            int first = i * 6;
            vertices[first] = new Vector3(0, 0, -.084f);
            vertices[first + 1] = a;
            vertices[first + 2] = b;
            vertices[first + 3] = new Vector3(0, 0, .084f);
            vertices[first + 4] = b;
            vertices[first + 5] = a;
        }
        for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
        var shape = new Mesh { name = "泉星 · 五角切面", vertices = vertices, triangles = triangles };
        shape.RecalculateNormals();
        return shape;
    }

    private void OnDestroy()
    {
        if (mesh) Destroy(mesh);
        if (gold) Destroy(gold);
    }
}
