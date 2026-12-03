using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Scène Cuisine : par-dessus le travail de l'équipe (décor de Lou-Ann, étagère, glisser-déposer,
// chaudron et grimoire de Sarah), ce script ajoute la boucle de jeu :
// les commandes en cours, le parchemin qui coche les ingrédients, Préparer / Vider,
// la préparation prête (bol ou fiole) et le retour au comptoir.
public class CuisineController : MonoBehaviour
{
    [Header("Données")]
    public ListeNiveaux liste;
    public NiveauData niveauParDefaut;

    [Header("Objets de l'équipe (trouvés par le menu de construction)")]
    public Chaudron chaudron;
    public Grimoire grimoire;
    [Tooltip("Mini-jeu de mélange (KAN-33, Sarah). Vide = trouvé automatiquement.")]
    public MiniJeuCuisson miniJeu;

    [Header("Mini-tickets")]
    public TicketUI[] tickets = new TicketUI[4];

    [Header("Parchemin (celui du décor, à droite)")]
    public Text titreCommande;
    public Text nomRecette;
    public Text listeIngredients;

    [Header("Préparation")]
    public GameObject fondPreparation;
    public RectTransform barrePreparation;
    public Button boutonPreparer;
    public Button boutonVider;

    [Header("Préparation prête")]
    public GameObject bol;
    public Image liquideBol;
    public GameObject fiole;
    public Image liquideFiole;
    public Text texteService;
    public Button boutonJeter;

    [Header("Navigation")]
    public Button rubanComptoir;
    public Button rubanBoutique;
    public Text texteMessage;

    [Header("Démo")]
    public DemoUI demo;

    GameManager gm;
    bool chaudronRestaure;
    int preparationsVues;
    GameObject livreGrimoire;
    PlatsPrets plats;   // les préparations finies attendent sur le côté (2 ou 3)
    const float EcartPlats = -240f;   // vers la gauche
    readonly HashSet<int> boutonsJeterRelies = new HashSet<int> { 0 };
    Text texteCompteur;

    void Start()
    {
        gm = GameManager.Assurer(liste);
        if (!gm.NiveauEnCours)
            gm.LancerNiveau(niveauParDefaut != null ? niveauParDefaut : liste.niveaux[0]);

        for (int i = 0; i < tickets.Length; i++) tickets[i].Initialiser(i);

        rubanComptoir.onClick.AddListener(() => gm.AllerA(GameManager.SceneComptoir));
        rubanBoutique.onClick.AddListener(() => gm.AllerA(GameManager.SceneBoutique));
        boutonPreparer.onClick.AddListener(Preparer);
        boutonVider.onClick.AddListener(Vider);
        boutonJeter.onClick.AddListener(() => gm.JeterPreparation(0));
        plats = new PlatsPrets(bol, liquideBol, fiole, liquideFiole, texteService, boutonJeter, new Vector2(EcartPlats, 0f));
        CreerCompteur();

        if (chaudron == null) chaudron = FindFirstObjectByType<Chaudron>();
        if (grimoire == null) grimoire = FindFirstObjectByType<Grimoire>();
        if (miniJeu == null) miniJeu = FindFirstObjectByType<MiniJeuCuisson>();
        if (chaudron != null) chaudron.ContenuChange += SurContenuChange;

        CreerClocheArrivee();
        PoserRaccourcis();
        GameManager.ClientArrive += SurClientArrive;

        gm.SignalerArrivee(GameManager.SceneCuisine);
    }

    void OnDestroy()
    {
        if (chaudron != null) chaudron.ContenuChange -= SurContenuChange;
        GameManager.ClientArrive -= SurClientArrive;
    }

    // ------------------------------------------------------------------
    // KAN-106 : une cloche qui sonne en cuisine quand un client entre au comptoir.
    // Créée au lancement (pas besoin de toucher à la scène), à gauche sous les rubans.
    // ------------------------------------------------------------------

    RectTransform clocheArrivee;
    RectTransform domeCloche;
    Text texteCloche;
    float clocheRestante;
    const float DureeCloche = 2.5f;

