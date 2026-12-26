Shader "Hidden/Huishan/Island Growth"
{
    Properties
    {
        _GrowthTime ("Growth time in seconds", Float) = 0
        _MatteStone ("Natural stone without emission", Float) = 0
        _Plant ("Plant family", Float) = 0
        _Relief ("Relief light", Range(0,1)) = .11
        _Crest ("Small cut-face glow", Range(0,1)) = 0
        _FishGlow ("Fish back and fin light", Range(0,2)) = 0
        _JadeGlow ("Jade mineral light", Range(0,1)) = 0
        _WaterfallBed ("Wet stone under the water", Range(0,1)) = 0
        _CaveShade ("Shaded rock at the Poetry Path cave", Range(0,1)) = 0
        _PoetryCliffs ("Sunlit stone of the Poetry Path", Range(0,1)) = 0
        _AmberRecess ("Warm stone inside the Poetry Path alcoves", Range(0,1)) = 0
        _Pavilion ("Pavilion color and relief", Range(0,1)) = 0
        _PavilionRoof ("Slate tile cobalt glaze", Range(0,1)) = 0
        _PavilionBlueOnly ("Glaze blue pigments only", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _TurfBlade ("Grass blade shading", Float) = 0
        _Canopy ("Tree canopy mask", Float) = 0
        _Chroma ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        Cull [_Cull]
        LOD 190
        CGPROGRAM
        #pragma surface surf Lambert addshadow fullforwardshadows nofog vertex:Grow
        #pragma target 3.0
        #include "IslandSurface.cginc"
        float _GrowthTime;
        half _MatteStone;
        // Bud in GardenPuzzle.WaterReveal.cs maps shelf, branch, stair, willow and paving to 0..4.
        // Each part has one root and one clock. Before the clock starts
        // triangles have zero area, including in the shadow caster pass.
        void Grow(inout appdata_full v)
        {
            float4 root = v.texcoord1;
            float4 motion = v.texcoord2;
            float age = _GrowthTime - root.w;
            if (age <= 0.0) { v.vertex.xyz = 0; return; }
            if (motion.y == 4.0)
            {
                // Lower each part onto its bed without sweeping through it.
                // Keep long sloping rails rigid, even across several treads.
                if (age >= motion.x) return;
                float t = saturate(age / motion.x);
                if (motion.w < .5)
                    v.vertex.y = lerp(root.y,v.vertex.y,smoothstep(0,.28,t));
                v.vertex.y += motion.z * (1 - smoothstep(.05,.95,t));
                return;
            }
            if (motion.y == 3.0)
            {
                // First stretch the trunk, then spread the crown and release the willow tips.
                GardenBreeze(v);
                float t = saturate(age/motion.x);
                float height = smoothstep(0,.87,t);
                float width = smoothstep(.13,1,t);
                float leaf = saturate((v.color.g-v.color.r)*12.0);
                float fold = leaf * (1-smoothstep(.46,1,t));
                v.vertex.y += max(0,2.36-v.vertex.y)*.67*fold;
                v.vertex.xyz *= float3(width,height,width);
                return;
            }
            if (age >= motion.x + motion.z) return;

            float3 offset = v.vertex.xyz - root.xyz;
            if (motion.y == 2.0)
            {
                // A moving edge follows the grade of the flight. Beyond the
                // edge the welded steps fold to a line across the path.
                float advance = motion.z <= 0.0 ? smoothstep(0.0, motion.x, age) : saturate(age / motion.z);
                float open = smoothstep(0.0, motion.x, age - motion.z);
                v.vertex.xz = root.xz + offset.xz * advance;
                v.vertex.y = root.y + motion.w * advance + (offset.y - motion.w) * open;
                return;
            }

            float u = saturate(age / motion.x);
            float height = u*u*(3.0-2.0*u);
            float width = height;
            if (motion.y == 0.0) width = smoothstep(0.0, .68, u);
            float3 scale = float3(width,height,width);
            v.vertex.xyz = root.xyz + offset * scale;
            v.normal = normalize(v.normal / max(.01, scale));
        }
        void surf(Input i, inout SurfaceOutput o)
        {
            IslandSurface(i,o);
            if (_MatteStone > .5h)
            {
                o.Albedo = i.color.rgb * _Chroma.rgb;
                o.Emission = 0;
            }
        }
        ENDCG
    }
    Fallback "Diffuse"
}
