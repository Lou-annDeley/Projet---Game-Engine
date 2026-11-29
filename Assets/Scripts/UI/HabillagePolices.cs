using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Polices de la DA (KAN-109), posées au lancement sur tous les textes du jeu,
// sans modifier le code ni les scènes de l'équipe.
// - Titres, boutons et textes en gras : Cinzel (Bold).
// - Textes normaux : IM Fell English (Italic pour les textes en italique), un peu agrandis (KAN-105).
// Polices dans Assets/Resources/Polices/ (licence OFL : libres pour un jeu).
[DefaultExecutionOrder(10001)]   // après les scripts de l'équipe et HabillageInterface : pas d'image avec l'ancienne police
public class HabillagePolices : MonoBehaviour
{
    // Agrandissement des textes normaux (IM Fell English est plus petite à taille égale)
    const float agrandissementTexte = 1.12f;
    // Tailles minimales (lisibilité) : textes normaux et petits titres, hors tickets
    const int tailleMinTexte = 21;
    const int tailleMinTitre = 20;

    static HabillagePolices instance;
    Font titre, texte, texteItalique;
    TMP_FontAsset titreTMP, texteTMP;
    readonly HashSet<int> faits = new HashSet<int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Installer()
    {
        if (instance != null) return;
        var go = new GameObject("HabillagePolices");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<HabillagePolices>();
    }

    void Awake()
    {
        titre = Resources.Load<Font>("Polices/Cinzel-Bold");
        texte = Resources.Load<Font>("Polices/IMFellEnglish-Regular");
        texteItalique = Resources.Load<Font>("Polices/IMFellEnglish-Italic");
    }

    // Chaque image : les textes créés pendant la partie (grimoire, messages...) changent de police
    // avant d'être affichés une seule fois
    void LateUpdate()
    {
        foreach (var t in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (faits.Add(t.GetInstanceID()) && t.GetComponent<PoliceDejaPosee>() == null) Habiller(t);
        foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (faits.Add(t.GetInstanceID()) && t.GetComponent<PoliceDejaPosee>() == null) Habiller(t);
    }

    // ---------- Textes « Legacy » (écrans de Syrine et de Sarah) ----------
    void Habiller(Text t)
    {
        if (titre == null || texte == null) return;

        // Panneau de gauche de la carte : « CHAPITRE 1 » devient « TA PROGRESSION »
        if (t.name == "Chapitre" && t.transform.parent != null && t.transform.parent.name == "Panneau_Chapitre")
            t.text = "TA PROGRESSION";

        bool gras = t.fontStyle == FontStyle.Bold || t.fontStyle == FontStyle.BoldAndItalic;
        bool italique = t.fontStyle == FontStyle.Italic;
        bool surBouton = EstLibelleDeBouton(t);

        if (gras || surBouton)
        {
            t.font = titre;
            t.fontStyle = FontStyle.Normal;                 // la police est déjà en gras
            // Petits titres (noms des clients...) un peu agrandis pour être lisibles, hors tickets
            if (!surBouton && t.GetComponentInParent<TicketUI>(true) == null)
            {
                t.fontSize = Mathf.Max(tailleMinTitre, t.fontSize);
                // la case doit pouvoir contenir au moins une ligne à cette taille
                var rt = t.rectTransform;
                if (rt.sizeDelta.y < t.fontSize * 1.45f) rt.sizeDelta = new Vector2(rt.sizeDelta.x, t.fontSize * 1.45f);
            }
            // Cinzel est large : le texte rétrécit tout seul s'il dépasse de sa case (ex. « Trop lent... »)
            t.resizeTextMaxSize = t.fontSize;
            t.resizeTextMinSize = Mathf.Max(10, t.fontSize / 2);
            t.resizeTextForBestFit = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }
        else
        {
            t.font = italique && texteItalique != null ? texteItalique : texte;
            t.fontStyle = FontStyle.Normal;
            if (t.GetComponentInParent<TicketUI>(true) != null)
            {
                // Tickets : petite case, le texte rétrécit s'il est trop long (« Soupe de carottes brumeuses »)
                t.resizeTextMaxSize = t.fontSize;
                t.resizeTextMinSize = Mathf.Max(9, Mathf.RoundToInt(t.fontSize * 0.6f));
                t.resizeTextForBestFit = true;
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.verticalOverflow = VerticalWrapMode.Truncate;
            }
            else t.fontSize = Mathf.Max(tailleMinTexte, Mathf.RoundToInt(t.fontSize * agrandissementTexte));
        }

        if (surBouton)
        {
            // Les flèches n'existent pas dans ces polices
            t.text = t.text.Replace("→", "»").Replace("←", "«");
        }
    }

    // ---------- Textes TextMeshPro (HUD et écrans de fin de Lou-Ann) ----------
    void Habiller(TMP_Text t)
    {
        if (titre == null || texte == null) return;
        if (titreTMP == null) titreTMP = CreerTMP(titre, t.font);
        if (texteTMP == null) texteTMP = CreerTMP(texte, t.font);
        if (titreTMP == null || texteTMP == null) return;

        bool gras = (t.fontStyle & FontStyles.Bold) != 0 || t.fontSize >= 48f
                    || EstLibelleDeBouton(t);
        if (gras)
        {
            t.font = titreTMP;
            t.fontStyle &= ~FontStyles.Bold;
        }
        else
        {
            t.font = texteTMP;
            t.fontSize *= agrandissementTexte;
        }
    }

    // Libellé d'un vrai bouton (pas la bulle, les tickets ni les lignes du grimoire, qui contiennent du texte courant)
    static bool EstLibelleDeBouton(Component t)
    {
        var b = t.GetComponentInParent<Button>(true);
        if (b == null) return false;
        if (b.GetComponent<BulleDialogue>() != null) return false;
        if (b.GetComponentInParent<TicketUI>(true) != null) return false;
        if (b.GetComponentInParent<Grimoire>(true) != null) return false;
        return true;
    }

    // Police TextMeshPro créée au lancement ; l'ancienne police sert de secours pour les symboles manquants
    static TMP_FontAsset CreerTMP(Font police, TMP_FontAsset secours)
    {
        var asset = TMP_FontAsset.CreateFontAsset(police);
        if (asset == null) return null;
        asset.name = police.name + " (TMP)";
        if (secours != null) asset.fallbackFontAssetTable = new List<TMP_FontAsset> { secours };
        return asset;
    }
}
