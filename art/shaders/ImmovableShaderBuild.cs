using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class ImmovableShaderBuild
{
    private const string ShaderPath = "Assets/ImmovableRefraction.shader";
    private const string BundleName = "samurai_immovable";

    public static void Run()
    {
        try
        {
            var args = Environment.GetCommandLineArgs();
            var output = args[Array.IndexOf(args, "-samuraiShaderOutput") + 1];
            Directory.CreateDirectory(output);
            var source = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (!source || ShaderUtil.ShaderHasError(source) || !source.isSupported)
                throw new InvalidOperationException("Immovable shader had compilation errors or is unsupported.");
            var manifest = BuildPipeline.BuildAssetBundles(output, new[] { new AssetBundleBuild
            {
                assetBundleName = BundleName, assetNames = new[] { ShaderPath }
            } }, BuildAssetBundleOptions.None, BuildTarget.StandaloneWindows64);
            if (!manifest) throw new InvalidOperationException("Immovable bundle build failed.");
            var bundle = AssetBundle.LoadFromMemory(File.ReadAllBytes(Path.Combine(output, BundleName)));
            if (!bundle) throw new InvalidOperationException("Immovable bundle did not load from memory.");
            var shader = bundle.LoadAsset<Shader>("ImmovableRefraction");
            if (!shader || !shader.isSupported) throw new InvalidOperationException("Bundled shader is unsupported.");
            VerifyRefraction(shader, output);
            bundle.Unload(true);
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    private static void VerifyRefraction(Shader shader, string output)
    {
        var camera = new GameObject("refraction camera").AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 1f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.gray;
        var target = new RenderTexture(384, 240, 24);
        camera.targetTexture = target;
        var backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
        backdrop.transform.position = Vector3.forward * 3f;
        backdrop.transform.localScale = new Vector3(3.4f, 2.1f, 1);
        var pattern = new Texture2D(96, 64) { filterMode = FilterMode.Point };
        for (int y = 0; y < pattern.height; y++)
        for (int x = 0; x < pattern.width; x++)
            pattern.SetPixel(x, y, ((x / 5 + y / 8) % 2 == 0) ? Color.white : Color.black);
        pattern.Apply();
        backdrop.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Unlit/Texture")) { mainTexture = pattern };

        var shield = new GameObject("refraction sample");
        shield.transform.position = Vector3.forward * 2f;
        var mesh = new Mesh();
        var positions = new Vector3[8];
        var normals = new Vector3[8];
        var colors = new Color[8];
        var indices = new int[18];
        var xs = new[] { -1.1f, -.6f, .6f, 1.1f };
        for (int i = 0; i < xs.Length; i++)
        {
            int row = 2*i;
            positions[row] = new Vector3(xs[i], -.67f, 0);
            positions[row+1] = new Vector3(xs[i], .67f, 0);
            normals[row] = normals[row+1] = new Vector3(.62f, 0, -.78f).normalized;
            colors[row] = colors[row+1] = new Color(1, 1, 1, i == 0 || i == 3 ? 0 : 1);
            if (i == 3) continue;
            int index = 6*i;
            indices[index] = row; indices[index+1] = row+1; indices[index+2] = row+2;
            indices[index+3] = row+1; indices[index+4] = row+3; indices[index+5] = row+2;
        }
        mesh.vertices = positions;
        mesh.normals = normals;
        mesh.colors = colors;
        mesh.triangles = indices;
        shield.AddComponent<MeshFilter>().sharedMesh = mesh;
        var surface = shield.AddComponent<MeshRenderer>();
        var material = new Material(shader);
        material.SetColor("_Tint", Color.clear);
        surface.sharedMaterial = material;

        var previous = RenderTexture.active;
        Color32[] Sample(bool enabled, string file)
        {
            surface.enabled = enabled;
            camera.Render();
            RenderTexture.active = target;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(output, file), texture.EncodeToPNG());
            var pixels = texture.GetPixels32();
            UnityEngine.Object.DestroyImmediate(texture);
            return pixels;
        }

        var baseline = Sample(false, "shield_before.png");
        var warped = Sample(true, "shield_after.png");
        RenderTexture.active = previous;
        double Difference(int from, int to)
        {
            double sum = 0;
            for (int y = 70; y < 170; y++)
            for (int x = from; x < to; x++)
            {
                int at = y*target.width+x;
                sum += Math.Abs(baseline[at].r-warped[at].r)/255.0;
            }
            return sum / (100*(to-from));
        }

        double center = Difference(130, 250);
        double edge = Math.Max(Difference(61, 67), Difference(317, 323));
        if (center < .12 || edge > .06 || edge >= center/3)
            throw new InvalidOperationException($"Shield image displacement or fading failed. Center {center:F3}, edge {edge:F3}.");
        Debug.Log($"[SAMURAI SHADER] PASS, checkerboard displacement {center:F3}, edge {edge:F3}");
    }
}
