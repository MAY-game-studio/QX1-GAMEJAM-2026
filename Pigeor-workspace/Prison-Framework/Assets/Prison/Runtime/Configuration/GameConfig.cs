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
        public float buildDuration=60;
        public int correctionTapeCost=5;
        public Vector2 goalCenter=new Vector2(74,19),goalSize=new Vector2(5,6);
        public float fallLimit=-5;
    }
}
