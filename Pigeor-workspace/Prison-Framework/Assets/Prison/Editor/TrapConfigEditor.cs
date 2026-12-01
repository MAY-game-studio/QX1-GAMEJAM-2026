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
            EditorGUILayout.HelpBox("参数直接保存在本 Prefab。停止 Play 后修改，重新开始游戏生效。单位为地图格；偏移 X 向右、Y 向上。",MessageType.Info);
            using(new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            {
                serializedObject.Update();
                var root=serializedObject.FindProperty("parameters");
                foreach(var name in new[]{"displayName","category","prefab","cost","collisionArea","placementArea","footprintArea","placement"})Draw(root,name);
                if(data.placement!=TrapPlacementKind.Free)Draw(root,"supportWidth");
                if(data.prefab is EraserDropTrap)Draw(root,"supportHeight");
                Draw(root,"icon");Draw(root,"description");
                if(data.prefab is PencilTrap)foreach(var name in new[]{"extendedHeight","delay","retractTime","cooldown"})Draw(root,name);
                else if(data.prefab is BlackHoleTrap){Draw(root,"influenceSize");Draw(root,"force");}
                else if(data.prefab is EraserDropTrap)Draw(root,"fallAcceleration");
                else foreach(var name in new[]{"radius","senseRadius","delay","cooldown","force","range"})Draw(root,name);
                serializedObject.ApplyModifiedProperties();
            }
            if(!data.collisionArea.IsValid||!data.placementArea.IsValid||!data.footprintArea.IsValid)EditorGUILayout.HelpBox("区域宽高必须为正数。",MessageType.Error);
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
