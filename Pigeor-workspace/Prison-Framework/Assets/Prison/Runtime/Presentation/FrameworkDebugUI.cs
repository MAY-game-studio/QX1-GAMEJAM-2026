using Prison.Core;
using UnityEngine;
namespace Prison.Runtime
{
    // Development UI only. Runtime services and actors do not depend on this view.
    public sealed class FrameworkDebugUI : MonoBehaviour
    {
        private GameBootstrap game;
        private int selection, rotation;
        private string notice;
        private Font font;
        private readonly Vector2[] directions = { Vector2.right, Vector2.up, Vector2.left, Vector2.down };
        private void Awake() { game = GetComponent<GameBootstrap>(); font = GameFont.Main; }
        private void OnGUI()
        {
            if (game.Session == null) return;
            GUI.skin.font = font; GUI.skin.label.fontSize = 16; GUI.skin.button.fontSize = 16;
            GUILayout.BeginArea(new Rect(20, 16, Mathf.Min(Screen.width - 40, 900), 170), GUI.skin.box);
            GUILayout.Label("画地为牢 / Framework Sandbox · " + game.Session.Phase);
            GUILayout.Label("角色 P" + game.Session.Runner + "：A/D 移动  W 跳跃  S 加速下落   |   陷阱 P" + game.Session.Trapper + "：SPACE   |   ESC 暂停");
            if (game.Scenes.IsLoading) GUILayout.Label("正在加载场景…");
            else Controls();
            if (!string.IsNullOrEmpty(game.Error)) GUILayout.Label(game.Error);
            if (!string.IsNullOrEmpty(notice)) GUILayout.Label(notice);
            GUILayout.EndArea();
            if (game.Arena != null && game.Session.IsRunning && game.Settings.showDebug)
            {
                var actor = game.Arena.Traps.NearestManual(game.Arena.Runner.transform.position);
                if (actor != null)
                {
                    Vector3 p = Camera.main.WorldToScreenPoint(actor.transform.position);
                    GUI.Label(new Rect(p.x - 70, Screen.height - p.y - 38, 200, 32), actor.CooldownRemaining > 0 ? "最近 / 冷却 " + actor.CooldownRemaining.ToString("0.0") : "最近 / SPACE");
                }
            }
            if (game.CanBuild && game.Arena != null) Placement();
        }
        private void Controls()
        {
            var session = game.Session;
            switch (session.Phase)
            {
                case RoundPhase.MainMenu:
                    if (ButtonHover.LayoutButton("打开 Sandbox")) game.OpenSandbox();
                    GUILayout.BeginHorizontal(); GUILayout.Label("主音量", GUILayout.Width(80));
                    game.Settings.masterVolume = GUILayout.HorizontalSlider(game.Settings.masterVolume, 0, 1); game.ApplySettings();
                    if (ButtonHover.LayoutButton("保存设置", GUILayout.Width(120))) game.SaveSettings(); GUILayout.EndHorizontal();
                    break;
                case RoundPhase.Build:
                    GUILayout.BeginHorizontal();
                    var definitions = game.Catalog.definitions;
                    for (int i = 0; i < definitions.Length; i++) if (ButtonHover.LayoutButton((i == selection ? "● " : "") + definitions[i].displayName)) selection = i;
                    if (ButtonHover.LayoutButton("方向 " + new[] { "→", "↑", "←", "↓" }[rotation])) rotation = (rotation + 1) % 4;
                    if (ButtonHover.LayoutButton("准备")) session.Ready(); GUILayout.EndHorizontal();
                    GUILayout.Label("平台上方点击布置；右键删除。框架不限制布置次数，不定义比赛胜负。");
                    break;
                case RoundPhase.Ready:
                    GUILayout.BeginHorizontal(); if (ButtonHover.LayoutButton("双方就绪，开始")) session.StartAttempt(); if (ButtonHover.LayoutButton("返回布置")) session.CancelReady(); GUILayout.EndHorizontal(); break;
                case RoundPhase.Run:
                    GUILayout.Label("尝试 " + session.Attempts + " / " + game.Arena.Seconds.ToString("0.0") + "s"); break;
                case RoundPhase.Pause:
                    if (ButtonHover.LayoutButton("继续")) session.TogglePause(); break;
                case RoundPhase.Result:
                    GUILayout.Label("本次结果：" + session.LastResult?.Outcome + "（不等于比赛胜负）");
                    GUILayout.BeginHorizontal(); if (ButtonHover.LayoutButton("重试")) session.StartAttempt(); if (ButtonHover.LayoutButton("继续布置")) session.BeginBuild(); if (ButtonHover.LayoutButton("手动换边")) session.SwapRoles(); if (ButtonHover.LayoutButton("主菜单")) session.ReturnToMenu(); GUILayout.EndHorizontal(); break;
            }
        }
        private void Placement()
        {
            if (Event.current.mousePosition.y < 200 || Camera.main == null || game.Catalog.definitions.Length == 0) return;
            selection = Mathf.Clamp(selection, 0, game.Catalog.definitions.Length - 1);
            Vector3 world = Camera.main.ScreenToWorldPoint(new Vector3(UnityEngine.Input.mousePosition.x, UnityEngine.Input.mousePosition.y, -Camera.main.transform.position.z));
            RaycastHit2D support = Physics2D.Raycast((Vector2)world + Vector2.up * .6f, Vector2.down, 1.5f, 1 << 9);
            Vector2 point = support.point + Vector2.up * .45f;
            var definition = game.Catalog.definitions[selection];
            string reason = "靠近平台表面放置";
            bool valid = support.collider != null && point.x >= 5 && point.x <= 41;
            if (valid && Physics2D.OverlapBox(point, Vector2.one * .8f, 0, 1 << 9)) { valid = false; reason = "不能嵌入地形"; }
            if (valid) valid = game.Arena.Traps.CanPlace(definition, point, game.Config.placementSpacing, game.Config.manualSpacing, out reason);
            GUI.color = valid ? Color.green : Color.red;
            GUI.Box(new Rect(Event.current.mousePosition.x + 12, Event.current.mousePosition.y, 240, 30), valid ? "可放置" : reason); GUI.color = Color.white;
            if (Event.current.type != EventType.MouseDown) return;
            if (Event.current.button == 0 && valid) { game.Arena.Traps.Place(definition, point, directions[rotation], game.Config); notice = definition.displayName + " 已放置"; Event.current.Use(); }
            else if (Event.current.button == 1) { game.Arena.Traps.RemoveNearest(world); Event.current.Use(); }
        }
    }
}
