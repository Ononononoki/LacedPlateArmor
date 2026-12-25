using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace SamuraiArmorPrototype
{
    internal sealed class EquipmentState
    {
        private static readonly AccessTools.FieldRef<Humanoid, ItemDrop.ItemData> Helmet = AccessTools.FieldRefAccess<Humanoid, ItemDrop.ItemData>("m_helmetItem");
        private static readonly AccessTools.FieldRef<Humanoid, ItemDrop.ItemData> Chest = AccessTools.FieldRefAccess<Humanoid, ItemDrop.ItemData>("m_chestItem");
        private static readonly AccessTools.FieldRef<Humanoid, ItemDrop.ItemData> Legs = AccessTools.FieldRefAccess<Humanoid, ItemDrop.ItemData>("m_legItem");
        private static readonly Dictionary<int, ItemDefinition> Definitions = new Dictionary<int, ItemDefinition>();
        internal static readonly EquipmentState Empty;
        private static EquipmentState Last;
        private static GameObject LastHead, LastBody, LastLeg;
        internal readonly int Head, Body, Leg;
        internal readonly int OriginalPieces;
        internal readonly bool FlametalCoat;
        internal readonly ArmorFamily Family;
        internal readonly string Set;

        static EquipmentState()
        {
            foreach (var item in PrototypeData.Items) Definitions.Add(item.Prefab.GetStableHashCode(), item);
            Last = Empty = new EquipmentState(0, 0, 0);
        }

        internal EquipmentState(int head, int body, int leg)
        {
            Head = head; Body = body; Leg = leg;
            var h = Lookup(head, ItemDrop.ItemData.ItemType.Helmet);
            var c = Lookup(body, ItemDrop.ItemData.ItemType.Chest);
            var l = Lookup(leg, ItemDrop.ItemData.ItemType.Legs);
            OriginalPieces = (Original(h) ? 1 : 0) | (Original(c) ? 2 : 0) | (Original(l) ? 4 : 0);
            FlametalCoat = Original(c) && c.SetName == "SamuraiFlametalSet";
            Set = h?.SetName != null && h.SetName == c?.SetName && h.SetName == l?.SetName ? h.SetName : "";
            Family = Set == "BloodbarkSet" ? ArmorFamily.Bloodbark : Set == "ApproachingStormSet" ? ArmorFamily.Storm :
                Set == "SamuraiSteelSet" ? ArmorFamily.Samurai : Set == "SamuraiFlametalSet" ? ArmorFamily.Flametal : ArmorFamily.None;
        }

        private static ItemDefinition Lookup(int hash, ItemDrop.ItemData.ItemType slot)
            => Definitions.TryGetValue(hash, out var item) && item.Slot == slot ? item : null;

        private static bool Original(ItemDefinition item) => item != null && item.OriginalBonuses && item.Slot != ItemDrop.ItemData.ItemType.Shoulder;
        private static int Hash(GameObject prefab) => prefab ? prefab.name.Replace("(Clone)", "").Trim().GetStableHashCode() : 0;

        internal static EquipmentState Read(Humanoid player)
        {
            var head = Helmet(player)?.m_dropPrefab;
            var body = Chest(player)?.m_dropPrefab;
            var leg = Legs(player)?.m_dropPrefab;
            bool sameHead = ReferenceEquals(head, LastHead);
            bool sameBody = ReferenceEquals(body, LastBody);
            bool sameLeg = ReferenceEquals(leg, LastLeg);
            if (sameHead && sameBody && sameLeg) return Last;
            Last = new EquipmentState(sameHead ? Last.Head : Hash(head), sameBody ? Last.Body : Hash(body), sameLeg ? Last.Leg : Hash(leg));
            LastHead = head;
            LastBody = body;
            LastLeg = leg;
            return Last;
        }
        internal bool HasSpeedBonus => (OriginalPieces & 4) != 0 || Family == ArmorFamily.Storm;
        internal bool Same(EquipmentState other) => other != null && Head == other.Head && Body == other.Body && Leg == other.Leg;
        internal bool HasBonuses => Family != ArmorFamily.None || OriginalPieces != 0;
    }
}
