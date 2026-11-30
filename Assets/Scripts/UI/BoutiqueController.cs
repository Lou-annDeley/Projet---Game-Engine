using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Scène Boutique : navigation (KAN-29) ; l'étal et l'achat sont ceux de Sarah (KAN-45).
// Les commandes en cours continuent pendant qu'on est ici, et les tickets restent visibles.
// Avant chaque achat, le vendeur de Lou-Ann demande si on est sûre (bulle avec Oui / Non).
public class BoutiqueController : MonoBehaviour
{
    public ListeNiveaux liste;
    public TicketUI[] tickets = new TicketUI[4];
    public Button rubanRetour;
    public Button rubanCuisine;
    public Text texteMessage;

    GameManager gm;

    void Start()
    {
        gm = GameManager.Assurer(liste);
        for (int i = 0; i < tickets.Length; i++) tickets[i].Initialiser(i);

        rubanRetour.onClick.AddListener(Retour);
        rubanCuisine.onClick.AddListener(() => gm.AllerA(GameManager.SceneCuisine));
    }

    void Retour()
    {
        if (QuestionOuverte) return;
        gm.AllerA(gm.NiveauEnCours ? GameManager.SceneComptoir : GameManager.SceneCarte);
    }

    void Update()
    {
        bool enJeu = gm.NiveauEnCours;
        rubanCuisine.gameObject.SetActive(enJeu);
        foreach (TicketUI t in tickets) t.gameObject.SetActive(enJeu);
        if (enJeu) foreach (TicketUI t in tickets) t.Afficher(gm);

        texteMessage.text = enJeu && gm.ClientsQuiAttendent > 0
            ? "Attention, des clients attendent au comptoir !"
            : "";

        PreparerArticles();
        MettreAJourBulle();

        Keyboard clavier = Keyboard.current;
        if (clavier == null) return;
        if (QuestionOuverte)
        {
            if (clavier.rightArrowKey.wasPressedThisFrame || clavier.numpadPlusKey.wasPressedThisFrame) ChangerQuantite(+1);
            if (clavier.leftArrowKey.wasPressedThisFrame || clavier.numpadMinusKey.wasPressedThisFrame) ChangerQuantite(-1);
            if (clavier.enterKey.wasPressedThisFrame || clavier.oKey.wasPressedThisFrame) RepondreOui();
            else if (clavier.nKey.wasPressedThisFrame || clavier.escapeKey.wasPressedThisFrame) RepondreNon();
            return;
        }
        if (clavier.tabKey.wasPressedThisFrame || clavier.escapeKey.wasPressedThisFrame) Retour();
    }

    // ================================================================
    // Le vendeur demande avant chaque achat
    // ================================================================

    const string NomVendeur = "LE VENDEUR";
    static readonly Vector2 PositionBulle = new Vector2(480f, 315f);   // au-dessus du chapeau du vendeur
    static readonly Vector2 TailleBulle = new Vector2(560f, 270f);
    const int QuantiteMax = 20;   // on en achète au plus 20 d'un coup

    GameObject bulle;
    BulleDialogue dialogue;
    Button boutonOui, boutonNon;
    Text texteOui, texteNon;
    DemandeAchat demande;     // l'article dont on parle
    int quantite = 1;
    GameObject ligneQuantite;   // [ - ]  3  [ + ]   Total : 9 pièces
    Button boutonMoins, boutonPlus;
    Text texteQuantite, texteTotal;
    float fermerDans = -1f;

    public bool QuestionOuverte => bulle != null && bulle.activeSelf && demande != null;

    void PreparerArticles()
    {
        foreach (var article in FindObjectsByType<ArticleBoutique>(FindObjectsSortMode.None))
            if (article.GetComponent<DemandeAchat>() == null)
                article.gameObject.AddComponent<DemandeAchat>().boutique = this;
    }

    public void Demander(DemandeAchat d)
    {
        if (bulle == null) CreerBulle();
        demande = d;
        fermerDans = -1f;
        IngredientData ing = d.Article.ingredient;
        int pieces = ArgentManager.Instance != null ? ArgentManager.Instance.Pieces : 0;
        bool assez = ArgentManager.Instance != null && ArgentManager.Instance.PeutPayer(ing.prixAchat);

        bulle.SetActive(true);
        quantite = 1;
        if (assez)
        {
            dialogue.Afficher(NomVendeur, ing.nom + ", " + Pieces(ing.prixAchat) + " l'unité. Combien je t'en emballe ?");
            boutonOui.gameObject.SetActive(true);
            ligneQuantite.SetActive(true);
            texteNon.text = "Non";
            AfficherQuantite();
        }
        else
        {
            dialogue.Afficher(NomVendeur, ing.nom + " coûte " + ing.prixAchat + " pièces, et tu n'en as que " + pieces +
                                          "... Reviens quand ta bourse sera plus lourde.");
            boutonOui.gameObject.SetActive(false);
            ligneQuantite.SetActive(false);
            texteNon.text = "D'accord";
        }
        boutonNon.gameObject.SetActive(true);
    }

