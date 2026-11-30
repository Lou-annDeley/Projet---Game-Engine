using UnityEngine;
using UnityEngine.SceneManagement;

// Vendeur de la boutique (KAN-111) : la grenouille au chapeau champignon, derrière le comptoir.
// Posé automatiquement quand la scène Boutique se charge, sans modifier la scène ni le code de l'équipe.
// Image : Assets/Resources/Boutique/vendeur.png (200 pixels par unité).
public class HabillageBoutique : MonoBehaviour
{
    // Réglages : centre du vendeur dans la scène (unités Unity) et respiration
    static readonly Vector3 position = new Vector3(5.6f, -1.31f, 0f);
    const float echelle = 1f;
    const float amplitudeRespiration = 0.03f;   // de combien il monte et descend (unités)
    const float vitesseRespiration = 1.6f;

    // Entre le décor (-100) et le comptoir du premier plan (50), qui cache le bas de son corps
    const int ordreAffichage = 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Installer()
    {
        SceneManager.sceneLoaded -= SurSceneChargee;
        SceneManager.sceneLoaded += SurSceneChargee;
        SurSceneChargee(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void SurSceneChargee(Scene scene, LoadSceneMode mode)
    {
        if (FindFirstObjectByType<BoutiqueController>() == null) return;
        if (GameObject.Find("Vendeur") != null) return;
        var sprite = Resources.Load<Sprite>("Boutique/vendeur");
        if (sprite == null) return;

        var go = new GameObject("Vendeur");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * echelle;
        var rendu = go.AddComponent<SpriteRenderer>();
        rendu.sprite = sprite;
        rendu.sortingOrder = ordreAffichage;
        go.AddComponent<HabillageBoutique>();
    }

    void Update()
    {
        transform.position = position + Vector3.up * (Mathf.Sin(Time.time * vitesseRespiration) * amplitudeRespiration);
    }
}
