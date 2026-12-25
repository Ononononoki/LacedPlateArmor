using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BepInEx.Configuration;
using Jotunn.Managers;
using Jotunn.Utils;

namespace SamuraiArmorPrototype
{
    internal static class Settings
    {
        internal static ConfigEntry<int> MaxStacks, OriginalMaxStacks;
        internal const int ActiveArmorStyle = 2;
        internal static ConfigEntry<float> TimerSeconds, SlashPerStack, SwordPerStack, BlockPerStack, AttackSpeedPerStack;
        internal static ConfigEntry<float> EarlySetSlashBonus, OriginalMove, OriginalSword, FlametalSword, OriginalSpeed, OriginalStackSword, OriginalTimer;
        internal static ConfigEntry<bool> LoseOneStackOnNonPerfectFullBlock, ResetOnFallDamage, BloodbarkTestRecipe;
        internal static ConfigEntry<string> BearMaterial;
        internal static ConfigEntry<float> Durability;
        internal static ConfigEntry<float> StormMovementPenalty, SteelMovementPenalty, BloodboneMovementPenalty;
        internal static ConfigEntry<float> ImmovableStationarySeconds, ImmovableShieldHealthPercent, ImmovableMovementGraceSeconds, FlametalMovementPenalty;
        internal static readonly Dictionary<string, ConfigEntry<float>> Armor = new Dictionary<string, ConfigEntry<float>>();
        internal static readonly Dictionary<string, ConfigEntry<string>> Recipes = new Dictionary<string, ConfigEntry<string>>();
        internal static Action Changed;
        private static ConfigFile File;
        private static readonly ConfigurationManagerAttributes Sync = new ConfigurationManagerAttributes { IsAdminOnly = true };
        internal const float NetworkPulseSeconds = 0.2f;
        internal const int MaximumPacketBytes = 16384;
        internal const float HealthTolerance = 0.0001f;