    public void RepondreOui()
    {
        if (!QuestionOuverte || !boutonOui.gameObject.activeSelf) return;
        IngredientData ing = demande.Article.ingredient;
        int achetes = 0;
        for (int i = 0; i < quantite; i++)
        {
            if (ArgentManager.Instance == null || !ArgentManager.Instance.PeutPayer(ing.prixAchat)) break;
            demande.Acheter();
            achetes++;
        }
        dialogue.Afficher(NomVendeur, achetes > 1 ? "Et voilà, " + achetes + " × " + ing.nom + " ! Merci, sorcière." : "Et voilà ! Merci, sorcière.");
        Finir();
    }

    // + et - : combien on en achète (au plus ce qu'on peut payer, et 20)
    public void ChangerQuantite(int pas)
    {
        if (!QuestionOuverte || !ligneQuantite.activeSelf) return;
        quantite = Mathf.Clamp(quantite + pas, 1, QuantiteMaxPayable());
        AfficherQuantite();
    }

    public int Quantite => quantite;

    int QuantiteMaxPayable()
    {
        int prix = Mathf.Max(1, demande.Article.ingredient.prixAchat);
        int pieces = ArgentManager.Instance != null ? ArgentManager.Instance.Pieces : 0;
        return Mathf.Clamp(pieces / prix, 1, QuantiteMax);
    }

    void AfficherQuantite()
    {
        int max = QuantiteMaxPayable();
        texteQuantite.text = quantite.ToString();
        texteTotal.text = "Total : " + Pieces(quantite * demande.Article.ingredient.prixAchat);
        boutonMoins.interactable = quantite > 1;
        boutonPlus.interactable = quantite < max;
    }

    static string Pieces(int n) => n + (n > 1 ? " pièces" : " pièce");

    public void RepondreNon()
    {
        if (!QuestionOuverte) return;
        dialogue.Afficher(NomVendeur, boutonOui.gameObject.activeSelf ? "Comme tu veux. Prends ton temps." : "À bientôt, alors.");
        Finir();
    }

    void Finir()
    {
        demande = null;
        ligneQuantite.SetActive(false);
        boutonOui.gameObject.SetActive(false);
        boutonNon.gameObject.SetActive(false);
        fermerDans = 1.4f;   // la bulle reste un instant, le temps de lire sa réponse
    }

    void MettreAJourBulle()
    {
        if (fermerDans < 0f || bulle == null) return;
        fermerDans -= Time.deltaTime;
        if (fermerDans <= 0f) { bulle.SetActive(false); fermerDans = -1f; }
    }

