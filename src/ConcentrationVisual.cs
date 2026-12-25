using UnityEngine;
using UnityEngine.Rendering;

namespace SamuraiArmorPrototype
{
    internal sealed class ConcentrationVisual : MonoBehaviour
    {
        private const int StitchCount = 3;
        private const float PulseSeconds = .25f;
        private static readonly int ColorKey = Shader.PropertyToID("_Color");
        private static readonly Color Steady = new Color(.42f, .68f, .86f, .64f);
        private static readonly Color Bright = new Color(.59f, .79f, .92f, .82f);
        private static Material SharedMaterial;
        private Player Wearer;
        private SkinnedMeshRenderer[] Stitches;
        private MaterialPropertyBlock Properties;
        private int LastTotal;
        private float PulseUntil;

        internal static void Add(SkinnedMeshRenderer coat, Player wearer, string variant, string sex)
        {
            if (!wearer || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || coat.GetComponent<ConcentrationVisual>()) return;
            if (!SharedMaterial)
            {
                var shader = Shader.Find("Sprites/Default");
                if (!shader) return;
                SharedMaterial = new Material(shader) { name = "Storm collar stitches", mainTexture = Texture2D.whiteTexture };
            }

            var visual = coat.gameObject.AddComponent<ConcentrationVisual>();
            visual.Wearer = wearer;
            visual.Properties = new MaterialPropertyBlock();
            visual.Stitches = new SkinnedMeshRenderer[StitchCount];
            for (int index = 0; index < StitchCount; index++)
            {
                var node = new GameObject("Concentration stitch " + (index + 1)) { layer = coat.gameObject.layer };
                node.transform.SetParent(coat.transform, false);
                var renderer = node.AddComponent<SkinnedMeshRenderer>();
                var mesh = ArmorModel.MeshFor(variant, sex, "Stitch" + (index + 1));
                if (mesh.colors.Length == 0)
                {
                    var colors = new Color[mesh.vertexCount];
                    for (int vertex = 0; vertex < colors.Length; vertex++) colors[vertex] = Color.white;
                    mesh.colors = colors;
                }
                renderer.sharedMesh = mesh;
                renderer.sharedMaterial = SharedMaterial;
                renderer.bones = coat.bones;
                renderer.rootBone = coat.rootBone;
                renderer.localBounds = coat.localBounds;
                renderer.quality = SkinQuality.Bone1;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.enabled = false;
                visual.Stitches[index] = renderer;
            }
        }

        private void LateUpdate()
        {
            if (Stitches == null) return;
            int total = NetworkState.IsOwner(Wearer) && !Wearer.IsDead() &&
                EquipmentState.Read(Wearer).Family == ArmorFamily.Storm ? NetworkState.Stacks : 0;
            if (total > LastTotal && total >= Settings.MaxStacks.Value) PulseUntil = Time.time + PulseSeconds;
            if (total == 0) PulseUntil = 0f;
            LastTotal = total;
            for (int index = 0; index < Stitches.Length; index++)
            {
                var stitch = Stitches[index];
                stitch.enabled = total > index;
                if (!stitch.enabled) continue;
                float pulse = index == Mathf.Min(Settings.MaxStacks.Value, StitchCount) - 1 ? Mathf.Clamp01((PulseUntil - Time.time) / PulseSeconds) : 0f;
                Properties.SetColor(ColorKey, Color.Lerp(Steady, Bright, pulse));
                stitch.SetPropertyBlock(Properties);
            }
        }
    }
}
