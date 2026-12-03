using UnityEngine;

// Bacs d'ingrédients remplis (KAN-110), comme dans Good Pizza Great Pizza, sans modifier IngredientSlot ni la scène.
// - Le bac est rempli de son ingrédient (texture vue de dessus) au lieu d'un ingrédient seul.
// - Plus le stock baisse, plus le niveau descend vers le fond du bac (la surface rapetisse et s'assombrit).
//   À 0, le bac est vide et grisé.
// - Quand on attrape le bac, c'est toujours l'ingrédient seul qui suit la souris (code de Sarah).
// - Un petit couteau apparaît dans le coin des bacs dont l'ingrédient doit passer par la planche.
// - Les bacs d'ingrédients toxiques ont un halo vert poison (niveau 5+).
// Textures : Assets/Resources/Bacs/<nom de la fiche ingrédient>.png (ex. ingr_citrouille.png).
// Sans texture (ingrédients rares), le bac garde l'ingrédient seul comme avant.
[DefaultExecutionOrder(10003)]
public class HabillageBacs : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Installer()
    {
        if (FindFirstObjectByType<HabillageBacs>() != null) return;
        var go = new GameObject("HabillageBacs");
        DontDestroyOnLoad(go);
        go.AddComponent<HabillageBacs>();
    }

    // Les bacs sont créés par l'étagère au lancement de la cuisine : on les équipe dès qu'ils existent
    void LateUpdate()
    {
        foreach (var s in FindObjectsByType<IngredientSlot>(FindObjectsSortMode.None))
            if (s.GetComponent<BacRempli>() == null) s.gameObject.AddComponent<BacRempli>().MettreAJour();
    }
}

[DefaultExecutionOrder(10004)]
public class BacRempli : MonoBehaviour
{
    // Ouverture du bac (bac plein) et fond du bac (presque vide), en fraction de la taille de l'image bac.png
    const float tailleOuverture = 0.825f;
    const float tailleFond = 0.56f;
    const float decalageOuvertureY = 0.005f;
    // Niveau quand il ne reste qu'un ingrédient (0 = fond du bac, 1 = plein)
    const float niveauMinimum = 0.2f;
    // Le remplissage s'assombrit en descendant (ombre des parois) : luminosité au fond
    const float lumiereAuFond = 0.7f;

    // Petit couteau des ingrédients à couper : coin du bac et taille (fraction de la largeur du bac)
    static readonly Vector2 coinCouteau = new Vector2(0.36f, -0.34f);
    const float tailleCouteau = 0.42f;

    // Halo vert autour des bacs d'ingrédients toxiques (comme sur leurs images d'ingrédient seul)
    const float margeHalo = 0.18f;      // largeur du halo, en fraction de la taille du bac
    const float opaciteHalo = 0.75f;
    static Sprite spriteHalo;

    IngredientSlot slot;
    SpriteRenderer bac, principal, remplissage, couteau, halo;
    bool pret;

    void LateUpdate() => MettreAJour();

    public void MettreAJour()
    {
        if (!pret && !Preparer()) return;

        if (remplissage != null)
        {
            int stock = StockManager.Instance != null ? StockManager.Instance.Quantite(slot.ingredient) : 1;
            int plein = Mathf.Max(1, slot.ingredient.stockDepart);
            principal.enabled = false;                                  // l'ingrédient seul ne sert qu'au glisser
            remplissage.enabled = stock > 0;
            if (stock > 0)
            {
                float v = stock >= plein ? 1f : Mathf.Lerp(niveauMinimum, 1f, (stock - 1f) / Mathf.Max(1f, plein - 1f));
                Vector2 tBac = slot.spriteBac.bounds.size;
                float taille = Mathf.Lerp(tailleFond, tailleOuverture, v) * tBac.x;
                remplissage.transform.localScale = Vector3.one * (taille / remplissage.sprite.bounds.size.x);
                remplissage.transform.localPosition = slot.spriteBac.bounds.center
                    + new Vector3(0f, decalageOuvertureY * tBac.y * v, 0f) - remplissage.sprite.bounds.center * remplissage.transform.localScale.x;
                float l = Mathf.Lerp(lumiereAuFond, 1f, v);
                Color c = bac.color;                                         // grisé avec le bac (verrouillé, vide)
                remplissage.color = new Color(c.r * l, c.g * l, c.b * l, c.a);
            }
        }

        // Couteau : seulement quand la découpe est active dans ce niveau et que l'ingrédient est à couper
        var planche = PlancheADecouper.Instance;
        bool aCouper = PlancheADecouper.DecoupeActive && planche.ingredientsADecouper.Contains(slot.ingredient);
        if (aCouper && couteau == null && planche.spriteCouteau != null) couteau = CreerCouteau(planche.spriteCouteau);
        if (couteau != null) couteau.enabled = aCouper;

        // Halo vert des ingrédients toxiques, qui pulse doucement (grisé avec le bac s'il est vide)
        if (slot.ingredient.EstToxique)
        {
            if (halo == null) halo = CreerHalo();
            float pulsation = 0.8f + 0.2f * Mathf.Sin(Time.time * 2.5f);
            Color c = Palette.VertPoison * bac.color;
            c.a = opaciteHalo * pulsation * bac.color.a;
            halo.color = c;
        }
    }

