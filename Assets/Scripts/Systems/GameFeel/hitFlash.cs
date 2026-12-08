using System.Collections;
using UnityEngine;

// switches the sprites to a flash material for a moment when hit
public class hitFlash : MonoBehaviour
{
    SpriteRenderer[] sprites;
    Material[] normalMaterials;

    void Awake()
    {
        sprites = GetComponentsInChildren<SpriteRenderer>();
        normalMaterials = new Material[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            normalMaterials[i] = sprites[i].sharedMaterial;
        }
    }

    public void flash(Material flashMaterial, float time)
    {
        StopAllCoroutines();
        StartCoroutine(flashRoutine(flashMaterial, time));
    }

    IEnumerator flashRoutine(Material flashMaterial, float time)
    {
        for (int i = 0; i < sprites.Length; i++)
        {
            sprites[i].sharedMaterial = flashMaterial;
        }

        yield return new WaitForSeconds(time);

        for (int i = 0; i < sprites.Length; i++)
        {
            sprites[i].sharedMaterial = normalMaterials[i];
        }
    }
}
