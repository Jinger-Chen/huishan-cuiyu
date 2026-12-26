using UnityEngine;

public sealed partial class GardenPuzzle
{
    private static readonly Vector3 WaterRockSpring = new(-5.282f, 1.663f, -1.887f);
    private Material waterRockSpringMaterial;

    private void BuildWaterRockSpring()
    {
        Vector3 crest = WaterRockSpring;
        Vector3 bend = crest + new Vector3(.022f, -.071f, -.026f);
        Vector3 outlet = crest + new Vector3(.026f, -.205f, -.055f);
        var surface = new Mesh { name = "背坡石縫 · 泉水" };
        surface.vertices = new[]
        {
            crest + Vector3.left * .048f, crest + Vector3.right * .044f,
            bend + Vector3.left * .061f, bend + Vector3.right * .055f,
            outlet + Vector3.left * .038f, outlet + Vector3.right * .027f
        };
        surface.triangles = new[] { 0, 2, 1, 1, 2, 3, 2, 4, 3, 3, 4, 5 };
        surface.RecalculateBounds();
        mechanismMeshes.Add(surface);

        waterRockSpringMaterial = new Material(Shader.Find("Huishan/RockSpring"));
        waterRockSpringMaterial.SetColor("_DeepTint", new Color(.12f, .36f, .43f));
        waterRockSpringMaterial.SetColor("_SilkTint", new Color(.35f, .70f, .74f));
        waterRockSpringMaterial.SetFloat("_Opacity", .72f);
        waterRockSpringMaterial.SetFloat("_FlowSpeed", 2.1f);
        waterRockSpringMaterial.SetFloat("_Lip", crest.y);
        waterRockSpringMaterial.SetFloat("_Foot", outlet.y);
        waterRockSpringMaterial.SetFloat("_CenterX", bend.x);
        waterRockSpringMaterial.SetFloat("_HalfWidth", .069f);

        var flow = new GameObject(surface.name);
        flow.transform.SetParent(transform, false);
        flow.AddComponent<MeshFilter>().sharedMesh = surface;
        var renderer = flow.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = waterRockSpringMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }
}
