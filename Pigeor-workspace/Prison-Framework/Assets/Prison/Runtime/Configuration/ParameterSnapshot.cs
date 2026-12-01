using System.Reflection;
using UnityEngine;

namespace Prison.Runtime
{
    // Prefab parameters are the only authored source. Existing gameplay consumes
    // disposable runtime snapshots, never a second set of editable assets.
    public static class ParameterSnapshot
    {
        public static void CopyFields(object source,object target)
        {
            foreach(var field in target.GetType().GetFields(BindingFlags.Instance|BindingFlags.Public))
            {
                var input=source.GetType().GetField(field.Name,BindingFlags.Instance|BindingFlags.Public);
                if(input!=null&&input.FieldType==field.FieldType)field.SetValue(target,input.GetValue(source));
            }
        }
        public static T Create<T>(object source)where T:ScriptableObject
        {var result=ScriptableObject.CreateInstance<T>();CopyFields(source,result);return result;}
    }
}
