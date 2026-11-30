using UnityEngine;
using UnityEngine.UI;

// Un ticket de commande sur parchemin (jusqu'à 4, KAN-38).
// Un clic dessus sélectionne la commande : le client vient au comptoir
// et le parchemin de la cuisine affiche sa recette.
public class TicketUI : MonoBehaviour
{
    public Button bouton;
    public GameObject contenu;
    public GameObject placeLibre;
    public Image cadreSelection;
    public Text texteNom;
    public Text texteRecette;
    public Text texteEtat;
    public Image[] points = new Image[3];
    [Tooltip("En cuisine : afficher les ingrédients qui manquent")]
    public bool afficherManques;

    int index;
    Vector3 positionContenu;
    bool positionNotee;

    public void Initialiser(int indexDansLaFile)
    {
        index = indexDansLaFile;
        bouton.onClick.AddListener(() =>
        {
            if (GameManager.Instance != null) GameManager.Instance.Selectionner(index);
        });
    }

    public void Afficher(GameManager gm)
    {
        bool occupe = index < gm.File.Count;
        contenu.SetActive(occupe);
        placeLibre.SetActive(!occupe);
        bouton.interactable = occupe;
        cadreSelection.enabled = false;
        if (!occupe) return;

        CommandeClient c = gm.File[index];
        cadreSelection.enabled = c == gm.Selection;
        texteNom.text = c.Metier.ToUpper();
        // KAN-100 : le client relou se repère tout de suite
        if (c.estRelou) texteNom.text = "<color=#A8324A>(!)</color> " + texteNom.text;
        texteRecette.text = c.EstUnRemede ? "<color=#597CB0>Remède :</color> " + c.NomCommande : c.NomCommande;

        for (int i = 0; i < points.Length; i++)
        {
            bool plein = !c.EnTrainDePartir && i < c.PointsDePatience;
            points[i].color = plein ? Palette.CouleurPatience(c.Humeur) : Palette.AvecAlpha(Palette.Contour, 0.35f);
        }

        texteEtat.text = TexteEtat(gm, c);
        if (c.estFantome) texteRecette.text = "<color=#597CB0>" + c.NomCommande + "</color>";
        Vibrer(c);
        AfficherBadgeRelou(c.estRelou && !c.EnTrainDePartir);
    }

    // KAN-100 : pastille « ! » au-dessus du ticket du client relou, qui bat comme un cœur pressé
    GameObject badgeRelou;
    void AfficherBadgeRelou(bool visible)
    {
        if (badgeRelou == null)
        {
            if (!visible) return;
            badgeRelou = CreerBadge();
        }
        badgeRelou.SetActive(visible);
        if (visible) badgeRelou.transform.localScale = Vector3.one * (1f + 0.12f * Mathf.Abs(Mathf.Sin(Time.time * 5f)));
    }

    GameObject CreerBadge()
    {
        var taille = ((RectTransform)contenu.transform).rect.size;
        var go = new GameObject("Badge_Relou", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(contenu.transform, false);
        rt.anchoredPosition = new Vector2(taille.x / 2f - 14f, taille.y / 2f - 2f);   // à cheval sur le coin haut (le HUD est juste au-dessus)
        rt.sizeDelta = new Vector2(40f, 40f);
        var rond = go.GetComponent<Image>();
        var modele = bouton != null ? bouton.targetGraphic as Image : null;
        if (points != null && points.Length > 0 && points[0] != null) modele = points[0];   // les points de patience sont ronds
        if (modele != null) { rond.sprite = modele.sprite; rond.type = modele.type; }
        rond.color = Palette.Hex("#A8324A");
        rond.raycastTarget = false;

        var texte = new GameObject("Point", typeof(RectTransform), typeof(Text));
        var rtt = (RectTransform)texte.transform;
        rtt.SetParent(rt, false);
        rtt.sizeDelta = new Vector2(40f, 40f);
        var t = texte.GetComponent<Text>();
        t.font = texteNom.font;
        t.fontSize = 28;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = Palette.Bougie;
        t.text = "!";
        t.raycastTarget = false;
        return go;
    }

    // Règles.txt : le ticket tremble quand la patience passe au rouge
    void Vibrer(CommandeClient c)
    {
        Transform t = contenu.transform;
        if (!positionNotee) { positionContenu = t.localPosition; positionNotee = true; }
        bool rouge = !c.EnTrainDePartir && !c.estFantome && c.Humeur == Humeur.Furieux;
        t.localPosition = rouge
            ? positionContenu + new Vector3(Mathf.Sin(Time.time * 45f) * 3f, 0f, 0f)
            : positionContenu;
    }

    string TexteEtat(GameManager gm, CommandeClient c)
    {
        if (c.estFantome && c.reaction == Reaction.Content) return "<color=#597CB0>Chassé !</color>";
        switch (c.reaction)
        {
            case Reaction.Content:
            case Reaction.Satisfait:
            case Reaction.Empoisonne:
                return "<color=#704941>Payé +" + c.gain + "</color>";
            case Reaction.Mecontent:
                return "<color=#A8324A>Rien payé</color>";
            case Reaction.PartiFache:
                return "<color=#A8324A>Parti !</color>";
            case Reaction.Mort:
                return "<color=#597CB0>Fantôme...</color>";
        }

        if (afficherManques)
        {
            var manquants = gm.IngredientsManquants(c);
            if (manquants.Count > 0) return "<color=#A8324A>Manque : " + manquants[0].nom + "</color>";
        }
        if (c.estFantome) return "<color=#597CB0>Hante la boutique</color>";
        if (c.EstUnRemede) return "<color=#6BA027>Empoisonné</color>";
        if (c.estRelou) return c.aChangeDAvis ? "<color=#A8324A>A changé d'avis !</color>" : "<color=#A8324A>Pressé !</color>";
        return c.estDeRetour ? "<color=#693287>De retour</color>" : "";
    }
}
