using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu principal (KAN-76) + crédits (KAN-82).
// S'affiche par-dessus la carte des niveaux au lancement du jeu (une seule fois par partie),
// sans scène en plus ni modification du code de l'équipe.
// - Continuer : ferme le menu (la sauvegarde est déjà chargée).
// - Nouvelle partie : efface la sauvegarde (après confirmation s'il y en a une) et repart de zéro.
// - Réglages : volumes (général, musique, effets) et règles des étoiles.
// - Crédits : parchemin avec l'équipe.
// - Quitter : ferme le jeu (sans effet dans l'éditeur Unity).
// Le ruban « Options » de la carte des niveaux devient « Menu » et rouvre ce menu.
// Image de fond facultative : Assets/Resources/Menu/menu_fond.png (sinon fond violet nuit).
public class MenuPrincipal : MonoBehaviour
{
    // ---------- Textes modifiables ----------
    const string Titre = "3Witches";
    const string SousTitre = "Soupes, potions et petits secrets";
    const string TexteCredits =
        "<b>Lou-Ann Deley</b>\nDirection artistique, interface, illustrations\n\n" +
        "<b>Sarah Dorseuil-Massaad</b>\nCuisine, grimoire, boutique, sauvegarde\n\n" +
        "<b>Syrine Hamidi</b>\nClients, comptoir, niveaux\n\n" +
        "<i>Polices : Cinzel et IM Fell English (licence OFL)</i>\n" +
        "<i>Projet Game Engine — ESILV 2026</i>";

    // Décalage horizontal du titre et des boutons (unités du canvas) : à droite de la maison du fond
    const float decalageX = 260f;

    static bool dejaMontre;
    static MenuPrincipal instance;

    bool depuisLaCarte;      // ouvert avec le bouton « Menu » de la carte : on peut toujours reprendre
    Font cinzel, fell, fellItalique;
    Sprite parcheminV, parcheminH;
    CanvasGroup groupe;
    GameObject panneauBoutons, panneauCredits, panneauConfirmation, panneauReglages;
    float fermeture = -1f;

    // Remis à zéro à chaque Play (même si « Enter Play Mode Options » est activé dans Unity)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { dejaMontre = false; instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AuLancement()
    {
        if (dejaMontre || SceneManager.GetActiveScene().name != GameManager.SceneCarte) return;
        dejaMontre = true;
        Ouvrir(false);
    }

    // Ouvre le menu (au lancement, ou avec le bouton « Menu » de la carte des niveaux)
    public static void Ouvrir(bool depuisLaCarte)
    {
        if (instance != null) return;
        var go = new GameObject("MenuPrincipal");
        go.SetActive(false);                                  // Awake attend que depuisLaCarte soit réglé
        instance = go.AddComponent<MenuPrincipal>();
        instance.depuisLaCarte = depuisLaCarte;
        go.SetActive(true);
    }

    void OnDestroy() { if (instance == this) instance = null; }

    void Awake()
    {
        cinzel = Resources.Load<Font>("Polices/Cinzel-Bold");
        fell = Resources.Load<Font>("Polices/IMFellEnglish-Regular");
        fellItalique = Resources.Load<Font>("Polices/IMFellEnglish-Italic");
        parcheminV = Resources.Load<Sprite>("Interface/parchemin_vertical");
        parcheminH = Resources.Load<Sprite>("Interface/parchemin_horizontal");
        Construire();
    }

    void Update()
    {
        if (fermeture < 0f) return;
        fermeture += Time.unscaledDeltaTime / 0.4f;           // fondu de 0,4 s
        groupe.alpha = 1f - fermeture;
        if (fermeture >= 1f) Destroy(gameObject);
    }

    // ================= Actions =================

    void Continuer()
    {
        groupe.interactable = false;
        groupe.blocksRaycasts = false;
        fermeture = 0f;
    }

    void NouvellePartie()
    {
        if (Sauvegarde.Existe || depuisLaCarte) Montrer(panneauConfirmation);
        else Continuer();                                      // rien à effacer : on commence
    }

