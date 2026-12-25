using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace SamuraiArmorPrototype
{
    internal static class VanillaArmorModel
    {
        private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
        private static readonly MethodInfo LoadImage = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule")
            ?.GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) });

        internal static void Apply(GameObject prefab, ItemDefinition definition)
        {
            var copies = new Dictionary<Material, Material>();
            var applied = new HashSet<MaterialTextureDefinition>();
            Func<Material, Material> recolor = source =>
            {
                if (!source) return source;
                if (copies.TryGetValue(source, out var cached)) return cached;
                string name = source.name.Replace(" (Instance)", "");
                Material result = null;
                foreach (var swap in definition.Textures)
                {
                    if (name != swap.Material) continue;
                    if (!source.HasProperty(swap.Property))
                        throw new InvalidOperationException("Native material property missing " + name + " " + swap.Property);
                    if (!result) result = new Material(source) { name = definition.Prefab + "_" + name };
                    result.SetTexture(swap.Property, Load(swap.Resource));
                    applied.Add(swap);
                }
                copies[source] = result ? result : source;
                return copies[source];
            };
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = recolor(materials[i]);
                renderer.sharedMaterials = materials;
            }
            var shared = prefab.GetComponent<ItemDrop>().m_itemData.m_shared;
            shared.m_armorMaterial = recolor(shared.m_armorMaterial);
            if (applied.Count != definition.Textures.Length)
                throw new InvalidOperationException("Native recolor plan was not fully applied for " + definition.Prefab);
        }

        private static Texture2D Load(string resource)
        {
            if (Textures.TryGetValue(resource, out var cached)) return cached;
            byte[] bytes;
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SamuraiArmorPrototype." + resource))
            {
                if (stream == null) throw new FileNotFoundException("Missing native recolor texture", resource);
                using (var memory = new MemoryStream())
                {
                    stream.CopyTo(memory);
                    bytes = memory.ToArray();
                }
            }
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                { name = resource, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            if (LoadImage == null || !(bool)LoadImage.Invoke(null, new object[] { texture, bytes, true }))
                throw new InvalidDataException("Cannot decode native recolor " + resource);
            Textures[resource] = texture;
            return texture;
        }
    }
}