        internal static void Bind(ConfigFile file)
        {
            File = file;
            MaxStacks = Bind("Storm", "MaxStacks", 3, "Maximum Concentration stacks.", new AcceptableValueRange<int>(1, 20));
            TimerSeconds = Number("Storm", "TimerSeconds", 4f, "Seconds per stack while the full set is equipped, including rest and idle.", 0.1f, 120f);
            SlashPerStack = Number("Storm", "SlashPerStack", 7f, "Slash damage percent per stack.");
            SwordPerStack = Number("Storm", "SwordPerStack", 5f, "Effective Sword skill percent per stack, without changing saved skill levels.");
            BlockPerStack = Number("Storm", "BlockPerStack", 5f, "Effective Block skill percent per stack, without changing saved skill levels.");
            AttackSpeedPerStack = Number("Storm", "AttackSpeedPerStack", PrototypeData.StormAttackSpeedPerStack, "Sword attack animation speed percent per stack.");
            LoseOneStackOnNonPerfectFullBlock = Bind("Storm", "LoseOneStackOnNonPerfectFullBlock", true, "A regular full block loses one stack without restarting the timer.");
            ResetOnFallDamage = Bind("Storm", "ResetOnFallDamage", true, "Actual fall HP damage resets Concentration.");
            EarlySetSlashBonus = Number("Bloodbark", "EarlySetSlashBonus", 20f, "Slash damage percent with all three Bloodbark pieces.");
            BearMaterial = Bind("Bloodbark", "BearMaterial", PrototypeData.DefaultBearMaterial, "Exact hide material prefab. BjornHide is vanilla Bear Hide, verified in the installed assets. BearPelt is not the native prefab name.");
            BloodbarkTestRecipe = Bind("Bloodbark", "UseTestRecipeWhenBearMissing", false, "Optional explicit fallback to one DeerHide per piece when the selected hide is missing. Off by default, so invalid materials produce a clear error.");
            OriginalMove = Number("Samurai", "HeadbandMovementPercent", PrototypeData.HeadbandMovementPercent, "Movement speed bonus from the steel headband. Flametal kabuto has no movement bonus.");
            OriginalSword = Number("Samurai", "CoatSwordDamagePercent", PrototypeData.SteelCoatSwordDamagePercent, "Sword damage bonus from a steel coat.");
            FlametalSword = Number("Samurai", "FlametalCoatSwordDamagePercent", PrototypeData.FlametalCoatSwordDamagePercent, "Sword damage bonus from a flametal cuirass, including mixed outfits.");
            OriginalSpeed = Number("Samurai", "BootsAttackSpeedPercent", PrototypeData.BootsAttackSpeedPercent, "Sword attack animation speed bonus from original leg armor.");
            OriginalStackSword = Number("Samurai", "SwordDamagePerStack", 5f, "Full steel set sword damage percent per Focus stack. Adds to the coat bonus. Flametal has no Focus.");
            OriginalTimer = Number("Samurai", "TimerSeconds", 4f, "Undamaged seconds per steel Focus stack, including idle and rest.", 0.1f, 120f);
            OriginalMaxStacks = Bind("Samurai", "MaxStacks", 3, "Maximum steel Focus stacks.", new AcceptableValueRange<int>(1, 20));
            Durability = Number("Items", "Durability", PrototypeData.Durability, "Maximum durability for test armor. Cape-slot scarves have the same durability.", 1f, 2000f);
            StormMovementPenalty = Number("Storm", "MovementPenaltyPercent", 5f, "Total movement penalty, split equally between coat and boots. The helmet has no movement modifier.", 0f, 50f);
            SteelMovementPenalty = Number("Samurai", "MovementPenaltyPercent", PrototypeData.SteelMovementPenaltyPercent, "Total movement penalty from the steel coat and boots.", 0f, 50f);
            BloodboneMovementPenalty = Number("Bloodbark", "MovementPenaltyPercent", PrototypeData.BloodboneMovementPenaltyPercent, "Total movement penalty from the wrap and boots.", 0f, 50f);
            ImmovableStationarySeconds = Number("Immovable", "StationarySeconds", PrototypeData.ImmovableStationarySeconds, "Continuous seconds without movement input to gain or regain the native shield.", 0.1f, 120f);
            ImmovableShieldHealthPercent = Number("Immovable", "ShieldMaxHealthPercent", PrototypeData.ImmovableShieldHealthPercent, "Native shield capacity as a percentage of maximum HP at activation. An active shield is never refilled.", 0.1f, 200f);
            ImmovableMovementGraceSeconds = Number("Immovable", "MovementGraceSeconds", PrototypeData.ImmovableMovementGraceSeconds, "Seconds the shield remains while moving. Stopping cancels expiration without restoring capacity.", 0.1f, 120f);
            FlametalMovementPenalty = Number("Immovable", "MovementPenaltyPercent", PrototypeData.FlametalMovementPenaltyPercent, "Total movement penalty split between flametal chest and legs. The kabuto has no movement modifier.", 0f, 50f);
            foreach (var item in PrototypeData.Items)
            {
                Armor[item.Prefab] = Number("Armor", item.Prefab, item.Armor, "Armor at quality one.", 0f, 200f);
                Recipes[item.Prefab] = Bind("Recipes", item.Prefab, RecipeText(item),
                    "Comma-separated prefab:amount entries. Add :upgrade after the craft amount to override the amount per quality upgrade.");
            }
            MigrateBalance(file);
            MigrateSteelRecipes(file);
            File.SettingChanged += (s, e) => Changed?.Invoke();
            SynchronizationManager.OnConfigurationSynchronized += (s, e) => Changed?.Invoke();
        }

        private static ConfigEntry<T> Bind<T>(string section, string key, T value, string description, AcceptableValueBase range = null)
            => File.Bind(section, key, value, new ConfigDescription(description, range, Sync));

        private static ConfigEntry<float> Number(string section, string key, float value, string description, float minimum = 0f, float maximum = 200f)
            => Bind(section, key, value, description, new AcceptableValueRange<float>(minimum, maximum));

        internal static string ArtVariant(string variant) => $"style{ActiveArmorStyle}_{variant}";

        private static string RecipeText(ItemDefinition item) => string.Join(",", item.Materials.Select(m =>
            m.Prefab + ":" + m.Amount + (m.AmountPerLevel > 0 ? ":" + m.AmountPerLevel : "")));

        private static void MigrateBalance(ConfigFile file)
        {
            var applied = file.Bind("Migrations", "ArmorBalance1058", false, "Whether the legacy armor and recipe defaults have been updated.");
            if (applied.Value) return;
            foreach (var item in PrototypeData.Items)
            {
                var armor = Armor[item.Prefab];
                var recipe = Recipes[item.Prefab];
                if (armor.Value == item.LegacyArmor) armor.Value = item.Armor;
                if (recipe.Value == item.LegacyRecipe) recipe.Value = RecipeText(item);
            }
            if (OriginalMove.Value == 5f) OriginalMove.Value = PrototypeData.HeadbandMovementPercent;
            if (FlametalMovementPenalty.Value == 10f) FlametalMovementPenalty.Value = PrototypeData.FlametalMovementPenaltyPercent;
            applied.Value = true;
        }

