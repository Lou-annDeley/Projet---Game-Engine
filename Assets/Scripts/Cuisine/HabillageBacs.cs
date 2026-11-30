using UnityEngine;

// Bacs d'ingrédients remplis (KAN-110), comme dans Good Pizza Great Pizza, sans modifier IngredientSlot ni la scène.
// - Le bac est rempli de son ingrédient (texture vue de dessus) au lieu d'un ingrédient seul.
// - Plus le stock baisse, plus le niveau descend vers le fond du bac (la surface rapetisse et s'assombrit).
//   À 0, le bac est vide et grisé.
// - Quand on attrape le bac, c'est toujours l'ingrédient seul qui suit la souris (code de Sarah).
// - Un petit couteau apparaît dans le coin des bacs dont l'ingrédient doit passer par la planche.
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

    IngredientSlot slot;
    SpriteRenderer bac, principal, remplissage, couteau;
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
