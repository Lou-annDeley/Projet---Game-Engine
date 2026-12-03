using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Habillage de l'interface (KAN-109).
// Les boutons et les parchemins sont construits en rectangles unis par le code de Syrine et de Sarah ;
// ce script leur pose les illustrations de Lou-Ann au lancement, sans modifier leur code ni leurs scènes.
// - Boutons : plaque de bois (teintée avec la couleur choisie par le code) + cadre en laiton par-dessus.
// - Parchemins (panneaux de la carte, démo, bulle des clients, mini-jeu de cuisson) : feuille de parchemin.
// - Raccourcis clavier : la ligne d'aide en bas de l'écran est retirée.
//     Cuisine : les raccourcis sont écrits sur le parchemin à droite (à la place du résumé de la recette,
//               qu'on retrouve dans le grimoire).
//     Comptoir et boutique : une petite touche est posée à côté de chaque bouton (Tab, B, Espace, 1-4).
// Les images sont en 9-slice (bordures réglées dans l'import) : les coins et le contour gardent
// toujours la même épaisseur à l'écran, quelle que soit la taille du bouton ou du panneau.
// Images dans Assets/Resources/Interface/.
[DefaultExecutionOrder(10000)]   // après les scripts de l'équipe : rien n'apparaît sans habillage, même une image
public class HabillageInterface : MonoBehaviour
{
    // Plus la valeur est grande, plus les coins et le contour sont fins (même valeur partout = même style)
    const float finesseBouton = 2.6f;
    const float finesseTouche = 4f;
    const float finesseParchemin = 1f;

    // Texte des raccourcis sur la feuille de la cuisine : inclinaison (degrés, négatif = sens des aiguilles
    // d'une montre) et décalage (unités du canvas). À ajuster si le texte ne tombe pas pile sur la feuille.
    const float inclinaisonRaccourcis = -40f;
    static readonly Vector2 decalageRaccourcis = new Vector2(-12, 0);

    static HabillageInterface instance;
    Sprite sFond, sCadre, sParcheminH, sParcheminV;
    Font cinzel, fell;
    Sprite sLouche, sLueur, sLueurRonde;
    // Point de l'image de la louche qui suit la souris (0,0 = bas gauche ; 1,1 = haut droite) : le creux de la louche
    static readonly Vector2 piedLouche = new Vector2(0.17f, 0.29f);
    readonly HashSet<int> faits = new HashSet<int>();
    // Halo sombre derrière les consignes : 0 = invisible, 1 = le plus sombre
    const float opaciteHalo = 0.7f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Installer()
    {
        if (instance != null) return;
        var go = new GameObject("HabillageInterface");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<HabillageInterface>();
    }

    void Awake()
    {
        sFond = Resources.Load<Sprite>("Interface/bouton_fond");
        sCadre = Resources.Load<Sprite>("Interface/bouton_cadre");
        sParcheminH = Resources.Load<Sprite>("Interface/parchemin_horizontal");
        sParcheminV = Resources.Load<Sprite>("Interface/parchemin_vertical");
        cinzel = Resources.Load<Font>("Polices/Cinzel-Bold");
        fell = Resources.Load<Font>("Polices/IMFellEnglish-Regular");
        sLouche = Resources.Load<Sprite>("Interface/louche");
        sLueur = Resources.Load<Sprite>("Interface/lueur");
        sLueurRonde = Resources.Load<Sprite>("Interface/lueur_ronde");
    }

