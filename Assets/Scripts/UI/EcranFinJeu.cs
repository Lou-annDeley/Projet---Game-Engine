using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;

// Écrans des deux fins du jeu (KAN-59) : « sorcière gentille » ou « empoisonneuse ».
// Le prefab Assets/Resources/EcranFinJeu.prefab est créé tout seul au lancement (caché) :
// aucune scène à modifier.
//
// Pour Syrine (deux fins, KAN-55), après le dernier niveau :
//   EcranFinJeu.Instance?.AfficherSelonScore();          // choisit la fin avec GameManager.EmpoisonnesTotal
//   EcranFinJeu.Retour += () => { /* retour au menu / à la carte */ };
public class EcranFinJeu : MonoBehaviour
{
    public static EcranFinJeu Instance { get; private set; }
    public static event Action Retour;

    [Header("Objets du prefab (à glisser ici)")]
    public GameObject contenu;
    public Image illustration;
    public TMP_Text texteTitre;
    public TMP_Text texteRecit;
    public TMP_Text texteScore;
    public Button boutonRetour;
    [Tooltip("Durée du fondu d'apparition, en secondes.")]
    public float dureeFondu = 1.5f;

    [Header("Fin gentille")]
    public Sprite imageGentille;
    public string titreGentille = "La sorcière bien-aimée";
    [TextArea(3, 6)] public string recitGentille =
        "Grâce à tes soupes et tes potions, le village n'a jamais été aussi heureux.\nTa boutique est devenue la plus aimée de la région.";

    [Header("Fin empoisonneuse")]
    public Sprite imageEmpoisonneuse;
    public string titreEmpoisonneuse = "L'empoisonneuse";
    [TextArea(3, 6)] public string recitEmpoisonneuse =
        "Les rues sont vides, les fantômes rôdent.\nTu règnes désormais seule sur un village de spectres.";

    [Header("Lisibilité du texte sur l'illustration")]
    [Tooltip("Voile sombre en dégradé en haut de l'image, sans bord visible (0 = pas de voile).")]
    [Range(0f, 1f)] public float opaciteVoile = 0.55f;
    [Tooltip("Hauteur du voile, en pixels (écran de référence 1920 x 1080).")]
    public float hauteurVoile = 560f;

    CanvasGroup groupe;
    float tFondu = -1f;
    static Sprite spriteDegrade;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreerAuLancement()
    {
        if (Instance != null) return;
        var prefab = Resources.Load<EcranFinJeu>("EcranFinJeu");
        if (prefab == null)
        {
            Debug.LogWarning("[Fin du jeu] Prefab introuvable : il doit s'appeler EcranFinJeu et être dans Assets/Resources.");
            return;
        }
        Instantiate(prefab).name = "EcranFinJeu";
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (contenu != null)
        {
            groupe = contenu.GetComponent<CanvasGroup>();
            if (groupe == null) groupe = contenu.AddComponent<CanvasGroup>();
            contenu.SetActive(false);
            RemplacerFondRecit();
            AgrandirBoutonRetour();
        }
    }

