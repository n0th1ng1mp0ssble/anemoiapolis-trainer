using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnemoiaTrainer
{
    /// <summary>All localised strings. Add a key to both tables when extending.</summary>
    internal static class L
    {
        public static bool English;

        private static readonly Dictionary<string, string> Zh = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> En = new Dictionary<string, string>();

        private static void Add(string key, string zh, string en)
        {
            Zh[key] = zh;
            En[key] = en;
        }

        static L()
        {
            Add("title", "Anemoiapolis 修改器", "Anemoiapolis Trainer");
            Add("close", "关闭", "close");
            Add("hud", "F1 菜单  F2 HUD  F3 穿墙  F8 复制  F10 混乱  F12 主菜单  (字母键 M/F/G/N 也可用)",
                        "F1 menu  F2 HUD  F3 noclip  F8 clone  F10 chaos  F12 main menu  (M/F/G/N also work)");
            Add("scene", "场景", "Scene");
            Add("player", "玩家", "Player");
            Add("pos", "位置", "Pos");
            Add("lan", "语言", "Lang");
            Add("save", "保存设置", "Save");
            Add("reset", "全部重置", "Reset all");
            Add("notfound", "未找到", "not found");

            // tabs
            Add("tab.move", "移动", "Move");
            Add("tab.light", "光源", "Light");
            Add("tab.gfx", "画面", "Video");
            Add("tab.spawn", "放置", "Spawn");
            Add("tab.scene", "场景", "Levels");
            Add("tab.fun", "趣味", "Fun");

            // movement
            Add("noclip.on", "开启穿墙/飞行 (F3)", "Enable noclip/fly (F3)");
            Add("noclip.off", "关闭穿墙/飞行 (F3)", "Disable noclip/fly (F3)");
            Add("fly.aim", "飞到准星前方", "Fly to crosshair");
            Add("speed", "移动速度", "Move speed");
            Add("speed.apply", "应用速度", "Apply speed");
            Add("flyspeed", "飞行速度", "Fly speed");
            Add("gravity", "重力", "Gravity");
            Add("gravity.apply", "应用重力", "Apply gravity");
            Add("gravity.zero", "重力归零（漂浮）", "Zero gravity (float)");
            Add("pos.save", "记录位置 (P)", "Save pos (P)");
            Add("pos.load", "回到位置 (O)", "Load pos (O)");
            Add("tp8", "向前传送 8m (Insert)", "Teleport 8m (Insert)");
            Add("tp30", "向前传送 30m (Home)", "Teleport 30m (Home)");
            Add("up", "上升 1.5m (PgUp)", "Up 1.5m (PgUp)");
            Add("down", "下降 1.5m (PgDn)", "Down 1.5m (PgDn)");
            Add("noclip.hint", "穿墙中：WASD 平移 / Q 上升 / E 下降 / Shift 加速",
                              "Noclip: WASD move / Q up / E down / Shift boost");

            // light
            Add("light.count", "场景光源", "Scene lights");
            Add("light.placed", "已放置", "placed");
            Add("light.override", "覆盖所有光源颜色/强度", "Override all light colour/intensity");
            Add("light.intensity", "光强倍率", "Intensity");
            Add("light.red", "红", "Red");
            Add("light.green", "绿", "Green");
            Add("light.blue", "蓝", "Blue");
            Add("light.color", "当前颜色", "Colour");
            Add("light.newpower", "新光源强度", "New light power");
            Add("light.point", "放置点光源 (K)", "Spawn point light (K)");
            Add("light.spot", "放置聚光灯", "Spawn spot light");
            Add("light.follow", "随身光源 (J)", "Follow light (J)");
            Add("light.clear", "清除放置 (End)", "Clear spawned (End)");
            Add("light.off", "关闭场景光源", "Disable scene lights");
            Add("light.on", "恢复场景光源", "Enable scene lights");
            Add("light.ambient", "环境光强度", "Ambient");
            Add("light.applyamb", "应用环境光", "Apply ambient");
            Add("light.fog", "雾密度", "Fog density");
            Add("light.applyfog", "应用雾", "Apply fog");

            // graphics
            Add("gfx.fov", "视野 FOV", "Field of view");
            Add("gfx.fovoverride", "启用 FOV 覆盖", "Override FOV");
            Add("gfx.fovreset", "恢复默认 FOV", "Reset FOV");
            Add("gfx.far", "远裁剪面", "Far clip");
            Add("gfx.scale", "渲染缩放", "Render scale");
            Add("gfx.scaleapply", "应用渲染缩放", "Apply render scale");
            Add("gfx.fps", "帧率上限", "FPS cap");
            Add("gfx.unlimited", "不限", "unlimited");
            Add("gfx.vsync", "垂直同步", "V-Sync");
            Add("gfx.shadows", "阴影", "Shadows");
            Add("gfx.aa", "抗锯齿", "Anti-aliasing");
            Add("gfx.aa0", "关", "Off");
            Add("gfx.apply", "应用画面设置", "Apply video settings");

            // spawn
            Add("spawn.count", "已放置", "Placed");
            Add("spawn.aim", "准星目标", "Crosshair target");
            Add("spawn.refresh", "刷新准星目标", "Refresh target");
            Add("spawn.none", "无", "none");
            Add("spawn.scale", "比例", "Scale");
            Add("spawn.freeze", "复制时禁用游戏逻辑", "Freeze logic on clones");
            Add("spawn.cube", "立方体", "Cube");
            Add("spawn.sphere", "球体", "Sphere");
            Add("spawn.cylinder", "圆柱", "Cylinder");
            Add("spawn.clone", "复制瞄准的物体 (G)", "Clone target (G)");
            Add("spawn.props", "场景素材", "Scene props");
            Add("spawn.noprops", "（当前场景没有可召唤的素材）", "(no props in this scene)");
            Add("spawn.rot", "旋转 90°", "Rotate 90°");
            Add("spawn.big", "放大 1.2x", "Scale 1.2x");
            Add("spawn.small", "缩小 0.8x", "Scale 0.8x");
            Add("spawn.del", "删除上一个 (B)", "Delete last (B)");
            Add("spawn.delaim", "删除瞄准物", "Delete target");
            Add("spawn.clear", "全部清除 (Del)", "Clear all (Del)");

            // scenes
            Add("lvl.current", "当前场景", "Current level");
            Add("lvl.status", "状态", "Status");
            Add("lvl.rescan", "重新扫描", "Rescan");
            Add("lvl.prev", "上一关", "Previous");
            Add("lvl.next", "下一关", "Next");
            Add("lvl.menu", "回主菜单 (N)", "Main menu (N)");
            Add("lvl.filter", "筛选", "Filter");
            Add("lvl.list", "场景列表（点击直接进入）", "Levels (click to load)");
            Add("lvl.empty", "（没有匹配的场景）", "(no matching levels)");

            // fun
            Add("fun.timescale", "时间缩放", "Time scale");
            Add("fun.applytime", "应用时间缩放", "Apply time scale");
            Add("fun.normaltime", "恢复正常时间", "Reset time");
            Add("fun.ghost", "幽灵 AI", "Ghost AI");
            Add("fun.aggr", "攻击性", "Aggression");
            Add("fun.minspeed", "最低速度", "Min speed");
            Add("fun.turn", "转向速度", "Turn speed");
            Add("fun.dist", "追击距离", "Chase distance");
            Add("fun.rubber", "橡皮筋距离", "Rubber band");
            Add("fun.apply", "应用幽灵参数", "Apply ghost params");
            Add("fun.freeze", "冻结幽灵", "Freeze ghosts");
            Add("fun.summon", "召唤幽灵", "Summon ghost");
            Add("fun.grapple", "抓钩射程", "Grapple range");
            Add("fun.applygrapple", "应用抓钩", "Apply grapple");
            Add("fun.launchforce", "发射力度", "Launch force");
            Add("fun.launch", "把自己发射出去", "Launch yourself");
            Add("fun.fire", "发射 8 发子弹", "Fire 8 shots");
            Add("fun.spray", "散射 30 发", "Spray 30");
            Add("fun.ragdoll", "所有物体物理化", "Physicalise all");
            Add("fun.unragdoll", "撤销物理化", "Undo physicalise");
            Add("fun.explode", "爆炸", "Explode");
            Add("fun.flood", "注水到 1.5m", "Flood to 1.5m");
            Add("fun.drain", "排空到 0", "Drain");
            Add("fun.inspect", "查看瞄准物", "Inspect target");
            Add("fun.chaos", "混乱模式 (H)", "Chaos mode (H)");
        }

        public static string T(string key)
        {
            var table = English ? En : Zh;
            string v;
            if (table.TryGetValue(key, out v)) return v;
            return Zh.TryGetValue(key, out v) ? v : key;
        }
    }
}