    // Chaque image, chaque bouton n'est habillé qu'une fois, dans la même image que sa création
    void LateUpdate()
    {
        foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            if (faits.Add(b.GetInstanceID())) HabillerBouton(b);

        foreach (var img in FindObjectsByType<Image>(FindObjectsSortMode.None))
        {
            if (faits.Contains(img.GetInstanceID())) continue;
            if (img.transform.Find("Lisere") != null || img.GetComponent<BulleDialogue>() != null || EstPanneauMiniJeu(img)
                || (img.name == "Carte" && img.GetComponentInParent<EcranFinNiveau>(true) != null))
            {
                faits.Add(img.GetInstanceID());
                HabillerParchemin(img);
            }
        }

        foreach (var t in FindObjectsByType<Text>(FindObjectsSortMode.None))
        {
            if (t.name == "Touches") t.gameObject.SetActive(false);    // ligne d'aide du bas de l'écran
            if (t.name == "Titre" && t.transform.parent != null && t.transform.parent.name == "Carte") t.gameObject.SetActive(false);   // titre « CARTE DES NIVEAUX »
            if (t.name == "Message" && t.GetComponent<BandeauMessage>() == null) PoserBandeau(t);           // consignes sur un parchemin
        }

        // Démo : halo ovale et doux autour de ce qu'il faut cliquer (pas de coins carrés)
        foreach (var demo in FindObjectsByType<DemoUI>(FindObjectsSortMode.None))
            if (demo.imageSurbrillance != null && sLueurRonde != null)
            {
                var halo = demo.imageSurbrillance;
                if (halo.sprite != sLueurRonde)
                {
                    halo.sprite = sLueurRonde;
                    halo.type = Image.Type.Simple;
                    halo.raycastTarget = false;
                }
                // la démo règle la taille à « cible + 30 » : l'ovale déborde largement pour envelopper la cible
                if (halo.gameObject.activeInHierarchy)
                {
                    Vector2 t = demo.surbrillance.sizeDelta - new Vector2(30f, 30f);
                    demo.surbrillance.sizeDelta = t * 1.55f + new Vector2(70f, 70f);
                }
            }

        // Tickets de commande : petites cartes en parchemin, lueur magenta pour celui qui est choisi
        foreach (var ticket in FindObjectsByType<TicketUI>(FindObjectsSortMode.None))
            HabillerTicket(ticket);

        // Sorcière de la démo : son image reste dans le panneau
        foreach (var demo in FindObjectsByType<DemoUI>(FindObjectsSortMode.None))
            if (demo.portrait != null)
            {
                var rt = demo.portrait.rectTransform;
                var panneau = rt.parent as RectTransform;
                if (panneau != null)
                {
                    rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, 0f);
                    rt.sizeDelta = new Vector2(rt.sizeDelta.x, panneau.rect.height - 40f);
                }
            }

        // Mini-jeu de cuisson : la louche de Lou-Ann suit la souris (si l'image existe)
        if (sLouche != null)
            foreach (var mj in FindObjectsByType<MiniJeuCuisson>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Transform louche = mj.transform.Find("Canvas_MiniJeu/MiniJeu/Louche");
                if (louche == null) continue;
                var img = louche.GetComponent<Image>();
                if (img == null || img.sprite == sLouche) continue;
                img.sprite = sLouche;
                img.color = Color.white;
                img.preserveAspect = true;
                var rt = (RectTransform)louche;
                rt.sizeDelta = new Vector2(180f, 180f * sLouche.rect.height / sLouche.rect.width);   // proportions de l'image
                rt.pivot = piedLouche;
            }

