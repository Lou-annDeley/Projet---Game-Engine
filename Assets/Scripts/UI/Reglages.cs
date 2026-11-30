using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Réglages (KAN-81) : volumes (général, musique, effets) et règles des étoiles.
// - Le panneau est construit par Reglages.ConstruirePanneau : utilisé par le menu principal
//   et par l'engrenage.
// - Engrenage : petite icône dans un coin, présente dans toutes les scènes du jeu. Un clic ouvre
//   les réglages et met le jeu en pause ; « Retour » reprend la partie.
public class Reglages : MonoBehaviour
{
    // ---- Réglages de l'engrenage ----
    static readonly Vector2 coinEngrenage = new Vector2(0f, 1f);      // (0, 1) = en haut à gauche, (1, 0) = en bas à droite
    static readonly Vector2 decalageEngrenage = new Vector2(42f, -35f);  // dans le bandeau du HUD (70 de haut)
    const float tailleEngrenage = 50f;
    const int margeBandeau = 90;                                         // le texte du HUD commence après l'engrenage

    const string RegleEtoiles =
        "<b>1 étoile</b> : tous les clients du niveau sont servis.\n\n" +
        "<b>2 étoiles</b> : en plus, aucun client n'a été servi alors qu'il était furieux.\n\n" +
        "<b>3 étoiles</b> : tout le monde a été servi calme, personne d'énervé.";

    static Reglages instance;
    GameObject engrenage, panneau;
    float ancienTimeScale = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Installer()
    {
        if (instance != null) return;
        var go = new GameObject("Reglages");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Reglages>();
    }

    void Awake()
    {
        var canvasGO = new GameObject("Canvas_Reglages", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;                         // au-dessus du jeu, sous le menu principal (500)
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Engrenage
        var img = CreerImage(canvasGO.transform, "Engrenage", Resources.Load<Sprite>("Interface/engrenage"), Color.white);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = coinEngrenage;
        rt.anchoredPosition = decalageEngrenage;
        rt.sizeDelta = new Vector2(tailleEngrenage, tailleEngrenage);
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var couleurs = b.colors;
        couleurs.highlightedColor = new Color(1f, 0.92f, 0.75f);
        b.colors = couleurs;
        b.onClick.AddListener(Ouvrir);
        img.gameObject.AddComponent<TourneAuSurvol>();
        engrenage = img.gameObject;

        // Panneau, sur un voile sombre
        var voile = CreerImage(canvasGO.transform, "Voile", null, new Color(0f, 0f, 0f, 0.55f));
        voile.raycastTarget = true;
        Etirer(voile.rectTransform);
        ConstruirePanneau(voile.transform, Vector2.zero, Fermer, RetourMenu);
        panneau = voile.gameObject;
        panneau.SetActive(false);
    }

    void Update()
    {
        // Pas d'engrenage par-dessus le menu principal (il a déjà son bouton Réglages)
        bool menuOuvert = FindFirstObjectByType<MenuPrincipal>() != null;
        engrenage.SetActive(!menuOuvert && !panneau.activeSelf);

        // Le texte du bandeau du HUD (pièces...) laisse la place à l'engrenage
        foreach (var groupe in FindObjectsByType<HorizontalLayoutGroup>(FindObjectsSortMode.None))
            if (groupe.name == "Bandeau" && groupe.padding.left < margeBandeau)
            {
                RectOffset p = groupe.padding;
                groupe.padding = new RectOffset(margeBandeau, p.right, p.top, p.bottom);   // recalcule la mise en page
            }
        if (menuOuvert && panneau.activeSelf) Fermer();
    }

    // Abandonne le niveau en cours, revient à la carte et ouvre le menu principal
    void RetourMenu()
    {
        panneau.SetActive(false);
        Time.timeScale = 1f;
        if (SceneManager.GetActiveScene().name == GameManager.SceneCarte) { MenuPrincipal.Ouvrir(true); return; }
        SceneManager.sceneLoaded += MenuApresChargement;
        if (GameManager.Instance != null) GameManager.Instance.RetourCarte();
        else SceneManager.LoadScene(GameManager.SceneCarte);
    }

    static void MenuApresChargement(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != GameManager.SceneCarte) return;
        SceneManager.sceneLoaded -= MenuApresChargement;
        MenuPrincipal.Ouvrir(true);
    }

