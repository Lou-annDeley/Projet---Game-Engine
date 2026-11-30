using UnityEngine;
using UnityEngine.UI;

// Barres de progression dans la DA (KAN-88), sans modifier le code ni les scènes de l'équipe.
// Les barres de l'équipe sont des rectangles qui s'étirent (localScale.x = avancement) :
// - la barre de cuisson au-dessus du chaudron (CuisineController) ;
// - les barres « Tours » et « Temps » du mini-jeu de la louche (MiniJeuCuisson).
// On les habille d'un tube en laiton : gorge sombre, liquide brillant de la même couleur, cadre doré.
// Le rectangle d'origine est caché mais continue d'être mis à jour par leur code : on lit son avancement.
// Images dans Assets/Resources/Interface/ : barre_fond, barre_remplissage, barre_cadre.
[DefaultExecutionOrder(10005)]
public class HabillageBarres : MonoBehaviour
{
    // De combien le parchemin du mini-jeu de la louche descend (unités du canvas 1920 x 1080)
    const float agrandissementParchemin = 36f;

    static HabillageBarres instance;
    Sprite sFond, sRemplissage, sCadre;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Installer()
    {
        if (instance != null) return;
        var go = new GameObject("HabillageBarres");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<HabillageBarres>();
    }

    void Awake()
    {
        sFond = Resources.Load<Sprite>("Interface/barre_fond");
        sRemplissage = Resources.Load<Sprite>("Interface/barre_remplissage");
        sCadre = Resources.Load<Sprite>("Interface/barre_cadre");
    }

    void LateUpdate()
    {
        if (sFond == null || sRemplissage == null || sCadre == null) return;

        // Barre de cuisson
        var cuisine = FindFirstObjectByType<CuisineController>();
        if (cuisine != null && cuisine.fondPreparation != null && cuisine.barrePreparation != null)
            Habiller(cuisine.fondPreparation.GetComponent<Image>(), cuisine.barrePreparation);

        // Barres du mini-jeu de la louche
        foreach (var mj in FindObjectsByType<MiniJeuCuisson>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            foreach (Transform t in mj.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "FondBarre")
                {
                    Transform barre = t.Find("Barre");
                    if (barre != null) Habiller(t.GetComponent<Image>(), (RectTransform)barre);
                }
                // Le parchemin descend un peu pour que le cadre des barres ne dépasse pas
                if (t.name == "Panneau" && t.parent != null && t.parent.name == "Cadre" && t.GetComponent<PanneauAgrandi>() == null)
                {
                    t.gameObject.AddComponent<PanneauAgrandi>();
                    var rt = (RectTransform)t;
                    rt.sizeDelta += new Vector2(0f, agrandissementParchemin);
                    rt.anchoredPosition -= new Vector2(0f, agrandissementParchemin / 2f);   // le haut ne bouge pas
                }
            }
    }

    void Habiller(Image fond, RectTransform barre)
    {
        if (fond == null || barre == null || fond.GetComponent<BarreLaiton>() != null) return;
        var b = fond.gameObject.AddComponent<BarreLaiton>();
        b.Construire(fond, barre, sFond, sRemplissage, sCadre);
    }
}

// Marque le parchemin du mini-jeu déjà agrandi
public class PanneauAgrandi : MonoBehaviour { }

// Une barre habillée : suit l'avancement du rectangle d'origine
public class BarreLaiton : MonoBehaviour
{
    // Épaisseur du cadre doré par rapport à la hauteur de la barre (7 px de cadre pour 34 px d'intérieur)
    const float rapportCadre = 7f / 34f;

    RectTransform barreOrigine, liquide;
    Image imageLiquide;

    public void Construire(Image fond, RectTransform barre, Sprite sFond, Sprite sRemplissage, Sprite sCadre)
    {
        barreOrigine = barre;
        float h = fond.rectTransform.rect.height;
        float pad = Mathf.Round(h * rapportCadre);
        float multiplicateur = sCadre.rect.height / (h + 2f * pad);

        // Couleur choisie par le code de l'équipe, puis rectangle d'origine caché
        var imageOrigine = barre.GetComponent<Image>();
        Color couleur = imageOrigine != null ? imageOrigine.color : Palette.MagentaPotion;
        if (imageOrigine != null) imageOrigine.enabled = false;

        // Gorge sombre (le fond d'origine prend l'image, légèrement agrandie sous le cadre)
        var gorge = Calque("Gorge", sFond, Color.white, multiplicateur, pad);
        gorge.transform.SetSiblingIndex(0);
        fond.color = Color.clear;

        // Liquide
        var go = new GameObject("Liquide", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        go.GetComponent<LayoutElement>().ignoreLayout = true;
        liquide = (RectTransform)go.transform;
        liquide.SetParent(transform, false);
        liquide.SetSiblingIndex(barre.GetSiblingIndex() + 1);
        liquide.anchorMin = new Vector2(0f, 0f);
        liquide.anchorMax = new Vector2(0f, 1f);
        liquide.pivot = new Vector2(0f, 0.5f);
        liquide.anchoredPosition = Vector2.zero;
        imageLiquide = go.GetComponent<Image>();
        imageLiquide.sprite = sRemplissage;
        imageLiquide.type = Image.Type.Sliced;
        imageLiquide.pixelsPerUnitMultiplier = sRemplissage.rect.height / Mathf.Max(1f, h);
        imageLiquide.color = new Color(couleur.r, couleur.g, couleur.b, 1f);
        imageLiquide.raycastTarget = false;

        // Cadre doré par-dessus
        var cadre = Calque("Cadre", sCadre, Color.white, multiplicateur, pad);
        cadre.transform.SetSiblingIndex(liquide.GetSiblingIndex() + 1);

        LateUpdate();
    }

    Image Calque(string nom, Sprite sprite, Color couleur, float multiplicateur, float pad)
    {
        var go = new GameObject(nom, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        go.GetComponent<LayoutElement>().ignoreLayout = true;
        var rt = (RectTransform)go.transform;
        rt.SetParent(transform, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(-pad, -pad);
        rt.offsetMax = new Vector2(pad, pad);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = multiplicateur;
        img.color = couleur;
        img.raycastTarget = false;
        return img;
    }

    void LateUpdate()
    {
        if (barreOrigine == null || liquide == null) return;
        float avancement = Mathf.Clamp01(barreOrigine.localScale.x);
        Rect r = ((RectTransform)transform).rect;
        // Le liquide garde ses bouts arrondis : il ne devient jamais plus court que sa hauteur
        liquide.sizeDelta = new Vector2(Mathf.Max(r.height, avancement * r.width), 0f);
        imageLiquide.enabled = avancement > 0.005f;
    }
}
