using UnityEngine;
using UnityEngine.EventSystems;

// Boutique : un clic sur un ingrédient ne l'achète plus tout de suite.
// Le vendeur demande d'abord « Je te l'emballe ? » (BoutiqueController), et on répond oui ou non.
// Posé tout seul sur chaque article de l'étal de Sarah (ArticleBoutique), sans changer son code :
// on met son clic en pause et on le rappelle seulement quand on a dit oui.
public class DemandeAchat : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public BoutiqueController boutique;
    public ArticleBoutique Article { get; private set; }
    bool pret;

    void Update()
    {
        if (pret) return;
        // Une frame après son arrivée : l'article de Sarah a fait son Start (abonnements au stock et à l'argent)
        Article = GetComponent<ArticleBoutique>();
        if (Article != null) Article.enabled = false;   // il ne reçoit plus les clics directement
        pret = true;
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (Article != null && Article.ingredient != null && boutique != null) boutique.Demander(this);
    }

    // Le survol (l'article grossit un peu) reste celui de Sarah
    public void OnPointerEnter(PointerEventData e) { if (Article != null) Article.OnPointerEnter(e); }
    public void OnPointerExit(PointerEventData e) { if (Article != null) Article.OnPointerExit(e); }

    // Oui : l'achat de Sarah (paiement, stock, petit rebond)
    public void Acheter()
    {
        if (Article == null) return;
        Article.enabled = true;
        Article.OnPointerClick(null);
        Article.enabled = false;
    }
}
