#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor-only helper: when you drop the Bandit King's art into Assets/Art/Enemy/Bandit King/
// it plugs it into the prefabs for you.
// Subfolders (like Hair/) are included.
//   - any PNG with "hair" in its name       -> Hair frames on banditKing (sorted by name, so hair1, hair2, hair3)
//   - any PNG with "hand" in its name       -> his Hand
//   - any PNG with "knife" in its name      -> the knives he holds in knife mode
//   - any PNG with "projectile" in its name -> the single flying knife (KnifeProjectile)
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
    static bool IsProjectile(string path) { return Path.GetFileNameWithoutExtension(path).ToLower().Contains("projectile"); }
    static bool IsKnife(string path) { return !IsProjectile(path) && Path.GetFileNameWithoutExtension(path).ToLower().Contains("knife"); }
    static bool IsHand(string path) { return Path.GetFileNameWithoutExtension(path).ToLower().Contains("hand"); }
    static bool IsBossArt(string path) { return IsHair(path) || IsKnife(path) || IsHand(path) || IsProjectile(path); }

    // make sure new hair/knife PNGs import as sprites
    void OnPreprocessTexture()
    {
        if (!InArtFolder(assetPath) || !IsBossArt(assetPath)) return;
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
        if (imported.Any(p => InArtFolder(p) && IsBossArt(p)))
            EditorApplication.delayCall += HookUp;
    }

    [MenuItem("Tools/Bandit King/Hook Up Art")]
    public static void HookUp()
    {
        if (!AssetDatabase.IsValidFolder(ArtFolder)) return;
        string[] pngs = Directory.GetFiles(ArtFolder, "*.png", SearchOption.AllDirectories)
            .Select(p => p.Replace('\\', '/'))
            .OrderBy(p => Path.GetFileName(p), System.StringComparer.OrdinalIgnoreCase)
            .ToArray();

        List<Sprite> hairFrames = pngs.Where(IsHair).Select(LoadSprite).Where(s => s != null).ToList();
        Sprite knife = pngs.Where(IsKnife).Select(LoadSprite).FirstOrDefault(s => s != null);
        Sprite hand = pngs.Where(IsHand).Select(LoadSprite).FirstOrDefault(s => s != null);
        Sprite flying = pngs.Where(IsProjectile).Select(LoadSprite).FirstOrDefault(s => s != null);

        if ((hairFrames.Count > 0 || knife != null || hand != null) && File.Exists(BossPrefab))
        {
            GameObject root = PrefabUtility.LoadPrefabContents(BossPrefab);
            spriteFrameAnimator hair = root.GetComponentInChildren<spriteFrameAnimator>(true);
            if (hair != null && hairFrames.Count > 0)
            {
                hair.frames = hairFrames.ToArray();
                hair.GetComponent<SpriteRenderer>().sprite = hairFrames[0];
            }
            banditKing boss = root.GetComponent<banditKing>();
            if (knife != null && boss != null && boss.heldKnives != null)
                SetSprite(boss.heldKnives.transform, knife);
            if (hand != null) SetSprite(root.transform.Find("Body/Hand"), hand);
            PrefabUtility.SaveAsPrefabAsset(root, BossPrefab);
            PrefabUtility.UnloadPrefabContents(root);
        }

        if (flying != null && File.Exists(KnifePrefab))
        {
            GameObject root = PrefabUtility.LoadPrefabContents(KnifePrefab);
            SetSprite(root.transform, flying);
            PrefabUtility.SaveAsPrefabAsset(root, KnifePrefab);
            PrefabUtility.UnloadPrefabContents(root);
        }

        Debug.Log("Bandit King art hooked up: " + hairFrames.Count + " hair frame(s), hand " + (hand != null ? hand.name : "none")
            + ", held knives " + (knife != null ? knife.name : "none") + ", flying knife " + (flying != null ? flying.name : "none"));
    }

    static void SetSprite(Transform t, Sprite sprite)
    {
        if (t == null) return;
        SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
        if (sr != null) sr.sprite = sprite;
    }

    static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
    }
}
#endif
