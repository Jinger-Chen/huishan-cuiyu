Shader "Huishan/Water"
{
    Properties
    {
        _Surface ("Water level", Float) = 0
        _Basin ("Basin center XZ / radius XZ", Vector) = (0,0,1,1)
        _Impact ("Fall hitting the pool (XYZ / ripple strength)", Vector) = (0,0,0,0)
        _ShoreGlow ("Golden light at rock and pier contacts", Range(0,1.35)) = .92
        _ShoreRim ("Distance to the water rim", 2D) = "white" {}
        _ShoreRimMap ("Rim map center and extents", Vector) = (0,0,1,1)
        _ShoreRimRange ("Rim map distance range", Float) = .30
    }
    SubShader
    {
        Tags { "Queue"="Transparent-15" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off Cull Back
        Blend One Zero
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _GardenOpaque, _GardenReflection, _ShoreRim;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4x4 _GardenReflectionViewProjection;
            float4 _Impact, _Basin, _ShoreRimMap;
            float _Surface, _ShoreGlow, _ShoreRimRange;

            struct Varyings
            {
                float4 screen : SV_POSITION;
                float4 projected : TEXCOORD0;
                float3 world : TEXCOORD1;
                float eye : TEXCOORD2;
            };
            half _GardenLook;

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.screen = UnityObjectToClipPos(v.vertex);
                o.projected = ComputeScreenPos(o.screen);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.eye = -UnityObjectToViewPos(v.vertex).z;
                return o;
            }

            float UnderwaterDepth(float2 uv, float eye)
            {
                float rawDepth = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv);
                float orthoDepth = rawDepth;
                #if defined(UNITY_REVERSED_Z)
                orthoDepth = 1-orthoDepth;
                #endif
                float sceneEye = lerp(LinearEyeDepth(rawDepth),
                    lerp(_ProjectionParams.y, _ProjectionParams.z, orthoDepth),unity_OrthoParams.w);
                return sceneEye - eye;
            }

            float EngravedLine(float phase, float thickness)
            {
                float dist = abs(frac(phase+.5)-.5);
                float aa = clamp(fwidth(phase)*.49,.025,.165);
                return 1-smoothstep(thickness-aa,thickness+aa,dist);
            }

            float WaveBundle(float2 p, float2 center, float2 along, float time, float phase)
            {
                float2 offset = p-center;
                float x = dot(offset,along);
                float side = dot(offset,float2(-along.y,along.x));
                side += .19*sin(x*2.46+phase) + .083*sin(x*4.23-phase);
                float tail = 1-smoothstep(.68,1.16,abs(x+.12*sin(side*6.6)));
                float cheeks = 1-smoothstep(.17,.275,abs(side)+.056*sin(x*4.36+phase));
                float inking = EngravedLine(side*15.8 + .15*sin(x*1.6 + phase) - time*.35,.092);
                return inking * tail * cheeks * (.70+.21*sin(x*6.4+side*8.0-time*.64));
            }

            float ShoreHash(float2 cell)
            {
                float3 bits = frac(cell.xyx*float3(.1031,.0973,.1099));
                bits += dot(bits,bits.yzx+33.33);
                return frac((bits.x+bits.y)*bits.z);
            }

            float ShoreNoise(float2 p)
            {
                float2 cell = floor(p);
                float2 blend = frac(p);
                blend *= blend*(3-2*blend);
                float first = lerp(ShoreHash(cell),ShoreHash(cell+float2(1,0)),blend.x);
                float second = lerp(ShoreHash(cell+float2(0,1)),ShoreHash(cell+float2(1,1)),blend.x);
                return lerp(first,second,blend.y);
            }

            float ShoreCrest(float phase, float width)
            {
                float aa = clamp(fwidth(phase)*.48,.002,.023);
                return 1-smoothstep(max(0,width-aa),width+aa,abs(phase));
            }

            half3 ShoreLight(float2 p, float time, float eyeGap, float verticalFactor, half3 color)
            {
                // Vertical separation keeps depth contacts consistent when the camera rotates.
                float depth = max(0,eyeGap*verticalFactor);
                float pixelSpan = max(max(length(ddx(p)),length(ddy(p))),.001);
                float slope = length(float2(ddx(depth),ddy(depth)))/pixelSpan;
                float stand = smoothstep(.055,.68,slope);
                float contact = smoothstep(-.014,.002,eyeGap)*smoothstep(.022,.26,slope);
                float contactWidth = lerp(.012,.030,stand);
                float contactAA = clamp(fwidth(depth)*.52,.002,.025);
                float pier = (1-smoothstep(max(0,contactWidth-contactAA),contactWidth+contactAA,depth))*contact;
                float pierGlow = (1-smoothstep(.024,.115+.042*stand,depth))*contact;

                // The baked distance holds the bank line in place on the actual water mesh.
                float2 rimScale = 1/(_ShoreRimMap.zw*2);
                float2 rimUV = (p-_ShoreRimMap.xy)*rimScale+.5;
                float distanceToRim = tex2D(_ShoreRim,rimUV).r*_ShoreRimRange;
                float bankNoise = ShoreNoise(p*3.2+float2(-.035,.026)*time);
                float bank = ShoreCrest(distanceToRim-(.021+.013*bankNoise),lerp(.004,.013,bankNoise));
                float rimGlow = 1-smoothstep(.027,.125,distanceToRim);
                float separateContact = smoothstep(.080,.164,distanceToRim);
                pier *= separateContact;
                pierGlow *= separateContact;
                float shallows = max(1-smoothstep(.044,.276,distanceToRim),
                    (1-smoothstep(.036,.23,depth))*contact*.82);

                // Project the patch pattern back toward the shore so each crest opens from a
                // local stretch of the waterline. The two lobes share a root in the calmer pockets.
                float2 rimGradient = float2(
                    tex2D(_ShoreRim,rimUV+float2(.036,0)*rimScale).r,
                    tex2D(_ShoreRim,rimUV+float2(0,.036)*rimScale).r)*_ShoreRimRange-distanceToRim;
                float2 towardInland = rimGradient*rsqrt(max(dot(rimGradient,rimGradient),.0001));
                float2 edgePosition = p-towardInland*distanceToRim*.81;
                float2 drift = edgePosition + float2(-.026,.017)*time;
                float swellNoise = ShoreNoise(drift*3.15+12.7);
                float breakNoise = ShoreNoise(drift*6.2-4.1);
                float pocket = .80*swellNoise+.20*breakNoise;
                float opening = smoothstep(.51,.82,pocket);
                float pulse = .5+.5*sin(time*1.20+swellNoise*4.6);
                float reaching = lerp(.31,.43,pulse);
                float lip = .039+reaching*opening;
                float patternMask = smoothstep(.50,.59,pocket)*(1-smoothstep(.31,.49,distanceToRim));
                patternMask *= 1-smoothstep(_ShoreRimRange*.89,_ShoreRimRange*.99,distanceToRim);
                float outerBranch = ShoreCrest(distanceToRim-lip,lerp(.005,.010,breakNoise));
                float forkMask = smoothstep(.47,.71,breakNoise)*smoothstep(.13,.25,opening);
                float fork = ShoreCrest(distanceToRim-lip+.17*opening*forkMask,.006)*forkMask;
                float crest = max(outerBranch,fork*.66)*patternMask;

                float edgePulse = lerp(.56,.85,bankNoise);
                float edge = max(bank*edgePulse,pier);
                float warmHalo = max(rimGlow*lerp(.48,.81,swellNoise),pierGlow);
                color = lerp(color,half3(.137h,.157h,.040h),shallows*.47*saturate(_ShoreGlow));
                // The crest shares the spring particles' pale yellow; the absorbed
                // part of the light leans a little warmer inside the water.
                half3 light = half3(1.52h,1.395h,.465h)*edge
                    + half3(.423h,.321h,.081h)*warmHalo*.72h
                    + half3(.109h,.077h,.014h)*shallows
                    + half3(1.12h,.966h,.298h)*crest;
                return color + light*_ShoreGlow;
            }

            half4 frag(Varyings i) : SV_Target
            {
                clip(i.world.y - _Surface + .014);
                float2 st = i.projected.xy / i.projected.w;
                float2 p = i.world.xz;
                float t = _Time.y;
                float waveA = dot(p,float2(6.4,2.75)) + t*1.53;
                float waveB = dot(p,float2(-3.44,8.1)) - t*1.71;
                float waveC = dot(p,float2(12.6,-7.2)) + t*2.05;
                float2 slope = .066*cos(waveA)*float2(.92,.4) + .044*cos(waveB)*float2(-.38,.92)
                    + .019*cos(waveC)*float2(.86,-.51);
                float2 impactDelta = p-_Impact.xz;
                float radius = length(impactDelta);
                float fallPulse = sin(radius*24.3 - t*10.5 + .55*sin(waveB));
                float fallRipple = exp(-radius*1.33) * _Impact.w;
                float secondary = sin(length(impactDelta*float2(.86,1.22))*17.1-t*7.2
                    + .46*sin(waveC));
                slope += impactDelta/max(.09,radius) * (.066*fallPulse+.031*secondary)*fallRipple;
                half3 normal = normalize(half3(slope.x,1,slope.y));

                float eyeGap = UnderwaterDepth(st,i.eye);
                float depth = max(0,eyeGap);
                if (depth > 8) depth = .29;
                float waterline = 1 - smoothstep(.012,.13,depth);
                float2 basinUV = abs((p-_Basin.xy)/_Basin.zw);
                float bank = saturate(1-max(basinUV.x,basinUV.y));
                float opticalDepth = min(depth * lerp(1.55,3.5,smoothstep(.015,.69,bank)), 3.6);
                float2 perturb = float2(dot(normal,UNITY_MATRIX_V[0].xyz),dot(normal,UNITY_MATRIX_V[1].xyz));
                // At the fish pond, bend the image only by the wave slope. Projecting
                // the flat normal a second time used to draw a second fish below
                // the first one, even with the planar reflection disabled.
                float2 bend = perturb;
                if (_Surface > 1)
                    bend -= float2(UNITY_MATRIX_V[0].y,UNITY_MATRIX_V[1].y);
                float2 refractedUV = saturate(st + bend*.074*smoothstep(.03,.45,depth));
                float refractedDepth = UnderwaterDepth(refractedUV,i.eye);
                if (refractedDepth < .018 || (_Surface > 1 && refractedDepth < .58*depth))
                    refractedUV = st;
                half3 bottom = tex2D(_GardenOpaque,refractedUV).rgb;

                half3 transmission = exp(-half3(.86,.31,.36)*opticalDepth);
                float shoreStyle = saturate(_ShoreGlow);
                half3 deep = lerp(half3(.012,.178,.181),half3(.008,.084,.16),shoreStyle*.68);
                half3 depthColor = bottom*transmission + deep*(1-transmission);
                float lightNet = 1 - saturate(abs(sin(waveA*.94 + .61*sin(waveB*.71))) * 6.3);
                lightNet *= saturate(.20 + .75*sin(waveB*.85 + .65*sin(waveC*.58)));
                depthColor += half3(.049,.080,.053)*lightNet*exp(-1.12*depth)*(1-waterline);

                half3 cameraBack = normalize(UNITY_MATRIX_V[2].xyz);
                half3 view = normalize(lerp(normalize(_WorldSpaceCameraPos-i.world),cameraBack,unity_OrthoParams.w));
                float fresnel = .11 + .54*pow(1-saturate(dot(view,normal)), 3);
                float3 waterPlane = float3(p.x, _Surface, p.y);
                float4 reflectedClip = mul(_GardenReflectionViewProjection, float4(waterPlane, 1));
                float2 reflectionUV = reflectedClip.xy / reflectedClip.w * .5 + .5;
                float arrived = saturate(_Impact.w/.48);
                float reflectionRipple = (1-arrived)*.054;
                half3 reflected = tex2D(_GardenReflection, saturate(reflectionUV + perturb * reflectionRipple)).rgb;
                half3 reflectedBlue = half3(.017,.041,.063);
                reflected = max(reflectedBlue, reflected*.74);
                half3 color = lerp(depthColor,reflected,fresnel);
                half3 lightHalf = normalize(view+normalize(half3(-.44,.62,-.65)));
                float sparkle = pow(saturate(dot(normal,lightHalf)),100);
                float waterFlash = smoothstep(.86,1,sin(waveA)*.62+sin(waveB)*.38);
                color += (half3(.30,.43,.39)*sparkle + half3(.036,.082,.072)*waterFlash)*(1-.48*shoreStyle);
                color += half3(.039,.10,.088)*waterline*(.58+.42*sin(waveA))*(1-.70*shoreStyle);
                float impactFoam = fallRipple*smoothstep(.52,1,fallPulse)*(.19+.81*smoothstep(.06,.94,sin(waveC)*.5+.5));
                color += half3(.60,.64,.20)*impactFoam*.72;
                color += half3(.32,.38,.076) * exp(-radius*radius*3.5) * _Impact.w;
                float angle = atan2(impactDelta.y,impactDelta.x);
                float brokenRing = smoothstep(.14,.92,sin(angle*9.0+radius*17.0+t*2.2)
                    *.51+sin(angle*16.0-radius*21.0-t*1.8)*.49);
                float churn = exp(-radius*4.4)*smoothstep(.03,.145,radius);
                half3 bubbles = half3(.51,.74,.57)*brokenRing*
                    (churn*.30 + fallRipple*.22*smoothstep(.68,.98,secondary));
                color += bubbles;
                float yellowCrest = pow(saturate(fallPulse),14)*fallRipple;
                color += half3(.53,.59,.12)*yellowCrest*(.5+.5*sin(waveB));
                if (_Impact.w > 0)
                {
                    float reach = length(impactDelta * float2(.78,1.24));
                    float around = saturate(.55-impactDelta.y*1.9);
                    float fineRipples = EngravedLine(reach*11.4 + .32*sin(impactDelta.x*4.8) - t*1.41, .108);
                    fineRipples *= around * smoothstep(.09,.27,reach) * (1-smoothstep(.83,1.73,reach));
                    float wake = WaveBundle(p,float2(3.92,.60),float2(.63,-.777),t,.7);
                    wake = max(wake,WaveBundle(p,float2(5.24,.18),float2(.803,-.596),t,2.13));
                    wake = max(wake,WaveBundle(p,float2(4.08,-.94),float2(.912,.410),t,4.18));
                    color += (half3(.30,.36,.13) * fineRipples + half3(.146,.237,.176) * wake) * _Impact.w;
                }
                float verticalFactor = max(.10,view.y)/max(.19,dot(view,cameraBack));
                half3 shaded = ShoreLight(p,t,eyeGap,verticalFactor,color);
                if (_GardenLook > 1.5 && _GardenLook < 2.5)
                    shaded = color*half3(.44,.85,1.10) + half3(.004,.035,.091) +
                        max(shaded-color,0)*half3(.25,.70,1.45);
                else if (_GardenLook > .5 && _GardenLook < 3.5)
                    shaded = lerp(shaded,half3(.013,.29,.25),.31)*half3(.62,1.04,1.16)
                        + half3(.002,.021,.028);
                else if (_GardenLook >= 3.5)
                    shaded = shaded*half3(.66,1.02,.93) + half3(.004,.028,.017);
                // Quiet water before the cascade appears. Keep the jade depth
                // at the far bank without reflecting an invisible mountain.
                if (_Surface > 1 && arrived < 1 && _GardenLook >= 3.5)
                {
                    half lee = smoothstep(-1.4,2.1,p.y - .28*sin(p.x*1.92 + .12*sin(t)));
                    half dusk = 1 - smoothstep(1.86,4.2,p.x);
                    half shade = saturate(.76*lee + .26*dusk);
                    half3 quiet = shaded * lerp(half3(.82,.93,.97),half3(.17,.30,.53),shade)
                        + half3(.009,.045,.05)*shade;
                    half wake = WaveBundle(p,float2(3.92,.60),float2(.63,-.777),t,.7);
                    wake = max(wake,WaveBundle(p,float2(5.24,.18),float2(.803,-.596),t,2.13));
                    quiet += half3(.090,.136,.134)*wake;
                    shaded = lerp(quiet,shaded,arrived);
                }
                return half4(shaded,1);
            }
            ENDCG
        }
    }
}
