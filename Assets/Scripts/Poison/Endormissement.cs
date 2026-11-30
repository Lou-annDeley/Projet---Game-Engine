using System.Collections.Generic;
using UnityEngine;

// KAN-51 / KAN-52 : le philtre d'oubli.
// Recette faite uniquement d'ingrédients verts (débloquée avec l'empoisonnement).
// On le sert à un client : il le boit, s'endort quelques secondes et sa patience ne baisse plus.
// On a le temps de préparer sa vraie commande (empoisonnée...) ; à son réveil il a tout oublié.
// À mettre sur le prefab StockManager (le menu 3Witches > Créer le philtre d'oubli le fait tout seul).
public class Endormissement : MonoBehaviour
{
    public static Endormissement Instance { get; private set; }

    [Tooltip("La recette du philtre (rec_philtre_d_oubli). Son niveau de déblocage décide quand il devient disponible.")]
    public RecetteData philtre;
    [Tooltip("Combien de secondes le client dort (sa patience est en pause).")]
    [Range(5f, 60f)] public float dureeSommeil = 25f;
    [TextArea(2, 3)] public string repliqueEndormi = "Oh... merci, c'est délicieux... *bâille* ... Zzz...";
    [TextArea(2, 3)] public string repliqueReveil = "Hein ? Je me suis assoupi ? ... Bon, ma commande arrive ?";

    // Clients endormis → moment où ils se réveillent
    static readonly Dictionary<CommandeClient, float> dormeurs = new Dictionary<CommandeClient, float>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { dormeurs.Clear(); }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static RecetteData Philtre => Instance != null ? Instance.philtre : null;

    public static bool Actif =>
        Instance != null && Instance.isActiveAndEnabled && Instance.philtre != null &&
        Progression.NiveauActuel >= Instance.philtre.niveauDeblocage;

    // Le contenu du chaudron est-il le philtre ?
    public static bool EstLePhiltre(List<IngredientData> contenu) =>
        Actif && Instance.philtre.EstBienPreparee(contenu);

    public static void Endormir(CommandeClient c)
    {
        if (Instance == null || c == null) return;
        dormeurs[c] = Time.time + Instance.dureeSommeil;
        c.replique = Instance.repliqueEndormi;
        Debug.Log($"[Philtre] {c.Nom} s'endort pour {Instance.dureeSommeil} s");
    }

    // Le client dort-il encore ? (au réveil, il dit sa réplique et sa patience repart)
    public static bool Dort(CommandeClient c)
    {
        if (c == null || !dormeurs.TryGetValue(c, out float reveil)) return false;
        if (Time.time < reveil) return true;

        dormeurs.Remove(c);
        if (!c.EnTrainDePartir && Instance != null) c.replique = Instance.repliqueReveil;
        Debug.Log($"[Philtre] {c.Nom} se réveille");
        return false;
    }

    // Secondes de sommeil restantes (0 s'il ne dort pas)
    public static float SommeilRestant(CommandeClient c)
    {
        if (c == null || !dormeurs.TryGetValue(c, out float reveil)) return 0f;
        return Mathf.Max(0f, reveil - Time.time);
    }

    public static void NouveauNiveau() { dormeurs.Clear(); }
}
