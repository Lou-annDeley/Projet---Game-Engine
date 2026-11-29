using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Textes posés dans le décor (KAN-109) : noms des ingrédients, étiquettes de la boutique, texte de la planche.
// Ils sont créés en « TextMesh » par le code de Sarah ; ce script les habille sans modifier son code.
// - Police IM Fell English, couleur bougie, petite ombre d'encre pour se lire sur le bois.
// - Cuisine : le nom d'un bac n'est plus écrit sous le bac (il passait sous les boutons et devant les
//   autres bacs) : il s'affiche sur une petite étiquette en parchemin, au-dessus de tout, au survol.
// - Boutique : le compteur « Pièces » en bas est retiré (déjà affiché dans le HUD).
[DefaultExecutionOrder(10002)]
public class HabillageTextesMonde : MonoBehaviour
{
    const float tailleEtiquetteBoutique = 0.85f;   // étiquettes nom / prix / stock de la boutique
    static readonly Vector3 decalageOmbre = new Vector3(0.02f, -0.02f, 0f);

    static HabillageTextesMonde instance;
    Font fell, cinzel;
    Sprite parchemin;
    readonly HashSet<int> faits = new HashSet<int>();
    readonly List<(TextMesh source, TextMesh ombre)> ombres = new List<(TextMesh, TextMesh)>();

    // Étiquette de survol (cuisine)
    RectTransform etiquette;
    Text texteEtiquette;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Installer()
    {
        if (instance != null) return;
        var go = new GameObject("HabillageTextesMonde");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<HabillageTextesMonde>();
    }

    void Awake()
    {
        fell = Resources.Load<Font>("Polices/IMFellEnglish-Regular");
        cinzel = Resources.Load<Font>("Polices/Cinzel-Bold");
        parchemin = Resources.Load<Sprite>("Interface/parchemin_horizontal");
        CreerEtiquette();
    }

    void LateUpdate()
    {
        foreach (var tm in FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (faits.Add(tm.GetInstanceID())) Habiller(tm);

        // Les ombres suivent leur texte (contenu, couleur transparente ou non)
        for (int i = ombres.Count - 1; i >= 0; i--)
        {
            var (source, ombre) = ombres[i];
            if (source == null || ombre == null) { ombres.RemoveAt(i); continue; }
            ombre.text = source.text;
            ombre.transform.position = source.transform.position + decalageOmbre;
        }

        AfficherEtiquetteSurvol();
    }

    void Habiller(TextMesh tm)
    {
        if (fell == null || tm.name == "Ombre_Texte") return;

        // Noms sous les bacs de la cuisine : remplacés par l'étiquette de survol
        if (tm.GetComponentInParent<IngredientSlot>(true) != null && (tm.name == "Nom" || tm.name == "OmbreNom"))
        {
            tm.GetComponent<MeshRenderer>().enabled = false;
            return;
        }
        // Compteur de pièces de la boutique : déjà dans le HUD
        if (tm.GetComponentInParent<AffichageArgent>(true) != null)
        {
            tm.GetComponent<MeshRenderer>().enabled = false;
            return;
        }

        PoserPolice(tm, fell);
        tm.color = new Color(Palette.Bougie.r, Palette.Bougie.g, Palette.Bougie.b, tm.color.a);
        if (tm.GetComponentInParent<ArticleBoutique>(true) != null) tm.characterSize *= tailleEtiquetteBoutique;

        // Ombre d'encre derrière le texte
        var go = new GameObject("Ombre_Texte");
        go.transform.SetParent(tm.transform, false);
        var ombre = go.AddComponent<TextMesh>();
        PoserPolice(ombre, fell);
        ombre.fontSize = tm.fontSize;
        ombre.characterSize = tm.characterSize;
        ombre.anchor = tm.anchor;
        ombre.alignment = tm.alignment;
        ombre.lineSpacing = tm.lineSpacing;
        ombre.color = new Color(0.1f, 0.06f, 0.03f, 0.9f);
        var mr = tm.GetComponent<MeshRenderer>();
        var mrOmbre = go.GetComponent<MeshRenderer>();
        mrOmbre.sortingLayerID = mr.sortingLayerID;
        mrOmbre.sortingOrder = mr.sortingOrder - 1;
        ombres.Add((tm, ombre));
        ombre.text = tm.text;
        go.transform.position = tm.transform.position + decalageOmbre;
    }

    static void PoserPolice(TextMesh tm, Font police)
    {
        tm.font = police;
        tm.GetComponent<MeshRenderer>().sharedMaterial = police.material;
    }

    // ---------- Étiquette de survol ----------

    void CreerEtiquette()
    {
        var canvasGO = new GameObject("Canvas_Etiquette", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 95;                      // au-dessus des boutons, sous le grimoire (100)
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var go = new GameObject("Etiquette", typeof(RectTransform), typeof(Image));
        etiquette = (RectTransform)go.transform;
        etiquette.SetParent(canvasGO.transform, false);
        etiquette.anchorMin = etiquette.anchorMax = Vector2.zero;
        etiquette.pivot = new Vector2(0.5f, 1f);
        var img = go.GetComponent<Image>();
        img.sprite = parchemin;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 3f;             // bords fins sur une petite étiquette
        img.raycastTarget = false;

        var t = new GameObject("Texte", typeof(RectTransform), typeof(Text), typeof(PoliceDejaPosee));
        var rt = (RectTransform)t.transform;
        rt.SetParent(etiquette, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        texteEtiquette = t.GetComponent<Text>();
        texteEtiquette.font = cinzel;
        texteEtiquette.fontSize = 20;
        texteEtiquette.color = Palette.Encre;
        texteEtiquette.alignment = TextAnchor.MiddleCenter;
        texteEtiquette.horizontalOverflow = HorizontalWrapMode.Overflow;
        texteEtiquette.raycastTarget = false;
        go.SetActive(false);
    }

    void AfficherEtiquetteSurvol()
    {
        if (etiquette == null) return;
        TextMesh survole = null;
        foreach (var slot in FindObjectsByType<IngredientSlot>(FindObjectsSortMode.None))
        {
            Transform nom = slot.transform.Find("Nom");
            if (nom != null && nom.gameObject.activeInHierarchy) { survole = nom.GetComponent<TextMesh>(); break; }
        }
        Camera cam = Camera.main;
        if (survole == null || cam == null) { etiquette.gameObject.SetActive(false); return; }

        string nomIngredient = survole.text.Replace("\n", " ");
        texteEtiquette.text = nomIngredient;
        float largeur = texteEtiquette.preferredWidth + 44f;

        // Position : sous le bac (là où était le nom), en unités du canvas 1920 x 1080
        var canvas = (RectTransform)etiquette.parent;
        Vector2 ecran = cam.WorldToScreenPoint(survole.transform.position);
        Vector2 taille = canvas.rect.size;
        Vector2 p = new Vector2(ecran.x / Screen.width * taille.x, ecran.y / Screen.height * taille.y);
        p.x = Mathf.Clamp(p.x, largeur / 2f + 10f, taille.x - largeur / 2f - 10f);

        etiquette.sizeDelta = new Vector2(largeur, 46f);
        etiquette.anchoredPosition = p;
        etiquette.gameObject.SetActive(true);
    }
}
