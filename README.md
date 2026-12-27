# 惠山 · 知鱼幻境（翠羽版）

**Unity 6000.6.6f1**　·　后四景可编辑工程　·　主分支 `main`

第一次加入项目，请先用 GitHub Desktop 克隆仓库，在 Unity Hub 添加仓库根目录。等待资源导入，打开 [05 水乐亭](<Assets/Scenes/05 水乐亭.unity>)，按 **Play** 开始。

[组员协作与版本恢复](CONTRIBUTING.md) · [场景](Assets/Scenes) · [游戏脚本](Assets/Scripts) · [编辑器工具](Assets/Editor)

| 想修改的内容 | 从这里开始 |
| --- | --- |
| 水乐亭、知鱼桥、寻诗径、涵光洞 | [四个场景](Assets/Scenes) 和 [关卡逻辑](Assets/Scripts/GardenPuzzle.cs) |
| 守境人对话和米粒收集 | [对话](Assets/Scripts/GardenPuzzle.Dialogue.cs) 和 [米粒](Assets/Scripts/GardenPuzzle.RiceGrains.cs) |
| 翠羽模型和步态 | [角色预制体](Assets/GardenData/Cuiyu/Cuiyu.prefab)、[行走动画](Assets/Scripts/ChickenWalk.cs) 和 [模型导入](Assets/Editor/CuiyuImport.cs) |
| Mac 构建 | [BuildLightGuide.Mac](Assets/Editor/BuildLightGuide.cs)，默认输出到 `Builds/` |

在 **Issues** 认领任务，说明会修改哪些场景或预制体。在自己的分支提交，再用 **Pull Request** 合回 `main`。每次添加、移动或删除资源时，一起提交对应的 `.meta`。

## 从头试玩和继续存档

双击新版 Mac 游戏本体会从水乐亭开始，米粒为 0/3，谜题、游园册和守境人对话都是初始状态。当前游玩期间可以按 H 回访解锁过的场景，完全退出再打开会重新开始。这个模式不会读取、删除或覆盖原存档。

- 单测寻诗径可以用 `-garden-fresh-preview -garden-preview-poetry`，前两景视为已通过，第三景从入口开始，米粒、诗页和对话保持空白。
- 需要沿用原来的存档并继续保存时，在启动参数中加 `-garden-resume`。试玩和自动测试优先保护个人存档。
- 单测涵光洞可以用 `-garden-fresh-preview -garden-preview-cave`，直接从第四景 0/3 开始，不读写个人存档。

在 Mac 上构建后，执行 `Tools/make-scene-preview.sh "/完整路径/游戏.app" cave` 生成第四景入口。把 `cave` 换成 `poetry` 可生成第三景入口，原有的 `Tools/make-poetry-preview.sh` 仍可用。请将入口与游戏放在一起，保留本体文件名。

## 米白折纸小鸡

四景的翠羽共用同一个预制体。当前外观来自 [PaperChick.glb](Art/Models/PaperChick/PaperChick.glb)，[同目录](Art/Models/PaperChick)保留 Blender 源文件与 FBX。四景按原来的脚下接触影、路径和碰撞控制行走。头部主体仍高 1.04，头顶折角另高 0.10。身躯、头、左右腿和左右翅膀各自保留折面，腿与翅膀沿模型原有的轴心运动。

- 模型共 136 个三角面。身躯 46 面、头部 34 面、每只翅膀 8 面、每条腿 20 面。头部新增的 18 面用于短喙与额头折面、两折纸冠和墨点眼。它们和身体共用同一种纸，色彩来自 Blender 的面角颜色 PaperTint，导出后对应 GLB 的 COLOR_0。
- 纸色和纤维强度在 [IvoryPaper.mat](Assets/GardenData/PaperChick/IvoryPaper.mat) 调整。[纸张着色器](Assets/GardenData/Shaders/IvoryPaper.shader)会随灯光和昼夜变化，镜头拉远后淡去细纹。
- 直接打开场景即可使用已生成的模型。更新造型时保留 PaperChick 下的 Body、Head、Leg.L、Leg.R、Wing.L、Wing.R 六个独立部件与轴心。应用旋转与缩放后保留纸色属性 PaperTint，按当前格式导出带法线、顶点颜色和 16 位索引的 GLB，替换美术目录中的同名文件。运行 **Garden → Update PaperChick from GLB**，提交预制体和生成的网格。无需重存四个场景。
- 运行下方朝向测试时会一并检查六个部件、纸张材质和四个活动关节，并分别保存四景的全景和角色近景。普通试玩不触发测试镜头。

