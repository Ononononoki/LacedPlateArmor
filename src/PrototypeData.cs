// generated from the prototype templates by art/prepare_test_build.py
using UnityEngine;

namespace SamuraiArmorPrototype
{
    internal sealed class MaterialRequirement
    {
        internal string Prefab;
        internal int Amount, AmountPerLevel;
    }
    internal sealed class MaterialTextureDefinition
    {
        internal string Material = string.Empty, Property = string.Empty, Resource = string.Empty;
    }
    internal sealed class ItemDefinition
    {
        internal string Prefab, BasePrefab, Token, Name, Variant, Station;
        internal string Description, SetName, LegacyRecipe;
        internal float Armor, LegacyArmor, ExtraMovementModifier, BlockStaminaModifier;
        internal int MinStationLevel;
        internal bool NativeVisual, HideHair, OriginalBonuses;
        internal MaterialTextureDefinition[] Textures;
        internal ItemDrop.ItemData.ItemType Slot;
        internal MaterialRequirement[] Materials;
    }
    internal static class PrototypeData
    {
        internal const float Armor = 1.0f;
        internal const float Weight = 1.0f;
        internal const float Durability = 800.0f;
        internal const float HeadbandMovementPercent = 0.0f;
        internal const float SteelCoatSwordDamagePercent = 10.0f;
        internal const float FlametalCoatSwordDamagePercent = 15.0f;
        internal const float BootsAttackSpeedPercent = 10.0f;
        internal const float StormAttackSpeedPerStack = 6.0f;
        internal const float ImmovableStationarySeconds = 3.0f;
        internal const float ImmovableShieldHealthPercent = 15.0f;
        internal const float ImmovableMovementGraceSeconds = 5.0f;
        internal const float FlametalMovementPenaltyPercent = 20.0f;
        internal const float SteelMovementPenaltyPercent = 16.0f;
        internal const int SteelIron = 10;
        internal const int SteelCoal = 5;
        internal const float BloodboneMovementPenaltyPercent = 2.0f;
        internal const float ArmorPerQuality = 2.0f;
        internal const int MaxQuality = 4;
#if THUNDERSTORE_BUILD
        internal const string Version = "1.0.0";
#else
        internal const string Version = "10.5.15";
#endif
        internal const string FutureBearMaterial = "BearPelt";
        internal const string DefaultBearMaterial = "BjornHide";
        internal const string ConcentrationToken = "se_concentration";
        internal const string ConcentrationName = "Concentration";
        internal const string ConcentrationTooltip = "The full Storm set builds Concentration. Taking damage resets it. A perfect parry keeps it.";
        internal static readonly ItemDefinition[] Items =
        {
            new ItemDefinition
            {
                Prefab = "SamuraiSteelHeadband", BasePrefab = "HelmetLeather",
                Token = "item_samuraiprototype_steel_headband", Name = "Steel Headband Prototype",
                Variant = "black_gold", Station = "forge",
                SetName = "SamuraiSteelSet", Armor = 28.0f, LegacyArmor = 16.0f, MinStationLevel = 1,
                HideHair = false,
                OriginalBonuses = true,
                Slot = ItemDrop.ItemData.ItemType.Helmet,
                LegacyRecipe = "LinenThread:10,Iron:1",
                Materials = new[] { new MaterialRequirement { Prefab = "Iron", Amount = SteelIron, AmountPerLevel = 5 }, new MaterialRequirement { Prefab = "LinenThread", Amount = 15, AmountPerLevel = 10 }, new MaterialRequirement { Prefab = "Coal", Amount = SteelCoal } }
            },
            new ItemDefinition
            {
                Prefab = "SamuraiSteelCoat", BasePrefab = "ArmorLeatherChest",
                Token = "item_samuraiprototype_steel_coat", Name = "Steel Coat Prototype",
                Variant = "black_gold", Station = "forge",
                SetName = "SamuraiSteelSet", Armor = 28.0f, LegacyArmor = 16.0f, MinStationLevel = 2,
                HideHair = false,
                OriginalBonuses = true,
                Slot = ItemDrop.ItemData.ItemType.Chest,
                LegacyRecipe = "LinenThread:10,Iron:1",
                Materials = new[] { new MaterialRequirement { Prefab = "Iron", Amount = SteelIron, AmountPerLevel = 3 }, new MaterialRequirement { Prefab = "LinenThread", Amount = 20, AmountPerLevel = 10 }, new MaterialRequirement { Prefab = "Coal", Amount = SteelCoal } }
            },
            new ItemDefinition
            {
                Prefab = "SamuraiSteelLegs", BasePrefab = "ArmorLeatherLegs",
                Token = "item_samuraiprototype_steel_legs", Name = "Steel Boots Prototype",
                Variant = "black_gold", Station = "forge",
                SetName = "SamuraiSteelSet", Armor = 28.0f, LegacyArmor = 16.0f, MinStationLevel = 2,
                HideHair = false,
                OriginalBonuses = true,
                Slot = ItemDrop.ItemData.ItemType.Legs,
                LegacyRecipe = "LinenThread:10,Iron:1",
                Materials = new[] { new MaterialRequirement { Prefab = "Iron", Amount = SteelIron, AmountPerLevel = 3 }, new MaterialRequirement { Prefab = "LinenThread", Amount = 20, AmountPerLevel = 10 }, new MaterialRequirement { Prefab = "Coal", Amount = SteelCoal } }
            },
            new ItemDefinition
            {
                Prefab = "SamuraiSteelScarf", BasePrefab = "CapeLinen",
                Token = "item_samuraiprototype_steel_scarf", Name = "Steel Scarf Prototype",
                Variant = "black_gold", Station = "forge",
                SetName = null, Armor = 1.0f, LegacyArmor = 0.0f, MinStationLevel = 1,
                ExtraMovementModifier = 0.02f,
                Description = "A light scarf for the cape slot. It makes you move a little faster.",
                HideHair = false,
                OriginalBonuses = true,
                Slot = ItemDrop.ItemData.ItemType.Shoulder,
                LegacyRecipe = "LinenThread:10,Iron:1",
                Materials = new[] { new MaterialRequirement { Prefab = "LinenThread", Amount = 4 }, new MaterialRequirement { Prefab = "LeatherScraps", Amount = 1 } }
            },
            new ItemDefinition
            {
                Prefab = "SamuraiFlametalHeadband", BasePrefab = "HelmetLeather",
                Token = "item_samuraiprototype_flametal_headband", Name = "Ashforged Kabuto Prototype",
                Variant = "flametal_heavy", Station = "blackforge",
                SetName = "SamuraiFlametalSet", Armor = 40.0f, LegacyArmor = 30.0f, MinStationLevel = 3,
                HideHair = true,
                OriginalBonuses = true,
                Slot = ItemDrop.ItemData.ItemType.Helmet,
                LegacyRecipe = "FlametalNew:10,CharredBone:5",
                Materials = new[] { new MaterialRequirement { Prefab = "FlametalNew", Amount = 16, AmountPerLevel = 8 }, new MaterialRequirement { Prefab = "AskHide", Amount = 3, AmountPerLevel = 1 }, new MaterialRequirement { Prefab = "CharredBone", Amount = 2 }, new MaterialRequirement { Prefab = "Eitr", Amount = 4, AmountPerLevel = 2 } }
            },
            new ItemDefinition
            {
                Prefab = "SamuraiFlametalCoat", BasePrefab = "ArmorLeatherChest",
                Token = "item_samuraiprototype_flametal_coat", Name = "Ashforged Cuirass Prototype",
                Variant = "flametal_heavy", Station = "blackforge",
                SetName = "SamuraiFlametalSet", Armor = 40.0f, LegacyArmor = 30.0f, MinStationLevel = 3,
                HideHair = false,
                OriginalBonuses = true,
                Slot = ItemDrop.ItemData.ItemType.Chest,
                LegacyRecipe = "FlametalNew:10,CharredBone:5",
                Materials = new[] { new MaterialRequirement { Prefab = "FlametalNew", Amount = 22, AmountPerLevel = 11 }, new MaterialRequirement { Prefab = "AskHide", Amount = 3, AmountPerLevel = 1 }, new MaterialRequirement { Prefab = "CharredBone", Amount = 5 }, new MaterialRequirement { Prefab = "MorgenHeart", Amount = 1 } }
            },
            new ItemDefinition
            {
                Prefab = "SamuraiFlametalLegs", BasePrefab = "ArmorLeatherLegs",
                Token = "item_samuraiprototype_flametal_legs", Name = "Ashforged Greaves Prototype",
                Variant = "flametal_heavy", Station = "blackforge",
                SetName = "SamuraiFlametalSet", Armor = 40.0f, LegacyArmor = 30.0f, MinStationLevel = 3,
                HideHair = false,
                OriginalBonuses = true,
                Slot = ItemDrop.ItemData.ItemType.Legs,
                LegacyRecipe = "FlametalNew:10,CharredBone:5",
                Materials = new[] { new MaterialRequirement { Prefab = "FlametalNew", Amount = 22, AmountPerLevel = 11 }, new MaterialRequirement { Prefab = "AskHide", Amount = 3, AmountPerLevel = 1 }, new MaterialRequirement { Prefab = "CharredBone", Amount = 5 } }
            },
            new ItemDefinition
            {
                Prefab = "SamuraiFlametalScarf", BasePrefab = "CapeLinen",
                Token = "item_samuraiprototype_flametal_scarf", Name = "Ashforged Scarf Prototype",
                Variant = "flametal_heavy", Station = "blackforge",
                SetName = null, Armor = 1.0f, LegacyArmor = 0.0f, MinStationLevel = 1,
                BlockStaminaModifier = -0.10f,
                Description = "An Ashforged scarf for the cape slot. Blocking uses less stamina.",
                HideHair = false,
                OriginalBonuses = true,
                Slot = ItemDrop.ItemData.ItemType.Shoulder,
                LegacyRecipe = "FlametalNew:10,CharredBone:5",
                Materials = new[] { new MaterialRequirement { Prefab = "LinenThread", Amount = 4 }, new MaterialRequirement { Prefab = "AskHide", Amount = 1 } }
            },
            new ItemDefinition
            {
                Prefab = "BloodbarkHelmet", BasePrefab = "HelmetTrollLeather",
                Token = "item_samuraiprototype_bloodbarkhelmet", Name = "Bloodbone Headwrap Prototype",
                Variant = "bloodbone", Station = "piece_workbench",
                Description = "Light hide and bone armor. The full set raises slash damage.", SetName = "BloodbarkSet", NativeVisual = false,
                Slot = ItemDrop.ItemData.ItemType.Helmet,
                Armor = 7.0f, LegacyArmor = 8.0f, MinStationLevel = 1,
                LegacyRecipe = "DeerHide:2,BjornHide:1,ElderBark:2,Bloodbag:1",
                Materials = new[] { new MaterialRequirement { Prefab = "DeerHide", Amount = 2, AmountPerLevel = 1 }, new MaterialRequirement { Prefab = "BjornHide", Amount = 1, AmountPerLevel = 1 }, new MaterialRequirement { Prefab = "ElderBark", Amount = 2 }, new MaterialRequirement { Prefab = "Bloodbag", Amount = 1 } },
                Textures = new MaterialTextureDefinition[0]
            },
            new ItemDefinition
            {
                Prefab = "BloodbarkChest", BasePrefab = "ArmorTrollLeatherChest",
                Token = "item_samuraiprototype_bloodbarkchest", Name = "Bloodbone Wrap Prototype",
                Variant = "bloodbone", Station = "piece_workbench",
                Description = "Light hide and bone armor. The full set raises slash damage.", SetName = "BloodbarkSet", NativeVisual = false,
                Slot = ItemDrop.ItemData.ItemType.Chest,
                Armor = 7.0f, LegacyArmor = 8.0f, MinStationLevel = 2,
                LegacyRecipe = "DeerHide:5,BjornHide:4,ElderBark:5,Bloodbag:4",
                Materials = new[] { new MaterialRequirement { Prefab = "DeerHide", Amount = 5, AmountPerLevel = 2 }, new MaterialRequirement { Prefab = "BjornHide", Amount = 4, AmountPerLevel = 1 }, new MaterialRequirement { Prefab = "ElderBark", Amount = 5 }, new MaterialRequirement { Prefab = "Bloodbag", Amount = 2 } },
                Textures = new MaterialTextureDefinition[0]
            },
            new ItemDefinition
            {
                Prefab = "BloodbarkLegs", BasePrefab = "ArmorTrollLeatherLegs",
                Token = "item_samuraiprototype_bloodbarklegs", Name = "Bloodbone Boots Prototype",
                Variant = "bloodbone", Station = "piece_workbench",
                Description = "Light hide and bone armor. The full set raises slash damage.", SetName = "BloodbarkSet", NativeVisual = false,
                Slot = ItemDrop.ItemData.ItemType.Legs,
                Armor = 7.0f, LegacyArmor = 8.0f, MinStationLevel = 2,
                LegacyRecipe = "DeerHide:3,BjornHide:3,ElderBark:3,Bloodbag:3",
                Materials = new[] { new MaterialRequirement { Prefab = "DeerHide", Amount = 3, AmountPerLevel = 2 }, new MaterialRequirement { Prefab = "BjornHide", Amount = 3, AmountPerLevel = 1 }, new MaterialRequirement { Prefab = "ElderBark", Amount = 3 }, new MaterialRequirement { Prefab = "Bloodbag", Amount = 2 } },
                Textures = new MaterialTextureDefinition[0]
            },
            new ItemDefinition
            {
                Prefab = "ApproachingStormHeadband", BasePrefab = "HelmetCarapace",
                Token = "item_samuraiprototype_approachingstormheadband", Name = "Storm Headband Prototype",
                Variant = "blue_silver", Station = "blackforge",
                Description = "Wear all three pieces to build Concentration over time. Each stack raises slash damage, sword and block skill and sword speed. Taking damage resets it.", SetName = "ApproachingStormSet", NativeVisual = false,
                Slot = ItemDrop.ItemData.ItemType.Helmet,
                Armor = 29.0f, LegacyArmor = 22.0f, MinStationLevel = 1,
                LegacyRecipe = "Carapace:8,ScaleHide:4,Sap:4,Eitr:2",
                Materials = new[] { new MaterialRequirement { Prefab = "Carapace", Amount = 14, AmountPerLevel = 7 }, new MaterialRequirement { Prefab = "ScaleHide", Amount = 3, AmountPerLevel = 1 }, new MaterialRequirement { Prefab = "Mandible", Amount = 2 }, new MaterialRequirement { Prefab = "Eitr", Amount = 4, AmountPerLevel = 2 } },
                Textures = new MaterialTextureDefinition[0]
            },
            new ItemDefinition
            {
                Prefab = "ApproachingStormCoat", BasePrefab = "ArmorMageChest",
                Token = "item_samuraiprototype_approachingstormcoat", Name = "Storm Coat Prototype",
                Variant = "blue_silver", Station = "blackforge",
                Description = "Wear all three pieces to build Concentration over time. Each stack raises slash damage, sword and block skill and sword speed. Taking damage resets it.", SetName = "ApproachingStormSet", NativeVisual = false,
                Slot = ItemDrop.ItemData.ItemType.Chest,
                Armor = 29.0f, LegacyArmor = 22.0f, MinStationLevel = 1,
                LegacyRecipe = "Carapace:12,ScaleHide:8,Sap:8,Eitr:4",
                Materials = new[] { new MaterialRequirement { Prefab = "Carapace", Amount = 18, AmountPerLevel = 9 }, new MaterialRequirement { Prefab = "ScaleHide", Amount = 3, AmountPerLevel = 1 }, new MaterialRequirement { Prefab = "Eitr", Amount = 4, AmountPerLevel = 2 } },
                Textures = new MaterialTextureDefinition[0]
            },
            new ItemDefinition
            {
                Prefab = "ApproachingStormBoots", BasePrefab = "ArmorCarapaceLegs",
                Token = "item_samuraiprototype_approachingstormboots", Name = "Storm Boots Prototype",
                Variant = "blue_silver", Station = "blackforge",
                Description = "Wear all three pieces to build Concentration over time. Each stack raises slash damage, sword and block skill and sword speed. Taking damage resets it.", SetName = "ApproachingStormSet", NativeVisual = false,
                Slot = ItemDrop.ItemData.ItemType.Legs,
                Armor = 29.0f, LegacyArmor = 23.0f, MinStationLevel = 1,
                LegacyRecipe = "Carapace:10,ScaleHide:6,Sap:6,Eitr:3",
                Materials = new[] { new MaterialRequirement { Prefab = "Carapace", Amount = 18, AmountPerLevel = 9 }, new MaterialRequirement { Prefab = "ScaleHide", Amount = 3, AmountPerLevel = 1 }, new MaterialRequirement { Prefab = "Eitr", Amount = 4, AmountPerLevel = 2 } },
                Textures = new MaterialTextureDefinition[0]
            },
        };
    }
}
