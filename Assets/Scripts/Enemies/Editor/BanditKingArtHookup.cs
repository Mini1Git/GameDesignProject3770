#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor-only helper: when you drop the Bandit King's art into Assets/Art/Enemy/Bandit King/
// it plugs it into the prefabs for you.
//   - any PNG with "hair" in its name  -> Hair frames on banditKing (sorted by name, so hair_1, hair_2, hair_3)
//   - any PNG with "knife" in its name -> KnifeProjectile sprite and the knives he holds in knife mode
// You can also run it by hand from the menu: Tools > Bandit King > Hook Up Art.

public class BanditKingArtHookup : AssetPostprocessor
{
    const string ArtFolder = "Assets/Art/Enemy/Bandit King";
    const string BossPrefab = "Assets/Prefabs/Enemies/banditKing.prefab";
    const string KnifePrefab = "Assets/Prefabs/Projectiles/KnifeProjectile.prefab";

    static bool InArtFolder(string path)
    {
        return path.Replace('\\', '/').StartsWith(ArtFolder + "/") && path.ToLower().EndsWith(".png");
    }

    static bool IsHair(string path) { return Path.GetFileNameWithoutExtension(path).ToLower().Contains("hair"); }
    static bool IsKnife(string path) { return Path.GetFileNameWithoutExtension(path).ToLower().Contains("knife"); }

    // make sure new hair/knife PNGs import as sprites
    void OnPreprocessTexture()
    {
        if (!InArtFolder(assetPath) || !(IsHair(assetPath) || IsKnife(assetPath))) return;
        TextureImporter importer = (TextureImporter)assetImporter;
        if (importer.importSettingsMissing) // only on first import, never overrides your own settings
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }

    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (imported.Any(p => InArtFolder(p) && (IsHair(p) || IsKnife(p))))
            EditorApplication.delayCall += HookUp;
    }

    [MenuItem("Tools/Bandit King/Hook Up Art")]
    public static void HookUp()
    {
        if (!AssetDatabase.IsValidFolder(ArtFolder)) return;
        string[] pngs = Directory.GetFiles(ArtFolder, "*.png")
            .Select(p => p.Replace('\\', '/'))
            .OrderBy(p => p, System.StringComparer.OrdinalIgnoreCase)
            .ToArray();

        List<Sprite> hairFrames = pngs.Where(IsHair).Select(LoadSprite).Where(s => s != null).ToList();
        Sprite knife = pngs.Where(IsKnife).Select(LoadSprite).FirstOrDefault(s => s != null);

        if (hairFrames.Count > 0 && File.Exists(BossPrefab))
        {
            GameObject root = PrefabUtility.LoadPrefabContents(BossPrefab);
            spriteFrameAnimator hair = root.GetComponentInChildren<spriteFrameAnimator>(true);
            if (hair != null)
            {
                hair.frames = hairFrames.ToArray();
                hair.GetComponent<SpriteRenderer>().sprite = hairFrames[0];
            }
            if (knife != null) SetHeldKnife(root, knife);
            PrefabUtility.SaveAsPrefabAsset(root, BossPrefab);
            PrefabUtility.UnloadPrefabContents(root);
        }
        else if (knife != null && File.Exists(BossPrefab))
        {
            GameObject root = PrefabUtility.LoadPrefabContents(BossPrefab);
            SetHeldKnife(root, knife);
            PrefabUtility.SaveAsPrefabAsset(root, BossPrefab);
            PrefabUtility.UnloadPrefabContents(root);
        }

        if (knife != null && File.Exists(KnifePrefab))
        {
            GameObject root = PrefabUtility.LoadPrefabContents(KnifePrefab);
            SpriteRenderer sr = root.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sprite = knife;
            PrefabUtility.SaveAsPrefabAsset(root, KnifePrefab);
            PrefabUtility.UnloadPrefabContents(root);
        }

        if (hairFrames.Count > 0 || knife != null)
            Debug.Log("Bandit King art hooked up: " + hairFrames.Count + " hair frame(s), knife " + (knife != null ? knife.name : "not found"));
    }

    static void SetHeldKnife(GameObject root, Sprite knife)
    {
        banditKing boss = root.GetComponent<banditKing>();
        if (boss == null || boss.heldKnives == null) return;
        SpriteRenderer sr = boss.heldKnives.GetComponent<SpriteRenderer>();
        if (sr != null) sr.sprite = knife;
    }

    static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
    }
}
#endif
