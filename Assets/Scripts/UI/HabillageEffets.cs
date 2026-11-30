using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Effets visuels (KAN-72), sans modifier le code ni les scènes de l'équipe.
// Cuisine (chaudron) :
//   - vapeur qui monte (légère quand il est vide, plus forte quand il est rempli) ;
//   - bulles qui éclatent à la surface du liquide ;
//   - éclaboussure de bulles et d'étincelles quand on ajoute un ingrédient ;
//   - fumée verte quand le chaudron est empoisonné.
// Comptoir (client servi) :
//   - pluie d'étincelles quand une fée se révèle ;
//   - fumée verte autour du client empoisonné ;
//   - le client qui meurt s'efface dans une brume bleutée et devient un fantôme.
// Images dans Assets/Resources/Effets/ : fumee, bulle, etincelle, fantome.
public static class HabillageEffets
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Installer()
    {
        SceneManager.sceneLoaded -= SurScene;
        SceneManager.sceneLoaded += SurScene;
        SurScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void SurScene(Scene scene, LoadSceneMode mode)
    {
        foreach (var c in Object.FindObjectsByType<Chaudron>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.GetComponent<EffetsChaudron>() == null) c.gameObject.AddComponent<EffetsChaudron>();
        foreach (var c in Object.FindObjectsByType<ComptoirController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.GetComponent<EffetsComptoir>() == null) c.gameObject.AddComponent<EffetsComptoir>();
    }

    public static Color Clair(Color c, float t) => Color.Lerp(c, Color.white, t);
}

// ======================================================================
// Chaudron (objets du décor : SpriteRenderer)
// ======================================================================
public class EffetsChaudron : MonoBehaviour
{
    // ---- Réglages ----
    const float vapeurVide = 0.7f;          // secondes entre deux bouffées quand le chaudron est vide
    const float vapeurPlein = 0.16f;        // ... quand il est rempli
    const float bullesParSeconde = 4f;
    const float opaciteVapeur = 0.42f;
    static readonly Color couleurVapeur = new Color(0.93f, 0.9f, 1f);

    class Particule
    {
        public SpriteRenderer rendu;
        public Vector3 vitesse;
        public float age, duree, taille0, taille1, opacite, rotation;
        public bool bulle, etincelle;
        public Color couleur;
    }

    Chaudron chaudron;
    SpriteRenderer rendu, liquide;
    Sprite sFumee, sBulle, sEtincelle;
    readonly List<Particule> actives = new List<Particule>();
    readonly Stack<SpriteRenderer> reserve = new Stack<SpriteRenderer>();
    float tVapeur, tBulle, tPoison;
    int dernierCompte;

    void Start()
    {
        chaudron = GetComponent<Chaudron>();
        rendu = GetComponent<SpriteRenderer>();
        liquide = chaudron.liquide;
        sFumee = Resources.Load<Sprite>("Effets/fumee");
        sBulle = Resources.Load<Sprite>("Effets/bulle");
        sEtincelle = Resources.Load<Sprite>("Effets/etincelle");
        chaudron.ContenuChange += SurContenuChange;
        dernierCompte = chaudron.Contenu.Count;
    }

    void OnDestroy()
    {
        if (chaudron != null) chaudron.ContenuChange -= SurContenuChange;
    }

    // Surface du liquide (même quand il est caché), en coordonnées du monde
    void Surface(out Vector3 centre, out Vector2 demi)
    {
        if (liquide != null && liquide.sprite != null)
        {
            Bounds b = liquide.sprite.bounds;
            centre = liquide.transform.TransformPoint(b.center);
            Vector3 e = Vector3.Scale(b.extents, liquide.transform.lossyScale);
            demi = new Vector2(e.x, e.y);
        }
        else
        {
            Bounds b = rendu != null ? rendu.bounds : new Bounds(transform.position, Vector3.one);
            centre = new Vector3(b.center.x, b.max.y - b.extents.y * 0.4f, 0f);
            demi = new Vector2(b.extents.x * 0.6f, b.extents.y * 0.2f);
        }
    }

    void Update()
    {
        if (chaudron == null || sFumee == null) return;
        float dt = Time.deltaTime;
        bool plein = chaudron.Contenu.Count > 0;
        bool poison = plein && chaudron.EstEmpoisonne;
        Surface(out Vector3 c, out Vector2 d);

        // Vapeur
        tVapeur -= dt;
        if (tVapeur <= 0f)
        {
            tVapeur = plein ? vapeurPlein : vapeurVide;
            Color col = poison ? EffetsTeinte(Palette.VertPoison, 0.45f) : couleurVapeur;
            Emettre(sFumee, c + new Vector3(Random.Range(-0.6f, 0.6f) * d.x, d.y * 0.2f, 0f),
                new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(0.55f, 0.85f), 0f),
                Random.Range(2.2f, 3f), Random.Range(0.45f, 0.6f), Random.Range(1.3f, 1.8f),
                (plein ? opaciteVapeur : opaciteVapeur * 0.45f), col, 6);
        }