        // « Ça bout... » est déjà écrit au-dessus de la barre de cuisson : pas besoin de le répéter en bas
        var cuisine = FindFirstObjectByType<CuisineController>();
        if (cuisine != null && cuisine.texteService != null && cuisine.texteService.text == "Ça bout...")
            cuisine.texteService.text = "";
    }

    // Seuls les rectangles unis (sprite par défaut de Unity ou aucun sprite) sont remplacés :
    // la cloche, le grimoire, les tickets et les médaillons de la carte gardent leurs images.
    static bool EstRectangleUni(Image img)
    {
        if (img.sprite == null) return true;
        string n = img.sprite.name;
        return n == "UISprite" || n == "Background";
    }

    // Mini-jeu de cuisson de Sarah : « Cadre » violet + « Panneau » couleur parchemin
    static bool EstPanneauMiniJeu(Image img)
    {
        return img.name == "Panneau" && img.transform.parent != null && img.transform.parent.name == "Cadre"
               && img.GetComponentInParent<MiniJeuCuisson>(true) != null;
    }

    // ================= Boutons =================

    void HabillerBouton(Button b)
    {
        var img = b.targetGraphic as Image;
        if (img == null || sFond == null || sCadre == null) return;
        if (!EstRectangleUni(img)) return;
        if (img.GetComponent<BulleDialogue>() != null) return;               // la bulle devient un parchemin
        if (b.GetComponentInParent<Grimoire>(true) != null) return;          // habillé par HabillageGrimoire
        if (b.GetComponentInParent<TicketUI>(true) != null) return;          // tickets : KAN-74
        if (b.name.StartsWith("Niveau_")) return;                             // médaillons : HabillageCarte

        PoserPlaque(img, finesseBouton);

        // Texte lisible sur le bois teinté : encre sur les bois clairs, bougie sur les bois foncés
        Color c = img.color;
        float lum = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
        Color encre = lum > 0.5f ? Palette.Encre : Palette.Bougie;
        foreach (var t in b.GetComponentsInChildren<Text>(true)) t.color = new Color(encre.r, encre.g, encre.b, t.color.a);
        foreach (var t in b.GetComponentsInChildren<TMPro.TMP_Text>(true)) t.color = new Color(encre.r, encre.g, encre.b, t.color.a);

        // Ourlet plat des rubans : remplacé par le cadre
        Transform ourlet = b.transform.Find("Ourlet");
        if (ourlet != null) ourlet.gameObject.SetActive(false);
    }

    // Plaque de bois (teinte de l'image gardée) + cadre en laiton derrière le texte
    void PoserPlaque(Image img, float finesse)
    {
        img.sprite = sFond;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = finesse;
        img.fillCenter = true;

        var go = new GameObject("Cadre_Laiton", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        go.GetComponent<LayoutElement>().ignoreLayout = true;
        var rt = (RectTransform)go.transform;
        rt.SetParent(img.transform, false);
        rt.SetSiblingIndex(0);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var cadre = go.GetComponent<Image>();
        cadre.sprite = sCadre;
        cadre.type = Image.Type.Sliced;
        cadre.pixelsPerUnitMultiplier = finesse;
        cadre.raycastTarget = false;
    }

    // ================= Parchemins =================

    // Bulle des clients : un peu plus haute pour que le bord déchiré ne coupe pas le nom,
    // et assez de place pour 4 lignes (le client relou ajoute une phrase).
    // Si une réplique est encore trop longue, le texte rapetisse au lieu de sortir du parchemin.
    // Elle est aussi remontée juste sous le bandeau du HUD, pour moins cacher les têtes des clients qui attendent.
    const float agrandissementBulle = 40f;
    const float remonteeBulle = 95f;      // le haut de la bulle arrive ~20 px sous le bandeau (70 px)
    static void AgrandirBulle(RectTransform rt, BulleDialogue bulle)
    {
        rt.sizeDelta += new Vector2(0f, agrandissementBulle);
        rt.anchoredPosition += new Vector2(0f, remonteeBulle);
        float haut = rt.sizeDelta.y / 2f;

        var nom = bulle.texteNom.rectTransform;
        nom.anchoredPosition = new Vector2(nom.anchoredPosition.x, haut - 30f);

        if (bulle.texte == null) return;
        var texte = bulle.texte.rectTransform;
        float hautTexte = haut - 50f, basTexte = -haut + 14f;
        texte.sizeDelta = new Vector2(texte.sizeDelta.x, hautTexte - basTexte);
        texte.anchoredPosition = new Vector2(texte.anchoredPosition.x, (hautTexte + basTexte) / 2f);
        bulle.texte.resizeTextForBestFit = true;
        bulle.texte.resizeTextMaxSize = bulle.texte.fontSize;
        bulle.texte.resizeTextMinSize = Mathf.Min(18, bulle.texte.fontSize);
        bulle.texte.verticalOverflow = VerticalWrapMode.Truncate;
    }

    void HabillerParchemin(Image img)
    {
        if (sParcheminH == null || sParcheminV == null) return;
        Vector2 taille = img.rectTransform.rect.size;
        img.sprite = taille.y > taille.x ? sParcheminV : sParcheminH;          // pas d'étirement visible
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = finesseParchemin;
        img.fillCenter = true;
        img.color = new Color(1f, 1f, 1f, img.color.a);                       // le papier garde ses couleurs

        // Liseré, ombre rectangulaire, pointe de la bulle, cadre violet du mini-jeu : remplacés par le bord déchiré
        Transform lisere = img.transform.Find("Lisere");
        if (lisere != null) lisere.gameObject.SetActive(false);
        // Bulle des clients : nom plus grand et plus foncé pour se lire sur le parchemin
        var bulle = img.GetComponent<BulleDialogue>();
        if (bulle != null && bulle.texteNom != null)
        {
            bulle.texteNom.fontSize = Mathf.Max(bulle.texteNom.fontSize, 26);
            bulle.texteNom.color = Palette.Prune;
            AgrandirBulle(img.rectTransform, bulle);
        }
        Transform pointe = img.transform.Find("Pointe");
        if (pointe != null) pointe.gameObject.SetActive(false);
        Transform parent = img.transform.parent;
        if (parent != null && parent.name.EndsWith("_Groupe"))
        {
            Transform ombre = parent.Find("Ombre");
            if (ombre != null) ombre.gameObject.SetActive(false);
        }
        if (EstPanneauMiniJeu(img))
        {
            var cadre = parent.GetComponent<Image>();
            if (cadre != null) cadre.color = Color.clear;
        }
    }

    // ================= Tickets =================

    void HabillerTicket(TicketUI t)
    {
        if (t.bouton == null || sParcheminH == null) return;
        var papier = t.bouton.targetGraphic as Image;
        if (papier == null || papier.sprite == sParcheminH) return;            // déjà habillé
        Vector2 taille = papier.rectTransform.sizeDelta;

        papier.sprite = sParcheminH;
        papier.type = Image.Type.Sliced;
        papier.pixelsPerUnitMultiplier = 2.5f;                                 // bords fins sur une petite carte
        papier.color = Color.white;

        if (t.cadreSelection != null && sLueur != null)
        {
            t.cadreSelection.sprite = sLueur;
            t.cadreSelection.type = Image.Type.Sliced;
            t.cadreSelection.color = Palette.MagentaPotion;
            t.cadreSelection.raycastTarget = false;
            t.cadreSelection.rectTransform.sizeDelta = taille + new Vector2(72f, 72f);
        }

        // Place libre : parchemin très pâle au lieu d'un rectangle lavande
        if (t.placeLibre != null)
        {
            var libre = t.placeLibre.GetComponent<Image>();
            if (libre != null)
            {
                libre.sprite = sParcheminH;
                libre.type = Image.Type.Sliced;
                libre.pixelsPerUnitMultiplier = 2.5f;
                libre.color = new Color(1f, 1f, 1f, 0.18f);
            }
        }
    }

    // ================= Consignes =================

    // « Retourne au comptoir... » : plus grand, sur un halo sombre très doux (discret, ne coupe pas le décor)
    void PoserBandeau(Text t)
    {
        t.fontSize = 24;                                    // + agrandissement de HabillagePolices
        t.horizontalOverflow = HorizontalWrapMode.Overflow;  // une seule ligne : le parchemin suit sa longueur
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;

        var go = new GameObject("Bandeau_Message", typeof(RectTransform), typeof(Image));
        var fond = (RectTransform)go.transform;
        fond.SetParent(t.transform.parent, false);
        fond.SetSiblingIndex(t.transform.GetSiblingIndex());  // juste derrière le texte
        var img = go.GetComponent<Image>();
        img.sprite = Resources.Load<Sprite>("Interface/halo_message");
        img.type = Image.Type.Sliced;
        img.color = new Color(1f, 1f, 1f, opaciteHalo);
        img.raycastTarget = false;
        go.SetActive(false);

        var b = t.gameObject.AddComponent<BandeauMessage>();
        b.texte = t;
        b.fond = fond;
    }

    // ================= Raccourcis clavier =================

    void PoserRaccourcis()
    {
        // Comptoir : une touche à côté de chaque commande
        var comptoir = FindFirstObjectByType<ComptoirController>();
        if (comptoir != null && comptoir.rubanCuisine != null && comptoir.rubanCuisine.transform.Find("Touche_Tab") == null)
        {
            Touche(comptoir.rubanCuisine, "Tab", new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10, 0));
            Touche(comptoir.rubanBoutique, "B", new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10, 0));
            Touche(comptoir.cloche, "Espace", new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-6, -6));
            for (int i = 0; i < comptoir.tickets.Length; i++)
                if (comptoir.tickets[i] != null)
                    Touche(comptoir.tickets[i].bouton, (i + 1).ToString(), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0, -6));
        }

        // Boutique : Tab ou Échap pour revenir
        var boutique = FindFirstObjectByType<BoutiqueController>();
        if (boutique != null && boutique.rubanRetour != null && boutique.rubanRetour.transform.Find("Touche_Tab") == null)
            Touche(boutique.rubanRetour, "Tab", new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10, 0));
    }


    void EcrireParcheminRaccourcis(Transform parchemin)
    {
        if (parchemin == null) return;
        // Le résumé de la recette est retiré (on le retrouve dans le grimoire)
        foreach (Transform enfant in parchemin) enfant.gameObject.SetActive(false);

        // Le texte suit l'inclinaison de la feuille du décor
        var bloc = new GameObject("Raccourcis", typeof(RectTransform));
        var rtBloc = (RectTransform)bloc.transform;
        rtBloc.SetParent(parchemin, false);
        rtBloc.anchoredPosition = decalageRaccourcis;
        rtBloc.sizeDelta = new Vector2(220, 340);
        rtBloc.localEulerAngles = new Vector3(0, 0, inclinaisonRaccourcis);

        Libelle(rtBloc, "RACCOURCIS", cinzel, 20, Palette.MagentaPotion, TextAnchor.MiddleCenter,
            new Vector2(0, 125), new Vector2(200, 30));

        string[,] lignes = { { "Espace", "préparer" }, { "Retour", "vider" }, { "G", "grimoire" },
                             { "Tab", "comptoir" }, { "B", "boutique" } };
        for (int i = 0; i < lignes.GetLength(0); i++)
        {
            float y = 72 - i * 38;
            // touche à droite de sa colonne, action à gauche de la sienne, de part et d'autre de x = -8
            Libelle(rtBloc, lignes[i, 0].ToUpper(), cinzel, 16, Palette.Encre, TextAnchor.MiddleRight,
                new Vector2(-63, y), new Vector2(110, 30));
            Libelle(rtBloc, lignes[i, 1], fell, 20, Palette.Encre, TextAnchor.MiddleLeft,
                new Vector2(57, y), new Vector2(110, 30));
        }
        Libelle(rtBloc, "Glisse les ingrédients\ndans le chaudron.",
            Resources.Load<Font>("Polices/IMFellEnglish-Italic"), 18, Palette.Encre, TextAnchor.MiddleCenter,
            new Vector2(-4, -125), new Vector2(200, 50));
    }

    // Petite touche de clavier (plaque couleur parchemin) accrochée à un bouton
    void Touche(Button cible, string touche, Vector2 ancre, Vector2 pivot, Vector2 decalage)
    {
        if (cible == null || sFond == null) return;
        float largeur = Mathf.Max(34f, 16f + touche.Length * 14f);
        var go = new GameObject("Touche_" + touche, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        go.GetComponent<LayoutElement>().ignoreLayout = true;
        var rt = (RectTransform)go.transform;
        rt.SetParent(cible.transform, false);
        rt.anchorMin = rt.anchorMax = ancre;
        rt.pivot = pivot;
        rt.anchoredPosition = decalage;
        rt.sizeDelta = new Vector2(largeur, 34f);
        var img = go.GetComponent<Image>();
        img.color = Palette.Parchemin;
        img.raycastTarget = false;
        PoserPlaque(img, finesseTouche);
        var t = Libelle(rt, touche.ToUpper(), cinzel, 15, Palette.Encre, TextAnchor.MiddleCenter, Vector2.zero, rt.sizeDelta);
        t.rectTransform.anchoredPosition = new Vector2(0, 1);
    }

    static Text Libelle(Transform parent, string contenu, Font police, int taille, Color couleur, TextAnchor ancre,
        Vector2 position, Vector2 dimensions)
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
        t.alignment = ancre;
        t.text = contenu;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}

// Parchemin derrière un texte de consigne : visible seulement quand il y a un message, à la taille du texte
public class BandeauMessage : MonoBehaviour
{
    public Text texte;
    public RectTransform fond;

    void LateUpdate()
    {
        if (texte == null || fond == null) return;
        bool visible = !string.IsNullOrEmpty(texte.text);
        if (fond.gameObject.activeSelf != visible) fond.gameObject.SetActive(visible);
        if (!visible) return;
        var rt = texte.rectTransform;
        fond.anchorMin = rt.anchorMin;
        fond.anchorMax = rt.anchorMax;
        fond.pivot = rt.pivot;
        fond.anchoredPosition = rt.anchoredPosition;
        fond.sizeDelta = new Vector2(texte.preferredWidth + 160f, texte.preferredHeight + 60f);
    }
}

// Marque les textes créés par les habillages : HabillagePolices n'y touche pas
public class PoliceDejaPosee : MonoBehaviour { }
