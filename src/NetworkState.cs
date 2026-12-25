using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace SamuraiArmorPrototype
{
    internal static class NetworkState
    {
        private const string StateRpc = "SamuraiArmor_State_v1";
        private const string ReplyRpc = "SamuraiArmor_Reply_v1";
        private const string DamageRpc = "SamuraiArmor_Damage_v1";
        private const int Protocol = 1;
        private static readonly AccessTools.FieldRef<Character, ZNetView> View = AccessTools.FieldRefAccess<Character, ZNetView>("m_nview");
        private static readonly Dictionary<ZDOID, Record> Records = new Dictionary<ZDOID, Record>();
        private static ZRoutedRpc Registered;
        private static EquipmentState LocalEquipment;
        private static long Sequence, LastReply, LastMutation;
        private static float NextPulse;
        private static ZDOID LocalCharacter;
        internal static int Stacks { get; private set; }
        internal static double Elapsed { get; private set; }

        private sealed class Record
        {
            internal long Sequence;
            internal long Owner;
            internal double Time;
            internal EquipmentState Equipment;
            internal readonly ConcentrationState State = new ConcentrationState();
        }

        private static long Server => ZNet.instance && ZNet.instance.IsServer() ? ZNet.GetUID() : ZNet.instance?.GetServerPeer()?.m_uid ?? 0;
        private static double Now => Time.timeAsDouble;

        internal static bool IsOwner(Player player)
        {
            if (!player || player != Player.m_localPlayer) return false;
            var view = View(player);
            return view && view.IsValid() && view.IsOwner();
        }

        internal static void Pump()
        {
            if (!ZNet.instance || ZRoutedRpc.instance == null)
            {
                if (Registered != null)
                {
                    Registered = null;
                    Records.Clear();
                    ClearLocal();
                }
                return;
            }
            if (Registered != ZRoutedRpc.instance)
            {
                Registered = ZRoutedRpc.instance;
                Records.Clear();
                ClearLocal();
                Registered.Register<ZPackage>(StateRpc, ReceiveState);
                Registered.Register<ZPackage>(ReplyRpc, ReceiveReply);
                Registered.Register<ZPackage>(DamageRpc, ReceiveDamage);
                Plugin.Log.LogInfo("armor state and authoritative damage RPCs registered");
            }
            var player = Player.m_localPlayer;
            if (!IsOwner(player)) return;
            var id = player.GetZDOID();
            if (LocalCharacter != id)
            {
                ClearLocal();
                LocalCharacter = id;
            }
            var equipment = player.IsDead() ? EquipmentState.Empty : EquipmentState.Read(player);
            if (!ReferenceEquals(equipment, LocalEquipment) && !equipment.Same(LocalEquipment))
            {
                Stacks = 0; Elapsed = 0;
                Send(player, equipment, ArmorEvent.Equipment, false);
            }
            else if (equipment.HasBonuses && Time.time >= NextPulse)
                Send(player, equipment, ArmorEvent.Pulse, false);
        }

        private static void ClearLocal()
        {
            Sequence = LastReply = LastMutation = 0;
            Stacks = 0; Elapsed = 0; NextPulse = 0;
            LocalEquipment = null;
            LocalCharacter = default;
        }

        internal static void EquipmentChanged(Player player)
        {
            if (!IsOwner(player) || Registered == null) return;
            var equipment = player.IsDead() ? EquipmentState.Empty : EquipmentState.Read(player);
            if (equipment.Same(LocalEquipment)) return;
            Stacks = 0; Elapsed = 0;
            Send(player, equipment, ArmorEvent.Equipment, false);
        }

        internal static void Damage(Player player, bool direct, bool fall = false)
        {
            if (!IsOwner(player)) return;
            var equipment = EquipmentState.Read(player);
            if (equipment.Family != ArmorFamily.Samurai && equipment.Family != ArmorFamily.Storm) return;
            if (equipment.Family == ArmorFamily.Storm && (!direct || fall && !Settings.ResetOnFallDamage.Value)) return;
            Stacks = 0; Elapsed = 0;
            Send(player, equipment, direct ? ArmorEvent.DirectDamage : ArmorEvent.OtherDamage, fall);
        }

        internal static void FullBlock(Player player)
        {
            if (!IsOwner(player) || EquipmentState.Read(player).Family != ArmorFamily.Storm || !Settings.LoseOneStackOnNonPerfectFullBlock.Value) return;
            Stacks = Math.Max(0, Stacks - 1);
            Send(player, EquipmentState.Read(player), ArmorEvent.FullBlock, false);
        }

        private static ZPackage Request(Player player, EquipmentState equipment, ArmorEvent reason, bool fall)
        {
            var package = new ZPackage();
            package.Write(Protocol);
            package.Write(player.GetZDOID());
            package.Write(++Sequence);
            package.Write(equipment.Head); package.Write(equipment.Body); package.Write(equipment.Leg);
            package.Write((int)reason); package.Write(fall);
            return package;
        }

        private static void Send(Player player, EquipmentState equipment, ArmorEvent reason, bool fall)
        {
            if (Registered == null || Server == 0) return;
            var package = Request(player, equipment, reason, fall);
            LocalEquipment = equipment;
            NextPulse = Time.time + Settings.NetworkPulseSeconds;
            if (reason != ArmorEvent.Pulse) LastMutation = Sequence;
            if (ZNet.instance.IsServer()) { package.SetPos(0); ReceiveState(ZNet.GetUID(), package); }
            else Registered.InvokeRoutedRPC(Server, StateRpc, new object[] { package });
        }

        private static bool ReadRequest(long sender, ZPackage package, out ZDOID id, out Record record)
        {
            id = default; record = null;
            if (!ZNet.instance || !ZNet.instance.IsServer() || package == null || package.Size() > Settings.MaximumPacketBytes) return false;
            if (package.ReadInt() != Protocol) return false;
            id = package.ReadZDOID();
            long sequence = package.ReadLong();
            var zdo = ZDOMan.instance?.GetZDO(id);
            if (zdo == null) return false;
            bool character = sender == ZNet.GetUID() ? Player.m_localPlayer && Player.m_localPlayer.GetZDOID() == id : ZNet.instance.GetPeer(sender)?.m_characterID == id;
            if (!CombatRules.AcceptSender(sender, zdo.GetOwner(), character)) return false;
            var equipment = new EquipmentState(package.ReadInt(), package.ReadInt(), package.ReadInt());
            int eventValue = package.ReadInt();
            bool fall = package.ReadBool();
            if (eventValue < 0 || eventValue > (int)ArmorEvent.FullBlock) return false;
            var reason = (ArmorEvent)eventValue;
            if (!Records.TryGetValue(id, out record) || record.Owner != sender)
            {
                record = new Record { Owner = sender, Time = Now, Equipment = equipment };
                Records[id] = record;
            }
            if (sequence <= record.Sequence) return false;
            if (record.Equipment.Family == ArmorFamily.Samurai || record.Equipment.Family == ArmorFamily.Storm)
                record.State.Advance(Math.Max(0, Now - record.Time), Settings.Interval(record.Equipment.Family), Settings.Maximum(record.Equipment.Family));
            record.Time = Now;
            if (!equipment.Same(record.Equipment)) record.State.Reset();
            record.Equipment = equipment;
            record.Sequence = sequence;
            if (reason != ArmorEvent.Equipment && !(fall && equipment.Family == ArmorFamily.Storm && !Settings.ResetOnFallDamage.Value))
                record.State.Apply(reason, equipment.Family, Settings.LoseOneStackOnNonPerfectFullBlock.Value);
            return true;
        }

        private static void Reply(long target, ZDOID id, Record record)
        {
            var package = new ZPackage();
            package.Write(Protocol); package.Write(id); package.Write(record.Sequence);
            package.Write(record.Equipment.Head); package.Write(record.Equipment.Body); package.Write(record.Equipment.Leg);
            package.Write(record.State.Stacks); package.Write(record.State.Elapsed);
            if (target == ZNet.GetUID()) { package.SetPos(0); ReceiveReply(ZNet.GetUID(), package); }
            else Registered.InvokeRoutedRPC(target, ReplyRpc, new object[] { package });
        }

        private static void ReceiveState(long sender, ZPackage package)
        {
            try
            {
                if (ReadRequest(sender, package, out var id, out var record)) Reply(sender, id, record);
            }
            catch (Exception error) { Plugin.Log.LogWarning("Rejected armor state packet. " + error.Message); }
        }

        private static void ReceiveReply(long sender, ZPackage package)
        {
            try
            {
                if (sender != Server || package == null || package.Size() > Settings.MaximumPacketBytes || package.ReadInt() != Protocol) return;
                var id = package.ReadZDOID();
                long sequence = package.ReadLong();
                var equipment = new EquipmentState(package.ReadInt(), package.ReadInt(), package.ReadInt());
                int stacks = package.ReadInt();
                double elapsed = package.ReadDouble();
                if (id != LocalCharacter || sequence < LastMutation || sequence <= LastReply || !equipment.Same(LocalEquipment)) return;
                if (double.IsNaN(elapsed) || double.IsInfinity(elapsed) || elapsed < 0) return;
                LastReply = sequence;
                Stacks = Math.Max(0, Math.Min(stacks, Settings.Maximum(equipment.Family)));
                Elapsed = elapsed;
            }
            catch (Exception error) { Plugin.Log.LogWarning("Rejected armor snapshot. " + error.Message); }
        }

        internal static void SendDamage(ZNetView view, string method, object[] parameters)
        {
            var hit = parameters.Length == 1 ? parameters[0] as HitData : null;
            var player = hit?.GetAttacker() as Player;
            if (method != "RPC_Damage" || !IsOwner(player) || Registered == null || Server == 0)
            {
                view.InvokeRPC(method, parameters);
                return;
            }
            var equipment = EquipmentState.Read(player);
            if (!equipment.HasBonuses) { view.InvokeRPC(method, parameters); return; }
            var package = Request(player, equipment, ArmorEvent.Pulse, false);
            LocalEquipment = equipment;
            package.Write(view.GetZDO().m_uid);
            hit.Serialize(ref package);
            if (ZNet.instance.IsServer()) { package.SetPos(0); ReceiveDamage(ZNet.GetUID(), package); }
            else Registered.InvokeRoutedRPC(Server, DamageRpc, new object[] { package });
        }

        private static void ReceiveDamage(long sender, ZPackage package)
        {
            try
            {
                if (!ReadRequest(sender, package, out var id, out var record)) return;
                var targetId = package.ReadZDOID();
                var target = ZDOMan.instance.GetZDO(targetId);
                if (target == null || target.GetOwner() == 0) return;
                var hit = new HitData();
                hit.Deserialize(ref package);
                if (hit.m_attacker != id) return;
                float sword = hit.m_skill == Skills.SkillType.Swords ? CombatRules.SwordBonus(record.Equipment.Family,
                record.Equipment.OriginalPieces, record.State.Stacks, Settings.CoatSword(record.Equipment), Settings.OriginalStackSword.Value) : 0f;
                float slash = CombatRules.SlashBonus(record.Equipment.Family, record.State.Stacks, Settings.EarlySetSlashBonus.Value, Settings.SlashPerStack.Value);
                float baseSlash = hit.m_damage.m_slash;
                hit.m_damage.Modify(CombatRules.Percent(sword));
                hit.m_damage.m_slash *= CombatRules.Percent(slash);
                if (Plugin.LogCounters.Value && (sword != 0f || slash != 0f))
                    Plugin.Log.LogInfo($"armor hit family={record.Equipment.Family} stacks={record.State.Stacks} swordBonus={sword:0.##}% slashBonus={slash:0.##}% slash={baseSlash:0.##}->{hit.m_damage.m_slash:0.##} server={ZNet.GetUID()}");
                Registered.InvokeRoutedRPC(target.GetOwner(), targetId, "RPC_Damage", new object[] { hit });
                Reply(sender, id, record);
            }
            catch (Exception error) { Plugin.Log.LogWarning("Rejected armor damage packet. " + error.Message); }
        }
    }
}