        // Fumée verte du poison : plus épaisse et plus lente
        if (poison)
        {
            tPoison -= dt;
            if (tPoison <= 0f)
            {
                tPoison = 0.22f;
                Emettre(sFumee, c + new Vector3(Random.Range(-0.7f, 0.7f) * d.x, d.y * 0.4f, 0f),
                    new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.3f, 0.5f), 0f),
                    Random.Range(2.5f, 3.4f), 0.6f, Random.Range(1.6f, 2.2f), 0.5f,
                    Color.Lerp(Palette.VertPoison, Palette.Contour, 0.25f), 7);
            }
        }

        // Bulles à la surface
        if (plein && sBulle != null)
        {
            tBulle -= dt;
            if (tBulle <= 0f)
            {
                tBulle = 1f / bullesParSeconde * Random.Range(0.6f, 1.4f);
                EmettreBulle(c, d, false);
            }
        }

        // Animation
        for (int i = actives.Count - 1; i >= 0; i--)
        {
            Particule p = actives[i];
            p.age += dt;
            float t = p.age / p.duree;
            if (t >= 1f) { Rendre(p); actives.RemoveAt(i); continue; }

            var tr = p.rendu.transform;
            tr.position += p.vitesse * dt;
            float taille = Mathf.Lerp(p.taille0, p.taille1, p.bulle ? Mathf.Min(1f, t * 3f) : t);
            tr.localScale = Vector3.one * taille;
            tr.Rotate(0f, 0f, p.rotation * dt);
            if (!p.bulle) p.vitesse.x += Mathf.Sin((p.age + i) * 2f) * 0.05f * dt;   // la vapeur ondule

            float a;
            if (p.bulle) a = t < 0.8f ? 1f : 1f - (t - 0.8f) / 0.2f;               // éclate à la fin
            else if (p.etincelle) a = Mathf.Sin(t * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(p.age * 25f));
            else a = Mathf.Sin(t * Mathf.PI);                                        // apparaît puis s'efface
            Color col = p.couleur; col.a = a * p.opacite;
            p.rendu.color = col;
        }
    }

    static Color EffetsTeinte(Color c, float clair) => HabillageEffets.Clair(c, clair);

    void EmettreBulle(Vector3 c, Vector2 d, bool rapide)
    {
        Vector2 r = Random.insideUnitCircle;
        Color col = liquide != null ? HabillageEffets.Clair(liquide.color, 0.35f) : Color.white;
        var p = Emettre(sBulle, c + new Vector3(r.x * d.x * 0.7f, r.y * d.y * 0.45f, 0f),
            rapide ? new Vector3(r.x, 1.2f, 0f) * 0.6f : Vector3.zero,
            rapide ? Random.Range(0.35f, 0.6f) : Random.Range(0.6f, 1f),
            0.05f, Random.Range(0.18f, 0.32f), 0.9f, col, 2);
        if (p != null) p.bulle = true;
    }

    // Éclaboussure quand un ingrédient tombe dans le chaudron
    void SurContenuChange()
    {
        int n = chaudron.Contenu.Count;
        if (n > dernierCompte && sBulle != null)
        {
            Surface(out Vector3 c, out Vector2 d);
            for (int i = 0; i < 8; i++) EmettreBulle(c, d, true);
            if (sEtincelle != null)
            {
                Color col = chaudron.EstEmpoisonne ? Palette.VertPoison : Palette.Bougie;
                for (int i = 0; i < 6; i++)
                {
                    Vector2 r = Random.insideUnitCircle;
                    var p = Emettre(sEtincelle, c + new Vector3(r.x * d.x * 0.6f, 0f, 0f),
                        new Vector3(r.x * 0.8f, Random.Range(1.2f, 2f), 0f), Random.Range(0.6f, 0.9f),
                        Random.Range(0.4f, 0.6f), 0.2f, 1f, col, 8);
                    if (p != null) { p.etincelle = true; p.rotation = Random.Range(-200f, 200f); }
                }
            }
        }
        dernierCompte = n;
    }

    Particule Emettre(Sprite sprite, Vector3 position, Vector3 vitesse, float duree, float taille0, float taille1,
        float opacite, Color couleur, int ordre)
    {
        if (sprite == null || actives.Count > 160) return null;
        SpriteRenderer sr = reserve.Count > 0 ? reserve.Pop() : new GameObject("Effet").AddComponent<SpriteRenderer>();
        sr.gameObject.SetActive(true);
        sr.transform.SetParent(transform, true);
        sr.transform.position = new Vector3(position.x, position.y, transform.position.z);
        sr.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        sr.sprite = sprite;
        sr.sortingLayerID = rendu != null ? rendu.sortingLayerID : 0;
        sr.sortingOrder = (rendu != null ? rendu.sortingOrder : 0) + ordre;
        var p = new Particule
        {
            rendu = sr, vitesse = vitesse, duree = duree, taille0 = taille0, taille1 = taille1,
            opacite = opacite, couleur = couleur, rotation = Random.Range(-15f, 15f)
        };
        sr.color = new Color(couleur.r, couleur.g, couleur.b, 0f);
        actives.Add(p);
        return p;
    }

    void Rendre(Particule p)
    {
        p.rendu.gameObject.SetActive(false);
        reserve.Push(p.rendu);
    }
}