## 翠羽行走方向

开场时，翠羽面向主路的第一段。行走时以脚下实际移动的水平方向为准，转动镜头不会改变朝向。小转弯可以边走边转，折返时先原地转身，朝向和去路相差不超过 30° 才迈步。乘云时保留原有的环顾动作，对话时看向守境人。

- [行走控制](Assets/Scripts/ChickenWalk.cs)的 `TryStepOnRoute` 返回 `false` 表示还在转身。这时要保留当前路程，下一帧再尝试迈步，避免跳过米粒或提前到站。[路径跟随](Assets/Scripts/GardenPuzzle.FreeWalk.cs)和[寻诗径的穿洞、上下云台](Assets/Scripts/GardenPuzzle.Poetry.cs)都使用这个方法。
- 用 `-garden-audit <空目录> -garden-audit-facing` 可按 30、60、120、144 帧的模拟步长检查四关入口、短距离折返和步态。全部通过时日志显示 `FACING ALL CHAPTERS PASSED`。完整通关测试只需 `-garden-audit <空目录>`。

## 通关出口的光

完成当前场景的开路条件后，出口的光会在约 0.6 秒内亮起。白点仍可点击，收集米粒不影响通关。水乐亭的光从瀑后洞口照向洞外，知鱼桥的光位于东峰望台下方的斜阶尽头。寻诗径补诗后，诗亭竹林侧和背岚小洞同时亮起。涵光洞的光落在最后一段石阶上方，走上石阶前移开天光会让出口光随之熄灭。

- 在 [GardenPuzzle.ExitLight.cs](Assets/Scripts/GardenPuzzle.ExitLight.cs) 调整各处的门槛位置、洞内方向、半宽、高度与来路坡度。洞口和最终停步点可以有一段距离。新增的光不参与碰撞。
- [ExitLight.shader](Assets/GardenData/Shaders/ExitLight.shader) 根据正交相机的深度在可见范围内投光，露天诗亭单独处理。[BuildLightGuide.Mac](Assets/Editor/BuildLightGuide.cs) 会把它加入 Mac 构建。
- 四景通行测试同时检查开局和通关时的亮灭。单测寻诗径后山时使用 `-garden-audit <空目录> -garden-audit-poetry -garden-poetry-route`。另加 `-garden-poetry-side` 可先走到未解锁的后山洞口，再回亭补诗并从侧台离开。

## 金色米粒

[查看四景拾米路线图](Docs/rice-routes.png) · [调整米粒位置](Assets/Scripts/GardenPuzzle.RiceGrains.cs)

每景有 3 粒，沿路靠近会自动拾取，停下时也能点选看得见的米粒。米粒随对应道路开放，收集顺序自由。知鱼桥别漏掉西岸临水阶，寻诗径可以先去东崖再折返上山，涵光洞记得从下层檐廊继续登楼。继续旧存档时保留已经拾取的米粒。

每次拾取会播放约 1.4 秒的[米粒特写](Assets/Scripts/GardenPuzzle.RicePickup.cs)。[背景滤镜](Assets/Resources/RiceFrost.shader)只模糊园景，保留原来的色彩和明暗。设备不支持模糊时，背景保持清晰。明亮的园景用深色字，夜景用浅色字。

米白浅金的米粒沿弧线飞到中央，转动时有一道亮光扫过切面。下方三个小标记依次出现，新收集的那一粒随轻响弹起、点亮。随后米粒飞回顶部计数，背景恢复清晰。点一下、按空格或 Esc 可快速收起。行走中拾取会自动走完刚才选的路。开始特写前就会记下拾取，快速收起也不会漏记。

调位置时，`PlaceGrain` 的四个参数依次是存档槽位、起点、终点和沿这段路走过的比例。路线图的数字为示范拾取顺序，存档槽位保持原有编号。用 `-garden-fresh-preview` 启动 Mac 版本可以从头试玩，不读写游园册进度。

## 涵光洞拾米与出洞

沿云岸上行拾第一粒。补完洞诗，点右侧廊桥上的白点，翠羽会沿瞩新楼檐廊拾米。点楼前回程白点回到洞口。把光束拖向守境人，石阶显现后点阶面，登阶拾取洞内的米粒。

