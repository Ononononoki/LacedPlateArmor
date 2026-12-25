using HarmonyLib;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace SamuraiArmorPrototype
{
    internal sealed class ImmovableVisual : MonoBehaviour
    {
        private const int AzimuthSegments = 36, LatitudeSegments = 24;
        private const float SideFadeDegrees = 30f, FadeSeconds = 0.28f;
        private const float RefractionStrength = .0221f;
        private static readonly Vector3 Radius = new Vector3(1.15f, 1.10f, 1.15f);
        private static readonly Vector3 Center = new Vector3(0f, 1.05f, 0f);
        private static readonly Color Tint = new Color(.48f, .65f, .73f, .36f);
        private static readonly int ActiveKey = "SamuraiArmor_ImmovableArc_v1".GetStableHashCode();
        private static readonly int ColorKey = Shader.PropertyToID("_Color");
        private static readonly AccessTools.FieldRef<Character, ZNetView> View =
            AccessTools.FieldRefAccess<Character, ZNetView>("m_nview");
        private static Mesh Hemisphere;
        private static readonly int RefractionKey = Shader.PropertyToID("_Refraction");
        private static readonly int VisibilityKey = Shader.PropertyToID("_Visibility");
        private static Material ArcMaterial;
        private static bool MissingShaderLogged;
        private static bool RefractionMaterial;

        private Player Player;
        private MeshRenderer Surface;
        private MaterialPropertyBlock Properties;
        private float Visibility;
        private ZDO LastData;
        private uint LastRevision;
        private bool ShieldActive;

        private void Awake() => Player = GetComponent<Player>();

        internal static void Publish(Player player, bool active)
        {
            if (!player) return;
            var view = View(player);
            if (!view || !view.IsValid() || !view.IsOwner()) return;
            var data = view.GetZDO();
            if (data.GetBool(ActiveKey, false) != active) data.Set(ActiveKey, active);
        }

        internal static float SideOpacity(float yawDegrees) =>
            Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((90f-Mathf.Abs(yawDegrees))/SideFadeDegrees));

        internal static Mesh CreateHemisphere() => BuildMesh(0, AzimuthSegments, false);

        private static Mesh BuildMesh(int firstColumn, int columnCount, bool neutral)
        {
            int columns = columnCount + 1;
            int count = columns * (LatitudeSegments + 1);
            var vertices = new Vector3[count * 2];
            var colors = new Color[count * 2];
            var normals = new Vector3[count * 2];
            var uvs = new Vector2[count * 2];
            var triangles = new int[columnCount * LatitudeSegments * 12];
            int index = 0;
            for (int row = 0; row <= LatitudeSegments; row++)
            {
                float latitude = Mathf.Lerp(-Mathf.PI/2f, Mathf.PI/2f, row/(float)LatitudeSegments);
                float distance = Mathf.Max(0f, Mathf.Cos(latitude));
                for (int col = 0; col <= columnCount; col++)
                {
                    float yaw = Mathf.Lerp(-90f, 90f, (firstColumn+col)/(float)AzimuthSegments);
                    float angle = yaw * Mathf.Deg2Rad;
                    int vertex = row * columns + col;
                    var direction = new Vector3(distance*Mathf.Sin(angle), Mathf.Sin(latitude),
                        Mathf.Max(0f, distance*Mathf.Cos(angle)));
                    vertices[vertex] = Vector3.Scale(Radius, direction);
                    float silver = .88f + .12f * Mathf.Sin(latitude);
                    float edge = SideOpacity(yaw) * Mathf.Lerp(.52f, 1f, distance);
                    colors[vertex] = neutral ? new Color(1f, 1f, 1f, edge) :
                        new Color(Tint.r*silver, Tint.g*silver, Tint.b*silver, Tint.a * edge);
                    var normal = new Vector3(direction.x/Radius.x, direction.y/Radius.y, direction.z/Radius.z).normalized;
                    normals[vertex] = normal;
                    uvs[vertex] = new Vector2((yaw+90f)/360f, (latitude+Mathf.PI/2f)/Mathf.PI);
                    int inner = vertex + count;
                    vertices[inner] = vertices[vertex];
                    colors[inner] = colors[vertex];
                    normals[inner] = -normal;
                    uvs[inner] = uvs[vertex];
                    if (row == LatitudeSegments || col == columnCount) continue;
                    triangles[index++] = vertex;
                    triangles[index++] = vertex + 1;
                    triangles[index++] = vertex + columns;
                    triangles[index++] = vertex + 1;
                    triangles[index++] = vertex + columns + 1;
                    triangles[index++] = vertex + columns;
                    triangles[index++] = inner;
                    triangles[index++] = inner + columns;
                    triangles[index++] = inner + 1;
                    triangles[index++] = inner + 1;
                    triangles[index++] = inner + columns;
                    triangles[index++] = inner + columns + 1;
                }
            }
            var mesh = new Mesh { name = "Flametal front shield", vertices = vertices, triangles = triangles, colors = colors, normals = normals, uv = uvs };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Shader LoadRefractionShader()
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SamuraiArmorPrototype.samurai_immovable"))
            {
                if (stream == null) return null;
                using (var bytes = new MemoryStream())
                {
                    stream.CopyTo(bytes);
                    var bundle = AssetBundle.LoadFromMemory(bytes.ToArray());
                    if (!bundle) return null;
                    var shader = bundle.LoadAsset<Shader>("ImmovableRefraction");
                    bundle.Unload(false);
                    return shader && shader.isSupported ? shader : null;
                }
            }
        }

        private bool CreateSurface()
        {
            if (!ArcMaterial)
            {
                var shader = LoadRefractionShader();
                RefractionMaterial = shader;
                if (!RefractionMaterial)
                {
                    shader = Shader.Find("Sprites/Default");
                    if (!MissingShaderLogged)
                    {
                        Plugin.Log.LogWarning("Immovable refraction shader is unavailable. Using the tint fallback.");
                        MissingShaderLogged = true;
                    }
                }
                if (!shader) return false;
                ArcMaterial = new Material(shader) { name = "Ashforged front shield" };
                if (!RefractionMaterial) ArcMaterial.mainTexture = Texture2D.whiteTexture;
                else ArcMaterial.SetFloat(RefractionKey, RefractionStrength);
                Hemisphere = BuildMesh(0, AzimuthSegments, RefractionMaterial);
            }
            var node = new GameObject("Flametal half-bubble") { layer = gameObject.layer };
            node.transform.SetParent(transform, false);
            node.transform.localPosition = Center;
            node.AddComponent<MeshFilter>().sharedMesh = Hemisphere;
            Surface = node.AddComponent<MeshRenderer>();
            Surface.sharedMaterial = ArcMaterial;
            Surface.shadowCastingMode = ShadowCastingMode.Off;
            Surface.receiveShadows = false;
            Properties = new MaterialPropertyBlock();
            return true;
        }

        private void LateUpdate()
        {
            if (!Player) return;
            var view = View(Player);
            var data = view && view.IsValid() ? view.GetZDO() : null;
            if (!ReferenceEquals(data, LastData) || (data != null && data.DataRevision != LastRevision))
            {
                LastData = data;
                LastRevision = data?.DataRevision ?? 0;
                ShieldActive = data != null && data.GetBool(ActiveKey, false);
            }
            bool active = ShieldActive && !Player.IsDead();
            if (active && !Surface && !CreateSurface()) return;
            if (!Surface) return;
            Visibility = Mathf.MoveTowards(Visibility, active ? 1f : 0f, Time.deltaTime/FadeSeconds);
            Surface.enabled = Visibility > 0f;
            if (!Surface.enabled) return;
            if (RefractionMaterial) Properties.SetFloat(VisibilityKey, Visibility);
            else Properties.SetColor(ColorKey, new Color(1f, 1f, 1f, Visibility));
            Surface.SetPropertyBlock(Properties);
        }
    }
}