// ======================================================================
// Comptoir (interface : Image)
// ======================================================================
[DefaultExecutionOrder(10010)]   // après ApparenceFee, ApparenceSommeil et HabillageClient
public class EffetsComptoir : MonoBehaviour
{
    // ---- Réglages ----
    const float dureeFumeePoison = 2.5f;     // secondes de fumée verte autour du client empoisonné
    const float dureeEffacement = 0.8f;      // le client s'efface avant que le fantôme apparaisse
    const float dureeApparition = 1.2f;      // le fantôme apparaît en fondu
    const float opaciteFantome = 0.85f;
    static readonly Color teinteFantome = new Color(0.82f, 0.9f, 1f);

    class Particule
    {
        public Image image;
        public Vector2 vitesse;
        public float age, duree, taille0, taille1, opacite, rotation;
        public bool etincelle;
        public Color couleur;
    }

    ComptoirController comptoir;
    Sprite sFumee, sEtincelle, sFantome;
    readonly List<Particule> actives = new List<Particule>();
    readonly Stack<Image> reserve = new Stack<Image>();
    readonly Dictionary<CommandeClient, float> debutPoison = new Dictionary<CommandeClient, float>();
    readonly Dictionary<CommandeClient, float> debutMort = new Dictionary<CommandeClient, float>();
    readonly HashSet<CommandeClient> feesEclatees = new HashSet<CommandeClient>();
    float tEmission;
    bool fantomeAffiche;

    void Awake()
    {
        comptoir = GetComponent<ComptoirController>();
        sFumee = Resources.Load<Sprite>("Effets/fumee");
        sEtincelle = Resources.Load<Sprite>("Effets/etincelle");
        sFantome = Resources.Load<Sprite>("Effets/fantome");
    }

    void LateUpdate()
    {
        if (comptoir == null || comptoir.spriteClient == null || GameManager.Instance == null) return;
        Image image = comptoir.spriteClient;
        RectTransform rc = image.rectTransform;
        CommandeClient c = GameManager.Instance.Selection;
        float dt = Time.deltaTime;
        tEmission -= dt;
        bool emettre = tEmission <= 0f;
        if (emettre) tEmission = 0.06f;

        // ---- Fée révélée : étincelles dorées et roses ----
        var fees = FeesManager.Instance;
        if (c != null && fees != null && FeesManager.EstRevelee(c, out float depuis) && depuis < fees.dureeFondu + 1.5f)
        {
            if (depuis >= fees.dureeFondu / 2f && feesEclatees.Add(c))
                for (int i = 0; i < 30; i++) Etincelle(rc, true);
            if (emettre) { Etincelle(rc, false); Etincelle(rc, false); }
        }

        // ---- Client empoisonné : fumée verte autour de la tête ----
        if (c != null && c.reaction == Reaction.Empoisonne)
        {
            if (!debutPoison.ContainsKey(c)) debutPoison[c] = Time.time;
            if (Time.time - debutPoison[c] < dureeFumeePoison && emettre && Random.value < 0.6f)
                Fumee(rc, 0.55f, 0.95f, Color.Lerp(Palette.VertPoison, Palette.Contour, 0.2f), 0.55f);
        }

        // ---- Client mort : il s'efface puis devient un fantôme ----
        bool mort = c != null && c.reaction == Reaction.Mort && sFantome != null;
        if (mort)
        {
            if (!debutMort.ContainsKey(c)) debutMort[c] = Time.time;
            float t = Time.time - debutMort[c];
            fantomeAffiche = true;
            image.gameObject.SetActive(true);
            if (comptoir.cape != null) comptoir.cape.gameObject.SetActive(false);
            if (t < dureeEffacement)
            {
                image.color = new Color(1f, 1f, 1f, 1f - t / dureeEffacement);
            }
            else
            {
                image.sprite = sFantome;
                float a = Mathf.Clamp01((t - dureeEffacement) / dureeApparition) * opaciteFantome;
                image.color = new Color(teinteFantome.r, teinteFantome.g, teinteFantome.b, a);
            }
            if (emettre && Random.value < (t < dureeEffacement + dureeApparition ? 0.9f : 0.25f))
                Fumee(rc, 0.05f, 0.6f, HabillageEffets.Clair(Palette.BleuBrume, 0.5f), 0.45f);
        }
        else if (fantomeAffiche)
        {
            fantomeAffiche = false;
            image.color = Color.white;
        }

        Animer(dt);
    }

