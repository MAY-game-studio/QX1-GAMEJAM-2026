using UnityEngine;
namespace Prison.Runtime
{
    public sealed class GameConfig : ScriptableObject
    {
        public string sandboxScene = "DemoArena";
        public LevelDefinition[] levels = new LevelDefinition[0];
        [Header("Character / grid units")]
        [Min(1)] public float runSpeed = 20;
        [Min(0)] public float crouchSpeed=4;
        [Min(1)] public float acceleration = 60;
        [Min(1)] public float releaseDeceleration = 32;
        [Min(1)] public float crouchBraking = 45;
        [Min(1)] public float airAcceleration = 60;
        [Min(1)] public float airTurnAcceleration=90;
        [Min(1)] public float gravity = 110;
        [Min(1)] public float fallGravityMultiplier = 1.5f;
        [Min(1)] public float minJumpHeight = 6;
        [Min(1)] public float maxJumpHeight = 14;
        [Min(.01f)] public float fullJumpHoldTime = .24f;
        [Tooltip("Legacy sandbox field; main game derives jump velocity from height and gravity.")]
        public float jumpSpeed = 12;
        [Header("Economy / provisional")]
        [Min(0)] public int startingCoins = 10;
        [Min(0)] public int roundIncome = 2;
        [Min(0)] public int goalScore = 1;
        [Header("Placement")]
        [Min(0)] public float manualSpacing = 4.5f;
        // Legacy value retained for serialized compatibility; placement now uses trap areas.
        [HideInInspector] public float placementSpacing = 1.2f;
        public Vector2 spawn = new Vector2(8, 16.03f);
        public Vector2 standingSize=new Vector2(3,4),crouchingSize=new Vector2(3,3);
        public int refreshCost=2,shopSlots=3;
        public float resultDuration=4;
        [InspectorName("失败死亡动作展示（秒）"),Min(.5f)]public float deathPresentationDuration=1.5f;
        [InspectorName("整局回合数（双方各扮演一次）"),Min(1)]public int matchRounds=6;
        [InspectorName("每张地图回合数"),Min(1)]public int roundsPerMap=3;
        [InspectorName("换图后全屏停留（秒）"),Min(0)]public float mapPreviewDuration=2;
        public float buildDuration=60;
        [InspectorName("对局阶段时长（秒）"),Min(1)]public float runDuration=60;
        public int correctionTapeCost=5;
        public Vector2 goalCenter=new Vector2(74,19),goalSize=new Vector2(5,6);
        public float fallLimit=-5;
    }
}
