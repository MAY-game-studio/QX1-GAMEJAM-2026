using UnityEngine;

namespace Prison.Runtime
{
    [System.Serializable]
    public sealed class PlayerParameters
    {
        [Header("角色尺寸（格）")]
        [InspectorName("站立宽 × 高")] public Vector2 standingSize=new Vector2(3,4);
        [InspectorName("蹲下宽 × 高")] public Vector2 crouchingSize=new Vector2(3,3);
        [Header("移动与跳跃")]
        [InspectorName("最大移速"),Min(1)]public float runSpeed=20;
        [InspectorName("蹲姿移动速度"),Min(0)]public float crouchSpeed=4;
        [InspectorName("地面加速度"),Min(1)]public float acceleration=60;
        [InspectorName("松手减速度"),Min(1)]public float releaseDeceleration=32;
        [InspectorName("蹲下刹车减速度"),Min(1)]public float crouchBraking=45;
        [InspectorName("空中加速度"),Min(1)]public float airAcceleration=60;
        [InspectorName("空中反向加速度"),Min(1)]public float airTurnAcceleration=90;
        [InspectorName("重力"),Min(1)]public float gravity=110;
        [InspectorName("下落重力倍率"),Min(1)]public float fallGravityMultiplier=1.5f;
        [InspectorName("短按跳跃高度"),Min(1)]public float minJumpHeight=6;
        [InspectorName("长按跳跃高度"),Min(1)]public float maxJumpHeight=14;
        [InspectorName("满跳按住时间"),Min(.01f)]public float fullJumpHoldTime=.24f;
        [Header("经济与回合（临时规则）")]
        [InspectorName("双方初始金币"),Min(0)]public int startingCoins=10;
        [InspectorName("每回合双方收入"),Min(0)]public int roundIncome=2;
        [InspectorName("每次获胜得分"),Min(0)]public int goalScore=1;
        [InspectorName("刷新一轮价格"),Min(0)]public int refreshCost=2;
        [InspectorName("结算展示时长（秒）"),Min(.5f)]public float resultDuration=4;
        [InspectorName("失败死亡动作展示（秒）"),Min(.5f)]public float deathPresentationDuration=1.5f;
        [InspectorName("整局回合数（双方各扮演一次）"),Min(1)]public int matchRounds=6;
        [InspectorName("每张地图回合数"),Min(1)]public int roundsPerMap=3;
        [InspectorName("换图后全屏停留（秒）"),Min(0)]public float mapPreviewDuration=2;
        [InspectorName("布置阶段时长（秒）"),Min(1)]public float buildDuration=60;
        [InspectorName("对局阶段时长（秒）"),Min(1)]public float runDuration=60;
        [InspectorName("涂改带价格（每回合一次）"),Min(0)]public int correctionTapeCost=5;
        [InspectorName("每轮陷阱选项数"),Range(1,3)]public int shopSlots=3;
        [InspectorName("手操陷阱最小间距"),Min(0)]public float manualSpacing=4.5f;
        [Header("旧地图回退定位（map.json.level 存在时以地图为准）")]
        [InspectorName("出生点（角色脚底）")]public Vector2 spawn=new Vector2(8,16.03f);
        [InspectorName("终点中心")]public Vector2 goalCenter=new Vector2(74,19);
        [InspectorName("终点宽 × 高")]public Vector2 goalSize=new Vector2(5,6);
        [InspectorName("坠落失败高度")]public float fallLimit=-5;
    }
    [DisallowMultipleComponent,AddComponentMenu("Prison/玩家参数配置")]
    public sealed class PlayerConfig:MonoBehaviour
    {
        public PlayerParameters parameters=new PlayerParameters();
        public GameConfig CreateRuntimeConfig()=>ParameterSnapshot.Create<GameConfig>(parameters);
    }
}
