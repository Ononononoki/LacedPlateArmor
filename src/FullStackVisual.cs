using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace SamuraiArmorPrototype
{
    internal sealed class FullStackVisual : MonoBehaviour
    {
        private const float PulseSeconds = .32f;
        private static readonly Color StormColor = new Color(.38f, .69f, 1f);
        private static readonly Color SteelColor = new Color(1f, .66f, .27f);
        private static readonly Vector3 StormOffset = new Vector3(.19f, .08f, -.12f);
        private static readonly Vector3 SteelOffset = new Vector3(.075f, .10f, -.085f);
        private static readonly Vector3[] StormArc =
        {
            new Vector3(-.045f, -.012f, .012f), new Vector3(-.015f, .014f, .006f),
            new Vector3(.006f, -.006f, 0), new Vector3(.045f, .012f, -.01f)
        };
        private static Material SharedMaterial;
        private Player Wearer;
        private Transform Anchor;
        private LineRenderer Line;
        private ArmorFamily Family;
        private bool Full;
        private float PulseUntil;

        internal static void Add(SkinnedMeshRenderer armor, Player wearer, ArmorFamily family)
        {
            if (!wearer || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || armor.GetComponent<FullStackVisual>()) return;
            string bone = family == ArmorFamily.Storm ? "Spine2" : "Head";
            var anchor = armor.bones.FirstOrDefault(transform => transform && transform.name == bone);
            if (!anchor) return;
            if (!SharedMaterial)
            {
                var shader = Shader.Find("Sprites/Default");
                if (!shader) return;
                SharedMaterial = new Material(shader) { name = "Samurai full stack accent", mainTexture = Texture2D.whiteTexture };
            }

            var visual = armor.gameObject.AddComponent<FullStackVisual>();
            visual.Wearer = wearer;
            visual.Anchor = anchor;
            visual.Family = family;
            var node = new GameObject("Samurai full stack accent") { layer = armor.gameObject.layer };
            node.transform.SetParent(armor.transform, false);
            var line = node.AddComponent<LineRenderer>();
            line.sharedMaterial = SharedMaterial;
            line.useWorldSpace = true;
            line.positionCount = family == ArmorFamily.Storm ? StormArc.Length : 2;
            line.widthCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(.5f, 1), new Keyframe(1, 0));
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            visual.Line = line;
        }

        private void LateUpdate()
        {
            if (!Line || !Anchor) return;
            bool full = NetworkState.IsOwner(Wearer) && !Wearer.IsDead() && NetworkState.Stacks >= Settings.Maximum(Family) &&
                EquipmentState.Read(Wearer).Family == Family;
            if (full && !Full) PulseUntil = Time.time + PulseSeconds;
            Full = full;
            Line.enabled = full;
            if (!full) return;

            float pulse = Mathf.Clamp01((PulseUntil - Time.time) / PulseSeconds);
            bool storm = Family == ArmorFamily.Storm;
            var frame = Wearer.transform;
            var origin = Anchor.position + frame.TransformDirection(storm ? StormOffset : SteelOffset);
            var color = storm ? StormColor : SteelColor;
            color.a = Mathf.Lerp(.23f, .72f, pulse);
            Line.startColor = Line.endColor = color;
            Line.widthMultiplier = Mathf.Lerp(.0025f, .008f, pulse);
            if (storm)
            {
                for (int i = 0; i < StormArc.Length; i++)
                    Line.SetPosition(i, origin + frame.TransformDirection(StormArc[i] * Mathf.Lerp(.55f, 1f, pulse)));
            }
            else
            {
                var length = frame.right * Mathf.Lerp(.018f, .052f, pulse);
                Line.SetPosition(0, origin - length);
                Line.SetPosition(1, origin + length);
            }
        }
    }
}
