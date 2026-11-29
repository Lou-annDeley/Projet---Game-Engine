using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Habillage de l'interface (KAN-109).
// Les boutons et les parchemins sont construits en rectangles unis par le code de Syrine et de Sarah ;
// ce script leur pose les illustrations de Lou-Ann au lancement, sans modifier leur code ni leurs scènes.
// - Boutons : plaque de bois (teintée avec la couleur choisie par le code) + cadre en laiton par-dessus.
// - Parchemins (panneaux de la carte, démo, bulle des clients) : feuille de parchemin.
// Les images sont en 9-slice (bordures réglées dans l'import) : les coins et le contour gardent
// toujours la même épaisseur à l'écran, quelle que soit la taille du bouton ou du panneau.
// Images dans Assets/Resources/Interface/.
public class HabillageInterface : MonoBehaviour
{
    // Plus la valeur est grande, plus les coins et le contour sont fins (même valeur partout = même style)
    const float finesseBouton = 2.6f;
    const float finesseParchemin = 1f;

    static HabillageInterface instance;
    Sprite sFond, sCadre, sParcheminH, sParcheminV;
    readonly HashSet<int> faits = new HashSet<int>();
    float prochainScan;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Installer()
    {
        if (instance != null) return;
        var go = new GameObject("HabillageInterface");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<HabillageInterface>();
        SceneManager.sceneLoaded += (s, m) => { if (instance != null) instance.prochainScan = 0f; };
    }

    void Awake()
    {
        sFond = Resources.Load<Sprite>("Interface/bouton_fond");
        sCadre = Resources.Load<Sprite>("Interface/bouton_cadre");
        sParcheminH = Resources.Load<Sprite>("Interface/parchemin_horizontal");
        sParcheminV = Resources.Load<Sprite>("Interface/parchemin_vertical");
    }

    // Les écrans sont construits dans les Start de l'équipe, et certains sont créés en cours de jeu :
    // on repasse régulièrement (4 fois par seconde), chaque objet n'est habillé qu'une fois.
    void LateUpdate()
    {
        if (Time.unscaledTime < prochainScan) return;
        prochainScan = Time.unscaledTime + 0.25f;

        foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (faits.Add(b.GetInstanceID())) HabillerBouton(b);

        foreach (var img in FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (faits.Contains(img.GetInstanceID())) continue;
            if (img.transform.Find("Lisere") != null || img.GetComponent<BulleDialogue>() != null)
            {
                faits.Add(img.GetInstanceID());
                HabillerParchemin(img);
            }
        }
    }

    // Seuls les rectangles unis (sprite par défaut de Unity ou aucun sprite) sont remplacés :
    // la cloche, le grimoire, les tickets et les médaillons de la carte gardent leurs images.
    static bool EstRectangleUni(Image img)
    {
        if (img.sprite == null) return true;
        string n = img.sprite.name;
        return n == "UISprite" || n == "Background";
    }

    void HabillerBouton(Button b)
    {
        var img = b.targetGraphic as Image;
        if (img == null || sFond == null || sCadre == null) return;
        if (!EstRectangleUni(img)) return;
        if (img.GetComponent<BulleDialogue>() != null) return;               // la bulle devient un parchemin
        if (b.GetComponentInParent<Grimoire>(true) != null) return;          // habillé par HabillageGrimoire
        if (b.GetComponentInParent<TicketUI>(true) != null) return;          // tickets : KAN-74
        if (b.name.StartsWith("Niveau_")) return;                             // médaillons : HabillageCarte

        img.sprite = sFond;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = finesseBouton;
        img.fillCenter = true;
        // (la couleur de l'image est gardée : c'est la teinte choisie par le code)

        // Ourlet plat des rubans : remplacé par le cadre
        Transform ourlet = b.transform.Find("Ourlet");
        if (ourlet != null) ourlet.gameObject.SetActive(false);

        var go = new GameObject("Cadre_Laiton", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        go.GetComponent<LayoutElement>().ignoreLayout = true;
        var rt = (RectTransform)go.transform;
        rt.SetParent(b.transform, false);
        rt.SetSiblingIndex(0);                                                 // derrière le texte
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var cadre = go.GetComponent<Image>();
        cadre.sprite = sCadre;
        cadre.type = Image.Type.Sliced;
        cadre.pixelsPerUnitMultiplier = finesseBouton;
        cadre.raycastTarget = false;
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

        // Liseré, ombre rectangulaire et pointe de la bulle : remplacés par le bord déchiré
        Transform lisere = img.transform.Find("Lisere");
        if (lisere != null) lisere.gameObject.SetActive(false);
        Transform pointe = img.transform.Find("Pointe");
        if (pointe != null) pointe.gameObject.SetActive(false);
        Transform parent = img.transform.parent;
        if (parent != null && parent.name.EndsWith("_Groupe"))
        {
            Transform ombre = parent.Find("Ombre");
            if (ombre != null) ombre.gameObject.SetActive(false);
        }
    }
}