    void CreerClocheArrivee()
    {
        Transform canvas = rubanComptoir.transform.parent;
        Image modele = rubanComptoir.GetComponent<Image>();
        Font police = texteService != null ? texteService.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        clocheArrivee = NouvelleImage(canvas, "Cloche_Arrivee", modele, Palette.Lavande, new Vector2(-830, 100), new Vector2(220, 64));
        domeCloche = NouvelleImage(clocheArrivee, "Dome", modele, Palette.Laiton, new Vector2(-72, 6), new Vector2(40, 36));
        NouvelleImage(domeCloche, "Bord", modele, Palette.Cuivre, new Vector2(0, -18), new Vector2(52, 8));
        NouvelleImage(domeCloche, "Battant", modele, Palette.Cuivre, new Vector2(0, -26), new Vector2(10, 10));

        var go = new GameObject("Texte", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(clocheArrivee, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = new Vector2(24, 0);
        rt.sizeDelta = new Vector2(150, 56);
        texteCloche = go.GetComponent<Text>();
        texteCloche.font = police;
        texteCloche.fontSize = 19;
        texteCloche.fontStyle = FontStyle.Bold;
        texteCloche.alignment = TextAnchor.MiddleCenter;
        texteCloche.color = Palette.Encre;
        texteCloche.raycastTarget = false;
        texteCloche.text = "Un client\narrive !";

        clocheArrivee.gameObject.SetActive(false);
    }

    static RectTransform NouvelleImage(Transform parent, string nom, Image modele, Color couleur, Vector2 position, Vector2 taille)
    {
        var go = new GameObject(nom, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = position;
        rt.sizeDelta = taille;
        var image = go.GetComponent<Image>();
        if (modele != null) { image.sprite = modele.sprite; image.type = modele.type; }
        image.color = couleur;
        image.raycastTarget = false;
        return rt;
    }

    // KAN-100 : alerte en cuisine quand le client relou est sur le point de partir
    RectTransform alerteRelou;
    Text texteAlerte;
    const float SeuilAlerte = 0.35f;   // reste de patience (35 %)

    void SurveillerRelou()
    {
        CommandeClient presse = null;
        foreach (CommandeClient c in gm.File)
            if (c.estRelou && !c.EnTrainDePartir && c.RatioPatience < SeuilAlerte) { presse = c; break; }

        if (presse == null)
        {
            if (alerteRelou != null) alerteRelou.gameObject.SetActive(false);
            return;
        }
        if (alerteRelou == null) CreerAlerteRelou();
        alerteRelou.gameObject.SetActive(true);
        texteAlerte.text = "(!) " + presse.Nom + "\ns'impatiente : vite,\nil va partir !";
        float pulsation = 0.75f + 0.25f * Mathf.Abs(Mathf.Sin(Time.time * 6f));
        alerteRelou.GetComponent<Image>().color = Palette.AvecAlpha(Palette.Hex("#A8324A"), pulsation);
    }

    void CreerAlerteRelou()
    {
        Transform canvas = rubanComptoir.transform.parent;
        Image modele = rubanComptoir.GetComponent<Image>();
        // sous la cloche d'arrivée, à gauche
        alerteRelou = NouvelleImage(canvas, "Alerte_Relou", modele, Palette.Hex("#A8324A"), new Vector2(-830, 6), new Vector2(230, 88));
        var go = new GameObject("Texte", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(alerteRelou, false);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(214, 80);
        texteAlerte = go.GetComponent<Text>();
        texteAlerte.font = texteService != null ? texteService.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        texteAlerte.fontSize = 16;
        texteAlerte.fontStyle = FontStyle.Bold;
        texteAlerte.alignment = TextAnchor.MiddleCenter;
        texteAlerte.color = Palette.Bougie;
        texteAlerte.raycastTarget = false;
    }

    void SurClientArrive(CommandeClient c)
    {
        if (clocheArrivee == null) return;
        clocheRestante = DureeCloche;
        texteCloche.text = c.estRelou ? "Un client\npressé !" : "Un client\narrive !";
        clocheArrivee.gameObject.SetActive(true);
    }

    void AnimerCloche()
    {
        if (clocheArrivee == null || clocheRestante <= 0f) return;
        clocheRestante -= Time.deltaTime;
        domeCloche.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(Time.time * 18f) * 18f * Mathf.Clamp01(clocheRestante));
        if (clocheRestante <= 0f) clocheArrivee.gameObject.SetActive(false);
    }

    void SurContenuChange()
    {
        gm.SynchroniserChaudron(chaudron.Contenu);
    }

    // KAN-33 (Sarah) : le mini-jeu de mélange passe avant la cuisson.
    // S'il n'y a pas de mini-jeu dans la scène, on lance directement la cuisson comme avant.
    void Preparer()
    {
        if (miniJeu != null && miniJeu.isActiveAndEnabled) miniJeu.Demarrer();
        else gm.LancerPreparation();
    }

    void Vider()
    {
        if (gm.EnPreparation || chaudron == null) return;
        if (miniJeu != null && miniJeu.EnCours) return;
        chaudron.Vider();
    }

    void Update()
    {
        if (!gm.NiveauEnCours) return;
        RelierAuChaudron();
        RelierAuGrimoire();
        LireClavier();
        AnimerCloche();
        SurveillerRelou();

        foreach (TicketUI t in tickets) t.Afficher(gm);
        // (le parchemin affiche maintenant les raccourcis, voir PoserRaccourcis)
        MettreAJourPreparation();
        MettreAJourService();

        texteMessage.text = gm.NiveauTermine
            ? "La journée est finie : retourne au comptoir pour le bilan."
            : gm.Message;
    }

    // Le chaudron de Sarah ne garde rien d'une scène à l'autre :
    // au retour en cuisine on le remplit avec ce que le GameManager a gardé.
    void RelierAuChaudron()
    {
        if (chaudron == null) return;

        if (!chaudronRestaure)
        {
            chaudronRestaure = true;   // une frame après Start, quand le chaudron est prêt
            preparationsVues = gm.PreparationsFinies;
            chaudron.ContenuChange -= SurContenuChange;
            foreach (var ingredient in gm.ContenuChaudron) chaudron.AjouterIngredient(ingredient);
            chaudron.ContenuChange += SurContenuChange;
        }

        // La préparation est finie : on vide le chaudron
        if (preparationsVues != gm.PreparationsFinies)
        {
            preparationsVues = gm.PreparationsFinies;
            chaudron.ContenuChange -= SurContenuChange;
            chaudron.Vider();
            chaudron.ContenuChange += SurContenuChange;
        }
    }

    // Le ruban et le livre du grimoire sont créés par le script de Sarah au lancement
    void RelierAuGrimoire()
    {
        if (grimoire == null) return;
        if (livreGrimoire == null)
        {
            Transform t = grimoire.transform.Find("Canvas_Grimoire/Livre");
            if (t != null) livreGrimoire = t.gameObject;
            if (demo != null && demo.cibles[(int)EtapeDemo.Grimoire] == null)
                demo.cibles[(int)EtapeDemo.Grimoire] = TrouverRubanGrimoire();
        }
        if (livreGrimoire != null && livreGrimoire.activeSelf) gm.SignalerGrimoireOuvert();
    }

    RectTransform TrouverRubanGrimoire()
    {
        foreach (Button b in grimoire.GetComponentsInChildren<Button>(true))
        {
            Text t = b.GetComponentInChildren<Text>(true);
            if (t != null && t.text == "Grimoire") return (RectTransform)b.transform;
        }
        return null;
    }

    // Tab : comptoir, B : boutique, G : grimoire, Espace : préparer, Retour arrière : vider
    void LireClavier()
    {
        Keyboard clavier = Keyboard.current;
        if (clavier == null) return;

        if (clavier.tabKey.wasPressedThisFrame) gm.AllerA(GameManager.SceneComptoir);
        if (clavier.bKey.wasPressedThisFrame) gm.AllerA(GameManager.SceneBoutique);
        if (clavier.gKey.wasPressedThisFrame && grimoire != null) grimoire.Basculer();
        if (livreGrimoire != null && livreGrimoire.activeSelf) return;
        if (miniJeu != null && miniJeu.EnCours) return;
        if (clavier.spaceKey.wasPressedThisFrame) Preparer();
        if (clavier.backspaceKey.wasPressedThisFrame) Vider();
    }

    // ---------- Parchemin en bas à droite : les raccourcis clavier ----------
    // Avant, il montrait la recette de la commande choisie ; elle est maintenant dans le grimoire (G)
    // et sur les mini-tickets. Les textes suivent l'inclinaison de la feuille du décor.

    const float InclinaisonFeuille = -14f;

    void PoserRaccourcis()
    {
        Transform feuille = titreCommande != null ? titreCommande.transform.parent : null;
        if (feuille == null || feuille.Find("Raccourcis") != null) return;
        foreach (Transform enfant in feuille) enfant.gameObject.SetActive(false);   // l'ancien résumé de recette
        Transform aide = feuille.parent != null ? feuille.parent.Find("Touches") : null;   // l'ancienne ligne d'aide : en double
        if (aide != null) aide.gameObject.SetActive(false);
        feuille.localEulerAngles = new Vector3(0f, 0f, InclinaisonFeuille);

        Font titre = Resources.Load<Font>("Polices/Cinzel-Bold");
        Font ecriture = Resources.Load<Font>("Polices/IMFellEnglish-Regular");
        Font italique = Resources.Load<Font>("Polices/IMFellEnglish-Italic");
        Font secours = titreCommande.font;

        var bloc = new GameObject("Raccourcis", typeof(RectTransform));
        var rtBloc = (RectTransform)bloc.transform;
        rtBloc.SetParent(feuille, false);
        rtBloc.anchoredPosition = new Vector2(-6f, 0f);
        rtBloc.sizeDelta = new Vector2(230f, 330f);

        Ligne(rtBloc, "RACCOURCIS", titre ?? secours, 21, Palette.MagentaPotion, TextAnchor.MiddleCenter, new Vector2(0, 128), new Vector2(220, 30));
        string[,] lignes =
        {
            { "ESPACE", "préparer" }, { "RETOUR", "vider" }, { "G", "grimoire" },
            { "TAB", "comptoir" }, { "B", "boutique" },
        };
        for (int i = 0; i < lignes.GetLength(0); i++)
        {
            float y = 80 - i * 36;
            Ligne(rtBloc, lignes[i, 0], titre ?? secours, 16, Palette.Encre, TextAnchor.MiddleRight, new Vector2(-60, y), new Vector2(110, 30));
            Ligne(rtBloc, lignes[i, 1], ecriture ?? secours, 20, Palette.Encre, TextAnchor.MiddleLeft, new Vector2(58, y), new Vector2(110, 30));
        }
        Ligne(rtBloc, "Glisse les ingrédients\ndans le chaudron.", italique ?? secours, 18, Palette.Encre, TextAnchor.MiddleCenter,
            new Vector2(0, -118), new Vector2(220, 50));
    }

    static void Ligne(Transform parent, string texte, Font police, int taille, Color couleur, TextAnchor alignement,
        Vector2 position, Vector2 dimensions)
    {
        // PoliceDejaPosee : l'habillage des polices de Lou-Ann ne repasse pas dessus
        var go = new GameObject("Texte", typeof(RectTransform), typeof(Text), typeof(PoliceDejaPosee));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchoredPosition = position;
        rt.sizeDelta = dimensions;
        var t = go.GetComponent<Text>();
        t.font = police;
        t.fontSize = taille;
        t.color = couleur;
        t.alignment = alignement;
        t.text = texte;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
    }

    void MettreAJourPreparation()
    {
        fondPreparation.SetActive(gm.EnPreparation);
        float avancement = 1f - gm.PreparationRestante / GameManager.DureePreparation;
        barrePreparation.localScale = new Vector3(Mathf.Clamp01(avancement), 1f, 1f);

        boutonPreparer.interactable = gm.PeutPreparer;
        boutonVider.interactable = !gm.EnPreparation && gm.ContenuChaudron.Count > 0;
    }

    // ---------- Bol (soupes) et fiole (potions, remèdes) : sprites de Lou-Ann ----------

    void MettreAJourService()
    {
        plats.Afficher(gm.PotionsPretes, true);
        if (gm.PotionsPretes.Count == 0) texteService.text = gm.EnPreparation ? "Ça bout..." : "";

        // Chaque plat a son bouton « Jeter »
        for (int i = 1; i < plats.Nombre; i++)
        {
            if (boutonsJeterRelies.Contains(i)) continue;
            Button b = plats.Obtenir(i).jeter;
            if (b == null) continue;
            int index = i;
            b.onClick.AddListener(() => gm.JeterPreparation(index));
            boutonsJeterRelies.Add(i);
        }

        if (texteCompteur != null)
        {
            int pretes = gm.PotionsPretes.Count;
            texteCompteur.text = "Prêtes : " + pretes + " / " + gm.PlacesPreparations;
            texteCompteur.color = gm.PlanDeTravailPlein ? Palette.Hex("#E8A0B8") : Palette.AvecAlpha(Palette.Parchemin, 0.9f);
        }
    }

    // « Prêtes : 1 / 2 » au-dessus des plats : combien de préparations on peut encore garder d'avance
    void CreerCompteur()
    {
        if (texteService == null) return;
        var go = new GameObject("Compteur_Preparations", typeof(RectTransform), typeof(Text));
        var rt = (RectTransform)go.transform;
        rt.SetParent(texteService.transform.parent, false);
        // Au-dessus du premier plat (le bol), à droite de la planche à découper :
        // la planche s'arrête vers x = -238 sur l'écran de référence
        Vector2 basPlat = ((RectTransform)bol.transform).anchoredPosition;
        rt.anchoredPosition = new Vector2(basPlat.x + 20f, basPlat.y + 130f);
        rt.sizeDelta = new Vector2(200f, 30f);
        texteCompteur = go.GetComponent<Text>();
        texteCompteur.font = texteService.font;
        texteCompteur.fontSize = 20;
        texteCompteur.fontStyle = FontStyle.Bold;
        texteCompteur.alignment = TextAnchor.MiddleCenter;
        texteCompteur.raycastTarget = false;
        texteCompteur.horizontalOverflow = HorizontalWrapMode.Wrap;   // rétrécit plutôt que de déborder sur la planche
        texteCompteur.resizeTextForBestFit = true;
        texteCompteur.resizeTextMinSize = 12;
        texteCompteur.resizeTextMaxSize = 20;
    }
}