    void ConfirmerNouvellePartie()
    {
        Sauvegarde.Effacer();
        // Les gestionnaires gardent la partie en mémoire : on les détruit pour repartir de zéro
        if (GameManager.Instance != null) Destroy(GameManager.Instance.gameObject);
        if (StockManager.Instance != null) Destroy(StockManager.Instance.gameObject);
        Destroy(gameObject);
        SceneManager.LoadScene(GameManager.SceneCarte);
    }

    void Quitter()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;     // dans Unity : arrête le Play
#else
        Application.Quit();
#endif
    }

    void Montrer(GameObject panneau)
    {
        panneauBoutons.SetActive(panneau == panneauBoutons);
        panneauCredits.SetActive(panneau == panneauCredits);
        panneauConfirmation.SetActive(panneau == panneauConfirmation);
        panneauReglages.SetActive(panneau == panneauReglages);
    }

    // ================= Construction =================

    void Construire()
    {
        var canvasGO = new GameObject("Canvas_Menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster), typeof(CanvasGroup));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;                            // au-dessus de tout (HUD, fins, grimoire)
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        groupe = canvasGO.GetComponent<CanvasGroup>();
        Transform racine = canvasGO.transform;

        // Fond : illustration si elle existe, sinon nuit violette
        var fond = CreerImage(racine, "Fond", Resources.Load<Sprite>("Menu/menu_fond"), Palette.NuitViolette);
        Etirer(fond.rectTransform);
        fond.raycastTarget = true;                            // bloque les clics sur la carte derrière
        if (fond.sprite != null) fond.color = Color.white;
        var voile = CreerImage(racine, "Voile", null, new Color(0.05f, 0.02f, 0.09f, fond.sprite != null ? 0.35f : 0f));
        Etirer(voile.rectTransform);

        // Titre
        var ombre = Texte(racine, Titre, cinzel, 120, new Color(0.1f, 0.04f, 0.12f, 0.8f), new Vector2(decalageX + 4, 296), new Vector2(1000, 160));
        Texte(racine, Titre, cinzel, 120, Palette.Bougie, new Vector2(decalageX, 300), new Vector2(1000, 160));
        Texte(racine, SousTitre, fellItalique, 40, Palette.Parchemin, new Vector2(decalageX, 200), new Vector2(1000, 60));
        ombre.name = "Titre_Ombre";

        // Boutons
        panneauBoutons = Vide(racine, "Boutons", new Vector2(decalageX, -110), new Vector2(420, 460));
        float y = 150f;
        bool reprendre = Sauvegarde.Existe || depuisLaCarte;
        if (reprendre) { Bouton(panneauBoutons.transform, "Continuer", Palette.MagentaPotion, y, Continuer); y -= 100f; }
        Bouton(panneauBoutons.transform, "Nouvelle partie", reprendre ? Palette.Lavande : Palette.MagentaPotion, y, NouvellePartie); y -= 100f;
        Bouton(panneauBoutons.transform, "Réglages", Palette.Lavande, y, () => Montrer(panneauReglages)); y -= 100f;
        Bouton(panneauBoutons.transform, "Crédits", Palette.Lavande, y, () => Montrer(panneauCredits)); y -= 100f;
        Bouton(panneauBoutons.transform, "Quitter", Palette.Prune, y, Quitter);

        // Crédits
        panneauCredits = Vide(racine, "Credits", new Vector2(decalageX, -130), new Vector2(720, 640));
        Parchemin(panneauCredits.transform, parcheminV, new Vector2(720, 640));
        Texte(panneauCredits.transform, "CRÉDITS", cinzel, 34, Palette.MagentaPotion, new Vector2(0, 245), new Vector2(600, 50));
        var credits = Texte(panneauCredits.transform, TexteCredits, fell, 27, Palette.Encre, new Vector2(0, -10), new Vector2(600, 440));
        credits.supportRichText = true;
        credits.lineSpacing = 0.95f;
        Bouton(panneauCredits.transform, "Retour", Palette.Lavande, -270f, () => Montrer(panneauBoutons));
        panneauCredits.SetActive(false);

        // Réglages : même panneau que l'engrenage en jeu (Reglages.cs)
        panneauReglages = Reglages.ConstruirePanneau(racine, new Vector2(decalageX - 40f, -170), () => Montrer(panneauBoutons));
        panneauReglages.SetActive(false);

        // Confirmation de la nouvelle partie
        panneauConfirmation = Vide(racine, "Confirmation", new Vector2(decalageX, -110), new Vector2(760, 340));
        Parchemin(panneauConfirmation.transform, parcheminH, new Vector2(760, 340));
        Texte(panneauConfirmation.transform, "NOUVELLE PARTIE ?", cinzel, 32, Palette.MagentaPotion, new Vector2(0, 100), new Vector2(660, 50));
        Texte(panneauConfirmation.transform, "Ta progression, ton argent et ton stock seront effacés.", fell, 28,
            Palette.Encre, new Vector2(0, 30), new Vector2(640, 80));
        Bouton(panneauConfirmation.transform, "Effacer", Palette.MagentaPotion, -80f, ConfirmerNouvellePartie, -150f, 260f);
        Bouton(panneauConfirmation.transform, "Annuler", Palette.Lavande, -80f, () => Montrer(panneauBoutons), 150f, 260f);
        panneauConfirmation.SetActive(false);
    }

    // ================= Outils =================

    // Bouton : rectangle uni + texte en gras ; HabillageInterface et HabillagePolices posent la plaque
    // de bois, le cadre en laiton et la police Cinzel automatiquement.
    void Bouton(Transform parent, string libelle, Color couleur, float y, UnityEngine.Events.UnityAction action,
        float x = 0f, float largeur = 360f)
    {
        var img = CreerImage(parent, "Bouton_" + libelle, null, couleur);
        img.raycastTarget = true;
        img.rectTransform.anchoredPosition = new Vector2(x, y);
        img.rectTransform.sizeDelta = new Vector2(largeur, 76);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(action);
        var t = Texte(img.transform, libelle, cinzel, 30, Palette.Bougie, Vector2.zero, new Vector2(largeur - 40, 70));
    }

    void Parchemin(Transform parent, Sprite sprite, Vector2 taille)
    {
        var img = CreerImage(parent, "Parchemin", sprite, Color.white);
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.rectTransform.sizeDelta = taille;
        img.raycastTarget = true;
        img.transform.SetAsFirstSibling();
    }

    static GameObject Vide(Transform parent, string nom, Vector2 position, Vector2 taille)
    {
        var go = new GameObject(nom, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchoredPosition = position;
        rt.sizeDelta = taille;
        return go;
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

    // Textes du menu : police choisie ici (HabillagePolices n'y touche pas)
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

// Ruban « Options » de la carte (sans effet pour l'instant, KAN-81) → « Menu » : rouvre le menu principal
[DefaultExecutionOrder(10003)]
public class BoutonMenuCarte : MonoBehaviour
{
    CarteNiveaux carteTraitee;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Installer()
    {
        var go = new GameObject("BoutonMenuCarte");
        DontDestroyOnLoad(go);
        go.AddComponent<BoutonMenuCarte>();
    }

    // Après le Start de la carte (qui branche son propre message sur le ruban)
    void LateUpdate()
    {
        var carte = FindFirstObjectByType<CarteNiveaux>();
        if (carte == null || carte == carteTraitee || carte.rubanOptions == null) return;
        carteTraitee = carte;
        carte.rubanOptions.onClick.RemoveAllListeners();
        carte.rubanOptions.onClick.AddListener(() => MenuPrincipal.Ouvrir(true));
        var texte = carte.rubanOptions.GetComponentInChildren<Text>(true);
        if (texte != null) texte.text = "Menu";
    }
}
