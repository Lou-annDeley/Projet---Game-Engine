using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Liquide du bol et de la fiole en cuisine : remplace le rectangle de couleur provisoire
// par une surface de soupe / un niveau de potion dessinés à la forme exacte du bol et de la fiole.
// La couleur reste donnée par le code de Sarah (CuisineController). Aucune scène ni code à modifier.
// Images dans Assets/Resources/Service/ : soupe_bol, potion_fiole (même taille que cont_bol / cont_fiole).
public class HabillageService : MonoBehaviour
{
    bool fait;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Installer()
    {
        SceneManager.sceneLoaded -= SurScene;
        SceneManager.sceneLoaded += SurScene;
        SurScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void SurScene(Scene scene, LoadSceneMode mode)
    {
        foreach (var c in Object.FindObjectsByType<CuisineController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.GetComponent<HabillageService>() == null) c.gameObject.AddComponent<HabillageService>();
    }

    void LateUpdate()
    {
        if (fait) return;
        var c = GetComponent<CuisineController>();
        if (c == null) return;
        Remplacer(c.liquideBol, "soupe_bol");
        Remplacer(c.liquideFiole, "potion_fiole");
        fait = true;
    }

    // Le liquide prend exactement la place du dessin du contenant (même taille, même cadrage)
    static void Remplacer(Image liquide, string nom)
    {
        if (liquide == null) return;
        var s = Resources.Load<Sprite>("Service/" + nom);
        if (s == null) { Debug.LogWarning("[Service] Image introuvable : Assets/Resources/Service/" + nom + ".png"); return; }

        Transform contenant = liquide.transform.parent;
        Image dessin = null;
        foreach (Transform enfant in contenant)
            if (enfant != liquide.transform && enfant.GetComponent<Image>() != null) { dessin = enfant.GetComponent<Image>(); break; }

        var rt = liquide.rectTransform;
        if (dessin != null)
        {
            var rd = dessin.rectTransform;
            rt.anchorMin = rd.anchorMin; rt.anchorMax = rd.anchorMax; rt.pivot = rd.pivot;
            rt.anchoredPosition = rd.anchoredPosition; rt.sizeDelta = rd.sizeDelta;
        }
        liquide.sprite = s;
        liquide.type = Image.Type.Simple;
        liquide.preserveAspect = true;
        liquide.raycastTarget = false;
        liquide.transform.SetAsLastSibling(); // par-dessus le contenant
    }
}
