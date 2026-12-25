using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;

namespace SamuraiArmorPrototype
{
#if THUNDERSTORE_BUILD
    [BepInPlugin(ModGuid, "Laced Plate Armor", PrototypeData.Version)]
#else
    [BepInPlugin(ModGuid, "SamuraiArmorPrototype", PrototypeData.Version)]
#endif
    [BepInDependency("com.jotunn.jotunn", BepInDependency.DependencyFlags.HardDependency)]
    [BepInDependency("onononoki.Iaido_Katana", BepInDependency.DependencyFlags.SoftDependency)]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Patch)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string ModGuid = "onononoki.SamuraiArmorPrototype";
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> LogCounters;
        private static readonly Dictionary<ItemDefinition, GameObject> RegisteredItems = new Dictionary<ItemDefinition, GameObject>();
        private static bool ConfigDirty;

        private void Awake()
        {
            Log = Logger;
#if THUNDERSTORE_BUILD
            LogCounters = Config.Bind("Debug", "LogCounters", false, "Writes armor registration and body fitting details.");
#else
            LogCounters = Config.Bind("Debug", "LogCounters", true, "Writes prototype registration and body fitting details.");
#endif
            Settings.Bind(Config);
            Log.LogInfo($"samurai armor visual style {Settings.ActiveArmorStyle}");
            if (LogCounters.Value) Log.LogInfo("samurai balance settings steel coat=" + Settings.OriginalSword.Value + "% flametal coat=" + Settings.FlametalSword.Value +
                "% steel head movement=" + Settings.OriginalMove.Value + "% legs sword animation speed=" + Settings.OriginalSpeed.Value +
                "% flametal movement penalty=" + Settings.FlametalMovementPenalty.Value + "% storm sword animation per stack=" + Settings.AttackSpeedPerStack.Value +
                "% durability=" + Settings.Durability.Value + ". armor attack speed bonuses require Swords skill");
            Settings.Changed += () => ConfigDirty = true;
            var translations = new Dictionary<string, string>();
            foreach (var item in PrototypeData.Items)
            {
#if THUNDERSTORE_BUILD
                translations[item.Token] = item.Name.Replace(" Prototype", "");
#else
                translations[item.Token] = item.Name;
#endif
                translations[item.Token + "_desc"] = item.Description ?? (item.Slot == ItemDrop.ItemData.ItemType.Shoulder
                    ? "Optional scarf for the cape slot. No set bonus."
                    : item.SetName == "SamuraiFlametalSet"
                    ? "Heavy Ashforged samurai armor. The chest raises sword damage and the legs raise sword speed. The full set gives a shield when you stand still."
                    : "Samurai armor. The headband adds move speed, the coat sword damage and the boots sword speed. The full set builds Focus while you are not hit.");
            }
            translations[PrototypeData.ConcentrationToken] = PrototypeData.ConcentrationName;
            translations[PrototypeData.ConcentrationToken + "_tooltip"] = PrototypeData.ConcentrationTooltip;
            translations["se_concentration_detail"] = "Concentration {0}/{1}\nGains a stack every {2:0.##} seconds.\nEach stack: +{3:0.##}% slash, +{4:0.##}% sword skill, +{5:0.##}% block skill, +{6:0.##}% sword speed.\nTaking damage resets it. A perfect parry keeps it.";
            translations["se_samurai_focus"] = "Samurai Focus";
            translations["se_samurai_focus_detail"] = "Steel Focus {0}/{1}\nGains a stack every {2:0.##} seconds without damage.\nEach stack: +{3:0.##}% sword damage.\nTaking damage resets it. A perfect parry keeps it.";
            translations["se_immovable"] = "Immovable";
            translations["se_immovable_detail"] = "Full Ashforged set\nStand still for {0:0.##} seconds to gain a shield of {1:0.##}% max HP.\nShield {3:0.##}/{4:0.##}.\nMoving keeps it for {2:0.##} seconds. A broken shield recharges after you stand still again.";
            translations["se_bloodbark"] = "Bloodbone";
            translations["se_bloodbark_detail"] = "Full Bloodbone set\n+{0:0.##}% slash damage.";
            LocalizationManager.Instance.GetLocalization().AddTranslation("English", translations);
            var harmony = new Harmony(ModGuid);
            harmony.PatchAll(Assembly.GetExecutingAssembly());
            AttackSpeed.IntegrateKatana(harmony);
            Commands.Register(Config);
            PrefabManager.OnVanillaPrefabsAvailable += AddItems;
#if THUNDERSTORE_BUILD
            Log.LogInfo("Laced Plate Armor " + PrototypeData.Version + " loaded");
#else
            Log.LogInfo("functional comparison build " + PrototypeData.Version + " loaded; live armor and network checks are required");
#endif
        }

        private void Update()
        {
            NetworkState.Pump();
            Immovable.Pump();
            if (!ConfigDirty || RegisteredItems.Count == 0) return;
            ConfigDirty = false;
            foreach (var item in RegisteredItems) ApplyStats(item.Value.GetComponent<ItemDrop>().m_itemData.m_shared, item.Key);
            foreach (var player in Player.GetAllPlayers())
            {
                if (!NetworkState.IsOwner(player)) continue;
                foreach (var item in player.GetInventory().GetAllItems())
                {
                    var definition = item.m_dropPrefab ? PrototypeData.Items.FirstOrDefault(d => d.Prefab == item.m_dropPrefab.name.Replace("(Clone)", "").Trim()) : null;
                    if (definition != null) ApplyStats(item.m_shared, definition);
                }
                AccessTools.Method(typeof(Player), "UpdateModifiers").Invoke(player, null);
            }
            RefreshRecipes();
            Log.LogInfo("armor settings refreshed from local edits or synchronized server configuration");
        }

        private static void ApplyStats(ItemDrop.ItemData.SharedData shared, ItemDefinition definition)
        {
            shared.m_armor = Settings.Armor[definition.Prefab].Value;
            shared.m_armorPerLevel = definition.SetName == null ? 0f : PrototypeData.ArmorPerQuality;
            shared.m_weight = PrototypeData.Weight;
            shared.m_maxQuality = definition.SetName == null ? 1 : PrototypeData.MaxQuality;
            shared.m_movementModifier = Settings.MovementModifier(definition);
            shared.m_blockStaminaModifier = definition.BlockStaminaModifier;
            shared.m_useDurability = true;
            shared.m_maxDurability = Settings.Durability.Value;
            shared.m_durabilityPerLevel = 0f;
        }

        private static void RefreshRecipes()
        {
            if (!ObjectDB.instance) return;
            foreach (var pair in RegisteredItems)
            {
                var item = pair.Value.GetComponent<ItemDrop>();
                var recipes = ObjectDB.instance.m_recipes.Where(r => r && r.m_item == item).ToArray();
                try
                {
                    var requirements = Settings.Requirements(pair.Key).Select(m => new Piece.Requirement
                    {
                        m_resItem = PrefabManager.Instance.GetPrefab(m.Prefab).GetComponent<ItemDrop>(),
                        m_amount = m.Amount, m_amountPerLevel = m.AmountPerLevel, m_recover = true
                    }).ToArray();
                    foreach (var recipe in recipes) { recipe.m_resources = requirements; recipe.m_enabled = true; }
                }
                catch (Exception error)
                {
                    foreach (var recipe in recipes) recipe.m_enabled = false;
                    Log.LogError("Recipe disabled for " + pair.Key.Prefab + ". " + error.Message);
                }
            }
        }

        private void AddItems()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= AddItems;
            var concentration = AddEffect<SE_Concentration>("SE_Concentration", PrototypeData.ConcentrationToken);
            var focus = AddEffect<SE_SamuraiFocus>("SE_SamuraiFocus", "se_samurai_focus");
            var bloodbark = AddEffect<SE_Bloodbark>("SE_Bloodbark", "se_bloodbark");
            var immovable = AddEffect<SE_Immovable>("SE_Immovable", "se_immovable");
            try { Immovable.Register(); }
            catch (Exception error) { Log.LogError("Immovable shield unavailable. Armor item registration continues.\n" + error); }
            int added = 0;
            foreach (var definition in PrototypeData.Items)
            {
                try
                {
                    var requirements = Settings.Requirements(definition);
                    var prefab = PrefabManager.Instance.CreateClonedPrefab(definition.Prefab, definition.BasePrefab);
                    if (!prefab) throw new InvalidOperationException("Missing base prefab " + definition.BasePrefab);
                    var shared = prefab.GetComponent<ItemDrop>().m_itemData.m_shared;
                    shared.m_itemType = definition.Slot;
                    ApplyStats(shared, definition);
                    prefab.GetComponent<ItemDrop>().m_itemData.m_durability = shared.m_maxDurability;
                    shared.m_setName = definition.SetName ?? "";
                    shared.m_setSize = definition.SetName != null ? 3 : 0;
                    shared.m_setStatusEffect = definition.SetName == "ApproachingStormSet" ? concentration : definition.SetName == "BloodbarkSet" ? bloodbark : definition.SetName == "SamuraiFlametalSet" ? immovable : definition.SetName != null ? focus : null;
                    shared.m_equipStatusEffect = null;
                    shared.m_damageModifiers = new List<HitData.DamageModPair>();
                    shared.m_variants = 1;
                    shared.m_eitrRegenModifier = 0f;
                    shared.m_heatResistanceModifier = 0f;
                    shared.m_homeItemsStaminaModifier = 0f;
                    shared.m_jumpStaminaModifier = 0f;
                    shared.m_attackStaminaModifier = 0f;
                    shared.m_dodgeStaminaModifier = 0f;
                    shared.m_swimStaminaModifier = 0f;
                    shared.m_sneakStaminaModifier = 0f;
                    shared.m_runStaminaModifier = 0f;
                    if (definition.NativeVisual)
                    {
                        VanillaArmorModel.Apply(prefab, definition);
                    }
                    else
                    {
                        shared.m_armorMaterial = null;
                        shared.m_helmetHideHair = definition.HideHair ? ItemDrop.ItemData.HelmetHairType.Hidden : ItemDrop.ItemData.HelmetHairType.Default;
                        shared.m_helmetHideBeard = ItemDrop.ItemData.HelmetHairType.Default;
                        ArmorModel.Build(prefab, definition);
                    }
                    var config = new ItemConfig
                    {
                        Name = "$" + definition.Token,
                        Description = "$" + definition.Token + "_desc",
                        CraftingStation = definition.Station,
                        MinStationLevel = definition.MinStationLevel,
                        Requirements = requirements.Select(m => new RequirementConfig(m.Prefab, m.Amount, m.AmountPerLevel, true)).ToArray()
                    };
                    try
                    {
                        config.Icons = new[] { ItemIcons.For(definition) };
                    }
                    catch (Exception error)
                    {
                        Log.LogWarning($"Prototype icon {definition.Prefab} keeps the base icon. {error.Message}");
                    }
                    if (!ItemManager.Instance.AddItem(new CustomItem(prefab, false, config)))
                        throw new InvalidOperationException("Item registration was rejected");
                    added++;
                    RegisteredItems[definition] = prefab;
                    if (LogCounters.Value) Log.LogInfo($"registered {definition.Prefab} slot={definition.Slot} armor={shared.m_armor} set={shared.m_setName} station={definition.Station} recipe={string.Join(", ", requirements.Select(m => m.Amount + " " + m.Prefab))}");
                }
                catch (Exception error)
                {
                    Log.LogError($"Prototype item {definition.Prefab} failed\n{error}");
                }
            }
            Log.LogInfo($"Samurai armor prototype registered {added}/{PrototypeData.Items.Length} items. Four designs. Steel Focus, Storm Concentration, Bloodbone, and native Flametal Immovable enabled.");
        }

        private static T AddEffect<T>(string name, string token) where T : StatusEffect
        {
            var effect = ScriptableObject.CreateInstance<T>();
            effect.name = name;
            effect.m_name = "$" + token;
            effect.m_icon = EffectIcons.For(token == "se_immovable" ? "immovable" : token == "se_bloodbark" ? "bloodbone" : token == "se_samurai_focus" ? "focus" : "concentration");
            if (!ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(effect, false)))
                throw new InvalidOperationException("Armor status effect registration rejected " + name);
            return effect;
        }

        [HarmonyPatch(typeof(VisEquipment), "AttachArmor")]
        private static class AttachArmor
        {
            private static void Postfix(VisEquipment __instance, List<GameObject> __result)
            {
                if (__result == null) return;
                foreach (var root in __result) ArmorModel.Fit(root, __instance);
            }
        }

        [HarmonyPatch(typeof(VisEquipment), "SetChestEquipped")]
        private static class RetrySteelChest
        {
            private static readonly int Steel = "SamuraiSteelCoat".GetStableHashCode();
            private static readonly ConditionalWeakTable<VisEquipment, object> Retried = new ConditionalWeakTable<VisEquipment, object>();

            private static void Prefix(VisEquipment __instance, int hash, ref int ___m_currentChestItemHash,
                List<GameObject> ___m_chestItemInstances, SkinnedMeshRenderer ___m_bodyModel)
            {
                if (hash != Steel)
                {
                    if (___m_currentChestItemHash == Steel) Retried.Remove(__instance);
                    return;
                }
                if (___m_currentChestItemHash != hash || ___m_chestItemInstances?.Exists(item => item) == true)
                {
                    Retried.Remove(__instance);
                    return;
                }
                if (!___m_bodyModel || !ObjectDB.instance || !ObjectDB.instance.GetItemPrefab(hash) || Retried.TryGetValue(__instance, out _)) return;
                // retry the cached empty selection once when the prefab and body are ready
                Retried.Add(__instance, new object());
                ___m_currentChestItemHash = 0;
                if (LogCounters.Value) Log.LogInfo("Retrying the cached Steel coat attachment.");
            }
        }

        [HarmonyPatch(typeof(Player), "Awake")]
        private static class PlayerVisual
        {
            private static void Postfix(Player __instance)
            {
                if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                    __instance.gameObject.AddComponent<ImmovableVisual>();
            }
        }

        [HarmonyPatch(typeof(VisEquipment), "AttachItem")]
        private static class AttachItem
        {
            private static void Postfix(VisEquipment __instance, GameObject __result) => ArmorModel.Fit(__result, __instance);
        }

        [HarmonyPatch(typeof(ItemStand), "GetAttachPrefab")]
        private static class ItemStandVisual
        {
            private static void Postfix(GameObject __0, ref GameObject __result)
            {
                if (!__result) __result = ArmorModel.ShelfVisual(__0);
            }
        }

        [HarmonyPatch(typeof(ItemStand), "IsSupported")]
        private static class ItemStandSupport
        {
            private static void Postfix(ItemDrop.ItemData __0, ItemStand.Orientation ___m_orientationType, ref bool __result)
            {
                if (!__result && ___m_orientationType == ItemStand.Orientation.Horizontal && __0 != null)
                    __result = ArmorModel.ShelfVisual(__0.m_dropPrefab) != null;
            }
        }
    }
}
