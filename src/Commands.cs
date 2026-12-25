using System;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;

namespace SamuraiArmorPrototype
{
    internal static class Commands
    {
        internal static void Register(ConfigFile file)
        {
            new Terminal.ConsoleCommand("samuraiarmor", "samuraiarmor status | items | reload", args =>
            {
                string action = args.Length > 1 ? args[1].ToLowerInvariant() : "status";
                if (action == "reload")
                {
                    if (ZNet.instance && !ZNet.instance.IsServer())
                    {
                        args.Context.AddString("Reload armor configuration on the host or server. Clients receive synchronized settings.");
                        return;
                    }
                    try { file.Reload(); args.Context.AddString("Armor configuration reloaded. Values and recipes refresh on the next update."); }
                    catch (Exception error) { args.Context.AddString("Armor reload failed. " + error.Message); }
                    return;
                }
                if (action == "items")
                {
                    foreach (var item in PrototypeData.Items)
                        args.Context.AddString(item.Prefab + " | " + item.Slot + " | " + Settings.Armor[item.Prefab].Value + " armor");
                    return;
                }
                var player = Player.m_localPlayer;
                if (!NetworkState.IsOwner(player)) { args.Context.AddString("Load a world before inspecting equipped armor."); return; }
                var equipment = EquipmentState.Read(player);
                args.Context.AddString("Samurai armor " + PrototypeData.Version + " | set " + (string.IsNullOrEmpty(equipment.Set) ? "none" : equipment.Set));
                var visual = player.GetComponentInChildren<VisEquipment>();
                if (visual)
                {
                    var fields = Traverse.Create(visual);
                    var selected = fields.Field("m_chestItem").GetValue<int>();
                    var attached = fields.Field("m_currentChestItemHash").GetValue<int>();
                    var instances = fields.Field("m_chestItemInstances").GetValue<System.Collections.Generic.List<UnityEngine.GameObject>>();
                    args.Context.AddString($"Chest equipped hash {equipment.Body} | visual selected {selected} | attached {attached} | instances {instances?.Count(item => item) ?? 0}");
                    var camera = UnityEngine.Camera.main;
                    if (camera) args.Context.AddString($"Camera near plane {camera.nearClipPlane:0.000} m");
                    if (instances != null)
                    {
                        foreach (var instance in instances.Where(item => item))
                        {
                            var skin = instance.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>(true);
                            if (skin) args.Context.AddString($"Chest renderer visible {skin.isVisible} | enabled {skin.enabled} | shadows {skin.shadowCastingMode} | bounds {skin.bounds.size}");
                        }
                    }
                }
                if (equipment.Family == ArmorFamily.Flametal)
                    args.Context.AddString("Immovable " + (Immovable.Active ? "active " + Immovable.Remaining.ToString("0.0") + "/" + Immovable.Maximum.ToString("0.0") : "charging") +
                        " | stationary " + Immovable.Stationary.ToString("0.00") + "/" + Settings.ImmovableStationarySeconds.Value + " s | movement grace " + Immovable.GraceRemaining.ToString("0.00") + " s. No Focus stacks.");
                else args.Context.AddString("Stacks " + NetworkState.Stacks + "/" + Settings.Maximum(equipment.Family) + " | timer " + NetworkState.Elapsed.ToString("0.00") + "/" + Settings.Interval(equipment.Family).ToString("0.00") + " s");
                args.Context.AddString("Effective Sword " + player.GetSkillLevel(Skills.SkillType.Swords) + " | Block " + player.GetSkillLevel(Skills.SkillType.Blocking) + " | attack animation multiplier " + AttackSpeed.Factor(player).ToString("0.00"));
                args.Context.AddString("Damage bonuses are applied by the host/server. Cosmetic slots do not count as equipped armor.");
            });
        }
    }
}