    SpriteRenderer CreerHalo()
    {
        var go = new GameObject("Halo_Poison");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteHalo();
        // La texture contient le bac au centre + la marge du halo de chaque côté
        Vector2 tBac = slot.spriteBac.bounds.size, tHalo = sr.sprite.bounds.size;
        float k = 1f + 2f * margeHalo;
        go.transform.localScale = new Vector3(tBac.x * k / tHalo.x, tBac.y * k / tHalo.y, 1f);
        go.transform.localPosition = slot.spriteBac.bounds.center;
        sr.sortingLayerID = bac.sortingLayerID;
        sr.sortingOrder = bac.sortingOrder + 2;   // centre transparent : on le pose au-dessus du bac, sous le couteau
        return sr;
    }

    // Texture du halo générée par le code (pas de PNG à importer) : carré aux coins arrondis,
    // transparent au centre, qui déborde un peu sur le bord du bac et s'estompe vers l'extérieur
    static Sprite SpriteHalo()
    {
        if (spriteHalo != null) return spriteHalo;
        const int n = 128;
        float bord = 0.5f / (1f + 2f * margeHalo);   // demi-taille du bac dans la texture
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = Mathf.Abs((x + 0.5f) / n - 0.5f), v = Mathf.Abs((y + 0.5f) / n - 0.5f);
                float dedans = Mathf.Max(u, v) - bord;   // < 0 : sur le bac
                float a;
                if (dedans < 0f) a = Mathf.Clamp01(1f + dedans / 0.04f);
                else
                {
                    float dx = Mathf.Max(u - bord, 0f), dy = Mathf.Max(v - bord, 0f);
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / (0.5f - bord));
                    a = (1f - d) * (1f - d);
                }
                pixels[y * n + x] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels(pixels);
        tex.Apply();
        spriteHalo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return spriteHalo;
    }

    // Attend qu'IngredientSlot ait créé l'ingrédient dessiné dans le bac
    bool Preparer()
    {
        slot = GetComponent<IngredientSlot>();
        bac = GetComponent<SpriteRenderer>();
        Transform t = transform.Find("Ingredient");
        if (slot == null || slot.ingredient == null || slot.spriteBac == null || t == null) return false;
        principal = t.GetComponent<SpriteRenderer>();
        if (principal == null) return false;

        var texture = Resources.Load<Sprite>("Bacs/" + slot.ingredient.name);
        if (texture != null)
        {
            var go = new GameObject("Remplissage");
            go.transform.SetParent(transform, false);
            remplissage = go.AddComponent<SpriteRenderer>();
            remplissage.sprite = texture;
            remplissage.sortingLayerID = bac.sortingLayerID;
            remplissage.sortingOrder = bac.sortingOrder + 1;
        }
        pret = true;
        return true;
    }

    SpriteRenderer CreerCouteau(Sprite sprite)
    {
        var go = new GameObject("Icone_Couteau");
        go.transform.SetParent(transform, false);
        Vector2 tailleBac = slot.spriteBac.bounds.size;
        float e = tailleCouteau * tailleBac.x / sprite.bounds.size.x;
        go.transform.localScale = Vector3.one * e;
        go.transform.localRotation = Quaternion.Euler(0f, 0f, 35f);
        go.transform.localPosition = slot.spriteBac.bounds.center
            + new Vector3(coinCouteau.x * tailleBac.x, coinCouteau.y * tailleBac.y, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerID = bac.sortingLayerID;
        sr.sortingOrder = bac.sortingOrder + 3;
        return sr;
    }
}
