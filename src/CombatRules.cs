using System;

namespace SamuraiArmorPrototype
{
    internal enum ArmorFamily { None, Samurai, Bloodbark, Storm, Flametal }
    internal enum ArmorEvent { Pulse, Equipment, DirectDamage, OtherDamage, FullBlock }

    internal sealed class ConcentrationState
    {
        internal int Stacks;
        internal double Elapsed;

        internal void Reset() { Stacks = 0; Elapsed = 0; }

        internal void Advance(double seconds, double interval, int maximum)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds <= 0) return;
            interval = Math.Max(0.1, interval);
            maximum = Math.Max(0, maximum);
            Stacks = Math.Max(0, Math.Min(Stacks, maximum));
            Elapsed += seconds;
            if (Elapsed < interval) return;
            int gains = (int)Math.Min(maximum, Math.Floor(Elapsed / interval));
            Stacks = Math.Min(maximum, Stacks + gains);
            Elapsed %= interval;
        }

        internal void Apply(ArmorEvent reason, ArmorFamily family, bool loseOne)
        {
            if (reason == ArmorEvent.Equipment || reason == ArmorEvent.DirectDamage ||
                reason == ArmorEvent.OtherDamage && family == ArmorFamily.Samurai) Reset();
            else if (reason == ArmorEvent.FullBlock && family == ArmorFamily.Storm && loseOne)
                Stacks = Math.Max(0, Stacks - 1);
        }
    }

    internal static class CombatRules
    {
        internal static float Percent(float value) => 1f + Math.Max(0f, value) / 100f;

        internal static float SwordBonus(ArmorFamily family, int originalPieces, int stacks, float coat, float perStack)
            => ((originalPieces & 2) != 0 ? coat : 0f) + (family == ArmorFamily.Samurai ? stacks * perStack : 0f);

        internal static float SlashBonus(ArmorFamily family, int stacks, float early, float storm)
            => family == ArmorFamily.Bloodbark ? early : family == ArmorFamily.Storm ? stacks * storm : 0f;

        internal static float AttackSpeed(ArmorFamily family, int originalPieces, int stacks, float boots, float storm, Skills.SkillType skill)
            => skill == Skills.SkillType.Swords ? Percent(((originalPieces & 4) != 0 ? boots : 0f) + (family == ArmorFamily.Storm ? stacks * storm : 0f)) : 1f;

        internal static bool AcceptSender(long sender, long owner, bool characterMatches)
            => sender != 0 && sender == owner && characterMatches;
    }

    internal sealed class ImmovableState
    {
        internal double Stationary, Moving;
        internal bool Activate, Remove;
        private bool WasShield;

        internal void Reset()
        {
            Stationary = Moving = 0;
            Activate = Remove = WasShield = false;
        }

        internal void Advance(double seconds, bool equipped, bool moving, bool shield, bool foreignShield, double charge, double grace)
        {
            Activate = Remove = false;
            if (!equipped || foreignShield)
            {
                Reset();
                Remove = shield;
                return;
            }
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0) return;
            if (WasShield && !shield) Stationary = 0;
            WasShield = shield;
            if (shield)
            {
                Stationary = 0;
                Moving = moving ? Moving + seconds : 0;
                if (moving && Moving >= grace) { Reset(); Remove = true; }
                return;
            }
            Moving = 0;
            Stationary = moving ? 0 : Stationary + seconds;
            if (Stationary >= charge) { Stationary = 0; Activate = true; }
        }
    }
}