    void Ouvrir()
    {
        if (panneau.activeSelf) return;
        ancienTimeScale = Time.timeScale;
        Time.timeScale = 0f;                               // pause pendant les réglages
        panneau.SetActive(true);
    }

    void Fermer()
    {
        panneau.SetActive(false);
        Time.timeScale = ancienTimeScale;
    }

    // ================= Panneau (partagé avec le menu principal) =================

    public static GameObject ConstruirePanneau(Transform parent, Vector2 position, UnityAction retour, UnityAction menu = null)
    {
        Font cinzel = Resources.Load<Font>("Polices/Cinzel-Bold");
        Font fell = Resources.Load<Font>("Polices/IMFellEnglish-Regular");

        var racine = new GameObject("Reglages", typeof(RectTransform));
        var r = (RectTransform)racine.transform;
        r.SetParent(parent, false);
        r.anchoredPosition = position;
        r.sizeDelta = new Vector2(1040, 580);
        Transform p = racine.transform;

        var fond = CreerImage(p, "Parchemin", Resources.Load<Sprite>("Interface/parchemin_horizontal"), Color.white);
        fond.type = UnityEngine.UI.Image.Type.Sliced;
        fond.rectTransform.sizeDelta = new Vector2(1040, 580);
        fond.raycastTarget = true;

        Texte(p, "RÉGLAGES", cinzel, 34, Palette.MagentaPotion, new Vector2(0, 230), new Vector2(900, 50));

        // Colonne de gauche : volumes
        Texte(p, "SON", cinzel, 24, Palette.Encre, new Vector2(-250, 165), new Vector2(400, 36));
        Curseur(p, fell, "Général", new Vector2(-250, 95), ReglagesSon.VolumeGeneral, v => ReglagesSon.VolumeGeneral = v);
        Curseur(p, fell, "Musique", new Vector2(-250, 5), ReglagesSon.VolumeMusique, v => ReglagesSon.VolumeMusique = v);
        Curseur(p, fell, "Effets", new Vector2(-250, -85), ReglagesSon.VolumeEffets, v => ReglagesSon.VolumeEffets = v);

        // Colonne de droite : règles des étoiles
        Texte(p, "LES ÉTOILES", cinzel, 24, Palette.Encre, new Vector2(240, 165), new Vector2(420, 36));
        var regles = Texte(p, RegleEtoiles, fell, 24, Palette.Encre, new Vector2(240, 15), new Vector2(420, 260));
        regles.supportRichText = true;
        regles.alignment = TextAnchor.UpperLeft;

        // Bouton Retour (rectangle uni : HabillageInterface pose la plaque de bois et le cadre en laiton)
        if (menu == null) Bouton(p, cinzel, "Retour", Palette.Lavande, new Vector2(0, -215), retour);
        else
        {
            Bouton(p, cinzel, "Reprendre", Palette.MagentaPotion, new Vector2(-170, -215), retour);
            Bouton(p, cinzel, "Menu principal", Palette.Lavande, new Vector2(170, -215), menu);
        }
        return racine;
    }

    // Bouton : rectangle uni (HabillageInterface pose la plaque de bois et le cadre en laiton)
    static void Bouton(Transform parent, Font police, string libelle, Color couleur, Vector2 position, UnityAction action)
    {
        var bouton = CreerImage(parent, "Bouton_" + libelle, null, couleur);
        bouton.raycastTarget = true;
        bouton.rectTransform.anchoredPosition = position;
        bouton.rectTransform.sizeDelta = new Vector2(300, 70);
        var b = bouton.gameObject.AddComponent<Button>();
        b.targetGraphic = bouton;
        b.onClick.AddListener(action);
        Texte(bouton.transform, libelle, police, 28, Palette.Encre, Vector2.zero, new Vector2(280, 64));
    }

