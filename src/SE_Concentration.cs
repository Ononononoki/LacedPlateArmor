using UnityEngine;

namespace SamuraiArmorPrototype
{
    public sealed class SE_Concentration : StatusEffect
    {
        public override void Setup(Character character)
        {
            base.Setup(character);
            m_icon = EffectIcons.For("concentration");
        }

        private int Stacks => NetworkState.IsOwner(m_character as Player) && EquipmentState.Read((Player)m_character).Family == ArmorFamily.Storm ? NetworkState.Stacks : 0;

        private int IconStacks, IconMaximum;
        private string IconText;

        public override string GetIconText()
        {
            int stacks = Stacks, maximum = Settings.MaxStacks.Value;
            if (IconText == null || stacks != IconStacks || maximum != IconMaximum)
            {
                IconStacks = stacks;
                IconMaximum = maximum;
                IconText = stacks + "/" + maximum;
            }
            return IconText;
        }

        public override void ModifySkillLevel(Skills.SkillType skill, ref float level)
        {
            if (skill == Skills.SkillType.Swords) level *= CombatRules.Percent(Stacks * Settings.SwordPerStack.Value);
            else if (skill == Skills.SkillType.Blocking) level *= CombatRules.Percent(Stacks * Settings.BlockPerStack.Value);
        }

        public override string GetTooltipString() => string.Format(Localization.instance.Localize("$se_concentration_detail"),
            Stacks, Settings.MaxStacks.Value, Settings.TimerSeconds.Value,
            Settings.SlashPerStack.Value, Settings.SwordPerStack.Value, Settings.BlockPerStack.Value, Settings.AttackSpeedPerStack.Value);
    }

    public sealed class SE_SamuraiFocus : StatusEffect
    {
        public override void Setup(Character character)
        {
            base.Setup(character);
            m_icon = EffectIcons.For("focus");
        }

        private int Stacks => NetworkState.IsOwner(m_character as Player) && EquipmentState.Read((Player)m_character).Family == ArmorFamily.Samurai ? NetworkState.Stacks : 0;
        public override string GetIconText() => Stacks + "/" + Settings.OriginalMaxStacks.Value;
        public override string GetTooltipString() => string.Format(Localization.instance.Localize("$se_samurai_focus_detail"),
            Stacks, Settings.OriginalMaxStacks.Value, Settings.OriginalTimer.Value, Settings.OriginalStackSword.Value);
    }

    public sealed class SE_Bloodbark : StatusEffect
    {
        public override void Setup(Character character)
        {
            base.Setup(character);
            m_icon = EffectIcons.For("bloodbone");
        }

        public override string GetTooltipString() => string.Format(Localization.instance.Localize("$se_bloodbark_detail"), Settings.EarlySetSlashBonus.Value);
    }
}