在洞内转角，如果漏了瞩新楼的米粒，点右下角「回矚新樓拾米」即可折返。回来时石阶依然亮着。点击出口亮处、前方台阶、白点或「循光出洞」走到止步台。米粒不作为通关门槛。

### 天光石阶

光束照稳后，九级石板从洞口向洞内逐级铺开。每一级先展开前沿，再顺着前一级的边缘向上接合。天光移开时按相反顺序收回。九级全部就位后，石阶恢复为原模型，碎片散去，白点与行走判定同时启用。站在石阶上或已经进洞时，道路继续保留。

[CaveSun](Assets/Scripts/GardenPuzzle.CaveSun.cs) 复用 [Paving](Assets/Scripts/GardenPuzzle.Paving.cs) 的踏面识别和切分方法。动画中石阶和光晕读取同一份临时网格，尚未显现的踏面没有可见面积。更改原模型时，检查 `CAVE TREADS` 日志中的级数以及显现、收回两个方向的中间画面。

用 `-garden-audit <空目录> -garden-audit-cave` 检查先登楼再出洞的 3/3 路线。加 `-garden-cave-late` 检查登阶后回楼补齐，加 `-garden-cave-direct` 检查 2/3 直接通关。分别查看日志中的 `CAVE RICE PASSED` 和 `CAVE SPOTLIGHT PASSED`。

## 知鱼桥后山路线

[查看知鱼桥后山路线图](Docs/bridge-trail.png)

走过主桥踩到鱼纹，等东岸石阶铺好。沿白点登上岔台，再选一条路。

- **山脊近路**　从岔台转上山脊，绕到山背。也可以先去东峰望台看桥，再原路下到山脊。
- **柳岸绕行**　从岔台沿北汀下行，经过柳树和背岸低台，沿山背长阶爬回洞前。北汀还有一段横向石阶可转上山脊，柳下可沿石阶回到起点。

两条路在洞前石阶上方汇合。点白点走下斜阶，抵达东峰背岩洞口才进入寻诗径。望台在洞口上方，登上望台不会过关。米粒和望台均为选玩内容。重访时保留鱼趣签，仍需接桥并踩到鱼纹。

[后山路线与镜头](Assets/Scripts/GardenPuzzle.BridgeTrail.cs) 使用原有路面。东岸保留原来的节点 6，洞口是节点 15。[升阶脚本](Assets/Scripts/GardenPuzzle.BridgeStages.cs) 只把北汀岔台的四块石板从水面层移回可走地面。

## 升阶竖琴试听

等翠羽站定、机关停止后，点右上角「試聽」。第一次播放上行滑奏，第二次播放梦幻短奏，之后交替播放。按 M 只控制背景音乐。

四景升阶只播放竖琴。关闭了原先的石板摩擦、敲击、云阶起落和循环风声。泉水录音仅在水乐亭加载，保留靠近池岸、听岩缝泉水的线索。拾米、收集和答题确认音仍然保留。

| 场景 | 上行滑奏 | 梦幻短奏 |
| --- | --- | --- |
| 水乐亭 | 池岸第一段台阶开始铺设 | 瀑后石路折返 |
| 知鱼桥 | 两侧石阶接合前起奏，高音落在山脊成形时 | — |
| 寻诗径 | 方塘边第一段石阶升起 | 诗亭后山转弯的石阶展开 |
| 涵光洞 | — | 第二次拨弦与天光石阶可通行的时刻对齐 |

升阶每次只触发一段竖琴。知鱼桥使用山脊落定时间减去 1.16 秒，涵光洞使用石阶可通行时间减去 1.37 秒。两个时差来自当前音频中高音的位置。若替换音频，请在 [GardenPuzzle.RouteAudio.cs](Assets/Scripts/GardenPuzzle.RouteAudio.cs) 更新时差和试听时长测试。天光移开时琴声渐弱，石阶完全退回后才能再次触发。

两段音效来自 Freesound 的 CC0 公开高品质 MP3 试听文件。修剪尾部、淡出并匹配响度后，离线减速，保留原音高。游戏以原速播放处理后的 44.1 kHz 双声道 PCM，文件存放在 [HuishanAudio](Assets/Resources/HuishanAudio)。