    // Position au hasard dans l'image du client (yMin..yMax : de bas en haut, en fraction de sa hauteur)
    Vector2 Dans(RectTransform rc, float yMin, float yMax)
    {
        Rect r = rc.rect;
        Vector2 basGauche = (Vector2)rc.localPosition + new Vector2(r.xMin, r.yMin);
        return basGauche + new Vector2(Random.Range(0.15f, 0.85f) * r.width, Random.Range(yMin, yMax) * r.height);
    }

    void Etincelle(RectTransform rc, bool explosion)
    {
        Color[] couleurs = { Palette.Bougie, HabillageEffets.Clair(Palette.MagentaPotion, 0.45f), Color.white, Palette.Laiton };
        Vector2 pos = Dans(rc, 0.2f, 0.95f);
        Vector2 v = explosion ? Random.insideUnitCircle * 260f : new Vector2(Random.Range(-20f, 20f), Random.Range(30f, 70f));
        var p = Emettre(rc, sEtincelle, pos, v, Random.Range(0.7f, 1.3f), Random.Range(18f, 30f), Random.Range(40f, 70f),
            1f, couleurs[Random.Range(0, couleurs.Length)]);
        if (p != null) { p.etincelle = true; p.rotation = Random.Range(-180f, 180f); }
    }

    void Fumee(RectTransform rc, float yMin, float yMax, Color couleur, float opacite)
    {
        Emettre(rc, sFumee, Dans(rc, yMin, yMax), new Vector2(Random.Range(-25f, 25f), Random.Range(35f, 70f)),
            Random.Range(1.4f, 2.2f), Random.Range(90f, 140f), Random.Range(200f, 280f), opacite, couleur);
    }

    Particule Emettre(RectTransform rc, Sprite sprite, Vector2 position, Vector2 vitesse, float duree,
        float taille0, float taille1, float opacite, Color couleur)
    {
        if (sprite == null || actives.Count > 120) return null;
        Image img = reserve.Count > 0 ? reserve.Pop() : CreerImage();
        var rt = img.rectTransform;
        rt.SetParent(rc.parent, false);
        rt.SetSiblingIndex(rc.GetSiblingIndex() + 1);        // juste devant le client
        rt.localPosition = position;
        rt.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));
        img.sprite = sprite;
        img.color = new Color(couleur.r, couleur.g, couleur.b, 0f);
        img.gameObject.SetActive(true);
        var p = new Particule
        {
            image = img, vitesse = vitesse, duree = duree, taille0 = taille0, taille1 = taille1,
            opacite = opacite, couleur = couleur, rotation = Random.Range(-20f, 20f)
        };
        actives.Add(p);
        return p;
    }

    static Image CreerImage()
    {
        var go = new GameObject("Effet", typeof(RectTransform), typeof(Image));
        var img = go.GetComponent<Image>();
        img.raycastTarget = false;
        img.preserveAspect = true;
        return img;
    }

    void Animer(float dt)
    {
        for (int i = actives.Count - 1; i >= 0; i--)
        {
            Particule p = actives[i];
            p.age += dt;
            float t = p.age / p.duree;
            if (t >= 1f || p.image == null)
            {
                if (p.image != null) { p.image.gameObject.SetActive(false); reserve.Push(p.image); }
                actives.RemoveAt(i);
                continue;
            }
            var rt = p.image.rectTransform;
            rt.localPosition += (Vector3)(p.vitesse * dt);
            if (p.etincelle) p.vitesse *= 1f - 2.5f * dt;               // les étincelles ralentissent
            float taille = Mathf.Lerp(p.taille0, p.taille1, t);
            rt.sizeDelta = new Vector2(taille, taille);
            rt.Rotate(0f, 0f, p.rotation * dt);
            float a = p.etincelle ? Mathf.Sin(t * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(p.age * 20f)) : Mathf.Sin(t * Mathf.PI);
            Color col = p.couleur; col.a = a * p.opacite;
            p.image.color = col;
        }
    }
}
