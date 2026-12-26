Shader "Huishan/Architecture Glow"
{
    Properties
    {
        [Enum(Frame,0,Tile,1,Stone,2,Screen,3,BridgeRail,4)] _Part ("Architectural element", Float) = 0
        _InnerLight ("Porcelain light", Range(0,2)) = 1
        _EdgeLight ("Crest and rim light", Range(0,2)) = 1
        _Translucency ("Porcelain transparency", Range(0,0.25)) = 0.10
        _HaloStrength ("Architectural halo", Range(0,1)) = 0.65
        _LitEmissionScale ("Porcelain lit-face emission", Range(0,1)) = 0.70
        [HideInInspector] _IsFragment ("Floating shard", Float) = 0
        [HideInInspector] _FragmentChroma ("Shard saturation", Float) = 1
        [HideInInspector] _CaveReveal ("Cave stair reveal", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+450" }
        Cull Back
        // Capture the opaque scenery once per camera, before any porcelain.
        // The skin still writes depth, so ribs and roofs sort as solids.
        GrabPass { "_GardenBehindPorcelain" }
        CGPROGRAM
        #include "UnityCG.cginc"
        #pragma surface surf Lambert nofog fullforwardshadows addshadow vertex:PorcelainVert finalcolor:PorcelainComposite exclude_path:deferred exclude_path:prepass
        #pragma target 3.0
        half _Part, _InnerLight, _EdgeLight, _ArchitectureShadowSaturation, _GardenLook, _IsFragment, _FragmentChroma;
        half _Translucency, _HaloStrength, _LitEmissionScale, _CaveReveal;
        sampler2D _GardenBehindPorcelain;
        struct Input
        {
            fixed4 color : COLOR;
            float3 worldNormal;
            float4 porcelainGrab;
            float stepWave;
        };

        void PorcelainVert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float wave = 0;
            if (_CaveReveal < .999)
            {
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                float progress = saturate((worldPos.z - 4.88) / 2.28);
                float reveal = smoothstep(progress * 0.56, progress * 0.56 + 0.44, _CaveReveal);
                float lift = 1.0 - reveal;
                float bounce = sin(reveal * 3.14159265) * lift * 0.065;
                v.vertex.y += -lift * lift * 0.72 + bounce;
                wave = exp(-pow((reveal - 0.55) * 3.4, 2.0)) * step(0.01, _CaveReveal);
            }
            o.porcelainGrab = ComputeGrabScreenPos(UnityObjectToClipPos(v.vertex));
            o.stepWave = wave;
        }

        void PorcelainComposite(Input i, SurfaceOutput o, inout fixed4 color)
        {
            half transmission = _IsFragment > .5 ? 0 : _Translucency;
            #if defined(UNITY_PASS_FORWARDADD)
            color.rgb *= 1 - transmission;
            #else
            if (transmission > 0)
            {
                half3 behind = tex2Dproj(_GardenBehindPorcelain, UNITY_PROJ_COORD(i.porcelainGrab)).rgb;
                color.rgb = lerp(color.rgb, behind, transmission);
            }
            #endif
        }

        void surf(Input i, inout SurfaceOutput o)
        {
            // The four selectable garden palettes share the same white ceramic.
            // Tint the shadows and the spill separately, never the entire scene.
            // Night keeps a cool cast, but it stays a pale jade lit from within
            // rather than a saturated blue shell.
            bool cool = _GardenLook > 1.5 && _GardenLook < 3.5;
            bool night = cool && _GardenLook < 2.5;
            // The reference ruin is white marble: the faces that catch the key
            // read as near-white, and the faces turned away fall into a pale
            // cyan. That cool shadow is the whole reason the building reads as
            // a solid volume rather than a flat white cut-out, so every
            // palette keeps a cyan shadow and only shifts its hue a little.
            // These two are the endpoints of the ramp, in linear space. The
            // shadow is a true cyan-blue rather than a grey: the blue channel
            // runs well ahead of the red, so a shaded face stays clearly blue
            // against the warm white of the lit ones, in the same family as
            // the keeper's colour rather than as a dull version of it.
            half3 shade = cool ? (night ? half3(.10,.42,.72) : half3(.16,.52,.78))
                               : (_GardenLook > 3.5 ? half3(.20,.54,.74) : half3(.22,.56,.78));
            half shadeLuma = dot(shade, half3(.22,.66,.12));
            bool fragment = _IsFragment > .5;
            half chroma = fragment ? _FragmentChroma : max(1, _ArchitectureShadowSaturation);
            shade = lerp(shadeLuma.xxx, shade, chroma);
            // Pull the architecture toward the keepers' cyan. Give the night
            // palette slightly more blue without changing its white endpoint.
            if (!fragment && chroma > 1.0)
            {
                shade.r = max(.012, shade.r * .24);
                shade.g = lerp(shade.g, shade.b, night ? .74 : .82);
            }
            half3 lit = cool ? half3(.90,.95,1) : half3(.97,1,1);
            half3 spill = cool ? half3(.34,.77,1) : half3(1,.71,.34);
            half3 n = normalize(i.worldNormal);
            // The key comes from above and to the left, the way the light
            // falls on the reference ruin. A face turned away from it must
            // fall well down the scale, or every surface clips to the same
            // white and the building reads as a flat cut-out.
            half3 keyDir = _CaveReveal >= 0 ? normalize(half3(-.45,.72,-.53)) : normalize(half3(-.45,.72,-.53));
            half key = saturate(.50 + .50*dot(n,keyDir));
            if (_Translucency < .001 && _Part > 1.5 && _Part < 2.5)
            {
                // For the opaque cave staircase facing the camera (+Z risers, +Y treads),
                // separate top treads (bright white) from front risers (crisp cyan-blue)
                // just like the steps of 瞩新楼.
                key = saturate(.22 + .78 * saturate(n.y) - .38 * saturate(-n.z));
            }
            // Push the ramp hard so the terminator falls off quickly and the
            // shadow side keeps a readable, distinctly cooler value. A face
            // square to the key sits near the middle of the scale and is
            // pulled down into the shadow rather than staying half white.
            key = saturate((key - .12) * 2.10);
            half rim = 1 - saturate(abs(dot(n,normalize(UNITY_MATRIX_V[2].xyz))));
            half3 ink = i.color.rgb;
            half value = dot(ink,half3(.22,.66,.12));
            half stone = 1 - step(.5,abs(_Part-2));
            half screen = 1 - step(.5,abs(_Part-3));
            half railing = step(3.5,_Part);
            half tile = 1 - step(.5,abs(_Part-1));
            // The bridge gate and its roof share a mesh. The exported tile
            // and ridge pigments identify the two even as the span moves.
            tile = max(tile,railing * (1-step(.055,ink.r)) * step(.12,ink.b));
            half carving = smoothstep(.07,.33,value);
            half frame = saturate(1-stone-screen-tile-railing);
            // The tile pigment is almost black, so a painted ridge cannot be
            // read from the vertex colour. Take the ridge from the shape of
            // the roof instead: a steep pitch is a hip, a flat run is a eave,
            // and the crest line catches the light along its length.
            half pitch = 1 - saturate(abs(n.y));
            half up = saturate(n.y);
            // The eave is the shallow turn at the foot of the roof and the
            // crest is the steep turn at the ridge. The broad slopes between
            // them stay plain, so they can fall into shadow like any other
            // face turned away from the key.
            half eave = tile * (1-smoothstep(.16,.30,pitch)) * smoothstep(.05,.15,pitch);
            half crest = tile * smoothstep(.74,.96,pitch);
            // A roof gathers light on its broad upper slopes and lets the
            // shadowed underside fall away to a cool rim.
            half roofLift = tile * (.10 + .13*up);
            half trim = eave * .42 + crest * .62;
            trim = max(trim, railing * smoothstep(.36,.49,value));
            // Narrow carved accents, not the full width of a column.
            trim = max(trim,frame * smoothstep(.43,.53,ink.r));
            trim = max(trim,screen * smoothstep(.30,.40,ink.r) * .42);
            // The lattice screens stay open. Light passes through the panels
            // so the pavilion reads as a frame around open air, the way the
            // reference ruins stand rather than sit as one solid block.
            half screenAir = screen * (1 - smoothstep(.30,.40,ink.r));
            // Structure carries the light. Roofs sit a step below the frame so
            // the columns and beams still read as the bones of the building.
            half weight = frame * .085;
            // The energy curve carries the whole light/dark separation. It
            // runs from a bright lit face down to a shadow face that still
            // glows, the way the reference's marble keeps its cool tint in
            // the dark instead of going grey. It is kept inside 0..1 so the
            // emission can never push a face past the point where it clips.
            half energy = saturate(.30 + .74*key + .085*carving + weight + roofLift
                        - .055*screen + screenAir * .075);
            // Stone stays part of the porcelain instead of sinking to a dull
            // grey, but it keeps a little less light than the timber frame.
            energy = saturate(energy + stone * .055);
            energy = saturate(energy + (night ? .10 : 0));
            energy = saturate(energy - (1.0 - step(1.5,_GardenLook)) * .038);
            // A stone base still catches the light along its carved edges.
            half edge = (.40*rim*rim*rim*rim + .71*trim + .072*frame + .095*railing) * (1-.42*stone);
            // Only narrow, lit details exceed the camera bloom threshold.
            // Broad planes retain their differences in light and the roof shadow.
            half3 porcelain = lerp(shade,lit,saturate(.06 + .96*key*key));
            // The colour the building actually shows. The ramp above already
            // carries the light and shadow of the marble, so this is the
            // value the surface ends on: near-white where the key lands and
            // a pale cyan where it does not.
            half3 body = porcelain;
            // The roof reads as a pale shell rather than a dark solid wedge.
            // The albedo is almost black: the building is lit by its own
            // emission, so the shaded side keeps the cool tint instead of
            // being flooded by the scene's ambient and clipping to white.
            o.Albedo = body * (.03 + .03*carving + .02*tile);
            // The emission is the building's own light. It carries the value
            // of each face, so the lit face lands near the reference's
            // near-white and the shaded face keeps its cool tint at a lower
            // brightness. The shadow still keeps most of its value: the
            // reference marble is a pale cyan in the dark, not a grey.
            half lift = saturate(.74 + .26*key) * (.90 + .12*energy);
            // The rim and crest light follows the colour of the surface it
            // sits on. A warm cream here used to flood every face turned away
            // from the camera and wash the cyan shadow back out to grey.
            // The crest keeps a cool bias in every palette, so it never
            // drags the shadow toward the warm end.
            half3 crestTint = lerp(body, lerp(lit,spill,.22), .38);
            o.Emission = body * lift * _InnerLight
                         + crestTint * (edge * _EdgeLight * (night ? 1.32 : 1.0));
            if (!fragment)
            {
                // Only grazing angles and bright trim feed the camera's bloom.
                // The broad cyan planes remain readable beneath the halo.
                half contour = smoothstep(.69, .97, rim) * (.24 + .76 * key);
                half accents = max(contour, (eave * .53 + crest * .31) * smoothstep(.40, .93, key));
                accents = max(accents, railing * smoothstep(.35, .55, value) * key * .40);
                o.Emission += lerp(half3(.65,.91,1), lit, key) * accents * _HaloStrength;

                // Reduce the lit porcelain, not the cyan shadow or the camera halo.
                // Roll off only stacked HDR highlights so adjacent rail faces stay distinct.
                half face = smoothstep(.32, .96, key);
                o.Emission *= lerp(1.0h, _LitEmissionScale, face);
                half peak = max(o.Emission.r, max(o.Emission.g, o.Emission.b));
                half excess = max(0.0h, peak - .90h);
                half mapped = .90h + excess / (1.0h + excess * 9.0h);
                o.Emission *= lerp(1.0h, min(1.0h, mapped / max(.01h, peak)), face);
                if (i.stepWave > .001)
                    o.Emission += half3(.58, .88, 1.0) * (i.stepWave * .26);
            }
            // Preserve the inscription on the poetry stele.
            if ((value < .058 && screen > .5) || (railing > .5 && ink.r > .14 && ink.g < .10))
            {
                o.Albedo *= .23;
                o.Emission *= .24;
            }
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
