using Prison.Runtime;
using UnityEditor;
using UnityEngine;

namespace Prison.Editor
{
    [CustomPropertyDrawer(typeof(TrapArea))]
    public sealed class TrapAreaDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property,GUIContent label)
            => EditorGUIUtility.singleLineHeight*3+6;
        public override void OnGUI(Rect position,SerializedProperty property,GUIContent label)
        {
            EditorGUI.BeginProperty(position,label,property);
            var row=new Rect(position.x,position.y,position.width,EditorGUIUtility.singleLineHeight);
            EditorGUI.LabelField(row,label,EditorStyles.boldLabel);
            EditorGUI.indentLevel++;
            row.y+=EditorGUIUtility.singleLineHeight+2;
            EditorGUI.PropertyField(row,property.FindPropertyRelative("size"),new GUIContent("宽 × 高（格）"));
            row.y+=EditorGUIUtility.singleLineHeight+2;
            EditorGUI.PropertyField(row,property.FindPropertyRelative("offset"),new GUIContent("中心偏移（X / Y）"));
            EditorGUI.indentLevel--;
            EditorGUI.EndProperty();
        }
    }


    [CustomEditor(typeof(TrapConfig))]
    public sealed class TrapConfigEditor:UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var data=((TrapConfig)target).parameters;
            EditorGUILayout.HelpBox(data.prefab is BlackHoleTrap?"黑洞的吸力与范围支持 Play 中即时调试，并保存到本 Prefab。其他参数停止 Play 后修改。":"参数直接保存在本 Prefab。停止 Play 后修改，重新开始游戏生效。单位为地图格；偏移 X 向右、Y 向上。",MessageType.Info);
            using(new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            {
                serializedObject.Update();
                var root=serializedObject.FindProperty("parameters");
                foreach(var name in new[]{"displayName","category","prefab","cost","collisionArea","placementArea","footprintArea","placement"})
                    using(new EditorGUI.DisabledScope(data.prefab is AdhesiveTapeTrap&&name=="collisionArea"))Draw(root,name);
                if(data.placement!=TrapPlacementKind.Free||data.prefab is TapePendulumTrap)Draw(root,"supportWidth");
                if(data.prefab is EraserDropTrap)Draw(root,"supportHeight");
                Draw(root,"icon");Draw(root,"description");
                if(data.prefab is DirectionalTrapActor)
                {
                    foreach(var name in new[]{"directional","muzzleOffset","projectileInterval","projectileSpeed","projectileLifetime","bubbleRadius"})Draw(root,name);
                    if(data.prefab is BubbleGunTrap){Draw(root,"delay");Draw(root,"captureDuration");}
                    else{Draw(root,"burstDuration");Draw(root,"cooldown");EditorGUILayout.PropertyField(root.FindPropertyRelative("force"),new GUIContent("单泡泡推动速度"));}
                }
                else if(data.prefab is PencilTrap)foreach(var name in new[]{"extendedHeight","delay","retractTime","cooldown"})Draw(root,name);
                else if(data.prefab is BlackHoleTrap){Draw(root,"attractionDuration");Draw(root,"cooldown");}
                else if(data.prefab is EraserDropTrap)Draw(root,"fallAcceleration");
                else if(data.prefab is AdhesiveTapeTrap)Draw(root,"slowMultiplier");
                else if(data.prefab is TapePendulumTrap)foreach(var name in new[]{"ropeMinLength","ropeMaxLength","swingAngle","swingPeriod"})Draw(root,name);
                else foreach(var name in new[]{"radius","senseRadius","delay","cooldown","force","range"})Draw(root,name);
                serializedObject.ApplyModifiedProperties();
            }
            if(data.prefab is BlackHoleTrap)
            {
                EditorGUILayout.Space();EditorGUILayout.LabelField("黑洞牵引（Play 中即时生效）",EditorStyles.boldLabel);
                serializedObject.Update();var root=serializedObject.FindProperty("parameters");
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.PropertyField(root.FindPropertyRelative("force"),new GUIContent("牵引加速度（格/秒²）","0 为无牵引；数值越大牵引越强。中心只牵引，不致死。"));
                EditorGUILayout.PropertyField(root.FindPropertyRelative("influenceSize"),new GUIContent("牵引范围（宽 × 高）"));
                if(EditorGUI.EndChangeCheck())
                {
                    var force=root.FindPropertyRelative("force");force.floatValue=Mathf.Max(0,force.floatValue);
                    var area=root.FindPropertyRelative("influenceSize");area.vector2Value=new Vector2(Mathf.Max(.1f,area.vector2Value.x),Mathf.Max(.1f,area.vector2Value.y));
                    serializedObject.ApplyModifiedProperties();var current=((TrapConfig)target).parameters;
                    if(EditorApplication.isPlaying&&GameBootstrap.Instance!=null)GameBootstrap.Instance.TuneBlackHoles(current.force,current.influenceSize);
                }
                else serializedObject.ApplyModifiedProperties();
            }
            if((!data.collisionArea.IsValid&&!(data.prefab is AdhesiveTapeTrap&&data.collisionArea.IsEmpty))||!data.placementArea.IsValid||!data.footprintArea.IsValid)EditorGUILayout.HelpBox("区域宽高必须为正数。",MessageType.Error);
            if(data.prefab is AdhesiveTapeTrap)EditorGUILayout.HelpBox("双面胶碰撞框为0，不阻挡角色；接触减速区域使用占地框，需贴地。",MessageType.None);
            if(data.prefab is TapePendulumTrap)EditorGUILayout.HelpBox("放置位置是摆锤静止时的本体中心。上方需"+data.ropeMinLength.ToString("0.#")+"～"+data.ropeMaxLength.ToString("0.#")+"格内的天花板；实际摆放与占地范围会包含绳子及完整摆动路径，可通过摆角和绳长调整。",MessageType.None);
            EditorGUILayout.HelpBox("橙：初始碰撞箱；绿：摆放检测；蓝：占地。摆放检测不能与墙体或已有陷阱占地重叠。",MessageType.None);
        }
        private static void Draw(SerializedProperty root,string name)=>EditorGUILayout.PropertyField(root.FindPropertyRelative(name),true);
    }
    [CustomEditor(typeof(PlayerConfig))]
    public sealed class PlayerConfigEditor:UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("玩家参数与当前回合规则集中保存在本 Prefab。地图墙体读取同目录 map.json；修改后重新开始游戏生效。",MessageType.Info);
            using(new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            {
                serializedObject.Update();
                var iterator=serializedObject.FindProperty("parameters").Copy();var end=iterator.GetEndProperty();
                bool enter=true;
                while(iterator.NextVisible(enter)&&!SerializedProperty.EqualContents(iterator,end)){EditorGUILayout.PropertyField(iterator,true);enter=false;}
                serializedObject.ApplyModifiedProperties();
            }
        }
    }
}
