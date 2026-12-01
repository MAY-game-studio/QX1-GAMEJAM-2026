using UnityEditor;
namespace Prison.Editor { public static class PaperTrapReferenceRepair { [MenuItem("Prison/Config/Validate Configs")] public static void Repair()=>TrapConfigSetup.Validate(); } }
