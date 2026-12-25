using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace SamuraiArmorPrototype
{
    internal static class ItemIcons
    {
        private static readonly Dictionary<string, Sprite> Icons = new Dictionary<string, Sprite>();
        private static readonly MethodInfo LoadImage = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule")
            ?.GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) });

        internal static Sprite For(ItemDefinition definition)
        {
            string key = Settings.ArtVariant(definition.Variant) + "_" + definition.Slot;
            if (Icons.TryGetValue(key, out var icon)) return icon;
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SamuraiArmorPrototype.item_" + key + ".png"))
            using (var bytes = new MemoryStream())
            {
                if (stream == null || LoadImage == null) throw new InvalidDataException("Missing inventory icon " + key);
                stream.CopyTo(bytes);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                    { name = "SamuraiItem_" + key, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                if (!(bool)LoadImage.Invoke(null, new object[] { texture, bytes.ToArray(), false }))
                    throw new InvalidDataException("Invalid inventory icon " + key);
                icon = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
                icon.name = texture.name;
                Icons.Add(key, icon);
                return icon;
            }
        }
    }
}
