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
        [InspectorName("最大移速"),Min(1)]public float runSpeed=16;
        [InspectorName("地面加速度"),Min(1)]public float acceleration=38;
        [InspectorName("松手减速度"),Min(1)]public float releaseDeceleration=18;
        [InspectorName("蹲下刹车减速度"),Min(1)]public float crouchBraking=45;
        [InspectorName("空中加速度"),Min(1)]public float airAcceleration=22;
        [InspectorName("重力"),Min(1)]public float gravity=64;
        [InspectorName("下落重力倍率"),Min(1)]public float fallGravityMultiplier=1.6f;
        [InspectorName("短按跳跃高度"),Min(1)]public float minJumpHeight=5;
        [InspectorName("长按跳跃高度"),Min(1)]public float maxJumpHeight=8;
        [InspectorName("满跳按住时间"),Min(.01f)]public float fullJumpHoldTime=.24f;
        [Header("经济与回合（临时规则）")]
        [InspectorName("双方初始金币"),Min(0)]public int startingCoins=10;
        [InspectorName("每回合双方收入"),Min(0)]public int roundIncome=2;
        [InspectorName("通关分数"),Min(0)]public int goalScore=1;
        [InspectorName("刷新一轮价格"),Min(0)]public int refreshCost=2;
        [InspectorName("每轮陷阱选项数"),Range(1,3)]public int shopSlots=3;
        [InspectorName("手操陷阱最小间距"),Min(0)]public float manualSpacing=4.5f;
        [Header("map.json 的出生点与终点定位")]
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
