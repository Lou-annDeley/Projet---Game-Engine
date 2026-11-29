using System;
using System.Collections.Generic;
using UnityEngine;

public enum ResultatFee { PasUneFee, Revelee, Empoisonnee }

// KAN-60 / 61 / 62 : les fées cachées parmi les clients.
// - KAN-60 : à partir de « Niveau Apparition », les clients marqués « Est Fee Cachee » (fiches clients)
//   sont des fées déguisées, et une fée se glisse de temps en temps dans la file.
// - KAN-61 : bien servie → elle se révèle (fondu vers le sprite de fée) ; empoisonnée → niveau perdu ;
//   mal servie → rien de spécial (client mécontent normal).
// - KAN-62 : la fée révélée donne un ingrédient magique (Poussière de fée) pour le remède anti-fantôme.
// À mettre sur le prefab StockManager (il suit le joueur dans toutes les scènes).
public class FeesManager : MonoBehaviour
{
    public static FeesManager Instance { get; private set; }

    [Header("Apparition (KAN-60)")]
    [Tooltip("Niveau à partir duquel les fées se cachent parmi les clients.")]
    [Range(1, 10)] public int niveauApparition = 6;
    [Tooltip("Chance qu'un nouveau client soit une fée (0.25 = environ 1 client sur 4).")]
    [Range(0f, 1f)] public float chanceFee = 0.25f;
    [Tooltip("Nombre maximum de fées envoyées exprès par niveau.")]
    [Range(1, 5)] public int feesMaxParNiveau = 2;

    [Header("Récompense (KAN-62)")]
    [Tooltip("Ingrédient magique offert. Vide = le premier ingrédient de type Magique du stock (Poussière de fée).")]
    public IngredientData recompense;
    [Range(1, 5)] public int quantite = 1;

    [Header("Apparence (KAN-61)")]
    [Tooltip("Sprite de la fée révélée : Assets/Sprites/Clients/fee_revelee.")]
    public Sprite spriteRevelee;
    [Tooltip("Durée du fondu du client vers la fée (secondes).")]
    [Range(0.2f, 2.5f)] public float dureeFondu = 1f;

    [Header("Répliques")]
    [TextArea(2, 4)] public string repliqueRevelee =
        "Tu m'as bien servie, sorcière... Je suis une fée ! Prends cette poussière, elle chasse les fantômes.";
    [TextArea(2, 4)] public string repliqueEmpoisonnee =
        "Tu as osé empoisonner une fée ?! Sois maudite : ta boutique ferme pour aujourd'hui !";

    // Fées révélées pendant ce niveau → moment de la révélation (pour le fondu)
    static readonly Dictionary<CommandeClient, float> revelees = new Dictionary<CommandeClient, float>();
    static int feesEnvoyees;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { revelees.Clear(); feesEnvoyees = 0; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static bool FeesActives =>
        Instance != null && Instance.isActiveAndEnabled && Progression.NiveauActuel >= Instance.niveauApparition;

    public static bool EstUneFee(CommandeClient c) =>
        FeesActives && c != null && c.client != null && c.client.estFeeCachee;

    // Appelé par le GameManager au début de chaque niveau
    public static void NouveauNiveau()
    {
        revelees.Clear();
        feesEnvoyees = 0;
    }

    // Appelé par le GameManager quand un client arrive : renvoie une fée, ou null
    public static ClientData TirerUneFee(List<ClientData> clients, Func<ClientData, bool> dejaDansLaFile)
    {
        if (!FeesActives || clients == null) return null;
        if (feesEnvoyees >= Instance.feesMaxParNiveau || UnityEngine.Random.value > Instance.chanceFee) return null;

        var possibles = clients.FindAll(c => c != null && c.estFeeCachee && !dejaDansLaFile(c));
        if (possibles.Count == 0) return null;

        feesEnvoyees++;
        ClientData fee = possibles[UnityEngine.Random.Range(0, possibles.Count)];
        Debug.Log($"[Fées] Une fée se cache parmi les clients : {fee.nom}");
        return fee;
    }

    // Appelé par le GameManager quand on sert la BONNE recette à un client
    public static ResultatFee ApresService(CommandeClient c, bool empoisonnee)
    {
        if (!EstUneFee(c)) return ResultatFee.PasUneFee;

        revelees[c] = Time.time;
        if (empoisonnee)
        {
            c.replique = Instance.repliqueEmpoisonnee;
            SonManager.Jouer(Son.FeeFurieuse);   // KAN-84
            Debug.Log($"[Fées] {c.Nom} était une fée... et elle a été empoisonnée : niveau perdu !");
            return ResultatFee.Empoisonnee;
        }

        c.replique = Instance.repliqueRevelee;
        SonManager.Jouer(Son.Fee);   // KAN-84
        IngredientData cadeau = Instance.Recompense;
        if (cadeau != null && StockManager.Instance != null) StockManager.Instance.Ajouter(cadeau, Instance.quantite);
        Debug.Log($"[Fées] {c.Nom} était une fée ! Elle offre {TexteRecompense}.");
        return ResultatFee.Revelee;
    }

    // Pour l'affichage au comptoir : ce client s'est-il révélé, et depuis combien de temps ?
    public static bool EstRevelee(CommandeClient c, out float depuis)
    {
        depuis = 0f;
        if (c == null || !revelees.TryGetValue(c, out float moment)) return false;
        depuis = Time.time - moment;
        return true;
    }

    IngredientData Recompense
    {
        get
        {
            if (recompense != null) return recompense;
            if (StockManager.Instance == null) return null;
            return StockManager.Instance.ingredients.Find(i => i != null && i.type == TypeIngredient.Magique);
        }
    }

    public static string TexteRecompense
    {
        get
        {
            if (Instance == null || Instance.Recompense == null) return "un cadeau magique";
            return Instance.quantite > 1
                ? $"{Instance.quantite} × {Instance.Recompense.nom}"
                : $"de la {Instance.Recompense.nom}";
        }
    }

    [ContextMenu("Test : +1 Poussière de fée")]
    void TestRecompense()
    {
        if (Recompense != null && StockManager.Instance != null) StockManager.Instance.Ajouter(Recompense, 1);
    }
}
