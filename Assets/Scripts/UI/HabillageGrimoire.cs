using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Habillage visuel du grimoire (KAN-108).
// Le grimoire de Sarah (Grimoire.cs) construit son livre en formes colorées au lancement ;
// ce script remplace ces formes par les illustrations de Lou-Ann, sans modifier le code de Sarah.
// Images dans Assets/Resources/Grimoire/ : grimoire_livre, grimoire_icone, grimoire_onglet,
// grimoire_rond, grimoire_entree.
public class HabillageGrimoire : MonoBehaviour
{
    // Position du livre et des zones de texte (unités du canvas 1920 x 1080)
    static readonly Vector2 positionLivre = new Vector2(0, -62);
    static readonly Vector2 tailleLivre = new Vector2(1540, 966);
    const float xPageGauche = -335f, xPageDroite = 340f;
    const float largeurListe = 540f;
    static readonly Vector2 tailleIcone = new Vector2(150, 172);
    // Décalage en plus de celui réglé par Sarah (Grimoire > Decalage Ruban), pour passer sous le HUD
    static readonly Vector2 decalageIcone = new Vector2(-10, -20);
    // Position du mot « GRIMOIRE » sous le livre (x, y ; y positif = plus haut)
    static readonly Vector2 decalageNom = new Vector2(0, 14);

