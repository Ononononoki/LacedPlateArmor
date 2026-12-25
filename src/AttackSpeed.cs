using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SamuraiArmorPrototype
{
    internal static class AttackSpeed
    {
        private static readonly AccessTools.FieldRef<CharacterAnimEvent, Character> Character = AccessTools.FieldRefAccess<CharacterAnimEvent, Character>("m_character");
        private static readonly AccessTools.FieldRef<CharacterAnimEvent, Animator> Animator = AccessTools.FieldRefAccess<CharacterAnimEvent, Animator>("m_animator");
        private static readonly AccessTools.FieldRef<CharacterAnimEvent, float> Pause = AccessTools.FieldRefAccess<CharacterAnimEvent, float>("m_pauseTimer");
        private static readonly AccessTools.FieldRef<CharacterAnimEvent, float> PauseSpeed = AccessTools.FieldRefAccess<CharacterAnimEvent, float>("m_pauseSpeed");
        private static Animator Owned;
        private static float BaseSpeed, WrittenSpeed;
        private static bool Written;
        private const float Tolerance = 0.0005f;

        internal static void Restore(Animator animator, bool paused, ref float pauseSpeed)
        {
            if (Written && Owned == animator && animator)
            {
                if (paused && Math.Abs(pauseSpeed - WrittenSpeed) <= Tolerance) pauseSpeed = BaseSpeed;
                if (Math.Abs(animator.speed - WrittenSpeed) <= Tolerance) animator.speed = BaseSpeed;
            }
            Written = false;
            Owned = null;
        }

        internal static void Write(Animator animator, float factor)
        {
            if (!animator || factor <= 1f || animator.speed <= 0f) return;
            Owned = animator;
            BaseSpeed = animator.speed;
            WrittenSpeed = BaseSpeed * factor;
            animator.speed = WrittenSpeed;
            Written = true;
        }

        internal static float Factor(Player player)
        {
            if (!NetworkState.IsOwner(player) || player.IsDead()) return 1f;
            return Factor(player, EquipmentState.Read(player));
        }

        private static float Factor(Player player, EquipmentState equipment)
        {
            var weapon = player.GetCurrentWeapon();
            return CombatRules.AttackSpeed(equipment.Family, equipment.OriginalPieces, NetworkState.Stacks,
                Settings.OriginalSpeed.Value, Settings.AttackSpeedPerStack.Value, weapon?.m_shared?.m_skillType ?? Skills.SkillType.None);
        }

        private static bool Attacking(Animator animator)
        {
            if (!animator || !animator.isInitialized) return false;
            for (int layer = 0; layer < animator.layerCount; layer++)
            {
                if (layer > 0 && animator.GetLayerWeight(layer) <= 0f) continue;
                if (animator.GetCurrentAnimatorStateInfo(layer).IsTag("attack") || animator.IsInTransition(layer) && animator.GetNextAnimatorStateInfo(layer).IsTag("attack")) return true;
            }
            return false;
        }

        [HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.CustomFixedUpdate))]
        private static class Animation
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix(CharacterAnimEvent __instance)
            {
                if (!Written) return;
                var local = Player.m_localPlayer;
                if (ReferenceEquals(local, null) || !ReferenceEquals(Character(__instance), local)) return;
                var animator = Animator(__instance);
                float pauseSpeed = PauseSpeed(__instance);
                Restore(animator, Pause(__instance) > 0f, ref pauseSpeed);
                PauseSpeed(__instance) = pauseSpeed;
            }

            [HarmonyAfter("onononoki.Iaido_Katana")]
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(CharacterAnimEvent __instance)
            {
                var player = Player.m_localPlayer;
                if (ReferenceEquals(player, null) || !ReferenceEquals(Character(__instance), player)) return;
                var equipment = EquipmentState.Read(player);
                if (!equipment.HasSpeedBonus || !NetworkState.IsOwner(player) || player.IsDead() || Pause(__instance) > 0f) return;
                var animator = Animator(__instance);
                if (Attacking(animator)) Write(animator, Factor(player, equipment));
            }
        }

        internal static void IntegrateKatana(Harmony harmony)
        {
            var type = AccessTools.TypeByName("Iaido_Katana.SwingWarp");
            if (type == null) return;
            var step = AccessTools.Method(type, "Step", new[] { typeof(Player), typeof(Animator), typeof(float), typeof(bool) });
            if (step == null) throw new InvalidOperationException("Installed katana swing timing API differs from the inspected source.");
            harmony.Patch(step, prefix: new HarmonyMethod(typeof(AttackSpeed), nameof(KatanaStep)));
            Plugin.Log.LogInfo("optional katana swing clock integration enabled");
        }

        private static void KatanaStep(Player player, ref float dt, bool paused)
        {
            if (paused || ReferenceEquals(player, null) || !ReferenceEquals(player, Player.m_localPlayer)) return;
            var equipment = EquipmentState.Read(player);
            if (equipment.HasSpeedBonus && NetworkState.IsOwner(player) && !player.IsDead()) dt *= Factor(player, equipment);
        }
    }
}
