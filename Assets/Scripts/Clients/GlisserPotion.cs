using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Règles.txt : « Slide les soupes du comptoir vers le client ».
// On attrape un plat (bol ou fiole) posé sur le comptoir et on le lâche sur le client : il est servi.
// Lâché ailleurs, il revient doucement à sa place. Il peut y avoir 2 ou 3 plats côte à côte :
// « index » dit lequel on sert. Ajouté tout seul par ComptoirController : rien à changer dans la scène.
public class GlisserPotion : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public ComptoirController comptoir;
    public int index;   // n° de la préparation prête (0 = la première)
    public Vector2 Depart { get { Preparer(); return depart; } }

    RectTransform rt;
    Vector2 depart;
    bool glisse;
    const float VitesseRetour = 12f;
    const float Grossissement = 1.1f;

    void Awake() { Preparer(); }

    void Preparer()
    {
        if (rt != null) return;
        rt = (RectTransform)transform;
        depart = rt.anchoredPosition;
        // Le bol et la fiole doivent pouvoir être attrapés à la souris
        foreach (Image image in GetComponentsInChildren<Image>(true)) image.raycastTarget = true;
    }

    // La place de départ devient la position actuelle (plat copié puis déplacé)
    public void FixerPlace()
    {
        Preparer();
        depart = rt.anchoredPosition;
    }

    void OnDisable()
    {
        // Servi ou jeté : il reprend sa place pour la prochaine préparation
        glisse = false;
        if (rt != null)
        {
            rt.anchoredPosition = depart;
            rt.localScale = Vector3.one;
        }
    }

    void Update()
    {
        Preparer();
        if (glisse) return;
        rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, depart, Time.deltaTime * VitesseRetour);
    }

    public void OnBeginDrag(PointerEventData e)
    {
        GameManager gm = GameManager.Instance;
        glisse = gm != null && index < gm.PotionsPretes.Count;
        if (!glisse) return;
        rt.SetAsLastSibling();
        rt.localScale = Vector3.one * Grossissement;
    }

    public void OnDrag(PointerEventData e)
    {
        if (!glisse) return;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)rt.parent, e.position, e.pressEventCamera, out Vector2 point))
            rt.anchoredPosition = point;
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (!glisse) return;
        glisse = false;
        rt.localScale = Vector3.one;

        GameManager gm = GameManager.Instance;
        if (gm == null || comptoir == null) return;
        if (!comptoir.EstSurLeClient(e.position)) return;    // lâché à côté : retour au comptoir

        gm.Servir(index);   // rien si aucun client n'est choisi
    }
}