        private static void MigrateSteelRecipes(ConfigFile file)
        {
            var applied = file.Bind("Migrations", "SteelRecipes1059", false, "Whether the 10.5.8 steel recipes and movement defaults have been updated.");
            if (applied.Value) return;
            foreach (var item in PrototypeData.Items.Where(item => item.SetName == "SamuraiSteelSet"))
            {
                var iron = item.Materials.First(material => material.Prefab == "Iron");
                var linen = item.Materials.First(material => material.Prefab == "LinenThread");
                var recipe = Recipes[item.Prefab];
                if (recipe.Value == $"Iron:12:{iron.AmountPerLevel},LinenThread:{linen.Amount}:{linen.AmountPerLevel}")
                    recipe.Value = RecipeText(item);
            }
            if (SteelMovementPenalty.Value == 14f) SteelMovementPenalty.Value = PrototypeData.SteelMovementPenaltyPercent;
            if (FlametalMovementPenalty.Value == 16f) FlametalMovementPenalty.Value = PrototypeData.FlametalMovementPenaltyPercent;
            applied.Value = true;
        }

        internal static MaterialRequirement[] Requirements(ItemDefinition item)
        {
            var result = new List<MaterialRequirement>();
            foreach (var part in Recipes[item.Prefab].Value.Split(','))
            {
                var pieces = part.Trim().Split(':');
                int perLevel = 0;
                if (pieces.Length < 2 || pieces.Length > 3 || string.IsNullOrWhiteSpace(pieces[0]) ||
                    !int.TryParse(pieces[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int amount) || amount <= 0 ||
                    (pieces.Length == 3 && (!int.TryParse(pieces[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out perLevel) || perLevel < 0)))
                    throw new InvalidOperationException("Invalid recipe for " + item.Prefab + " near " + part);
                string name = pieces[0].Trim();
                if (pieces.Length == 2) perLevel = item.Materials.FirstOrDefault(m => m.Prefab == name)?.AmountPerLevel ?? 0;
                if (name == PrototypeData.FutureBearMaterial || name == PrototypeData.DefaultBearMaterial) name = BearMaterial.Value.Trim();
                var prefab = PrefabManager.Instance.GetPrefab(name);
                if (!prefab)
                {
                    if (item.SetName == "BloodbarkSet" && name == BearMaterial.Value.Trim() && BloodbarkTestRecipe.Value)
                    {
                        Plugin.Log.LogWarning("Intended Bloodbark material '" + name + "' is missing. EXPLICIT TEST RECIPE enabled for " + item.Prefab + ": 1 DeerHide. No substitute was selected for the real recipe.");
                        return new[] { new MaterialRequirement { Prefab = "DeerHide", Amount = 1, AmountPerLevel = 1 } };
                    }
                    throw new InvalidOperationException("Missing exact recipe material '" + name + "' for " + item.Prefab);
                }
                if (!prefab.GetComponent<ItemDrop>()) throw new InvalidOperationException("Recipe prefab '" + name + "' is not an inventory item.");
                if (result.Any(m => m.Prefab == name)) throw new InvalidOperationException("Duplicate recipe material " + name);
                result.Add(new MaterialRequirement { Prefab = name, Amount = amount, AmountPerLevel = perLevel });
            }
            if (result.Count == 0) throw new InvalidOperationException("Empty recipe for " + item.Prefab);
            if (item.SetName != null && result.All(m => m.AmountPerLevel == 0))
                foreach (var material in result) material.AmountPerLevel = Math.Max(1, material.Amount / 2);
            return result.ToArray();
        }

        internal static float MovementModifier(ItemDefinition item)
        {
            if (item.Slot == ItemDrop.ItemData.ItemType.Helmet)
                return item.SetName == "SamuraiSteelSet" ? OriginalMove.Value / 100f : 0f;
            switch (item.SetName)
            {
                case "SamuraiSteelSet": return -SteelMovementPenalty.Value / 200f;
                case "SamuraiFlametalSet": return -FlametalMovementPenalty.Value / 200f;
                case "BloodbarkSet": return -BloodboneMovementPenalty.Value / 200f;
                case "ApproachingStormSet": return -StormMovementPenalty.Value / 200f;
                default: return item.ExtraMovementModifier;
            }
        }

        internal static double Interval(ArmorFamily family) => family == ArmorFamily.Samurai ? OriginalTimer.Value : TimerSeconds.Value;
        internal static int Maximum(ArmorFamily family) => family == ArmorFamily.Samurai ? OriginalMaxStacks.Value : MaxStacks.Value;
        internal static float CoatSword(EquipmentState equipment) => equipment.FlametalCoat ? FlametalSword.Value : OriginalSword.Value;
    }
}