    Transform livre;
    RectTransform liste;
    bool fait;
    Sprite sLivre, sIcone, sOnglet, sRond, sEntree, sHalo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Installer()
    {
        SceneManager.sceneLoaded -= SurScene;
        SceneManager.sceneLoaded += SurScene;
        SurScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void SurScene(Scene scene, LoadSceneMode mode)
    {
        foreach (var g in Object.FindObjectsByType<Grimoire>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (g.GetComponent<HabillageGrimoire>() == null) g.gameObject.AddComponent<HabillageGrimoire>();
    }

    void Awake()
    {
        sLivre = Charger("grimoire_livre"); sIcone = Charger("grimoire_icone");
        sOnglet = Charger("grimoire_onglet"); sRond = Charger("grimoire_rond"); sEntree = Charger("grimoire_entree");
        sHalo = Charger("grimoire_halo");
    }

    void LateUpdate()
    {
        // Le livre de Sarah est construit dans son Start : on attend qu'il existe
        if (!fait)
        {
            Transform canvas = transform.Find("Canvas_Grimoire");
            if (canvas == null) return;
            livre = canvas.Find("Livre");
            if (livre == null) return;
            Habiller(canvas);
            fait = true;
        }

        // Les lignes de la liste sont recréées à chaque changement d'onglet
        if (liste != null)
            foreach (Transform entree in liste)
            {
                var img = entree.GetComponent<Image>();
                if (img == null || img.sprite == sEntree) continue;
                img.sprite = sEntree;
                img.type = Image.Type.Simple;
                img.color = new Color(0.72f, 0.55f, 0.36f, 0.28f);
                var rt = (RectTransform)entree;
                rt.sizeDelta = new Vector2(largeurListe, rt.sizeDelta.y);
            }
    }

    void Habiller(Transform canvas)
    {
        // Bouton « Grimoire » : icône du livre fermé
        Transform ruban = canvas.Find("Bouton_Grimoire");
        if (ruban != null && sIcone != null)
        {
            var img = ruban.GetComponent<Image>();
            img.sprite = sIcone; img.type = Image.Type.Simple; img.preserveAspect = true; img.color = Color.white;
            var rr = (RectTransform)ruban;
            rr.sizeDelta = tailleIcone;
            // Même coin et même décalage que Sarah, recalculés pour la taille de l'icône
            var g = GetComponent<Grimoire>();
            if (g != null)
                rr.anchoredPosition = g.decalageRuban + decalageIcone
                    + new Vector2((0.5f - g.coinRuban.x) * tailleIcone.x, (0.5f - g.coinRuban.y) * tailleIcone.y);
            var t = ruban.GetComponentInChildren<Text>(true);
            if (t != null) t.gameObject.SetActive(false);

            // Petit nom sous le livre, pour que le joueur sache où cliquer
            var nom = new GameObject("Nom_Grimoire", typeof(RectTransform), typeof(Text), typeof(Shadow), typeof(PoliceDejaPosee));
            var rn = (RectTransform)nom.transform;
            rn.SetParent(ruban, false);
            rn.anchorMin = rn.anchorMax = new Vector2(0.5f, 0f);
            rn.pivot = new Vector2(0.5f, 1f);
            rn.anchoredPosition = decalageNom;
            rn.sizeDelta = new Vector2(200, 30);
            var tn = nom.GetComponent<Text>();
            tn.text = "GRIMOIRE";
            tn.font = Resources.Load<Font>("Polices/Cinzel-Bold");
            tn.fontSize = 17;
            tn.color = Palette.Bougie;
            tn.alignment = TextAnchor.MiddleCenter;
            tn.raycastTarget = false;
            var ombre = nom.GetComponent<Shadow>();
            ombre.effectColor = new Color(0.1f, 0.04f, 0.12f, 0.9f);
            ombre.effectDistance = new Vector2(1.5f, -1.5f);

            // Halo lumineux derrière le livre au survol
            if (sHalo != null)
            {
                var halo = new GameObject("Halo_Grimoire", typeof(RectTransform), typeof(Image));
                halo.transform.SetParent(ruban.parent, false);
                halo.transform.SetSiblingIndex(ruban.GetSiblingIndex()); // juste derrière l'icône
                var rh = (RectTransform)halo.transform;
                rh.anchorMin = rr.anchorMin; rh.anchorMax = rr.anchorMax; rh.pivot = rr.pivot;
                rh.anchoredPosition = rr.anchoredPosition;
                rh.sizeDelta = tailleIcone * 1.9f;
                var hi = halo.GetComponent<Image>();
                hi.sprite = sHalo; hi.raycastTarget = false; hi.color = Color.clear;
                var survol = ruban.gameObject.AddComponent<HaloSurvol>();
                survol.halo = hi;
            }
        }

        // Livre illustré à la place de la couverture, des pages et de la reliure
        Transform couverture = livre.Find("Couverture");
        if (couverture != null && sLivre != null)
        {
            var img = couverture.GetComponent<Image>();
            img.sprite = sLivre; img.type = Image.Type.Simple; img.color = Color.white;
            var rt = (RectTransform)couverture;
            rt.sizeDelta = tailleLivre; rt.anchoredPosition = positionLivre;
        }
        Cacher("Pages"); Cacher("Reliure");

        // Onglets en tissu (Sarah leur donne déjà leur couleur) posés sur le haut du livre
        float hautLivre = positionLivre.y + tailleLivre.y / 2f;
        foreach (string nom in new[] { "Bouton_Soupes", "Bouton_Potions", "Bouton_Remèdes", "Bouton_Poisons" })
        {
            Transform o = livre.Find(nom);
            if (o == null || sOnglet == null) continue;
            var img = o.GetComponent<Image>();
            img.sprite = sOnglet; img.type = Image.Type.Simple;
            var rt = (RectTransform)o;
            rt.sizeDelta = new Vector2(240, 80);
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, hautLivre - 18f);
            o.SetAsFirstSibling(); // derrière le livre : seul le haut de l'onglet dépasse
        }

        // Bouton fermer : sceau rond dans le coin du livre
        Transform fermer = livre.Find("Bouton_X");
        if (fermer != null && sRond != null)
        {
            var img = fermer.GetComponent<Image>();
            img.sprite = sRond; img.type = Image.Type.Simple;
            var rt = (RectTransform)fermer;
            rt.sizeDelta = new Vector2(72, 72);
            rt.anchoredPosition = new Vector2(tailleLivre.x / 2f - 40f, hautLivre - 30f);
        }

        // Le voile reste tout derrière
        Transform voile = livre.Find("Voile");
        if (voile != null) voile.SetAsFirstSibling();

        // Textes et liste recentrés sur les pages illustrées
        int n = 0;
        foreach (Transform enfant in livre)
        {
            if (enfant.name == "Texte")
            {
                var rt = (RectTransform)enfant;
                if (n == 0) { rt.anchoredPosition = new Vector2(xPageGauche, 320); rt.sizeDelta = new Vector2(560, 70); }
                else
                {
                    // Le bas de la page droite est laissé libre pour le ruban ; une recette trop longue rétrécit
                    rt.anchoredPosition = new Vector2(xPageDroite + 20f, 35f);
                    rt.sizeDelta = new Vector2(560, 610);
                    var texte = enfant.GetComponent<Text>();
                    if (texte != null)
                    {
                        texte.resizeTextMaxSize = Mathf.RoundToInt(texte.fontSize * 1.12f);   // taille des polices de la DA
                        texte.resizeTextMinSize = Mathf.Max(12, texte.fontSize * 2 / 3);
                        texte.resizeTextForBestFit = true;
                        texte.horizontalOverflow = HorizontalWrapMode.Wrap;
                        texte.verticalOverflow = VerticalWrapMode.Truncate;
                    }
                }
                n++;
            }
            else if (enfant.name == "Liste")
            {
                liste = (RectTransform)enfant;
                liste.anchoredPosition = new Vector2(xPageGauche, 250);
                liste.sizeDelta = new Vector2(largeurListe, liste.sizeDelta.y);
            }
        }
    }

    void Cacher(string nom)
    {
        Transform t = livre.Find(nom);
        if (t != null) t.gameObject.SetActive(false);
    }

    static Sprite Charger(string nom)
    {
        var s = Resources.Load<Sprite>("Grimoire/" + nom);
        if (s == null) Debug.LogWarning("[Grimoire] Image introuvable : Assets/Resources/Grimoire/" + nom + ".png");
        return s;
    }
}

// Fait briller un halo derrière un bouton quand la souris passe dessus
public class HaloSurvol : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
{
    public Image halo;
    public Color couleur = new Color(1f, 0.85f, 0.5f, 1f);   // lumière de bougie
    public float vitesse = 8f;
    bool survole;
    float niveau;

    public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) { survole = true; }
    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { survole = false; }

    void Update()
    {
        if (halo == null) return;
        niveau = Mathf.MoveTowards(niveau, survole ? 1f : 0f, Time.unscaledDeltaTime * vitesse);
        float pulse = survole ? 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 4f) : 1f;
        Color c = couleur; c.a = niveau * 0.9f * pulse;
        halo.color = c;
        transform.localScale = Vector3.one * (1f + 0.06f * niveau);
    }
}
