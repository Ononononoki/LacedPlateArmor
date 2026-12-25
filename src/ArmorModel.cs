using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace SamuraiArmorPrototype
{
    public sealed class ArmorShape : MonoBehaviour
    {
        public string Key;

        private static readonly FieldInfo CameraFirstPerson = AccessTools.TypeByName("CameraMod.CameraMod")?
            .GetField("fpv", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        private Player Wearer;
        private SkinnedMeshRenderer Skin;

        internal void TrackCloseView(Player wearer, SkinnedMeshRenderer skin)
        {
            Wearer = wearer;
            Skin = skin;
            enabled = wearer;
        }

        private void LateUpdate()
        {
            if (!Skin || !Wearer || Wearer != Player.m_localPlayer) return;
            if (!Skin.updateWhenOffscreen) Skin.updateWhenOffscreen = true;
            if (Skin.shadowCastingMode == ShadowCastingMode.ShadowsOnly && CameraFirstPerson?.GetValue(null) is bool fpv && !fpv)
                Skin.shadowCastingMode = ShadowCastingMode.On;
        }
    }

    internal static class ArmorModel
    {
        private const float BaseSmoothness = 0.12f, MetalSmoothness = 0.65f;
        private const string ShelfVisualName = "samurai_display";
        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static readonly MethodInfo LoadImage = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule")
            ?.GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) });

        internal static Mesh MeshFor(string variant, string sex, string slot)
        {
            string key = variant + "_" + sex + "_" + slot;
            if (!Meshes.TryGetValue(key, out var mesh))
            {
                var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SamuraiArmorPrototype." + key + ".bin");
                if (stream == null) throw new FileNotFoundException("Armor mesh is missing", key);
                mesh = RuntimeMesh.Read(stream, key);
                Meshes.Add(key, mesh);
            }
            return mesh;
        }

        private static Material MaterialFor(string variant)
        {
            if (Materials.TryGetValue(variant, out var material)) return material;
            var source = Jotunn.Managers.PrefabManager.Instance.GetPrefab("ArmorFenringChest")
                .GetComponentsInChildren<SkinnedMeshRenderer>(true).First().sharedMaterial;
            material = new Material(source) { name = "SamuraiPrototype_" + variant, color = Color.white };
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SamuraiArmorPrototype." + variant + "_atlas.png"))
            using (var bytes = new MemoryStream())
            {
                if (stream == null || LoadImage == null) throw new InvalidDataException("Armor texture could not be loaded");
                stream.CopyTo(bytes);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = variant + "_atlas", filterMode = FilterMode.Point };
                if (!(bool)LoadImage.Invoke(null, new object[] { texture, bytes.ToArray(), false }))
                    throw new InvalidDataException("Invalid armor texture");
                material.SetTexture("_MainTex", texture);
            }
            ConfigureSurface(material, variant);
            Materials.Add(variant, material);
            return material;
        }

        private static void ConfigureSurface(Material material, string variant)
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SamuraiArmorPrototype." + variant + "_surface.png"))
            using (var bytes = new MemoryStream())
            {
                if (stream == null || LoadImage == null) throw new InvalidDataException("Armor surface mask could not be loaded");
                stream.CopyTo(bytes);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true)
                    { name = variant + "_surface", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                if (!(bool)LoadImage.Invoke(null, new object[] { texture, bytes.ToArray(), false }))
                    throw new InvalidDataException("Invalid armor surface mask");
                material.SetTexture("_MetallicGlossMap", texture);
            }
            foreach (string name in new[] { "_BumpMap", "_EmissionMap" })
                if (material.HasProperty(name)) material.SetTexture(name, null);
            foreach (string name in new[] { "_BumpScale", "_NoiseGlowEnabled", "_Cull" })
                if (material.HasProperty(name)) material.SetFloat(name, 0f);
            if (material.HasProperty("_TwoSidedNormals"))
            {
                material.SetFloat("_TwoSidedNormals", 1f);
                material.EnableKeyword("_TWOSIDEDNORMALS_ON");
            }
            foreach (string name in new[] { "_Metallic", "_UseGlossmap" })
                if (material.HasProperty(name)) material.SetFloat(name, 1f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", BaseSmoothness);
            if (material.HasProperty("_MetalGloss")) material.SetFloat("_MetalGloss", MetalSmoothness);
            if (material.HasProperty("_MetalColor")) material.SetColor("_MetalColor", Color.white);
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", Color.black);
            material.DisableKeyword("_NORMALMAP");
            material.DisableKeyword("NOISEGLOW");
        }

        private static void ConfigureCloth(Material material)
        {
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_UseGlossmap", 0f);
            material.SetFloat("_Glossiness", BaseSmoothness);
            material.SetFloat("_MetalGloss", BaseSmoothness);
        }

        internal static void Build(GameObject prefab, ItemDefinition definition)
        {
            // only the new cloned prefab is stripped of its borrowed visuals
            foreach (Transform child in prefab.transform.Cast<Transform>().ToArray())
                UnityEngine.Object.DestroyImmediate(child.gameObject);
            foreach (var renderer in prefab.GetComponents<Renderer>()) renderer.enabled = false;
            foreach (var particles in prefab.GetComponents<ParticleSystem>()) particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            string variant = Settings.ArtVariant(definition.Variant);
            var material = MaterialFor(variant);
            if (definition.Slot == ItemDrop.ItemData.ItemType.Shoulder)
            {
                material = new Material(material) { name = material.name + "_scarf" };
                ConfigureCloth(material);
            }
            var mesh = MeshFor(variant, "male", definition.Slot.ToString());
            var attach = new GameObject("attach_skin");
            attach.transform.SetParent(prefab.transform, false);
            attach.AddComponent<ArmorShape>().Key = variant + "|" + definition.Slot;
            var node = new GameObject("cloth");
            node.transform.SetParent(attach.transform, false);
            node.transform.localRotation = new Quaternion(-0.7071068f, 0f, 0f, 0.7071068f);
            node.transform.localScale = Vector3.one * 100f;
            var skin = node.AddComponent<SkinnedMeshRenderer>();
            // as many bones as the mesh wants, or unity writes an error line for each helmet. the game puts the wearer's own in
            skin.bones = Enumerable.Repeat(node.transform, mesh.bindposes.Length).ToArray();
            skin.sharedMesh = mesh;
            skin.sharedMaterial = material;
            skin.quality = SkinQuality.Bone4;
            if (definition.Slot == ItemDrop.ItemData.ItemType.Helmet)
            {
                if (definition.Variant != "flametal_heavy") skin.quality = SkinQuality.Bone1;
                skin.updateWhenOffscreen = true;
            }
            skin.localBounds = mesh.bounds;
            attach.SetActive(false);

            string displayName = variant + "_" + definition.Slot + "_display";
            var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SamuraiArmorPrototype." + displayName + ".bin");
            if (stream == null) throw new FileNotFoundException("Compact armor mesh is missing", displayName);
            var dropMesh = RuntimeMesh.ReadDisplay(stream, displayName);
            var drop = DisplayObject("default", prefab.transform, dropMesh, material);
            var collider = drop.AddComponent<BoxCollider>();
            collider.center = dropMesh.bounds.center;
            collider.size = Vector3.Max(dropMesh.bounds.size, Vector3.one * 0.04f);

            // item stands clone the active child without the ground collider
            var shelf = new GameObject(ShelfVisualName);
            shelf.layer = prefab.layer;
            shelf.transform.SetParent(prefab.transform, false);
            shelf.SetActive(false);
            DisplayObject("attachobj", shelf.transform, dropMesh, material);
        }

        private static GameObject DisplayObject(string name, Transform parent, Mesh mesh, Material material)
        {
            var display = new GameObject(name) { layer = parent.gameObject.layer };
            display.transform.SetParent(parent, false);
            display.AddComponent<MeshFilter>().sharedMesh = mesh;
            display.AddComponent<MeshRenderer>().sharedMaterial = material;
            return display;
        }

        internal static GameObject ShelfVisual(GameObject prefab) => prefab ? prefab.transform.Find(ShelfVisualName)?.gameObject : null;

        internal static void Fit(GameObject root, VisEquipment equipment)
        {
            if (!root || !equipment) return;
            var marker = root.GetComponent<ArmorShape>();
            if (!marker || string.IsNullOrEmpty(marker.Key)) return;
            var key = marker.Key.Split('|');
            bool female = equipment.GetModelIndex() == 1;
            var skin = root.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!skin) return;
            var player = equipment.GetComponentInParent<Player>();
            marker.TrackCloseView(player, skin);
            if (player && player == Player.m_localPlayer) skin.updateWhenOffscreen = true;
            string sex = female ? "female" : "male";
            skin.sharedMesh = MeshFor(key[0], sex, key[1]);
            skin.localBounds = skin.sharedMesh.bounds;
            if (key[0] == Settings.ArtVariant("blue_silver") && key[1] == "Chest")
            {
                ConcentrationVisual.Add(skin, player, key[0], sex);
                FullStackVisual.Add(skin, player, ArmorFamily.Storm);
            }
            if (key[0] == Settings.ArtVariant("black_gold") && key[1] == "Helmet")
                FullStackVisual.Add(skin, player, ArmorFamily.Samurai);
            if (Plugin.LogCounters.Value) Plugin.Log.LogInfo($"fit {marker.Key} body={(female ? "female" : "male")} bones={skin.bones.Length} cloth=none");
        }
    }
}