- [oggraphics · 610703](https://freesound.org/people/oggraphics/sounds/610703/) → `HarpGlissando.wav`，取前 2.05 秒，速度为原来的 2/3，成品约 3.04 秒。
- [nathanmanaker · 486952](https://freesound.org/people/nathanmanaker/sounds/486952/) → `HarpFlourish.wav`，取前 2.49 秒，速度为原来的 72%，成品约 3.44 秒。

## 四景铺阶

用 `-garden-fresh-preview -garden-record-from-bridge` 启动 Mac 版本可直接从知鱼桥开始，不录屏，也不写入个人进度。接通白玉扣，过桥踩上鱼纹，观察东岸转台、两岸相接处和山顶。每一段山坡到位后，踏石从上方逐级落下，最后安放石栏。下一段山可以在前一段铺路时升起。知鱼桥这段动画用时约 4.03 秒。

| 场景 | 要检查的地方 |
| --- | --- |
| 水乐亭 | 瀑后的折返路接到小洞短阶。前山三处断桥沿用原机关。 |
| 知鱼桥 | 东岸七级石阶落在草坡上，西岸绕开老柳，背山石径接到东峰洞口。 |
| 寻诗径 | 方塘上方的石阶接到候云处。乘云抵达后，石路从高台向背崖两侧铺开。 |
| 涵光洞 | 右侧檐廊支路和洞外背阶分段铺设。洞内暗阶仍由天光机关控制。 |

[铺阶脚本](Assets/Scripts/GardenPuzzle.Paving.cs) 按原模型的水平踏面临时切分石板，给切口补面。每级的起始时间由 `StoneTime` 按场景坐标计算，[着色器](Assets/GardenData/Shaders/GardenGrowth.shader) 控制落差。完成后恢复原网格和材质，再启用白点和可行走的碰撞面。更换模型或改名后，请复查各段的识别数量、顺序和拐角。知鱼桥的山体分段在 [BridgeTerraces](Assets/Scripts/GardenPuzzle.BridgeStages.cs)，其中的山脊落定时间也用于对齐竖琴高音。

独立的植被生长和石阶出现动画共用 `TrailRevealSpeed`，当前值为 `0.80f`。每级石板的动作、相邻两级的间隔和植被的生长用时都变为原来的 1.25 倍。涵光洞暗阶的显现也随之放慢，光束移开后的隐去速度保持原样。山体、建筑、随地形一起移动的草皮、瀑布、镜头和行走仍用原速。

用 `-garden-audit <空目录> -garden-record-from-bridge -garden-audit-rice` 可单测知鱼桥的拾取特写。检查目录里的分阶段截图，以及日志中的 `RICE TAP PASSED` 和 `RICE SKIP PASSED`。测试先点桥上的米粒，再与守境人对话，解锁西岸的米粒并快速收起第二次特写。

运行 Mac 构建时加上 `-garden-audit <空目录>` 可检查四景通行。日志应出现各段的 `PAVING` 记录和 `GARDEN ALL CHAPTERS PASSED`。单测知鱼桥时另加 `-garden-record-from-bridge -garden-audit-bridge-only`。再用独立的空目录并加上 `-garden-island-revisit` 可验证已有印记时往返过桥，检查 `ISLAND REVISIT PASSED 6`。首次测试走柳岸，重访测试走山脊并往返望台，均应出现 `TRAIL PASSED` 及 `cave=15`。

---

以下保留原工程的玩法和美术说明。文中提到的独立参考包、Blender 原档与演示影片不包含在本仓库中。

Unity 版本為 6000.6.6f1。解壓後在 Unity Hub 加入這個專案目錄，開啟 Assets/Scenes/05 水乐亭.unity 並點擊 Play。專案已儲存四景及建置順序。若要重新建置 Apple 晶片版，使用 Garden 選單的 Build light guide for Mac。

## 知魚橋 · 從魚眼看橋

在 Unity 開啟 `Assets/Scenes/06 知鱼桥.unity` 後按 Play。遊園冊依次記錄三處：橋上與莊子聽完任一問答並結束對話，收錄「濠梁問答」；點主橋斷口的白點，化作小魚看橋底，回橋後收錄「橋下魚影」；點白玉扣接通橋面，過橋踩到東岸的魚紋，收下「魚趣籤」。第一次對話結束才開放兩處入水。西岸臨水臺的隨魚游是選玩路線，不會收錄橋下魚影。

- 右鍵拖曳可以環顧，鬆手後視線回到魚頭正前方。按空格、Esc 或點左下角的返回文字可提早結束，八秒後也會自動返回。站在原地可點「魚的視角」再看一次。
- 回到橋上後點小雞旁的白玉扣，石欄和橋板升起。西岸觀魚是自由探索，不會提前打開機關。
- 魚紋啟動東岸石階。上到岔臺後可走山脊或沿柳岸繞行，在山背下石階抵達洞口，前往尋詩徑。東峰望臺可以往返。
- 在執行中的 Hierarchy 展開「知魚橋 · 池中游魚」下第 4 或第 6 條魚的「小鱼与游动的鳍」。第一人稱時主相機是「魚眼 · 第一人稱」的子物件，局部座標為零。魚眼位置和游姿在 `SpringPuzzleFish.cs`，投影和環顧在 `GardenOrbit.cs`，觸發和返回在 `GardenPuzzle.WaterFish.cs` 與 `GardenPuzzle.ZhiyuLook.cs`。
- 知魚橋的橋身、橋欄和石牌樓保留白玉光暈。兩岸階梯、轉臺、石徑和岸欄使用 `ZhiyuStone.mat`。莊子的 `ZhiyuPaper.mat` 依《知魚幻境・魚視角版》還原為青藍半透紙衣（不透明度 .72、內光 .68、透光色 .65/1/.97），並開啟原有的紙衣內光與衣襬反光；其他守境人不變。`GardenFragments.cs` 恢復斷橋兩側開場即有的漂浮殘構，沒有碰撞，不是收集物。
- Mac 版直接開啟遊戲會從第一景重新開始。以 `-garden-fresh-preview -garden-record-from-bridge` 啟動可直接試玩知魚橋，不改寫遊園冊進度。

## 建築與光色

四景建築都保留原有的低多邊形折面、飛簷、窗櫺和石作。水樂亭與尋詩徑的蘭亭偏暖白，知魚橋與涵光洞的矚新樓偏青白。背光面、檐口和雕刻邊緣使用柔和的白玉高光，建築整體一起生長，知魚橋以外的階梯與沿階欄杆沿用各景原來的材質。

在 `Assets/GardenData` 可編輯五份 `Porcelain` 材質。`Frame` 控制梁柱，`Tile` 控制屋瓦，`Stone` 控制台基及橋面，`Screen` 控制門窗及匾額，`BridgeRail` 控制橋欄及石坊。`Shaders/ArchitectureGlow.shader` 負責折面光色和邊緣柔光，`Assets/Scripts/ArchitectureLook.cs` 保持四景的暖白、青白配色。

Unity 編輯器試玩、自動測試、錄影和帶有 `-garden-mute-music` 的預覽會關閉背景音樂，保留環境音與互動音效。一般開啟 Mac 遊戲時，按 M 可開關音樂，原有的音樂設定保留。

## 第一關 · 水樂亭

### 一 · 池岸

開場只見魚池、低崖與斷階。可直接點荷葉間帶光圈的藍魚，或循白點到岸邊再點魚。只走到岸邊不會開路。

### 二 · 柳徑與水樂亭

藍魚潛入水底，柳徑與水樂亭一起從池岸後方升起。池邊的泉星可自由收集。點石階上方的白點，經轉臺上亭見蘇軾，也可先到左側背坡尋找泉眼。

點對話下方的小箭頭可翻到楹聯「風送岩□潤墨池」。在空格輸入「泉」或點選候選字。答對後收下聲趣籤，亭後石坪上會亮起一個白點。這時後山仍未升起。

### 三 · 瀑布與後山

點亭後的白點，等小雞走到聽泉臺，後山才會隆起，石階沿背坡展開，瀑布落入魚池。循白點下山，點洞口的白光，穿過山洞前往知魚橋。

### 編輯與重播

- 第一關對應 `Assets/Scenes/05 水乐亭.unity`。編輯模式保留完整模型。按 Play 後場景才會切到第一階段。按 R 可重看魚池開場。
- `Assets/Scripts/GardenPuzzle.WaterLayers.cs` 依岩塊及踏步拆分模型和碰撞，並處理第一階段的岸線。執行期間可在 `Garden · real-time island geometry` 下檢視各組模型。
- 在 `GardenPuzzle.WaterReveal.cs` 的 `PrepareGrowth` 中調整各部件的根部、開始時間與生長時長。石階由 `Flight` 指定起點、方向、坡度與速度。載入第一關時由 `PrepareWaterGrowth` 預先計算各部件的頂點資料。柳徑與水樂亭共用一段生長動畫。亭基、欄杆、梁柱、屋頂及蘇軾都在「水樂亭 · 整亭」下，以同一中心等比長大。可用 `PavilionStart` 與 `PavilionEnd` 調整整亭出現的時間。瀑布與後山在下一段出現。每段完成後恢復原網格及通行路徑。
- `GardenGrowth.shader` 在不透明材質上移動頂點，使用原來的島嶼著色和陰影。水面、水流、收集物和藍魚提示各自保留遊戲中的效果。建築使用 `ArchitectureGlow.shader`，整座亭、橋、蘭亭或樓閣保持完整比例同步出現。
- `SpringPuzzleFish.cs` 讓藍魚和三條朱紅小魚共用魚身、眼睛、魚鰭與尾鰭的立體模型。只有藍魚帶光圈和解謎互動。路面的白點沿用無描邊版本。
- `GardenPuzzle.WaterFish.cs` 管理點魚後的生長動畫。轉臺只供通行與選路。`GardenPuzzle.cs` 中的 `CompleteKeeperDialogue` 在補完楹聯後開放通往聽泉臺的路線。`GardenPuzzle.WaterRear.cs` 中的 `ArriveAtWaterRear` 在小雞抵達聽泉臺時觸發最後一段生長動畫。
- 重訪時保留已收錄的泉星、趣籤和楹聯。已補完楹聯的玩家可略過對話，仍須點魚，循白點上亭，再走到亭後聽泉臺。

## 第二至四關 · 三階段生長

場景檔保留完整模型。按 Play 後，「一」的物件留在原處，「二」和「三」的物件依次出現在各自的分組中。每次重訪都能重看兩段動畫，已收錄的內容不會消失。

| 幻境 | 開場 | 第二階段 | 第三階段 |
| --- | --- | --- | --- |
| 知魚橋 | 西岸、魚池、斷橋和莊子 | 談話後到斷口隨魚游，返回橋面點白玉扣，石坊整座升起，主橋接合 | 過橋踩到魚紋處的白點，升起東岸階梯和背山，繞到東峰背面的洞口離開 |
| 尋詩徑 | 方塘、岩廊和登山徑 | 走到紋樣轉臺，出現竹徑、蘭亭與候雲石坪 | 乘雲落在亭前，背山的折階和小洞展開 |
| 涵光洞 | 雲岸、畫案和汪由敦 | 抵達畫案，右側山徑與矚新樓升起 | 洞道接續展開，補完洞詩後可借天光登階 |

- 共用邏輯在 `Assets/Scripts/GardenPuzzle.IslandStages.cs`。調整 `IslandRise.Grow` 可分別控制山體、階欄、建築與草木的生長時間。建築共用一個基點，從小到大保持比例。每株植物從自己的根部長出。
- 各關的幾何分件和通行條件分別在 `GardenPuzzle.BridgeStages.cs`、`GardenPuzzle.PoemStages.cs` 與 `GardenPuzzle.CaveStages.cs`。繪製和碰撞使用相同的分件規則。生長結束後才開放通行與下一個互動。
- 改模型時保留場景物件名稱。若重新安排位置，請同時檢查分件的世界座標、建築底部的中心以及小雞落腳點。

## 尋詩徑 · 乘雲入亭

在 `Assets/Scenes/07 寻诗径.unity` 按 Play 即可單獨檢視。這一景採用「尋詩徑紅魚版」的岩廊、台階、碰撞網格和兩組山洞。亭下通方塘，下一層的山腰洞通東崖。穿洞時小雞和腳下的影子漸隱，出洞後恢復。單純往返兩個洞口不會觸發詩頁。方塘四尾紅魚的游線在 `SpringPuzzleFish.cs` 的 `channel`，此處的紅魚只供觀賞。

- 在分岔處點水紋，或沿雲紋直達候雲石坪。點選祥雲後，小雞踏上雲背，隨雲從原來的七級梯道升到詩亭門前。雲停穩後小雞走下來，點案前的地面即可把詩頁交給李賀。可點同一朵雲返回，補看另一處景。
- `Assets/Resources/RuyiCloud.bytes` 由提供的「祥云.glb」轉出，保留 732 個三角面、切面法線和頂點色。場景內只有一朵可乘的雲。在 `GardenPuzzle.Poetry.cs` 的 `BuildCloud` 調整大小，`LowerMooring`、`UpperMooring` 設置靠岸點，`RideCloud` 控制起伏與速度。石梯及斜底已從原始地形資料和場景碰撞中移除。
- 最後一段改乘祥雲抵達詩亭側門。帶著其中一頁進亭即可交給李賀，亦可折返尋找另一頁。集齊三粒米並非通關條件。
- 補詩後，點詩亭靠竹林一側的白點可以從側臺前往涵光洞。也可以點另一側的白點，沿背山折階下行，穿過背嵐小洞進入涵光洞。背山鏡頭會跟隨上、下行方向切換，仍可手動旋轉。
- 先探洞時會停在洞口。點外側石階上的白點，翠羽會沿原路回亭，與守境人交談後再選出口。
- 測試兩條路時，以 `-garden-audit <空目錄> -garden-audit-poetry -garden-poetry-route` 開啟遊戲，檢查先補詩再穿洞的路線。換一個空目錄並加上 `-garden-poetry-side`，檢查先探洞、回亭補詩、從側臺離開的路線。兩次都須在日誌看到 `POETRY ENTERED 08`。

## 各景植被

在場景的 Hierarchy 搜尋「園植」能單獨移動、旋轉或縮放每一叢植物。美術網格位於 `Assets/GardenData/Planting`。這些物件只參與繪製與陰影，不新增會擋住行走或點擊的碰撞體。

- 水樂亭池岸種垂柳和芙蕖。池邊的柳樹從開場可見，另一棵樹在點魚後隨柳徑長出。
- 知魚橋有岸柳、荷葉和成群浮萍，保留中央水域供魚群游動。
- 尋詩徑以十四叢竹子、秋色山楓與石縫青苔圍出山徑。每叢六至九竿，五邊竹節配成簇的菱形折葉。四景以低多邊形網格和頂點色呈現植被。
- 涵光洞保留裸岩和洞內暖光。石蕨、岩苔是配合岩洞環境的美術設計。

`Assets/Editor/GardenPlants` 包含植栽建模和放置程式。日常建置會保留已編好的場景。Garden 選單裡的 Rebuild four planting groups 會依照 `GardenPlanting.cs` 重新生成植被，並取代手動調整的園植節點。Blender 原檔與實機效果的對應關係見壓縮包「05 祥雲與場景參考」。

## 四位守境人 · 紙行客

蘇軾、莊子、李賀及汪由敦共用「紙行客」造型，各自保留原有的身分、對話和解謎流程。在場景的 Hierarchy 搜尋「纸行客」即可分別調整站位、朝向及大小。衣襬底部為旋轉中心。蘇軾和李賀會隨整座亭子升起。

原始 GLB 的斗笠、面龐、頸部、立領、長袍與飄帶合在 `Assets/GardenData/PaperWalker.asset`。保留六件原始幾何、頂點色與折面法線。除莊子外的三位角色共用 `PaperWalker.mat`，可調 Paper opacity（紙衣不透明度）、Light inside the paper（內光強度）與 Transmitted light（透光顏色）。`Shaders/PaperWalker.shader` 先定位鏡頭前最近的紙面，再混合背景與內光。青白內光沿紙衣的折面散開，衣襬較亮，面龐和斗笠較實，飄帶更透。

四位角色下的「紙衣 · 內光」與「衣襬 · 石面反光」負責照亮周圍的地面及陳設。亭子升起時燈光會跟著增強。專案中新增的透光與光暈僅在 Unity 中呈現。「04 角色原檔」保留原始 Blender、GLB 和 360 度轉臺影片。

`Assets/Editor/PaperWalker.glb.bytes` 是所提供 GLB 的逐位元組副本。編輯器的 `PaperWalkerImport.cs` 讀取此模型的節點位移及網格格式。選單 Garden 下的 Install paper wanderer in four scenes 會從該副本重新建立網格，並重設四景守境人的位置和燈光。一般建置無需重新安裝。

## 操作

- 水樂亭預設晴翠、知魚橋青玉、尋詩徑金秋、涵光洞藍晶。按 V 或點右上的配色名稱可調整當前幻境，選擇按景分別儲存。
- 點右上「氛圍」或按 F，選原景、薄霧、細雨、流螢。氛圍選擇可跨景保留。
- 用左鍵點選路面。水樂亭與知魚橋也可直接點貼在路面的白色光點，讓小雞沿石階與石廊走向該處。
- 走到機關旁，點選或按住左鍵拖動發亮部件。遊園冊可查看趣籤、觀察記錄、走過路線的詩頁和下一步提示。
- 走近蘇軾或莊子即可對話。點選機械小雞想問的問題，聽完可以接著問。首訪莊子需先聽完至少一題，再用「結束對話」解鎖入水；也可以再點角色重聊。
- 只有水樂亭保留水聲，走近池岸時變響，離開時漸弱。站定後點右上「試聽」可交替播放兩段豎琴。
- 按住滑鼠右鍵拖曳，可以轉動島嶼視角。也可按 Q／E 向兩側轉。點「復位」回到當前位置的引導鏡頭。
- 按 M 或點右上的「音樂」開關背景音樂。
- 按 H 開啟或闔上遊園冊。介面使用隨專案附帶的匯文明朝體 GBK，遊園冊開啟時鏡頭把景物移到右側。點選已到過的景名，再選「回到此景」即可重訪。畫面左下可點選「縮小」「放大」「復位」，也可用滾輪縮放。按 R 回到目前這一景的入口。
- 遊玩期間會保留已收錄的趣籤、詩頁及機關進度。只有用 `-garden-resume` 開啟遊戲時才會讀寫舊存檔。

## 四景

- 水樂亭先點藍魚，讓柳徑和亭子一起升起。上亭找蘇軾補聯，收下聲趣籤，再點亭後的白點。小雞踏上聽泉臺後，瀑布和後山才會出現。沿石階下到洞口，穿洞前往知魚橋。
- 知魚橋先點橋上的白點與莊子對話，再往前走到主橋斷口。抵達時，鏡頭會切到橙魚的雙眼之間。回到橋上後點斷口旁的白玉扣，橋板連同石欄會從水中升起。點對面白點沿主橋過去，在魚紋處收下魚趣籤，沿東岸石階上山。經柳岸或山脊繞到東峰背面，下石階走到洞口。
- 尋詩徑可選方塘或乘雲兩種詩意。兩路共用一朵祥雲。先看水紋會帶方塘頁上亭，直接乘雲則帶回乘雲頁。交給李賀後可原路返回，收齊另一頁。補詩前可到背嵐小洞探路，再點洞外白點回亭。補詩後可從亭側或背嵐小洞進入涵光洞。
- 涵光洞到達石坪後，矚新樓與洞道依次展開。找汪由敦補完洞詩，拖動天光照亮石階。入洞後可回樓拾米，或循光前往止步臺合冊。

四景在岸上採用可旋轉的正交鏡頭，到了候雲石坪、背嵐小洞、畫案與折洞會隨站位切換取景。遠景的三座浮島各自對應其餘三景，由 Assets/Scripts/DistantGardenIslands.cs 配置。關卡物件和光提示由 Assets/Scripts/GardenPuzzle 相關腳本在執行時配置。

每一景均可從入口重看三個階段。遊戲支援用 `-garden-resume` 載入水樂幻境分階段版的遊園存檔。

水樂亭的泉水聲使用玩家選取的 Alex_Jauk 錄音。 [Water Flow Sound](https://pixabay.com/sound-effects/nature-water-flow-sound-200050/)

蘇軾在錢塘水樂洞所記的「自然宮商」，見《蘇米志林》。乾隆在《題惠山園八景・水樂亭》的詩注中引述這段記載。「人間第二泉」用蘇軾遊無錫惠山烹小龍團的詩。遊戲中的相遇和過洞路線是創作。 [蘇米志林](https://www.shidianguji.com/zh/book/HY2266/chapter/1kpah1xd94ht2) · [御製詩五集卷六十六](https://www.shidianguji.com/zh/book/SK3122/chapter/1kg0rxcgl96wj) · [惠山謁錢道人烹小龍團登絕頂望太湖](https://zh.wikisource.org/wiki/惠山謁錢道人烹小龍團登絕頂望太湖)

莊子與惠子的濠梁問答出自《莊子・秋水》。頤和園諧趣園的知魚橋借用了這個典故。遊戲中的升橋機關和魚趣籤是創作。 [《莊子・秋水》](https://ctext.org/zhuangzi/floods-of-autumn/zh) · [北京市公園管理中心《頤和園的一座小院：諧趣園》](https://gygl.beijing.gov.cn/whgy/whgy_wsgc/201912/t20191206_885570.html)
