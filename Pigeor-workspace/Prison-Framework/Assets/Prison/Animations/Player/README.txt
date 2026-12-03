角色 Animator（player(2).zip 版）

Player.controller：双击在 Animator 窗口查看状态与转换。
Idle：待机5帧，6fps循环。
Run：跑步5帧，10fps循环，RunRate参数按当前水平速度调整播放速度。
Jump：跳跃1帧，上升与下落共用。
Crouch：蹲下4帧，8fps循环，蹲姿慢行沿用此状态。
Dizzy：眩晕4帧，8fps循环，对应泡泡困住。
Die：死亡15帧，12fps单次播放，结束后保持末帧。

参数由 RunnerAnimationView 驱动：Grounded、Moving、Crouching、Captured、Dead、RunRate。
死亡、眩晕、蹲下、空中、跑步、待机依次按条件切换。所有转换立即响应，死亡状态保持到下一回合。
Animator位于 RunnerCharacter.prefab，并已挂在 DemoArena 的 Runner 下。
角色脚底统一对齐，待机轮廓对应3×4；蹲下采用素材姿态与现有3×3碰撞箱。向左行动自动翻转。暂停冻结动画；换回合重置为待机和默认朝向。

素材：Assets/Prison/Art/PlayerV2。
新版死亡图集56700×1890超出Unity直接读取范围，按3780×1890网格无损拆为15张PNG，完整保留所有帧和透明通道。原始大图保存在 Tools/ArtSources/PlayerV2/DieSheet.png，源压缩包为用户提供的player(2).zip。
其余图集由Unity Sprite Importer直接切片。六组素材共34帧。
重新生成入口：Prison > Player > Prepare Animator。该入口会重建动画曲线、状态转换和场景挂载；手动调整动画后请直接保存相关资产。
