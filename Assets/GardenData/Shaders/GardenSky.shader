Shader "Huishan/Night"
{
    Properties
    {
        _Azimuth ("Azimuth", Float) = 0
        _Aspect ("Aspect", Float) = 1.6
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Opaque" }
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Azimuth, _Aspect;
            half _GardenLook;

            float hash(float2 cell)
            {
                float3 p = frac(float3(cell.xyx) * .1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float stars(float2 samplePosition, float count, float seed)
            {
                float2 xy = samplePosition * count;
                float2 cell = floor(xy);
                float h = hash(cell + seed);
                float2 offset = float2(hash(cell + 17.0 + seed), hash(cell + 173.0 + seed))*.64 + .18;
                float radius = lerp(.015, .048, h*h);
                float d = length(frac(xy) - offset);
                float soft = max(max(fwidth(xy.x), fwidth(xy.y))*.75, .008);
                return (1 - smoothstep(radius, radius+soft, d)) * smoothstep(.79,.99,h);
            }

            float noise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(hash(cell),hash(cell+float2(1,0)),f.x),
                            lerp(hash(cell+float2(0,1)),hash(cell+1),f.x),f.y);
            }

            float cloud(float2 p)
            {
                return .57*noise(p) + .26*noise(p*2.07+13) + .12*noise(p*4.15-5)
                    + .05*noise(p*8.21+2);
            }

            void peaks(float2 p, float seed, float spacing, float base, float height, float strength, inout half3 color)
            {
                float x = p.x*spacing+seed;
                float cell = floor(x);
                [unroll] for (int j=-1; j<=1; ++j)
                {
                    float id = cell+j;
                    float center = id+lerp(.23,.76,hash(float2(id,seed)));
                    float h = hash(float2(id+3.1,seed));
                    float top = base+height*lerp(.60,1.35,h);
                    float y = (p.y-base)/max(.03,top-base);
                    float width = lerp(.17,.48,hash(float2(id+8,seed)));
                    float dx = (x-center+.10*(1-y));
                    float spine = 1-smoothstep(.64,1.03,y);
                    float section = width*(.57+.43*spine) + .042*(noise(float2(x*11,p.y*29))-.5);
                    float cap = top - pow(abs(dx)/width,2.0)*height*.30;
                    float needles = noise(float2(x*42,seed))*height*.035;
                    // Overlapping canopies sit along the crown of each distant peak.
                    float trees = 0;
                    for (int t = 0; t < 3; ++t)
                    {
                        float tree = id*7.13+t;
                        float tx = center + (t-1)*width*.36;
                        float shift = hash(float2(tree,seed));
                        float ty = top - abs(t-1)*height*.065 + height*lerp(.019,.053,shift);
                        float2 bough = float2((x-tx)/(.052+shift*.025),(p.y-ty)/(.009+shift*.005));
                        float crown = 1-smoothstep(.60,1.16,length(bough));
                        bough += float2(.32,.78);
                        crown = max(crown,(1-smoothstep(.58,1.17,length(bough)))*.91);
                        float trunk = (1-smoothstep(.005,.013,abs(x-tx)))*
                            smoothstep(ty-.045,ty-.021,p.y)*(1-smoothstep(ty-.009,ty,p.y));
                        trees = max(trees,max(crown,trunk));
                    }
                    float edge = (1-smoothstep(section*.86,section,abs(dx)))*
                        (1-smoothstep(cap-.005,cap+.003,p.y-needles));
                    float footFog = smoothstep(base-.055,base+.13,p.y+cloud(p*float2(7,16))*.078);
                    float ridges = cloud(float2(x*20,p.y*6))*.69 + .31*noise(float2(x*54,p.y*17));
                    half3 stone = lerp(half3(.20,.39,.435),half3(.44,.61,.595),ridges + .16*step(.07,dx));
                    stone = lerp(stone,half3(.17,.36,.38),smoothstep(.88,1.01,y)*.37);
                    color = lerp(color,stone,edge*footFog*strength);
                    color = lerp(color,half3(.22,.43,.44),trees*footFog*strength*.82);
                }
            }

            half3 day(float2 uv)
            {
                float2 p = float2((uv.x-.5)*_Aspect,uv.y);
                float2 wind = float2(_Time.y*.0035,0);
                float sun = saturate(1-length((p-float2(.13,.58))*float2(.85,1.00)));
                half3 color = lerp(half3(.24,.47,.50),half3(.71,.82,.74),sun*sun);
                peaks(p,2.19,4.6,.26,.25,.25,color);
                peaks(p,8.22,3.55,.26,.37,.45,color);
                float2 farCloud = p*float2(3.3,7.6)+wind;
                float veil = smoothstep(.38,.70,cloud(farCloud)) *
                    (.38+.62*(1-smoothstep(.28,.97,uv.y)));
                color = lerp(color,half3(.82,.86,.73),veil*.76);
                peaks(p,3.44,4.58,-.13,.35,.43,color);
                peaks(p,5.85,2.91,-.17,.33,.36,color);
                float billows = cloud(p*float2(4.2,11.4)-wind+9.6);
                float mist = smoothstep(.42,.72,billows+.12*sin(uv.y*15+p.x*2.2));
                color = lerp(color,half3(.84,.85,.73),mist*.40);
                return color;
            }

            void jadePeak(float2 uv, float x, float baseY, float peakY, float width,
                float seed, float opacity, inout half3 color)
            {
                float y = saturate((uv.y-baseY)/(peakY-baseY));
                float xOffset = (uv.x-x + (1-y)*width*.28) / width;
                float shoulder = 1.07 - y*.33 + noise(float2(uv.y*34,seed))*.18;
                float crest = peakY - pow(abs(xOffset),2.7)*(peakY-baseY)*.24
                    + (noise(float2(xOffset*5+seed,17))-.5)*.019;
                float silhouette = (1-smoothstep(shoulder-.055,shoulder,abs(xOffset))) *
                    (1-smoothstep(crest-.002,crest+.003,uv.y));
                float baseFog = smoothstep(baseY,baseY+(peakY-baseY)*.78,
                    uv.y + (cloud(uv*float2(8,12)+seed)-.5)*.072);
                float seam = noise(float2(xOffset*9+seed,uv.y*8+xOffset*.9));
                float face = smoothstep(-.16,.03,xOffset) * .29 + seam*.34;
                half3 stone = lerp(half3(.057,.251,.218),half3(.24,.51,.40),face);
                color = lerp(color,stone,silhouette*baseFog*opacity);
            }

            half3 jadeSky(float2 uv, float2 az)
            {
                float2 p = float2((uv.x-.5)*_Aspect,uv.y);
                float2 drift = float2(_Time.y*.0021,0);
                half3 zenith = half3(.018,.165,.162);
                half3 lowAir = half3(.125,.39,.305);
                half3 mint = half3(.47,.84,.60);
                half3 color = lerp(lowAir,zenith,smoothstep(.19,1,uv.y));
                float cloudContour = .295 + .068*sin(p.x*1.8+.9) + .022*cos(p.x*3.5);
                float cloudBelt = exp(-pow((uv.y-cloudContour)*3.65,2.0));
                color = lerp(color,mint,cloudBelt*.89);
                float smallStars = stars(p+az*.05,44,33)*.53 + stars(p-az*.031,73,72)*.36;
                color += half3(.48,.80,.63)*smallStars*smoothstep(.23,.83,uv.y);
                jadePeak(uv,.17,.34,.72,.037,2,.15,color);
                jadePeak(uv,.31,.29,.65,.066,5,.31,color);
                jadePeak(uv,.46,.27,.59,.046,14,.25,color);
                jadePeak(uv,.905,.33,.86,.053,8,.42,color);
                jadePeak(uv,.974,.24,.68,.051,16,.37,color);
                float stream = cloud(p*float2(3.3,12.1)+drift+7.0);
                color = lerp(color,mint,smoothstep(.31,.77,stream)*cloudBelt*.56);
                jadePeak(uv,.038,.02,.41,.056,18,.38,color);
                jadePeak(uv,.105,.035,.32,.045,22,.44,color);
                jadePeak(uv,.25,.03,.31,.060,31,.29,color);
                jadePeak(uv,.34,.09,.51,.056,7,.32,color);
                jadePeak(uv,.96,.015,.31,.052,26,.39,color);
                float lowCloud = cloud(p*float2(5.7,14.4)-drift+22.0);
                float foreground = smoothstep(.39,.73,lowCloud + .09*sin(uv.y*21+p.x*2.9));
                color = lerp(color,lerp(lowAir,mint,smoothstep(.03,.31,uv.y)),
                    foreground*(1-smoothstep(.21,.59,uv.y))*.61);
                return color;
            }

            void sunnyCliff(float2 uv, float x, float bottom, float top, float width,
                float depth, float seed, inout half3 color)
            {
                if (abs(uv.x-x) > width*1.46 || uv.y < bottom-.09 || uv.y > top+width) return;
                float rise = top-bottom;
                float height = saturate((uv.y-bottom)/rise);
                float shift = (noise(float2(uv.y*9,seed))-.5)*.26;
                float localX = (uv.x-x)/width + shift*(1-height*.6);
                float profile = (1.24-.54*height) + (noise(float2(uv.y*29,seed+8))-.5)*.15;
                float crown = top - pow(abs(localX),2.7)*rise*.19
                    + (noise(float2(localX*4+seed,18))-.5)*rise*.078;
                float border = (1-smoothstep(profile-.027,profile+.014,abs(localX))) *
                    (1-smoothstep(crown-.0015,crown+.002,uv.y));
                float fog = smoothstep(bottom,bottom+rise*.59,
                    uv.y+(cloud(uv*float2(10,17)+seed)-.5)*.08);
                float slope = noise(float2(localX*6+seed,uv.y*5)) * .69
                    + noise(float2(localX*19+seed,uv.y*14))*.31;
                float relief = floor(saturate(slope*1.18)*7)/7;
                float light = saturate(.28 + relief*.50 - localX*.31);
                half3 shadedRock = lerp(half3(.047,.139,.125),half3(.33,.33,.185),light);
                half3 farRock = lerp(half3(.104,.295,.313),half3(.285,.445,.40),light);
                half3 stone = lerp(farRock,shadedRock,depth);
                float turfWidth = .045 + noise(float2(localX*17,seed))*.085;
                float turf = smoothstep(crown-rise*turfWidth,crown-rise*.025,uv.y);
                half3 moss = lerp(half3(.127,.347,.152),half3(.44,.57,.145),light);
                stone = lerp(stone,moss,turf*lerp(.54,.93,depth));
                color = lerp(color,stone,border*fog*lerp(.38,.97,depth));

                // Clumps share the sloping crown but vary in height, width and branching.
                if (uv.y < top-rise*.17) return;
                [loop] for (int t = 0; t < 5; ++t)
                {
                    float jitter = hash(float2(t,seed));
                    float tx = x+width*((t-2)*.32+(jitter-.5)*.20);
                    float treeBase = top-pow(abs((tx-x)/width),2.7)*rise*.19 - rise*.019;
                    float extent = width*lerp(.12,.24,jitter);
                    float treeHeight = extent*lerp(1.0,2.8,depth);
                    float2 bough = (uv-float2(tx,treeBase+treeHeight))/float2(extent,treeHeight*.48);
                    float ragged = (noise(uv*float2(235,218)+seed+t)-.5)*.47;
                    float leaf = (1-smoothstep(.80,1.04,length(bough)+ragged));
                    leaf = max(leaf,1-smoothstep(.70,1.05,length(bough*1.24+float2(.58,.39))+ragged));
                    leaf = max(leaf,1-smoothstep(.70,1.05,length(bough*1.35-float2(.72,-.61))+ragged));
                    float trunk = (1-smoothstep(extent*.046,extent*.18,abs(uv.x-tx+(.12-bough.y*.1)*extent))) *
                        smoothstep(treeBase-.002,treeBase+.004,uv.y)*(1-smoothstep(-.57,-.11,bough.y));
                    float treeOpacity = lerp(.24,.94,depth);
                    color = lerp(color,half3(.155,.145,.070),trunk*treeOpacity);
                    half3 needles = lerp(half3(.087,.273,.135),half3(.465,.600,.135),
                        saturate(.52+bough.y*.35-bough.x*.27+ragged));
                    color = lerp(color,needles,leaf*treeOpacity);
                }
            }

            half3 sunnySky(float2 uv)
            {
                float2 p = float2((uv.x-.5)*_Aspect,uv.y);
                float2 drift = float2(_Time.y*.0016,0);
                float amber = exp(-length((uv-float2(.065,.90))*float2(3.8,2.0))*2.0);
                half3 color = lerp(half3(.38,.65,.67),half3(.98,.88,.61),amber*.88);
                const float4 layout[14] = {
                    float4(.32,.33,1.13,.088), float4(.58,.37,1.02,.078),
                    float4(.77,.31,.88,.082), float4(.90,.37,1.04,.069),
                    float4(.33,.36,.80,.091), float4(.221,.24,.77,.074),
                    float4(.962,.27,.73,.048), float4(.145,.08,.47,.067),
                    float4(.36,.07,.39,.037), float4(.49,.00,.30,.037),
                    float4(.97,.06,.31,.053), float4(.053,-.30,.26,.119),
                    float4(.221,-.29,.145,.092), float4(.91,-.15,.16,.083)
                };
                const float2 pigment[14] = {
                    float2(.19,6), float2(.14,20), float2(.31,28), float2(.36,21),
                    float2(.34,5), float2(.41,12), float2(.43,7), float2(.31,29),
                    float2(.31,23), float2(.35,11), float2(.37,17), float2(.86,27),
                    float2(.77,41), float2(.48,13)
                };
                [loop] for (int layer = 0; layer < 14; ++layer)
                {
                    if (layer == 7)
                    {
                        float bands = cloud(p*float2(3.5,9.6)+drift+5.6);
                        float broadFog = exp(-pow((uv.y-.44+.095*sin(p.x*2.6))*3.0,2.0));
                        color = lerp(color,half3(.51,.76,.73),
                            broadFog*(.24 + .68*smoothstep(.35,.73,bands)));
                    }
                    if (layer == 11)
                    {
                        float vapor = cloud(p*float2(4.5,12.4)-drift+12.3);
                        float bank = .50+.50*sin(uv.y*13.6+p.x*1.65-1.75);
                        float brightFog = smoothstep(.38,.78,vapor+bank*.17)
                            *(1-smoothstep(.24,.62,uv.y));
                        half3 fogTint = lerp(half3(.63,.82,.77),half3(.99,.92,.70),
                            exp(-pow((uv.x-.22)*2.85,2.0))*.91);
                        color = lerp(color,fogTint,brightFog*.88);
                    }
                    float4 cliff = layout[layer];
                    float2 variation = pigment[layer];
                    sunnyCliff(uv,cliff.x,cliff.y,cliff.z,cliff.w,variation.x,variation.y,color);
                }
                float beamCoord = uv.y+.70*uv.x;
                float beam = exp(-pow((beamCoord-.942)*16.0,2.0))*.37
                    + exp(-pow((beamCoord-1.035)*26.0,2.0))*.29;
                beam *= 1-smoothstep(.07,.64,uv.x);
                color += half3(.75,.57,.27)*beam;
                return color;
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                if (_GardenLook > .5 && _GardenLook < 1.5) return half4(day(uv),1);
                if (_GardenLook > 3.5) return half4(sunnySky(uv),1);
                float2 az = float2(cos(_Azimuth), sin(_Azimuth));
                if (_GardenLook > 2.5 && _GardenLook < 3.5) return half4(jadeSky(uv,az),1);
                float2 p = float2((uv.x-.5)*_Aspect,uv.y-.12) + az*.17;
                float wash = saturate(1.07-length(float2(p.x*.47,(uv.y-.21)*1.23)));
                half3 midnightBlue = half3(.0026,.0052,.0535);
                half3 horizonBlue = half3(.0085,.035,.140);
                half3 color = lerp(midnightBlue, horizonBlue, wash);
                float horizon = .218 + .070*sin(uv.x*3.85 + az.x*.86)
                                      + .021*sin(uv.x*8.5 + az.y*.68);
                float hill = smoothstep(-.005,.01,horizon-uv.y);
                color = lerp(color,color*half3(.80,.90,1.06),hill*.82);
                float softStars = stars(p,49,0)*.31 + stars(p*1.07,24,72)*.46;
                color += half3(.49,.65,.73) * softStars * smoothstep(.07,.50,uv.y);
                return half4(color,1);
            }
            ENDCG
        }
    }
}
