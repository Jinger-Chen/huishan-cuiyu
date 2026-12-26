// Only complete building elements use the porcelain finish. Plinths are
// separate meshes from the stair flights and their approach balustrades.
// The pavilion's own platform keeps its original material: the 台明石础与围廊铺地
// floor it stands on, and the 正景 mesh that carries the outer stone slab and
// its balustrade. Both read as part of the rock garden rather than as
// porcelain architecture, so they are left alone.
public static class ArchitectureLook
{
    public enum Part { Frame, Tile, Stone, Screen, BridgeRail }
    public const string ShaderName = "Huishan/Architecture Glow";
    public static string Asset(Part part) => $"Assets/GardenData/Porcelain{part}.mat";

    public static Part? Identify(string label) => label switch
    {
        "Solid | 02 外檐青柱与内檐红柱" or "Solid | 03 檐下梁枋与椽头" or
        "Solid | 兰亭｜圆柱、柱础与彩梁" or "Solid | 02 廊柱、梁枋与檐廊" => Part.Frame,
        "Solid | 05 灰筒瓦卷棚歇山" or "Solid | 兰亭｜灰筒瓦、翼角和四脊攒尖" or
        "Solid | 04 卷棚歇山与筒瓦" => Part.Tile,
        "Solid | 06 建筑 · 知鱼石桥" or
        "Solid | 兰亭｜阶条石与铺墁" or "Solid | 01 两层石台与高处接面" or
        "Solid | 瞩新楼｜原型三间二进二层" or "天光 · 原石階" => Part.Stone,
        "Solid | 04 楣子栏槛与隔扇" or "Solid | 06 朱板山花与匾额" or
        "Solid | 兰亭｜井字天花、坐凳与诗碑" or "Solid | 03 明间门与后退槛窗" => Part.Screen,
        "Solid | 06｜知鱼桥石栏与石牌楼" => Part.BridgeRail,
        _ => null
    };

    public const string ShoreStone = "Assets/GardenData/ZhiyuStone.mat";
    public static bool IsShoreStone(string label) => label is
        "Solid | 06 新建｜东峰背岩小洞" or
        "Solid | 06 新建｜知鱼桥背岸三段回游石阶" or
        "Solid | 06 新路径 · 北汀与临池台阶" or
        "Solid | 06 精修｜背坡岩床与石台收边" or
        "Solid | 06 路径 · 两岸石径" or
        "Solid | 06｜北汀回游与柳荫" or
        "Solid | 06｜知鱼桥东岸叠阶与回转台" or
        "Solid | 06｜统一尺度石阶" or
        "Solid | 石阶、转台与外侧石栏.001" or
        "Solid | 西岸｜四折石级与观鱼短阶" or
        "Solid | 西岸｜透孔栏与临水开口";

    public static bool IsZhiyuGlow(string label) =>
        label == "Solid | 06 建筑 · 知鱼石桥" ||
        label == "Solid | 06｜知鱼桥石栏与石牌楼";
}
