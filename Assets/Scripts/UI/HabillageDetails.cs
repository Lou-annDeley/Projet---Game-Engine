using UnityEngine;
using UnityEngine.UI;

// Finitions dans la DA, sans modifier le code ni les scènes de l'équipe :
// - Cuisine : l'alerte « Un client arrive ! » (KAN-106) devient une étiquette en parchemin avec une
//   cloche en laiton qui se balance ; l'alerte du client relou (KAN-100) devient un parchemin entouré
//   d'une lueur rouge qui pulse.
// - Cuisine : les petits tickets de commande sont agrandis pour être lisibles.
// - Comptoir : la lettre du manager (KAN-101) est écrite sur un vrai parchemin.
// - Carte : les étoiles du panneau de droite utilisent la même étoile que les médaillons.
// Images : Interface/parchemin_horizontal, Interface/cloche, Interface/lueur, Carte/etoile.
[DefaultExecutionOrder(10006)]
public class HabillageDetails : MonoBehaviour
{
    // ---- Réglages ----
    const float echelleTicketsCuisine = 1.25f;     // taille des petits tickets de la cuisine
    const float ecartTicketsCuisine = 185f;        // distance entre deux tickets (unités du canvas)
    const float premierTicketCuisineX = -520f;

    static HabillageDetails instance;
    Sprite sParchemin, sCloche, sLueur, sEtoile;
    Image lueurRelou;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Installer()
    {
        if (instance != null) return;
        var go = new GameObject("HabillageDetails");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<HabillageDetails>();
    }

    void Awake()
    {
        sParchemin = Resources.Load<Sprite>("Interface/parchemin_horizontal");
        sCloche = Resources.Load<Sprite>("Interface/cloche");
        sLueur = Resources.Load<Sprite>("Interface/lueur");
        sEtoile = Resources.Load<Sprite>("Carte/etoile");
    }

