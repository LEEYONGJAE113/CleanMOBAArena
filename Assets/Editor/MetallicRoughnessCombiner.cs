using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// metallic 텍스처와 roughness 텍스처를 합쳐 URP Lit의 Metallic Map용 텍스처를 만든다.
///   R(G, B) = metallic,  A = 1 - roughness (= smoothness)
/// 사용법: Project 창에서 이름에 "metal"이 들어간 텍스처와 "rough"가 들어간 텍스처를 함께 선택하고
///         메뉴 Tools → Metallic+Roughness 합치기
/// 결과: metallic 텍스처와 같은 폴더에 "...metallicSmoothness.png" 생성 (sRGB 꺼짐)
/// </summary>
public static class MetallicRoughnessCombiner
{
    private const string MenuPath = "Tools/Metallic+Roughness 합치기";

    [MenuItem(MenuPath)]
    private static void Combine()
    {
        Texture2D metallicTex = null, roughnessTex = null;
        foreach (var obj in Selection.objects)
        {
            if (obj is not Texture2D tex) continue;
            string n = tex.name.ToLowerInvariant();
            if (n.Contains("rough")) roughnessTex = tex;
            else if (n.Contains("metal")) metallicTex = tex;
        }

        if (metallicTex == null || roughnessTex == null)
        {
            EditorUtility.DisplayDialog("Metallic+Roughness 합치기",
                "이름에 'metal'이 들어간 텍스처와 'rough'가 들어간 텍스처를 함께 선택해 주세요.", "확인");
            return;
        }

        string metallicPath = AssetDatabase.GetAssetPath(metallicTex);
        string roughnessPath = AssetDatabase.GetAssetPath(roughnessTex);

        try
        {
            EditorUtility.DisplayProgressBar("Metallic+Roughness 합치기", "텍스처 읽는 중…", 0.2f);

            // 가져오기 설정(압축·Read/Write)과 상관없이 원본 파일에서 직접 읽음
            Texture2D metal = LoadRaw(metallicPath);
            Texture2D rough = LoadRaw(roughnessPath);

            int w = metal.width, h = metal.height;
            Color32[] m = metal.GetPixels32();
            Color32[] r = rough.width == w && rough.height == h ? rough.GetPixels32() : null;
            var result = new Color32[w * h];

            EditorUtility.DisplayProgressBar("Metallic+Roughness 합치기", "합치는 중…", 0.5f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    byte metallic = m[i].r;
                    byte roughness = r != null
                        ? r[i].r
                        // 크기가 다르면 roughness를 metallic 크기에 맞춰 늘려 읽음
                        : (byte)Mathf.RoundToInt(rough.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h).r * 255f);
                    result[i] = new Color32(metallic, metallic, metallic, (byte)(255 - roughness));
                }
            }

            var output = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            output.SetPixels32(result);
            output.Apply();

            EditorUtility.DisplayProgressBar("Metallic+Roughness 합치기", "저장 중…", 0.8f);
            string dir = Path.GetDirectoryName(metallicPath);
            string baseName = Path.GetFileNameWithoutExtension(metallicPath);
            string outPath = Path.Combine(dir, baseName + "Smoothness.png").Replace('\\', '/');
            File.WriteAllBytes(outPath, output.EncodeToPNG());

            Object.DestroyImmediate(metal);
            Object.DestroyImmediate(rough);
            Object.DestroyImmediate(output);

            // 가져오기 설정: 색이 아니라 데이터이므로 sRGB 끔, 알파는 그대로 사용
            AssetDatabase.ImportAsset(outPath);
            if (AssetImporter.GetAtPath(outPath) is TextureImporter importer)
            {
                importer.sRGBTexture = false;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = false;
                importer.SaveAndReimport();
            }

            var created = AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
            Selection.activeObject = created;
            EditorGUIUtility.PingObject(created);
            Debug.Log($"[Metallic+Roughness 합치기] 완료: {outPath}", created);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    [MenuItem(MenuPath, true)]
    private static bool Validate() => Selection.objects.Length >= 2;

    private static Texture2D LoadRaw(string assetPath)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        tex.LoadImage(File.ReadAllBytes(assetPath));
        return tex;
    }
}