    // Le rectangle d'ombre derrière le récit devient un voile en dégradé sur toute la largeur,
    // qui s'efface vers le bas : on ne voit plus de bords
    void RemplacerFondRecit()
    {
        Transform t = contenu.transform.Find("FondRecit");
        if (t == null) return;
        var img = t.GetComponent<Image>();
        if (img == null) return;
        if (opaciteVoile <= 0f) { t.gameObject.SetActive(false); return; }
        var rt = img.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, hauteurVoile);
        img.sprite = SpriteDegrade();
        img.type = Image.Type.Simple;
        img.color = new Color(Palette.NuitViolette.r, Palette.NuitViolette.g, Palette.NuitViolette.b, opaciteVoile);
        img.raycastTarget = false;
    }

    static Sprite SpriteDegrade()
    {
        if (spriteDegrade != null) return spriteDegrade;
        const int h = 64;
        var tex = new Texture2D(1, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
        {
            float v = y / (h - 1f);                       // 0 en bas, 1 en haut
            float a = Mathf.SmoothStep(0f, 1f, v);
            tex.SetPixel(0, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply();
        spriteDegrade = Sprite.Create(tex, new Rect(0, 0, 1, h), new Vector2(0.5f, 0.5f));
        return spriteDegrade;
    }

    // « Retour au menu » en Cinzel dépassait du cadre : bouton plus large,
    // texte calé à l'intérieur du cadre en laiton et qui rétrécit s'il le faut
    void AgrandirBoutonRetour()
    {
        if (boutonRetour == null) return;
        var rtBouton = (RectTransform)boutonRetour.transform;
        rtBouton.sizeDelta = new Vector2(Mathf.Max(rtBouton.sizeDelta.x, 360f), Mathf.Max(rtBouton.sizeDelta.y, 80f));
        var texte = boutonRetour.GetComponentInChildren<TMP_Text>(true);
        if (texte == null) return;
        var rt = texte.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(30f, 12f);
        rt.offsetMax = new Vector2(-30f, -12f);
        texte.alignment = TextAlignmentOptions.Center;
        texte.textWrappingMode = TextWrappingModes.NoWrap;
        texte.enableAutoSizing = true;
        texte.fontSizeMax = texte.fontSize;
        texte.fontSizeMin = 18f;
    }

    // Ombre douce sous les lettres (underlay de TextMeshPro) au lieu d'un rectangle :
    // à refaire après le changement de police (HabillagePolices remet le matériau de la police)
    void OmbrerTextes()
    {
        OmbrerTexte(texteTitre);
        OmbrerTexte(texteRecit);
        OmbrerTexte(texteScore);
    }

    static void OmbrerTexte(TMP_Text t)
    {
        if (t == null) return;
        ShaderUtilities.GetShaderPropertyIDs();
        Material m = t.fontMaterial;                   // copie propre à ce texte
        m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(Palette.NuitViolette.r, Palette.NuitViolette.g, Palette.NuitViolette.b, 0.9f));
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.3f);
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.4f);
        m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.5f);
        m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.6f);
        t.UpdateMeshPadding();
    }

    void Start()
    {
        if (boutonRetour != null) boutonRetour.onClick.AddListener(() => { Cacher(); Retour?.Invoke(); });
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void Update()
    {
        if (tFondu < 0f || groupe == null) return;
        tFondu += Time.unscaledDeltaTime;
        groupe.alpha = Mathf.Clamp01(tFondu / Mathf.Max(dureeFondu, 0.01f));
        if (groupe.alpha >= 1f) tFondu = -1f;
    }

    // Choisit la fin d'après le compteur d'empoisonnés du GameManager de Syrine
    public void AfficherSelonScore()
    {
        int empoisonnes = GameManager.Instance != null ? GameManager.Instance.EmpoisonnesTotal : 0;
        Afficher(empoisonnes >= GameManager.SeuilFinEmpoisonneuse, empoisonnes);
    }

    public void Afficher(bool empoisonneuse, int empoisonnes = 0)
    {
        if (illustration != null)
        {
            illustration.sprite = empoisonneuse ? imageEmpoisonneuse : imageGentille;
            illustration.enabled = illustration.sprite != null;
        }
        if (texteTitre != null) texteTitre.text = empoisonneuse ? titreEmpoisonneuse : titreGentille;
        if (texteRecit != null) texteRecit.text = empoisonneuse ? recitEmpoisonneuse : recitGentille;
        if (texteScore != null) texteScore.text = $"Clients empoisonnés : {empoisonnes}";

        if (EventSystem.current == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        if (contenu != null) contenu.SetActive(true);
        OmbrerTextes();
        if (groupe != null) { groupe.alpha = 0f; tFondu = 0f; }
    }

    public void Cacher() { if (contenu != null) contenu.SetActive(false); }

    [ContextMenu("Test : fin gentille")]
    void TestGentille() { Afficher(false, 0); }

    [ContextMenu("Test : fin empoisonneuse")]
    void TestEmpoisonneuse() { Afficher(true, 7); }
}