    // La bulle est faite au premier clic, avec le parchemin des tickets et les rubans de Lou-Ann
    void CreerBulle()
    {
        Transform canvas = rubanRetour.transform.parent;
        bulle = new GameObject("Bulle_Vendeur", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)bulle.transform;
        rt.SetParent(canvas, false);
        rt.anchoredPosition = PositionBulle;
        rt.sizeDelta = TailleBulle;
        var fond = bulle.GetComponent<Image>();
        Image modele = tickets.Length > 0 && tickets[0] != null && tickets[0].bouton != null ? tickets[0].bouton.targetGraphic as Image : null;
        if (modele != null && modele.sprite != null) { fond.sprite = modele.sprite; fond.type = modele.type; fond.color = Color.white; }
        else fond.color = Palette.Parchemin;
        fond.raycastTarget = true;   // les clics sur la bulle ne passent pas jusqu'à l'étal

        // Petite pointe vers le vendeur, en bas à droite
        var pointe = new GameObject("Pointe", typeof(RectTransform), typeof(Image));
        var rp = (RectTransform)pointe.transform;
        rp.SetParent(rt, false);
        rp.anchoredPosition = new Vector2(TailleBulle.x * 0.25f, -TailleBulle.y / 2f + 2f);
        rp.sizeDelta = new Vector2(34f, 34f);
        rp.localEulerAngles = new Vector3(0f, 0f, 45f);
        rp.SetAsFirstSibling();
        var imgPointe = pointe.GetComponent<Image>();
        imgPointe.color = modele != null && modele.sprite != null ? Palette.Hex("#EFE0C2") : Palette.Parchemin;
        imgPointe.raycastTarget = false;

        Font policeNom = tickets.Length > 0 && tickets[0] != null && tickets[0].texteNom != null ? tickets[0].texteNom.font : texteMessage.font;
        Font policeTexte = tickets.Length > 0 && tickets[0] != null && tickets[0].texteRecette != null ? tickets[0].texteRecette.font : texteMessage.font;

        dialogue = bulle.AddComponent<BulleDialogue>();
        dialogue.texteNom = Texte(rt, "Nom", policeNom, 18, Palette.MagentaPotion, new Vector2(0f, 105f), new Vector2(TailleBulle.x - 50f, 28f), TextAnchor.MiddleLeft);
        dialogue.texteNom.fontStyle = FontStyle.Bold;
        dialogue.texte = Texte(rt, "Texte", policeTexte, 25, Palette.Encre, new Vector2(0f, 48f), new Vector2(TailleBulle.x - 50f, 90f), TextAnchor.UpperLeft);

        // Quantité : [ - ]  1  [ + ]   Total : 3 pièces
        ligneQuantite = new GameObject("Quantite", typeof(RectTransform));
        var rq = (RectTransform)ligneQuantite.transform;
        rq.SetParent(rt, false);
        rq.anchoredPosition = new Vector2(0f, -28f);
        rq.sizeDelta = new Vector2(TailleBulle.x - 50f, 50f);
        boutonMoins = CopierRuban("Bouton_Moins", rq, new Vector2(-185f, 0f), out Text texteMoins);
        boutonPlus = CopierRuban("Bouton_Plus", rq, new Vector2(-55f, 0f), out Text textePlus);
        foreach (Button b in new[] { boutonMoins, boutonPlus }) b.transform.localScale = new Vector3(0.3f, 0.62f, 1f);
        // le texte des petits boutons ne doit pas être écrasé par l'échelle
        foreach (Text t in new[] { texteMoins, textePlus }) { t.transform.localScale = new Vector3(0.62f / 0.3f, 1f, 1f); t.fontSize = 34; }
        texteMoins.text = "-";
        textePlus.text = "+";
        boutonMoins.onClick.AddListener(() => ChangerQuantite(-1));
        boutonPlus.onClick.AddListener(() => ChangerQuantite(+1));
        texteQuantite = Texte(rq, "Nombre", policeNom, 30, Palette.Encre, new Vector2(-120f, 0f), new Vector2(60f, 46f), TextAnchor.MiddleCenter);
        texteQuantite.fontStyle = FontStyle.Bold;
        texteTotal = Texte(rq, "Total", policeTexte, 24, Palette.Encre, new Vector2(110f, 0f), new Vector2(240f, 46f), TextAnchor.MiddleLeft);

        boutonOui = CopierRuban("Bouton_Oui", rt, new Vector2(-95f, -95f), out texteOui);
        boutonNon = CopierRuban("Bouton_Non", rt, new Vector2(95f, -95f), out texteNon);
        texteOui.text = "Oui";
        texteNon.text = "Non";
        boutonOui.onClick.AddListener(RepondreOui);
        boutonNon.onClick.AddListener(RepondreNon);
        bulle.SetActive(false);
    }

    static Text Texte(Transform parent, string nom, Font police, int taille, Color couleur, Vector2 position, Vector2 dimension, TextAnchor ancre)
    {
        var go = new GameObject(nom, typeof(RectTransform), typeof(Text));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchoredPosition = position;
        rt.sizeDelta = dimension;
        var t = go.GetComponent<Text>();
        t.font = police;
        t.fontSize = taille;
        t.color = couleur;
        t.alignment = ancre;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    // Un ruban comme « Retour » (même habillage), en plus petit
    Button CopierRuban(string nom, Transform parent, Vector2 position, out Text libelle)
    {
        GameObject copie = Instantiate(rubanRetour.gameObject, parent, false);
        copie.name = nom;
        var rt = (RectTransform)copie.transform;
        rt.anchoredPosition = position;
        rt.localScale = Vector3.one * 0.72f;
        foreach (Transform enfant in copie.transform)
            if (enfant.gameObject.name.StartsWith("Touche_")) enfant.gameObject.SetActive(false);   // pas de « Tab » sur Oui / Non
        Button b = copie.GetComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent();
        b.gameObject.SetActive(true);
        libelle = null;
        foreach (Text t in copie.GetComponentsInChildren<Text>(false)) { libelle = t; break; }
        if (libelle == null)
            libelle = Texte(copie.transform, "Libelle", texteMessage.font, 26, Palette.Encre, Vector2.zero, rt.sizeDelta, TextAnchor.MiddleCenter);
        return b;
    }
}
