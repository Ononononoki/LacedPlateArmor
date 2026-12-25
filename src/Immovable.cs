using System;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace SamuraiArmorPrototype
{
    internal static class Immovable
    {
        internal const string ShieldName = "SE_ImmovableShield";
        private static readonly int ShieldHash = ShieldName.GetStableHashCode();
        private static readonly AccessTools.FieldRef<SE_Shield, float> Absorbed = AccessTools.FieldRefAccess<SE_Shield, float>("m_damage");
        private static readonly AccessTools.FieldRef<SE_Shield, float> Capacity = AccessTools.FieldRefAccess<SE_Shield, float>("m_totalAbsorbDamage");
        private static readonly AccessTools.FieldRef<StatusEffect, int> NameHash = AccessTools.FieldRefAccess<StatusEffect, int>("m_nameHash");
        private static readonly ImmovableState State = new ImmovableState();
        private static Player Owner;
        private static double LastTime;
        private static bool OtherShield;
        private static bool Tracking;
        private static bool Registered;
        internal static float Remaining { get; private set; }
        internal static float Maximum { get; private set; }
        internal static bool Active { get; private set; }
        internal static double Stationary => State.Stationary;
        internal static double GraceRemaining => Math.Max(0, Settings.ImmovableMovementGraceSeconds.Value - State.Moving);

        internal static SE_Shield CreateTemplate(SE_Shield source)
        {
            var shield = UnityEngine.Object.Instantiate(source);
            shield.name = ShieldName;
            NameHash(shield) = 0;
            shield.m_name = "$se_immovable";
            shield.m_icon = EffectIcons.For("immovable");
            shield.m_hidden = true;
            shield.m_ttl = 0;
            shield.m_ttlPerItemLevel = 0;
            shield.m_absorbDamage = 0;
            shield.m_absorbDamageWorldLevel = 0;
            shield.m_absorbDamagePerSkillLevel = 0;
            shield.m_levelUpSkillOnBreak = Skills.SkillType.None;
            shield.m_levelUpSkillFactor = 0;
            shield.m_startEffects = new EffectList();
            shield.m_hitEffects = new EffectList();
            shield.m_breakEffects = new EffectList();
            shield.m_stopEffects = new EffectList();
            return shield;
        }

        internal static void Register()
        {
            var source = PrefabManager.Cache.GetPrefab<SE_Shield>("Staff_shield");
            if (!source) throw new InvalidOperationException("Native Staff_shield SE_Shield is unavailable for Immovable");
            if (!ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(CreateTemplate(source), false)))
                throw new InvalidOperationException("Native Immovable shield registration rejected");
            Registered = true;
        }

        private static void Remove(Player player)
        {
            ImmovableVisual.Publish(player, false);
            if (player && NetworkState.IsOwner(player)) player.GetSEMan().RemoveStatusEffect(ShieldHash);
            State.Reset();
            Active = false;
            Remaining = Maximum = 0;
        }

        internal static void Pump()
        {
            if (!Registered) return;
            var player = Player.m_localPlayer;
            if (Owner != player)
            {
                Remove(Owner);
                Owner = player;
                LastTime = Time.timeAsDouble;
                OtherShield = false;
                Tracking = true;
            }
            if (ReferenceEquals(player, null)) return;
            bool flametal = EquipmentState.Read(player).Family == ArmorFamily.Flametal;
            if (!flametal && !Tracking)
            {
                LastTime = Time.timeAsDouble;
                return;
            }
            if (!NetworkState.IsOwner(player)) return;
            double now = Time.timeAsDouble;
            double seconds = Math.Max(0, now - LastTime);
            LastTime = now;
            var effects = player.GetSEMan();
            var shield = effects.GetStatusEffect(ShieldHash) as SE_Shield;
            bool equipped = flametal && !player.IsDead();
            bool foreign = equipped && effects.GetStatusEffects().Exists(effect => effect is SE_Shield && effect.NameHash() != ShieldHash);
            bool moving = equipped && (player.GetMoveDir().sqrMagnitude > 0f || player.InDodge());
            bool before = Active;
            State.Advance(seconds, equipped, moving, shield, foreign, Settings.ImmovableStationarySeconds.Value, Settings.ImmovableMovementGraceSeconds.Value);
            if (State.Remove)
            {
                effects.RemoveStatusEffect(ShieldHash);
                shield = null;
                if (Plugin.LogCounters.Value) Plugin.Log.LogInfo("immovable shield removed reason=" + (!equipped ? "set removed or death" : foreign ? "native external shield" : "movement grace expired"));
            }
            if (State.Activate)
            {
                shield = effects.AddStatusEffect(ShieldHash) as SE_Shield;
                if (shield)
                {
                    shield.m_absorbDamage = player.GetMaxHealth() * Settings.ImmovableShieldHealthPercent.Value / 100f;
                    shield.SetLevel(0, 0);
                    if (Plugin.LogCounters.Value) Plugin.Log.LogInfo("immovable shield activated capacity=" + shield.m_absorbDamage + " maxHP=" + player.GetMaxHealth());
                }
            }
            Active = shield;
            Tracking = equipped || shield;
            ImmovableVisual.Publish(player, Active);
            Maximum = shield ? Capacity(shield) : 0;
            Remaining = shield ? Math.Max(0, Maximum - Absorbed(shield)) : 0;
            if (Plugin.LogCounters.Value && before && !Active && !State.Remove) Plugin.Log.LogInfo("immovable native shield broke. stationary recharge restarted");
            if (Plugin.LogCounters.Value && foreign && !OtherShield) Plugin.Log.LogInfo("immovable waits for the external native shield without replacing it");
            OtherShield = foreign;
        }
    }

    public sealed class SE_Immovable : StatusEffect
    {
        public override string GetIconText()
            => Immovable.Active ? Math.Ceiling(Immovable.Remaining).ToString() : Math.Ceiling(Math.Max(0, Settings.ImmovableStationarySeconds.Value - Immovable.Stationary)) + "s";

        public override string GetTooltipString() => string.Format(Localization.instance.Localize("$se_immovable_detail"),
            Settings.ImmovableStationarySeconds.Value, Settings.ImmovableShieldHealthPercent.Value, Settings.ImmovableMovementGraceSeconds.Value,
            Immovable.Active ? Immovable.Remaining : 0, Immovable.Active ? Immovable.Maximum : 0);
    }
}