    // Curseur de volume : tube en laiton (mêmes images que les barres du jeu) + bouton rond
    static void Curseur(Transform parent, Font police, string nom, Vector2 position, float valeur, UnityAction<float> changement)
    {
        Texte(parent, nom, police, 26, Palette.Encre, position + new Vector2(0, 30), new Vector2(380, 34)).alignment = TextAnchor.MiddleLeft;

        var racine = new GameObject("Curseur_" + nom, typeof(RectTransform));
        var rr = (RectTransform)racine.transform;
        rr.SetParent(parent, false);
        rr.anchoredPosition = position + new Vector2(0, -6);
        rr.sizeDelta = new Vector2(380, 22);

        var fond = Calque(rr, "Fond", "Interface/barre_fond", Color.white, 48f / 32f, 5f);
        fond.raycastTarget = true;

        var zone = new GameObject("Zone", typeof(RectTransform));
        zone.transform.SetParent(rr, false);
        Etirer((RectTransform)zone.transform);
        var rempli = CreerImage(zone.transform, "Remplissage", Resources.Load<Sprite>("Interface/barre_remplissage"), Palette.MagentaPotion);
        rempli.type = UnityEngine.UI.Image.Type.Sliced;
        rempli.pixelsPerUnitMultiplier = 36f / 22f;
        rempli.rectTransform.sizeDelta = Vector2.zero;           // le curseur règle la largeur, pas de taille en plus

        Calque(rr, "Cadre", "Interface/barre_cadre", Color.white, 48f / 32f, 5f);

        var zonePoignee = new GameObject("ZonePoignee", typeof(RectTransform));
        zonePoignee.transform.SetParent(rr, false);
        Etirer((RectTransform)zonePoignee.transform);
        var poignee = CreerImage(zonePoignee.transform, "Poignee", Resources.Load<Sprite>("Interface/bouton_rond"), Color.white);
        poignee.rectTransform.sizeDelta = new Vector2(34, 12);      // + hauteur de la barre (22) = cran de 34 x 34
        poignee.raycastTarget = true;

        var slider = racine.AddComponent<Slider>();
        slider.fillRect = rempli.rectTransform;
        slider.handleRect = poignee.rectTransform;
        slider.targetGraphic = poignee;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = valeur;
        slider.onValueChanged.AddListener(changement);
    }

    static Image Calque(RectTransform parent, string nom, string sprite, Color couleur, float multiplicateur, float marge)
    {
        var img = CreerImage(parent, nom, Resources.Load<Sprite>(sprite), couleur);
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = multiplicateur;
        Etirer(img.rectTransform);
        img.rectTransform.offsetMin = new Vector2(-marge, -marge);
        img.rectTransform.offsetMax = new Vector2(marge, marge);
        return img;
    }

    static Image CreerImage(Transform parent, string nom, Sprite sprite, Color couleur)
    {
        var go = new GameObject(nom, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = couleur;
        img.raycastTarget = false;
        return img;
    }

    // Textes avec la police choisie ici (HabillagePolices n'y touche pas)
    static Text Texte(Transform parent, string contenu, Font police, int taille, Color couleur, Vector2 position, Vector2 dimensions)
    {
        var go = new GameObject("Texte", typeof(RectTransform), typeof(Text), typeof(PoliceDejaPosee));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchoredPosition = position;
        rt.sizeDelta = dimensions;
        var t = go.GetComponent<Text>();
        t.font = police;
        t.fontSize = taille;
        t.color = couleur;
        t.alignment = TextAnchor.MiddleCenter;
        t.text = contenu;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    static void Etirer(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}

// L'engrenage tourne doucement quand la souris passe dessus
public class TourneAuSurvol : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
{
    bool survol;
    public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => survol = true;
    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => survol = false;
    void OnDisable() => survol = false;     // caché pendant les réglages : il ne doit plus tourner après
    void Update()
    {
        if (survol) transform.Rotate(0f, 0f, -90f * Time.unscaledDeltaTime);
    }
}