    void LateUpdate()
    {
        var cuisine = FindFirstObjectByType<CuisineController>();
        if (cuisine != null)
        {
            Transform canvas = cuisine.rubanComptoir != null ? cuisine.rubanComptoir.transform.parent : null;
            if (canvas != null)
            {
                HabillerCloche(canvas.Find("Cloche_Arrivee"));
                HabillerRelou(canvas.Find("Alerte_Relou"));
            }
            AgrandirTickets(cuisine);
        }

        foreach (var m in FindObjectsByType<MessageManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            HabillerLettre(m.transform);

        var carte = FindFirstObjectByType<CarteNiveaux>();
        if (carte != null && sEtoile != null)
        {
            if (carte.etoilesDetail != null)
                foreach (var e in carte.etoilesDetail)
                    if (e != null)
                    {
                        if (e.sprite != sEtoile) { e.sprite = sEtoile; e.preserveAspect = true; e.rectTransform.sizeDelta *= 1.4f; }
                        CouleurEtoile(e);
                    }
            if (carte.noeuds != null)
                foreach (var n in carte.noeuds)
                    if (n != null && n.etoiles != null)
                        foreach (var e in n.etoiles) if (e != null) CouleurEtoile(e);
        }
    }

    // Étoiles bien visibles : gagnée = or vif, pas gagnée = étoile sombre (au lieu de presque transparente).
    // La carte de Syrine met Laiton pour une étoile gagnée.
    static readonly Color orEtoile = new Color(1f, 0.85f, 0.45f, 1f);
    static readonly Color etoileVide = new Color(0.27f, 0.2f, 0.25f, 0.9f);

    static void CouleurEtoile(Image e)
    {
        bool gagnee = Proche(e.color, Palette.Laiton) || Proche(e.color, orEtoile);
        e.color = gagnee ? orEtoile : etoileVide;
    }

    static bool Proche(Color a, Color b) =>
        Mathf.Abs(a.r - b.r) < 0.02f && Mathf.Abs(a.g - b.g) < 0.02f && Mathf.Abs(a.b - b.b) < 0.02f && a.a > 0.5f;

    // ---------- Cloche d'arrivée ----------
    void HabillerCloche(Transform t)
    {
        if (t == null || t.GetComponent<DejaHabille>() != null || sParchemin == null) return;
        t.gameObject.AddComponent<DejaHabille>();
        PoserParchemin(t.GetComponent<Image>());
        var rt = (RectTransform)t;
        rt.sizeDelta = new Vector2(240, 78);

        Transform dome = t.Find("Dome");
        if (dome != null && sCloche != null)
        {
            // Le code de Syrine fait balancer le « Dome » : on y met l'image de la cloche
            foreach (var img in dome.GetComponentsInChildren<Image>(true)) img.enabled = false;
            var go = new GameObject("Cloche", typeof(RectTransform), typeof(Image));
            var rc = (RectTransform)go.transform;
            rc.SetParent(dome, false);
            rc.pivot = new Vector2(0.5f, 0.9f);                 // se balance depuis son anneau
            rc.sizeDelta = new Vector2(62, 62);
            rc.anchoredPosition = new Vector2(0, 22);
            var ic = go.GetComponent<Image>();
            ic.sprite = sCloche;
            ic.raycastTarget = false;
            var rd = (RectTransform)dome;
            rd.anchoredPosition = new Vector2(-78, -6);
        }
        foreach (var txt in t.GetComponentsInChildren<Text>(true))
        {
            txt.color = Palette.Encre;
            ((RectTransform)txt.transform).anchoredPosition = new Vector2(28, 0);
        }
    }

    // ---------- Alerte du client relou ----------
    void HabillerRelou(Transform t)
    {
        if (t == null || sParchemin == null) return;
        var img = t.GetComponent<Image>();
        if (t.GetComponent<DejaHabille>() == null)
        {
            t.gameObject.AddComponent<DejaHabille>();
            PoserParchemin(img);
            foreach (var txt in t.GetComponentsInChildren<Text>(true)) txt.color = Palette.Hex("#A8324A");
            if (sLueur != null)
            {
                // Lueur rouge derrière le parchemin
                var go = new GameObject("Lueur_Relou", typeof(RectTransform), typeof(Image));
                var rl = (RectTransform)go.transform;
                rl.SetParent(t.parent, false);
                rl.SetSiblingIndex(t.GetSiblingIndex());
                var rt = (RectTransform)t;
                rl.anchorMin = rt.anchorMin; rl.anchorMax = rt.anchorMax; rl.pivot = rt.pivot;
                rl.anchoredPosition = rt.anchoredPosition;
                rl.sizeDelta = rt.sizeDelta + new Vector2(72, 72);
                lueurRelou = go.GetComponent<Image>();
                lueurRelou.sprite = sLueur;
                lueurRelou.type = Image.Type.Sliced;
                lueurRelou.raycastTarget = false;
            }
        }
        // Le code de Syrine fait pulser la couleur de l'image en rouge : on garde le papier blanc
        // et c'est la lueur qui pulse
        float pulsation = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.time * 6f));
        if (img != null) img.color = Color.white;
        if (lueurRelou != null)
        {
            lueurRelou.gameObject.SetActive(t.gameObject.activeSelf);
            lueurRelou.color = Palette.AvecAlpha(Palette.Hex("#A8324A"), pulsation);
        }
    }

    // ---------- Tickets de la cuisine ----------
    void AgrandirTickets(CuisineController cuisine)
    {
        if (cuisine.tickets == null) return;
        for (int i = 0; i < cuisine.tickets.Length; i++)
        {
            var ticket = cuisine.tickets[i];
            if (ticket == null || ticket.GetComponent<DejaHabille>() != null) continue;
            ticket.gameObject.AddComponent<DejaHabille>();
            var rt = (RectTransform)ticket.transform;
            rt.localScale = Vector3.one * echelleTicketsCuisine;
            rt.anchoredPosition = new Vector2(premierTicketCuisineX + i * ecartTicketsCuisine, rt.anchoredPosition.y);
            // Nom de la recette en gras, encre bien noire
            if (ticket.texteRecette != null)
            {
                ticket.texteRecette.fontStyle = FontStyle.Bold;
                ticket.texteRecette.color = Palette.Encre;
            }
        }
    }

    // ---------- Lettre du manager ----------
    void HabillerLettre(Transform racine)
    {
        foreach (Transform t in racine.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != "Papier" || t.parent == null || t.parent.name != "Cadre") continue;
            if (t.GetComponent<DejaHabille>() != null) return;
            t.gameObject.AddComponent<DejaHabille>();
            var cadre = t.parent.GetComponent<Image>();
            if (cadre != null) cadre.color = Color.clear;          // plus de cadre violet
            var papier = t.GetComponent<Image>();
            PoserParchemin(papier);
            papier.pixelsPerUnitMultiplier = 0.8f;                  // bords déchirés bien visibles sur une grande lettre
            ((RectTransform)t).sizeDelta += new Vector2(60, 60);
            return;
        }
    }

    void PoserParchemin(Image img)
    {
        if (img == null) return;
        img.sprite = sParchemin;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 2.5f;
        img.color = Color.white;
    }
}

// Marque un objet déjà habillé
public class DejaHabille : MonoBehaviour { }
