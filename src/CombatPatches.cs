using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace SamuraiArmorPrototype
{
    internal static class CombatPatches
    {
        [ThreadStatic] private static Context Current;
        [ThreadStatic] private static int MaximumHealthChange;

        private sealed class Context
        {
            internal Context Previous;
            internal Player Player;
            internal float Health;
            internal bool Blocked, Parried, Fall;
        }

        private static void Blocked(Humanoid character)
        {
            if (Current != null && Current.Player == character) Current.Blocked = true;
        }

        private static void Parried(Humanoid character)
        {
            if (Current != null && Current.Player == character) Current.Parried = true;
        }

        [HarmonyPatch(typeof(Character), "RPC_Damage")]
        private static class DirectDamage
        {
            private static void Prefix(Character __instance, HitData hit, out Context __state)
            {
                __state = null;
                if (!NetworkState.IsOwner(__instance as Player)) return;
                __state = new Context { Previous = Current, Player = (Player)__instance, Health = __instance.GetHealth(),
                    Fall = hit.m_hitType == HitData.HitType.Fall };
                Current = __state;
            }

            private static void Finalizer(Exception __exception, Context __state)
            {
                if (__state == null) return;
                try
                {
                    if (__exception != null || !__state.Player) return;
                    float lost = __state.Health - __state.Player.GetHealth();
                    if (Plugin.LogCounters.Value && EquipmentState.Read(__state.Player).HasBonuses)
                        Plugin.Log.LogInfo("armor incoming hpLost=" + Math.Max(0f, lost) + " parried=" + __state.Parried + " blocked=" + __state.Blocked + " parryExempt=" + __state.Parried);
                    if (!__state.Parried && lost > Settings.HealthTolerance) NetworkState.Damage(__state.Player, true, __state.Fall);
                    else if (__state.Blocked && !__state.Parried) NetworkState.FullBlock(__state.Player);
                }
                finally { Current = __state.Previous; }
            }
        }

        [HarmonyPatch(typeof(Character), nameof(Character.SetHealth))]
        private static class OtherDamage
        {
            private static void Prefix(Character __instance, out float __state)
                => __state = Current == null && MaximumHealthChange == 0 && NetworkState.IsOwner(__instance as Player) ? __instance.GetHealth() : 0f;

            private static void Postfix(Character __instance, float __state)
            {
                if (__state > 0f && __state - __instance.GetHealth() > Settings.HealthTolerance)
                    NetworkState.Damage((Player)__instance, false);
            }
        }

        [HarmonyPatch(typeof(Character), nameof(Character.SetMaxHealth))]
        private static class MaximumHealth
        {
            private static void Prefix(Character __instance, out float __state)
            {
                __state = NetworkState.IsOwner(__instance as Player) ? __instance.GetHealth() : -1f;
                if (__state >= 0f) MaximumHealthChange++;
            }

            private static void Finalizer(Character __instance, float __state)
            {
                if (__state < 0f) return;
                MaximumHealthChange--;
                float clamped = Math.Max(0f, __state - __instance.GetHealth());
                if (Current != null && Current.Player == __instance) Current.Health -= clamped;
                if (clamped > Settings.HealthTolerance && Plugin.LogCounters.Value && EquipmentState.Read((Player)__instance).HasBonuses)
                    Plugin.Log.LogInfo("armor maximum HP adjustment preserved stacks hpClamped=" + clamped);
            }
        }

        [HarmonyPatch(typeof(Humanoid), "BlockAttack")]
        private static class BlockOutcome
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var code = instructions.ToList();
                var damage = AccessTools.Method(typeof(HitData), nameof(HitData.BlockDamage));
                var perfect = AccessTools.Field(typeof(Humanoid), "m_perfectBlockEffect");
                if (code.Count(i => i.Calls(damage)) != 1 || code.Count(i => i.LoadsField(perfect)) != 1)
                    throw new InvalidOperationException("Installed block outcome anchors differ. Armor block patch cannot be applied safely.");
                foreach (var instruction in code)
                {
                    if (instruction.LoadsField(perfect))
                    {
                        yield return new CodeInstruction(OpCodes.Dup).MoveLabelsFrom(instruction);
                        yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(CombatPatches), nameof(Parried)));
                    }
                    yield return instruction;
                    if (instruction.Calls(damage))
                    {
                        yield return new CodeInstruction(OpCodes.Ldarg_0);
                        yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(CombatPatches), nameof(Blocked)));
                    }
                }
            }
        }

        [HarmonyPatch]
        private static class OutgoingDamage
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                foreach (var type in new[] { typeof(Character), typeof(Destructible), typeof(TreeBase), typeof(TreeLog) })
                    yield return AccessTools.Method(type, "Damage", new[] { typeof(HitData) });
            }

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var code = instructions.ToList();
                var invoke = AccessTools.Method(typeof(ZNetView), nameof(ZNetView.InvokeRPC), new[] { typeof(string), typeof(object[]) });
                if (code.Count(i => i.Calls(invoke)) != 1)
                    throw new InvalidOperationException("Installed damage RPC anchor differs. Armor damage routing cannot be applied safely.");
                foreach (var instruction in code)
                {
                    if (!instruction.Calls(invoke)) { yield return instruction; continue; }
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(NetworkState), nameof(NetworkState.SendDamage))).MoveLabelsFrom(instruction);
                }
            }
        }

        [HarmonyPatch(typeof(Humanoid), "UpdateEquipmentStatusEffects")]
        private static class Equipment
        {
            private static void Postfix(Humanoid __instance)
            {
                if (__instance is Player player)
                {
                    NetworkState.EquipmentChanged(player);
                    if (NetworkState.IsOwner(player)) Immovable.Pump();
                }
            }
        }
    }
}
