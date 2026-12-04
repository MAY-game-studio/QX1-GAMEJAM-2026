using UnityEngine;
namespace Prison.Runtime
{
    public enum TrapCategory { [InspectorName("固定式")] Fixed, [InspectorName("自动式")] Automatic, [InspectorName("手操式")] Manual }
    public enum TrapPlacementKind
    {
        [InspectorName("自由放置")] Free,
        [InspectorName("贴地面")] Floor,
        [InspectorName("贴天花板")] Ceiling,
        [InspectorName("贴左侧墙面")] LeftWall,
        [InspectorName("贴右侧墙面")] RightWall
    }
    [System.Serializable]
    public struct TrapArea
    {
        [InspectorName("宽 × 高（格）")] public Vector2 size;
        [InspectorName("中心相对安装点偏移（格）")] public Vector2 offset;
        public TrapArea(Vector2 size, Vector2 offset) { this.size = size; this.offset = offset; }
        public Rect At(Vector2 anchor) => new Rect(anchor + offset - size * .5f, size);
        public bool IsEmpty => size==Vector2.zero && Finite(offset.x) && Finite(offset.y);
        public bool IsValid => size.x > 0 && size.y > 0 && Finite(size.x) && Finite(size.y) && Finite(offset.x) && Finite(offset.y);
        private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    }
    public sealed class TrapDefinition : ScriptableObject
    {
        [Header("基本信息")]
        [InspectorName("名称")] public string displayName;
        [InspectorName("类别")] public TrapCategory category;
        [InspectorName("游戏实体预制体")] public TrapActor prefab;
        [InspectorName("价格"), Min(0)] public int cost = 3;
        [Header("1 · 本身碰撞箱（初始状态 / 橡皮为下落实体）")]
        [InspectorName("碰撞箱")] public TrapArea collisionArea = new TrapArea(Vector2.one, Vector2.zero);
        [Header("2 · 摆放判定面积（检测墙体与已有陷阱占地）")]
        [InspectorName("摆放检测框")] public TrapArea placementArea = new TrapArea(Vector2.one, Vector2.zero);
        [Header("3 · 占地面积（放置后为后续陷阱保留）")]
        [InspectorName("占地框")] public TrapArea footprintArea = new TrapArea(Vector2.one, Vector2.zero);
        [Header("额外安装要求")]
        [InspectorName("安装方式")]
        public TrapPlacementKind placement = TrapPlacementKind.Free;
        [InspectorName("所需平整支撑长度"), Min(.1f)] public float supportWidth = 1;
        [InspectorName("橡皮支架高度"), Min(.1f)] public float supportHeight = 3;
        [Header("显示")]
        [InspectorName("图标")] public Sprite icon;
        [InspectorName("说明"), TextArea] public string description;
        [Header("机关行为")]
        [InspectorName("铅笔最大高度"), Min(.1f)] public float extendedHeight = 9;
        [InspectorName("铅笔回收时间"), Min(.01f)] public float retractTime = 1.6f;
        [InspectorName("黑洞持续吸引时间"),Min(.1f)] public float attractionDuration=2;
        [InspectorName("黑洞牵引宽 × 高")] public Vector2 influenceSize = new Vector2(9,9);
        [InspectorName("落石加速度"), Min(1)] public float fallAcceleration = 48;
        [InspectorName("作用半径"), Min(.1f)] public float radius = 2;
        [InspectorName("自动感应半径"), Min(.1f)] public float senseRadius = 2.4f;
        [InspectorName("激活延迟 / 铅笔伸出时间"), Min(.01f)] public float delay = .9f;
        [InspectorName("冷却时间"), Min(.1f)] public float cooldown = 1.8f;
        [InspectorName("牵引 / 推力"), Min(0)] public float force = 42;
        [InspectorName("作用距离"), Min(.1f)] public float range = 5;
        [Header("双面胶与摆锤")]
        [InspectorName("地面移速倍率"),Range(.05f,1)]public float slowMultiplier=.35f;
        [InspectorName("最短绳长（挂点到本体中心）"),Min(.1f)]public float ropeMinLength=4;
        [InspectorName("最长绳长（挂点到本体中心）"),Min(.1f)]public float ropeMaxLength=6;
        [InspectorName("最大摆角"),Range(0,75)]public float swingAngle=35;
        [InspectorName("完整摆动周期（秒）"),Min(.1f)]public float swingPeriod=2.6f;
        [Header("方向与泡泡机关")]
        [InspectorName("支持四向旋转")] public bool directional;
        [InspectorName("喷口偏移（初始朝右）")] public Vector2 muzzleOffset=new Vector2(1.2f,0);
        [InspectorName("泡泡发射间隔"),Min(.03f)] public float projectileInterval=2;
        [InspectorName("泡泡速度"),Min(.1f)] public float projectileSpeed=8;
        [InspectorName("泡泡存活时间"),Min(.01f)] public float projectileLifetime=2;
        [InspectorName("泡泡半径"),Min(.05f)] public float bubbleRadius=.55f;
        [InspectorName("困住角色时长"),Min(.01f)] public float captureDuration=1.25f;
        [InspectorName("汽水持续喷射时间"),Min(.01f)] public float burstDuration=1.2f;

        // Retained only so old serialized assets can be migrated without losing their geometry.
        [HideInInspector] public Vector2 placementSize = Vector2.one;
        [HideInInspector] public Vector2 clearanceSize = Vector2.zero;
        [HideInInspector] public int geometryVersion;
    }
}
