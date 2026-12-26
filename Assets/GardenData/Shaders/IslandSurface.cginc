// Shared by the normal island and the opaque growth animation.
        half _Plant;

        void GardenBreeze(inout appdata_full v)
        {
            if (_Plant < .5h || _Plant > 3.5h) return;
            float3 world = mul(unity_ObjectToWorld,v.vertex).xyz;
            float a = _Time.y*1.43 + world.x*.71 + world.z*.81;
            float canopy = saturate(v.vertex.y*.73);
            float tip = saturate((v.color.g-v.color.r)*6.3);
            float wind = sin(a) + .39*sin(a*2.16 + world.y*2.1);
            if (_Plant < 1.5h)
                v.vertex.xz += float2(.027,.013)*wind*canopy*(.33+.67*tip);
            else if (_Plant < 2.5h)
                v.vertex.y += (.004+.011*saturate(v.vertex.y*3.1))*sin(a*.76 + world.z*1.46);
            else v.vertex.xz += float2(.009,.006)*wind*max(0,v.vertex.y);
        }

        half _Relief, _Crest, _JadeGlow, _FishGlow, _WaterfallBed, _Pavilion, _CaveShade;
        half _PavilionRoof, _PavilionBlueOnly, _PoetryCliffs, _AmberRecess;
        half4 _Chroma;
        half _GardenLook, _Canopy, _TurfBlade;
        static const half3 KeyDirection = half3(-.438h,.618h,-.648h);

        struct Input
        {
            fixed4 color : COLOR;
            float3 worldPos;
            float3 worldNormal;
        };

        half JadeMineral(float3 p, half3 normal, half3 pigment, half brightness)
        {
            // Restrict the light to jade that already faces into the light. Deep blue and
            // indigo faces, the pale cut faces, and the underside retain their own value.
            half jade = smoothstep(.05h, .24h, pigment.g - pigment.r)
                * smoothstep(.025h, .15h, pigment.b - pigment.r);
            jade *= smoothstep(.18h, .35h, brightness) * (1 - smoothstep(.56h, .84h, brightness));
            jade *= smoothstep(-.46h, -.08h, normal.y);

            // Long, irregular beds of color are anchored to the rock through an orbit.
            float deposits = sin(dot(p, float3(1.72, .87, -1.56)))
                + .56 * sin(dot(p, float3(-2.56, 1.91, .73)))
                + .28 * sin(dot(p, float3(3.40, -1.73, 2.52)));
            half patch = smoothstep(.66, 1.41, deposits);
            float lay = p.y + p.x * .24 - p.z * .18
                + .078 * sin(dot(p, float3(1.64, 1.41, .83)));
            float gap = abs(frac(lay * .64 + .31) - .5);
            half seam = (1 - smoothstep(.005, .036, gap)) * smoothstep(.91, 1.52, deposits);
            return jade * (.43h * patch + .57h * seam);
        }

        half3 CaveFinish(float3 p, half3 normal, half3 stone)
        {
            float cliff = 6.36 + .245*(p.y-2) - .08*(p.x-1.675);
            float signedDepth = p.z - cliff;
            half upperWall = smoothstep(1.04,1.75,p.y)*(1-smoothstep(3.95,4.22,p.y));
            half alongWall = smoothstep(-.24,.46,p.x)*(1-smoothstep(2.77,3.27,p.x));
            half exterior = smoothstep(-.20,-.035,signedDepth)*upperWall*alongWall;
            half shadow = (1-smoothstep(.065h,.18h,stone.g))*smoothstep(.012h,.032h,stone.b-stone.r);

            // The original faces carry the relief. A lifted slate tone lets
            // the inner cut register as a deeper shadow in the same rock.
            half height = smoothstep(1.22,3.77,p.y);
            half facing = smoothstep(-.06h,.90h,normal.z);
            half3 slate = lerp(half3(.029h,.041h,.065h),half3(.058h,.081h,.109h),height*facing);
            stone = lerp(stone,slate,exterior*shadow*.86h);

            half seam = smoothstep(2.30,2.50,p.x)*(1-smoothstep(2.68,2.91,p.x))
                * smoothstep(4.92,5.22,p.z)*(1-smoothstep(5.82,6.08,p.z))
                * smoothstep(1.74,2.01,p.y)*(1-smoothstep(3.49,3.90,p.y));
            half jade = smoothstep(.05h,.28h,stone.g-stone.r);
            stone = lerp(stone,half3(.037h,.101h,.110h),seam*jade*.90h);
            half sill = (1-smoothstep(.56,.65,abs(p.x-1.675)))
                * smoothstep(5.55,5.78,p.z)*(1-smoothstep(6.29,6.47,p.z))
                * smoothstep(1.65,1.78,p.y)*(1-smoothstep(1.99,2.06,p.y));
            stone = lerp(stone,half3(.034h,.055h,.079h),sill*jade*.91h);

            half recess = (1-smoothstep(.61,.74,abs(p.x-1.62)))
                * smoothstep(4.29,4.42,p.z)*(1-smoothstep(-.105,-.025,signedDepth))
                * smoothstep(1.73,1.94,p.y)*(1-smoothstep(3.55,3.77,p.y));
            half nearMouth = smoothstep(4.48,6.40,p.z);
            half side = max(normal.x,0)*nearMouth;
            half3 interior = lerp(half3(.010h,.018h,.036h),half3(.024h,.043h,.069h),nearMouth);
            interior += side*half3(.009h,.014h,.016h);
            return lerp(stone,interior,recess*.93h);
        }

        void PavilionFinish(half3 pigment, half3 normal, inout half3 albedo, inout half3 emission)
        {
            half blueTile = smoothstep(.045h,.145h,pigment.b-pigment.r)
                * (1-smoothstep(.19h,.30h,pigment.r));
            // The exported cool gray stone can be blue-biased. Only the tile and
            // paint pigments have this much separation from both red and green.
            half tile = smoothstep(.072h,.152h,pigment.b-pigment.r)
                * smoothstep(.032h,.092h,pigment.b-pigment.g)
                * (1-smoothstep(.12h,.19h,pigment.r));
            half bluePaint = smoothstep(.11h,.18h,pigment.b-pigment.r)
                * smoothstep(.104h,.138h,pigment.b-pigment.g)
                * (1-smoothstep(.232h,.267h,pigment.r));
            half slate = _PavilionRoof * smoothstep(.037h,.070h,pigment.b-pigment.r)
                * smoothstep(-.028h,-.003h,pigment.b-pigment.g)
                * (1-smoothstep(.17h,.23h,pigment.r));
            half cobalt = max(max(tile,bluePaint),slate);
            half greenPaint = smoothstep(.045h,.13h,pigment.g-pigment.r)
                * smoothstep(-.04h,.018h,pigment.g-pigment.b);
            half redPaint = smoothstep(.080h,.26h,pigment.r-pigment.g)
                * (1-smoothstep(.090h,.19h,pigment.g-pigment.b));
            half painted = saturate(max(max(blueTile,cobalt),max(greenPaint,redPaint)));
            half finish = _Pavilion * lerp(1,cobalt,_PavilionBlueOnly);

            half3 vivid = pigment * (1 + blueTile*half3(-.37h,.22h,.54h)
                + greenPaint*half3(-.25h,.28h,.12h) + redPaint*half3(.34h,-.31h,-.17h));
            half blueLevel = max(pigment.b,pigment.g);
            half3 glazeColor = blueLevel*lerp(half3(.030h,.330h,1.96h),half3(.085h,.482h,1.68h),
                smoothstep(.29h,.45h,blueLevel));
            vivid = lerp(vivid,glazeColor,cobalt);
            // The stylized relief follows the scene key through an orbit. Eave undersides
            // keep a small cool ambient response, while actual shadows still come from Lambert.
            half key = dot(normal, KeyDirection);
            half facing = smoothstep(-.27h,.67h,key);
            facing *= lerp(.36h,1,smoothstep(-.62h,.06h,normal.y));
            half relief = lerp(lerp(.73h,.39h,painted),lerp(1.13h,1.33h,painted),facing);
            albedo = lerp(albedo,vivid * (.88h*relief),finish);

            half crest = smoothstep(.76h,.96h,key) * smoothstep(.17h,.55h,normal.y) * max(blueTile,cobalt);
            half3 ambient = vivid*_Relief*lerp(.22h,.92h,facing);
            half3 glaze = vivid*.37h*crest;
            emission = lerp(emission,ambient+glaze,finish);
        }

        // Mesh pigments distinguish turf, masonry, timber and the original rock faces.
        // Relight those surfaces with separate palette ramps to retain the facets.
        void IslandLook(half3 baseColor, float3 p, half3 n, inout half3 albedo, inout half3 emission)
        {
            bool warm = _GardenLook < 1.5h;
            bool blue = _GardenLook >= 1.5h && _GardenLook < 2.5h;
            bool sunlit = _GardenLook > 3.5h;
            half3 c = baseColor;
            half green = smoothstep(.045h,.21h,c.g-c.r);
            half bright = max(c.r,max(c.g,c.b));
            half light = smoothstep(-.52h,.92h,dot(n,KeyDirection));
            half up = smoothstep(.19h,.78h,n.y);
            half detail = .5h + .5h*sin(p.y*12.8 + p.x*.64 + p.z*.91);
            half value = smoothstep(.017h,.47h,bright);
            half3 pigment = c;
            if (_TurfBlade > 0)
            {
                half3 root = warm ? half3(.40,.16,.014) : blue ? half3(.013,.21,.077)
                    : sunlit ? half3(.12,.31,.012) : half3(.108,.30,.073);
                half3 tip = warm ? half3(1,.71,.19) : blue ? half3(.25,.63,.16)
                    : sunlit ? half3(.68,.96,.05) : half3(.53,.84,.23);
                pigment = lerp(root,tip,c.r);
                albedo = pigment*.61h;
                emission = pigment*(.34h+.23h*c.r);
                return;
            }
            if (_JadeGlow > 0)
            {
                half turf = green * smoothstep(.31h,.65h,n.y);
                half rim = green * smoothstep(.57h,.88h,c.g) * smoothstep(.11h,.52h,n.y);
                turf = max(turf,rim);
                half facet = saturate(.16h+.42h*value+.24h*light+.13h*up+.05h*detail);
                half3 cliffDark = warm ? half3(.105,.069,.094) : blue ? half3(.016,.024,.117) : sunlit ? half3(.080,.074,.045) : half3(.044,.143,.147);
                half3 cliffLuminous = warm ? half3(.57,.325,.238) : blue ? half3(.122,.155,.57) : sunlit ? half3(.39,.345,.216) : half3(.135,.63,.565);
                if (warm && _PoetryCliffs > 0)
                {
                    cliffDark = lerp(cliffDark, half3(.325,.235,.198), _PoetryCliffs);
                    cliffLuminous = lerp(cliffLuminous, half3(.935,.735,.524), _PoetryCliffs);
                }
                half3 stone = lerp(cliffDark,cliffLuminous,facet);
                half3 turfDark = warm ? half3(.59,.235,.035) : blue ? half3(.027,.25,.12) : sunlit ? half3(.217,.47,.012) : half3(.23,.51,.13);
                half3 turfLight = warm ? half3(1.0,.66,.155) : blue ? half3(.21,.67,.135) : sunlit ? half3(.51,.89,.041) : half3(.61,.885,.28);
                half3 grass = lerp(turfDark,turfLight,saturate(.22h + .46h*value + .31h*light));
                pigment = lerp(stone,grass,turf);
                if (_CaveShade > 0)
                {
                    half interior = 1-smoothstep(.018h,.10h,c.g);
                    pigment *= 1-.36h*interior;
                }
            }
            else if (_Canopy > 0)
            {
                half canopy = max(green,smoothstep(.014h,.045h,c.g-c.r));
                half3 bark = warm ? half3(.27,.15,.10) : blue ? half3(.09,.077,.17) : half3(.25,.20,.102);
                half3 leaf = warm ? lerp(half3(.49,.095,.102),half3(.97,.33,.24),value)
                    : blue ? lerp(half3(.025,.17,.13),half3(.22,.49,.20),value)
                    : sunlit ? lerp(half3(.16,.30,.032),half3(.58,.83,.09),value)
                    : lerp(half3(.17,.38,.092),half3(.57,.76,.20),value);
                if (blue) leaf = lerp(leaf, half3(.59,.105,.18), smoothstep(.32,.83,sin(p.y*4.6+p.x*.9))*.79h);
                pigment = lerp(bark*lerp(.50h,1.32h,value),leaf,canopy);
            }
            else if (_FishGlow == 0 && _Relief < .4)
            {
                half masonry = smoothstep(.16h,.28h,c.r)*smoothstep(.025h,.075h,c.b-c.r)*
                    smoothstep(-.02h,.025h,c.g-c.r);
                half3 pale = warm ? half3(.85,.61,.48) : blue ? half3(.38,.52,.70) : sunlit ? half3(.81,.68,.42) : half3(.55,.68,.60);
                pigment = lerp(pigment,pale*lerp(.45h,1.16h,value),masonry);
                if (_Pavilion > 0)
                {
                    half tile = smoothstep(.048h,.109h,c.b-c.r)*smoothstep(.017h,.064h,c.b-c.g)*
                         (1-smoothstep(.14h,.23h,c.r));
                    half paint = max(green,smoothstep(.08h,.18h,c.r-c.g));
                    if (warm) pigment = lerp(pigment,half3(.67,.195,.136)*lerp(.53h,1.30h,value),paint*.81h);
                    half3 roof = warm ? half3(.48,.181,.123) : blue ? half3(.024,.116,.40) : sunlit ? half3(.030,.15,.40) : half3(.115,.24,.35);
                    pigment = lerp(pigment,roof*lerp(.54h,1.55h,value),tile);
                }
            }
            if (_FishGlow > 0 || _Relief >= .4) return;
            albedo = pigment * (blue ? .75h : .81h);
            half3 bounce = warm ? half3(.094,.073,.086) : blue ? half3(.030,.054,.122) : half3(.061,.111,.092);
            emission = pigment*(.16h+.19h*light) + bounce*(.51h-.16h*light);
            if (blue && _JadeGlow > 0)
            {
                half crystal = smoothstep(.69h,.88h,c.r)*smoothstep(.81h,.97h,c.g)*smoothstep(.64h,.80h,c.b);
                albedo = lerp(albedo,half3(.03,.46,.76),crystal);
                emission += half3(.035,.57,1.16)*crystal*lerp(.47h,1.19h,light);
            }
        }

        void IslandSurface(Input i, inout SurfaceOutput o)
        {
            half3 stone = i.color.rgb * _Chroma.rgb;
            if (_Plant > .5h)
            {
                // Preserve the colour difference between warm leaves, jade bamboo and lotus.
                half key = saturate(.5h+.5h*dot(i.worldNormal, KeyDirection));
                half3 cast = _GardenLook > 2.5h && _GardenLook < 3.5h
                    ? half3(.80h,.99h,1.19h) : half3(1,1,.995h);
                o.Albedo = stone * .76h;
                o.Emission = stone * (.19h+.20h*key) * cast;
                o.Alpha = 1;
                return;
            }
            if (_WaterfallBed > 0)
            {
                float3 p = i.worldPos;
                float center = 3.04 + .029*sin(p.y*2.1);
                float strip = 1 - smoothstep(.205,.36,abs(p.x-center));
                strip *= (1-smoothstep(.051,.145,abs(p.z-(2.12+.097*p.y))));
                strip *= smoothstep(1.60,2.04,p.y) * (1-smoothstep(5.58,5.86,p.y));
                strip *= smoothstep(.73,.94,-i.worldNormal.z);
                half3 wetStone = half3(.037h,.238h,.18h) * (.89h + .11h*sin(p.x*23.0 + p.y*1.41));
                stone = lerp(stone,wetStone,strip * _WaterfallBed);
            }
            if (_CaveShade > 0)
                stone = lerp(stone,CaveFinish(i.worldPos,i.worldNormal,stone),_CaveShade);
            half3 albedo = stone * .88;
            half brightness = dot(stone, half3(.2126, .7152, .0722));
            half3 emission = stone * (_Relief + _Crest * smoothstep(.55, .93, brightness));
            if (_Pavilion > 0)
                PavilionFinish(stone, i.worldNormal, albedo, emission);
            if (_GardenLook > 0) IslandLook(stone, i.worldPos, i.worldNormal, albedo, emission);
            if (_AmberRecess > 0 && _GardenLook > 0 && _GardenLook < 1.5h)
                emission += stone * _AmberRecess * .34h;
            if (_PoetryCliffs > 0 && _GardenLook > 0 && _GardenLook < 1.5h)
            {
                half up = smoothstep(.70h,.88h,i.worldNormal.y);
                half exposure = saturate(.50h + dot(i.worldNormal,half3(-.47,.55,-.46))*.46h);
                half inset = smoothstep(-.68h,1.75h,i.worldPos.y);
                half warm = saturate(stone.b*1.64h + .35h*exposure + .157h*inset);
                half3 slate = lerp(half3(.278,.210,.216),half3(.867,.692,.56),warm);
                half turf = up * smoothstep(.22h,.41h,stone.g-stone.r);
                half3 golden = lerp(half3(.733,.344,.063),half3(1,.704,.215),.36h+exposure*.60h);
                half3 face = lerp(slate,golden,turf);
                albedo = face*.79h;
                emission = face*(.201h+.072h*exposure);
            }
            o.Albedo = albedo;
            o.Emission = emission;
            if (_JadeGlow > 0)
            {
                half mineral = JadeMineral(i.worldPos, i.worldNormal, stone, brightness);
                o.Emission += half3(.023h, .42h, .86h) * (_JadeGlow * mineral) * step(1.5h,_GardenLook) * (1-step(2.5h,_GardenLook));
            }
            if (_FishGlow > 0)
            {
                half crest = smoothstep(.18h, .86h, i.worldNormal.y);
                half colorPeak = max(.12h, max(stone.r, max(stone.g, stone.b)));
                half3 pigment = lerp(stone/colorPeak, half3(1.0h,.88h,.52h), .29h);
                half glowVariation = .94h + .06h * sin(_Time.y*1.43 + i.worldPos.x*2.2 + i.worldPos.z*1.47);
                o.Emission += pigment * _FishGlow * (.23h + .76h*crest) * glowVariation;
            }
            o.Alpha = 1;
        }
