using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Ce qui sort du chaudron une fois la préparation finie.
public class Potion
{
    public RecetteData recette;      // recette reconnue (null = ratée ou remède)
    public RemedeData remede;        // remède reconnu
    public bool empoisonnee;
    public IngredientData poison;    // l'ingrédient toxique utilisé
    public bool philtreOubli;        // KAN-51/52 (Sarah) : philtre qui endort le client
    public List<IngredientData> contenu = new List<IngredientData>();

    public string Nom => remede != null ? remede.nom : recette != null ? recette.nom : "Préparation ratée";
    public bool DansUnBol => recette == null ? remede == null : Textes.DansUnBol(recette);
}

// GameManager persistant entre les scènes (KAN-28).
// Il n'est placé dans aucune scène : il se crée tout seul la première fois
// et survit aux changements de scène (DontDestroyOnLoad).
//
// Il s'appuie sur le travail de l'équipe au lieu de le refaire :
//   argent       -> ArgentManager (Sarah)       stock      -> StockManager (Sarah)
//   niveau       -> Progression (Sarah)         poison     -> PoisonManager + ClientsEmpoisonnes (Sarah)
//   HUD          -> HUD (Lou-Ann)               fin        -> EcranFinNiveau (Lou-Ann)
// et il garde le reste : clients, commandes en cours, temps, contenu du chaudron, progression de la carte.
public class GameManager : MonoBehaviour
{
    public const string SceneCarte = "MenuCarte";
    public const string SceneComptoir = "Comptoir";
    public const string SceneCuisine = "Cuisine";
    public const string SceneBoutique = "Boutique";

    public const float DureePreparation = 3f;
    public const int CommandesMaxAbsolu = 4;
    const float DureeReaction = 2.6f;
    const float FacteurPatienceRelou = 1.5f;   // KAN-100 : sa patience baisse plus vite
    const float DelaiSiComptoirVide = 3f;      // comptoir vide : le groupe suivant arrive vite
    const float ChanceRetour = 0.3f;        // KAN-42 : chance qu'un ancien client revienne
    const float ChanceRetourMalade = 0.5f;  // KAN-56 : chance qu'un client empoisonné revienne demander un remède
    public const int SeuilFinEmpoisonneuse = 3;   // ancien seuil, encore lu par EcranFinJeu (Lou-Ann)
    public const int PoidsPoison = 3;             // KAN-55 : un client empoisonné pèse autant que 3 étoiles
    const int NiveauPremierFantome = 6;           // KAN-57 : fantômes et fées à partir du niveau 6 (Règles.txt)
    const int RecompenseFantome = 30;

    public static GameManager Instance { get; private set; }

    // ---------- Partie ----------
    public ListeNiveaux Liste { get; private set; }
    public int NiveauMaxDebloque { get; private set; } = 1;
    public Dictionary<int, int> EtoilesParNiveau { get; } = new Dictionary<int, int>();

    readonly Dictionary<ClientData, int> dernierNiveauVu = new Dictionary<ClientData, int>();
    bool demoDejaFaite;
    int empoisonnesSansManager;
    readonly List<ClientData> clientsMorts = new List<ClientData>();   // ils reviennent en fantômes
    public bool JeuTermine { get; private set; }                       // le dernier niveau est réussi
    public bool FinVue { get; private set; }

    // KAN-55 : les étoiles tirent vers la fin gentille, le poison vers la fin empoisonneuse
    public int PointsGentille => EtoilesTotales;
    public int PointsPoison => EmpoisonnesTotal * PoidsPoison;
    public bool FinEmpoisonneuse => PointsPoison > PointsGentille;
    // Position sur la jauge de la carte : 0 = gentille, 1 = empoisonneuse, 0,5 = à égalité
    public float Penchant => PointsPoison == 0 ? 0f : PointsPoison / (float)(PointsPoison + PointsGentille);

    // ---------- Niveau en cours ----------
    public NiveauData Niveau { get; private set; }
    public float TempsRestant { get; private set; }
    public List<CommandeClient> File { get; } = new List<CommandeClient>();
    public CommandeClient Selection { get; private set; }
    public string Message { get; private set; } = "";

    // Copie du contenu du chaudron de Sarah : il reste quand on change de scène
    public List<IngredientData> ContenuChaudron { get; } = new List<IngredientData>();
    // Préparations prêtes, posées sur le côté en cuisine puis sur le comptoir :
    // on peut en faire 2 d'avance aux niveaux 1-4, 3 ensuite (NiveauData.preparationsDAvance)
    readonly List<Potion> potionsPretes = new List<Potion>();
    public IReadOnlyList<Potion> PotionsPretes => potionsPretes;
    public Potion PotionPrete => potionsPretes.Count > 0 ? potionsPretes[0] : null;
    public int PlacesPreparations => Niveau != null ? Mathf.Clamp(Niveau.preparationsDAvance, 1, 3) : 1;
    public bool PlanDeTravailPlein => potionsPretes.Count >= PlacesPreparations;
    public float PreparationRestante { get; private set; }
    public int PreparationsFinies { get; private set; }   // la cuisine s'en sert pour vider le chaudron
    List<IngredientData> enPreparation;

    public int ClientsArrives { get; private set; }
    public int ClientsServis { get; private set; }
    public int ClientsPartis { get; private set; }
    public int ClientsFurieux { get; private set; }      // servis alors qu'ils étaient furieux
    public int ClientsEnerves { get; private set; }      // servis alors qu'ils étaient énervés
    int clientsARevenir;   // clients qui ont fui le fantôme et reviendront
    public bool FantomeVenu { get; private set; }
    public bool FantomeVaincu { get; private set; }
    int relousEnvoyes;

    // KAN-106 : prévient la cuisine (icône de cloche) quand un client entre (la sonnette est jouée par le SonManager de Sarah)
    public static event System.Action<CommandeClient> ClientArrive;
    public int EmpoisonnesDuNiveau { get; private set; }
    public int ArgentGagne { get; private set; }
    public int Pourboires { get; private set; }

    public int CompteurGains { get; private set; }
    public int DernierGain { get; private set; }

    public EtapeDemo EtapeActuelle { get; private set; } = EtapeDemo.Terminee;
    public bool DemoActive => EtapeActuelle != EtapeDemo.Terminee;

    float attenteProchainClient;
    int numeroCommande;
    bool finEnregistree;
    int argentDebutNiveau;
    readonly Dictionary<IngredientData, int> stockDebutNiveau = new Dictionary<IngredientData, int>();

    // ================================================================
    // Création
    // ================================================================

    public static GameManager Assurer(ListeNiveaux liste)
    {
        if (Instance == null)
        {
            var go = new GameObject("GameManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<GameManager>();
            go.AddComponent<DebugTouches>();
            // Boutons de l'écran de fin de Lou-Ann (KAN-77)
            EcranFinNiveau.Continuer += Instance.RetourCarte;
            EcranFinNiveau.Rejouer += Instance.Rejouer;
            // Écran des deux fins de Lou-Ann (KAN-59) : son bouton ramène à la carte
            EcranFinJeu.Retour += Instance.RetourDeLaFin;
            Instance.ChargerSauvegarde();   // KAN-47 (Sarah)
        }
        if (Instance.Liste == null) Instance.Liste = liste;
        return Instance;
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        EcranFinNiveau.Continuer -= RetourCarte;
        EcranFinJeu.Retour -= RetourDeLaFin;
        EcranFinNiveau.Rejouer -= Rejouer;
        Instance = null;
    }

    // ---------- Raccourcis vers les managers de Sarah ----------
    public int Argent => ArgentManager.Instance != null ? ArgentManager.Instance.Pieces : 0;

    public int StockDe(IngredientData ingredient) =>
        StockManager.Instance != null ? StockManager.Instance.Quantite(ingredient) : 0;

    public int EmpoisonnesTotal =>
        ClientsEmpoisonnes.Instance != null ? ClientsEmpoisonnes.Instance.totalEmpoisonnes : empoisonnesSansManager;

    List<RemedeData> Remedes =>
        ClientsEmpoisonnes.Instance != null ? ClientsEmpoisonnes.Instance.remedes : new List<RemedeData>();

    // ================================================================
    // Lancer un niveau
    // ================================================================

    public void LancerNiveau(NiveauData niveau)
    {
        Niveau = niveau;
        TempsRestant = niveau.dureeSecondes;
        File.Clear();
        Selection = null;
        ContenuChaudron.Clear();
        potionsPretes.Clear();
        PreparationRestante = 0f;
        enPreparation = null;
        ClientsArrives = ClientsServis = ClientsPartis = EmpoisonnesDuNiveau = 0;
        ClientsFurieux = ClientsEnerves = relousEnvoyes = clientsARevenir = 0;
        FantomeVenu = FantomeVaincu = false;
        ArgentGagne = Pourboires = 0;
        attenteProchainClient = niveau.delaiEntreClients - 1.5f; // le premier client arrive vite
        finEnregistree = false;
        Message = "";
        NiveauPerdu = false;
        FeesManager.NouveauNiveau();   // KAN-60 (Sarah)
        Endormissement.NouveauNiveau();   // KAN-51 (Sarah)

        // L'étagère, le poison et le HUD de l'équipe suivent le numéro du niveau
        Progression.ChangerNiveau(niveau.numero);

        argentDebutNiveau = Argent;
        stockDebutNiveau.Clear();
        if (StockManager.Instance != null)
            foreach (var ingredient in StockManager.Instance.ingredients)
                if (ingredient != null) stockDebutNiveau[ingredient] = StockDe(ingredient);

        if (EcranFinNiveau.Instance != null) EcranFinNiveau.Instance.Cacher();

        // KAN-50 : on prévient quand les ingrédients montent en qualité
        int qualite = QualiteIngredients.QualiteDuNiveau(niveau.numero);
        if (qualite > QualiteIngredients.QualiteDuNiveau(niveau.numero - 1))
            Message = "Tes ingrédients sont maintenant " + QualiteIngredients.NomQualite(qualite) +
                      " : les préparations se vendent plus cher.";

        EtapeActuelle = EtapeDemo.Terminee;
        if (niveau.avecDemo && !demoDejaFaite)
        {
            EtapeActuelle = EtapeDemo.Bienvenue;
            NouveauClient(RecetteLaPlusSimple());
        }
    }

    RecetteData RecetteLaPlusSimple()
    {
        RecetteData plusSimple = Niveau.recettes[0];
        foreach (var recette in Niveau.recettes)
            if (recette.ingredients.Count < plusSimple.ingredients.Count) plusSimple = recette;
        return plusSimple;
    }

    // ================================================================
    // Infos lues par l'interface
    // ================================================================

    public bool NiveauEnCours => Niveau != null;
    public bool EnPreparation => PreparationRestante > 0f;

    // KAN-61 (Sarah) : empoisonner une fée fait perdre le niveau (fin 3 s après, le temps de voir la fée)
    public bool NiveauPerdu { get; private set; }
    float momentNiveauPerdu;

    // Fini quand :
    // - le nombre de clients demandé est servi (on ne peut pas en servir plus) ;
    // - ou le temps est écoulé (réussi ou non selon le nombre de clients servis) ;
    // - ou une fée a été empoisonnée.
    // Dans les deux premiers cas, on laisse finir l'animation des clients qui partent.
    // Un fantôme ne part jamais : à la fin du temps, le niveau est perdu.
    public bool NiveauTermine =>
        Niveau != null && !DemoActive &&
        ((NiveauPerdu && Time.time - momentNiveauPerdu > 3f) ||
         (!File.Exists(c => c.EnTrainDePartir) &&
          (TempsRestant <= 0f || (ClientsServis >= Niveau.objectifClients && !FantomePresent))));

    public bool ObjectifAtteint =>
        Niveau != null && !NiveauPerdu && !FantomePresent && ClientsServis >= Niveau.objectifClients;

    public bool FantomePresent
    {
        get
        {
            foreach (var c in File) if (c.estFantome && !c.EnTrainDePartir) return true;
            return false;
        }
    }

    // 1 étoile : objectif (servir tous les clients). +1 : aucun client servi furieux.
    // +1 : tout le monde servi calme (personne d'énervé non plus).
    public int Etoiles
    {
        get
        {
            if (!ObjectifAtteint) return 0;
            int etoiles = 1;
            if (ClientsFurieux == 0) etoiles++;
            if (ClientsFurieux == 0 && ClientsEnerves == 0) etoiles++;
            return etoiles;
        }
    }

    public int EtoilesDe(NiveauData niveau) =>
        EtoilesParNiveau.TryGetValue(niveau.numero, out int etoiles) ? etoiles : 0;

    public bool EstDebloque(NiveauData niveau) => niveau.numero <= NiveauMaxDebloque;

    // KAN-47 (Sarah) : sauvegarde de la progression (niveaux, étoiles, démo ; l'argent et le stock
    // sont rechargés par ArgentManager et StockManager eux-mêmes)
    public bool DemoDejaFaite => demoDejaFaite;

    void ChargerSauvegarde()
    {
        if (!Sauvegarde.Existe) return;
        NiveauMaxDebloque = Mathf.Max(1, Sauvegarde.NiveauMaxDebloque);
        EtoilesParNiveau.Clear();
        foreach (var paire in Sauvegarde.Etoiles()) EtoilesParNiveau[paire.Key] = paire.Value;
        demoDejaFaite = Sauvegarde.DemoFaite;
        Debug.Log($"[Sauvegarde] Partie chargée : niveau max {NiveauMaxDebloque}, {EtoilesParNiveau.Count} niveau(x) avec étoiles");
    }

    public int ClientsQuiAttendent
    {
        get
        {
            int n = 0;
            foreach (var c in File) if (!c.EnTrainDePartir) n++;
            return n;
        }
    }

    public int DansLeChaudron(IngredientData ingredient)
    {
        int n = 0;
        foreach (var i in ContenuChaudron) if (i == ingredient) n++;
        return n;
    }

    // Ingrédients de la commande qu'on ne peut plus ajouter (bac vide)
    public List<IngredientData> IngredientsManquants(CommandeClient c)
    {
        var manquants = new List<IngredientData>();
        foreach (var ingredient in c.IngredientsCommande)
            if (StockDe(ingredient) <= 0 && DansLeChaudron(ingredient) == 0 && !manquants.Contains(ingredient))
                manquants.Add(ingredient);
        return manquants;
    }

    // ================================================================
    // Boucle
    // ================================================================

    void Update()
    {
        if (Niveau == null) return;
        float dt = Time.deltaTime;

        if (EnPreparation)
        {
            PreparationRestante -= dt;
            if (PreparationRestante <= 0f) FinirPreparation();
        }

        for (int i = File.Count - 1; i >= 0; i--)
        {
            CommandeClient c = File[i];
            if (!c.EnTrainDePartir) continue;
            c.tempsAvantDepart -= dt;
            if (c.tempsAvantDepart <= 0f) RetirerDeLaFile(c);
        }

        MettreAJourHUD();

        // Niveau fini : plus rien ne bouge (les clients encore au comptoir ne s'énervent pas après le bilan)
        if (finEnregistree) return;

        // Pendant la démo : le temps est arrêté, le client attend, personne d'autre n'entre
        if (DemoActive) return;

        if (TempsRestant > 0f) TempsRestant = Mathf.Max(0f, TempsRestant - dt);

        foreach (CommandeClient c in File)
        {
            if (c.EnTrainDePartir || c.estFantome) continue;
            if (Endormissement.Dort(c)) continue;   // KAN-51 (Sarah) : il dort, sa patience ne baisse pas
            c.patienceRestante -= c.estRelou ? dt * FacteurPatienceRelou : dt;
            if (c.patienceRestante <= 0f) PartirFache(c);
        }

        // KAN-57 : en milieu de journée (ou quand la moitié des clients est passée),
        // un client mort peut revenir hanter la boutique
        bool milieuDeJournee = TempsRestant <= Niveau.dureeSecondes * 0.5f || ClientsArrives >= Niveau.nombreClients / 2;
        if (!FantomeVenu && TempsRestant > 0f && milieuDeJournee) EssayerFantome();

        RelouChangeDAvis(dt);

        // KAN-38 : les clients arrivent par groupes (1, puis 2, puis 3-4), dans la limite des places libres.
        // Ils continuent d'arriver jusqu'à la fin du temps (un client parti fâché est remplacé),
        // mais jamais plus que ce qu'il faut pour atteindre l'objectif.
        int clientsUtiles = Niveau.objectifClients - ClientsServis - ClientsQuiAttendent;
        bool encoreDesClients = TempsRestant > 0f && clientsUtiles > 0 && !FantomePresent;
        int placesLibres = Mathf.Min(Niveau.commandesMax, CommandesMaxAbsolu) - ClientsQuiAttendent;
        if (encoreDesClients && placesLibres > 0)
        {
            attenteProchainClient += dt;
            float delai = ClientsQuiAttendent == 0
                ? Mathf.Min(Niveau.delaiEntreClients, DelaiSiComptoirVide)
                : Niveau.delaiEntreClients;
            if (attenteProchainClient >= delai)
            {
                int groupe = Random.Range(Niveau.tailleGroupeMin, Mathf.Max(Niveau.tailleGroupeMin, Niveau.tailleGroupeMax) + 1);
                groupe = Mathf.Min(groupe, placesLibres, clientsUtiles);
                for (int i = 0; i < groupe; i++) NouveauClient();
            }
        }

        if (NiveauTermine && !finEnregistree) EnregistrerFin();
    }

    // Le HUD de Lou-Ann : temps restant et objectif (KAN-73)
    void MettreAJourHUD()
    {
        if (HUD.Instance == null) return;
        HUD.Instance.AfficherTemps(TempsRestant);
        string objectif = "Servis : " + ClientsServis + " / " + Niveau.objectifClients;
        HUD.Instance.AfficherObjectif(objectif);
    }

    // ================================================================
    // Clients (KAN-37, KAN-38, KAN-42, KAN-56)
    // ================================================================

    void NouveauClient(RecetteData recetteImposee = null)
    {
        attenteProchainClient = 0f;
        if (clientsARevenir > 0) clientsARevenir--;
        var commande = new CommandeClient { numero = ++numeroCommande };

        // Un client empoisonné revient parfois avec une anomalie et demande son remède
        DossierEmpoisonne malade = recetteImposee == null ? ChoisirMalade() : null;
        if (malade != null)
        {
            commande.client = Liste.clients.Find(c => c != null && c.id == malade.clientId);
            commande.remede = malade.remede;
            commande.estDeRetour = true;
        }
        else
        {
            commande.client = ChoisirClient(out commande.estDeRetour);
            commande.recette = recetteImposee != null ? recetteImposee : ChoisirRecette(commande.client);
        }

        // KAN-100 : le bon nombre de relous dans la journée, répartis au hasard
        if (commande.recette != null && !commande.EstUnRemede && (relouForce || relousEnvoyes < Niveau.nombreRelous))
        {
            int restants = Niveau.nombreClients - ClientsArrives;
            int relousRestants = Niveau.nombreRelous - relousEnvoyes;
            if (relouForce || Random.value < (float)relousRestants / Mathf.Max(1, restants))
            {
                commande.estRelou = true;
                relousEnvoyes++;
                float tirage = Random.value;   // « parfois » : 4 fois sur 5 il change d'avis
                commande.changeDAvis = tirage < 0.4f ? MomentChangement.PendantLaPreparation
                                     : tirage < 0.8f ? MomentChangement.AuService
                                     : MomentChangement.Jamais;
            }
        }

        float facteur = commande.client != null ? commande.client.facteurPatience : 1f;
        commande.patienceMax = Niveau.patienceSecondes * facteur;
        commande.patienceRestante = commande.patienceMax;
        commande.replique = PhraseDeCommande(commande);
        if (commande.estRelou) commande.replique += " Et je suis pressé, hein !";

        File.Add(commande);
        ClientsArrives++;
        ClientArrive?.Invoke(commande);
        if (Selection == null || Selection.EnTrainDePartir) Selection = commande;
        if (commande.client != null) dernierNiveauVu[commande.client] = Niveau.numero;
    }

    DossierEmpoisonne ChoisirMalade()
    {
        if (ClientsEmpoisonnes.Instance == null || Liste == null || Random.value > ChanceRetourMalade) return null;
        var possibles = new List<DossierEmpoisonne>();
        foreach (var dossier in ClientsEmpoisonnes.Instance.malades)
        {
            ClientData client = Liste.clients.Find(c => c != null && c.id == dossier.clientId);
            if (client != null && dossier.remede != null && !EstDansLaFile(client)) possibles.Add(dossier);
        }
        return possibles.Count > 0 ? possibles[Random.Range(0, possibles.Count)] : null;
    }

    // KAN-42 : en général un visage nouveau du niveau, mais parfois un client
    // d'un niveau précédent revient. Jamais deux fois le même en même temps.
    ClientData ChoisirClient(out bool deRetour)
    {
        deRetour = false;
        if (Liste == null || Liste.clients.Count == 0) return null;

        // KAN-60 (Sarah) : à partir du niveau des fées, une fée se glisse parfois parmi les clients
        ClientData fee = FeesManager.TirerUneFee(Liste.clients, EstDansLaFile);
        if (fee != null)
        {
            deRetour = fee.niveauApparition < Niveau.numero;
            return fee;
        }

        var nouveaux = new List<ClientData>();
        var anciens = new List<ClientData>();
        foreach (ClientData c in Liste.clients)
        {
            if (c == null || c.niveauApparition > Niveau.numero || EstDansLaFile(c)) continue;
            bool dejaVenuAvant = c.niveauApparition < Niveau.numero ||
                                 (dernierNiveauVu.TryGetValue(c, out int n) && n < Niveau.numero);
            if (dejaVenuAvant) anciens.Add(c); else nouveaux.Add(c);
        }

        if (anciens.Count > 0 && (nouveaux.Count == 0 || Random.value < ChanceRetour))
        {
            deRetour = true;
            return anciens[Random.Range(0, anciens.Count)];
        }
        if (nouveaux.Count > 0) return nouveaux[Random.Range(0, nouveaux.Count)];
        return Liste.clients[Random.Range(0, Liste.clients.Count)];
    }

    bool EstDansLaFile(ClientData client)
    {
        foreach (var c in File) if (c.client == client) return true;
        return false;
    }

    RecetteData ChoisirRecette(ClientData client)
    {
        var possibles = new List<RecetteData>();
        if (client != null)
            foreach (var r in client.commandesPossibles)
                if (Niveau.recettes.Contains(r)) possibles.Add(r);
        if (possibles.Count == 0) possibles.AddRange(Niveau.recettes);
        return possibles[Random.Range(0, possibles.Count)];
    }

    string PhraseDeCommande(CommandeClient c)
    {
        if (c.EstUnRemede)
            return "Regardez-moi ça : " + c.remede.anomalie.ToLower() + "... Il me faut " +
                   Textes.AvecArticle(c.remede.nom) + ", vite !";

        string modele = "Bonsoir ! Je voudrais {recette}, s'il vous plaît.";
        if (c.client != null && c.client.repliquesCommande != null && c.client.repliquesCommande.Length > 0)
            modele = c.client.repliquesCommande[Random.Range(0, c.client.repliquesCommande.Length)];

        string phrase = modele.Replace("{recette}", Textes.AvecArticle(c.recette.nom));
        if (c.estDeRetour && c.client != null && !string.IsNullOrEmpty(c.client.repliqueRetour))
            phrase = c.client.repliqueRetour + " " + phrase;
        return phrase;
    }

    // ================================================================
    // Fantômes (KAN-57) et potion anti-fantôme (KAN-58)
    // ================================================================

    void EssayerFantome(bool force = false)
    {
        if (Liste == null || Liste.potionAntiFantome == null) return;
        bool unMortRode = clientsMorts.Count > 0 && Niveau.numero >= NiveauPremierFantome;
        if (!force && !unMortRode && !Niveau.fantomeObligatoire) return;
        FantomeVenu = true;   // un seul fantôme par niveau

        // Tous les clients s'enfuient en le voyant... et reviendront quand il sera chassé
        foreach (var c in File)
        {
            if (c.EnTrainDePartir) continue;
            c.reaction = Reaction.PartiFache;
            c.gain = 0;
            c.tempsAvantDepart = DureeReaction;
            c.replique = "Un fantôme !!!";
            if (c.estRelou) relousEnvoyes--;
            ClientsArrives--;   // il n'est pas perdu : il reviendra plus tard
            clientsARevenir++;
        }

        RecetteData potion = Liste.potionAntiFantome;
        var fantome = new CommandeClient
        {
            numero = ++numeroCommande,
            estFantome = true,
            recette = potion,
            client = clientsMorts.Count > 0 ? clientsMorts[Random.Range(0, clientsMorts.Count)] : null,
            patienceMax = 1f,
            patienceRestante = 1f
        };
        fantome.replique = "Hou hou... Tu croyais te débarrasser de moi ? Je ne partirai pas sans " +
                           Textes.AvecArticle(potion.nom) + " !";
        File.Add(fantome);
        Selection = fantome;
        Message = fantome.Nom + " hante la boutique ! Prépare " + Textes.AvecArticle(potion.nom) + " (" +
                  IngredientsEnTexte(potion) + ") avant la fin de la journée.";
    }

    static string IngredientsEnTexte(RecetteData recette)
    {
        var noms = new List<string>();
        foreach (var i in recette.ingredients) if (i != null) noms.Add(i.nom.ToLower());
        return string.Join(", ", noms);
    }

    void ServirFantome(CommandeClient c, Potion potion)
    {
        if (potion.recette != Liste.potionAntiFantome || potion.empoisonnee)
        {
            // Le fantôme ne part pas : la préparation est perdue
            c.tempsAvantDepart = 0f;
            c.replique = "Hou hou hou ! Ce n'est pas ça qui va me faire peur.";
            Message = "Raté : il faut " + Textes.AvecArticle(Liste.potionAntiFantome.nom) + ", avec la poussière de fée.";
            return;
        }
        c.reaction = Reaction.Content;
        c.replique = "Aaah... je retrouve enfin le repos. Merci, sorcière.";
        c.gain = RecompenseFantome;
        FantomeVaincu = true;
        attenteProchainClient = Niveau.delaiEntreClients;   // les clients reviennent tout de suite
        if (c.client != null) clientsMorts.Remove(c.client);
        Message = "Le fantôme est chassé ! Les clients peuvent revenir (+" + RecompenseFantome + " pièces).";
    }

    // ================================================================
    // Client relou (KAN-100) : il change d'avis une fois, pendant qu'on prépare sa commande
    // ================================================================

    void RelouChangeDAvis(float dt)
    {
        CommandeClient c = Selection;
        if (c == null || !c.estRelou || c.aChangeDAvis || c.EnTrainDePartir) return;
        if (c.changeDAvis != MomentChangement.PendantLaPreparation) return;

        bool onPrepare = ContenuChaudron.Count >= 2 || EnPreparation || potionsPretes.Count > 0;
        if (!onPrepare) return;
        if (c.avantChangement < 0f) c.avantChangement = Random.Range(1.5f, 4f);
        c.avantChangement -= dt;
        if (c.avantChangement > 0f) return;

        ChangerDAvis(c, "Euh... en fait non ! Je préfère ");
    }

    // Il veut une autre recette : la préparation faite pour lui ne sert plus, il faut la jeter
    bool ChangerDAvis(CommandeClient c, string debut)
    {
        var autres = new List<RecetteData>(Niveau.recettes);
        autres.Remove(c.recette);
        c.aChangeDAvis = true;
        if (autres.Count == 0) return false;
        c.recette = autres[Random.Range(0, autres.Count)];
        c.replique = debut + Textes.AvecArticle(c.recette.nom) + ".";
        Message = c.Nom + " a changé d'avis : jette la préparation et fais " + Textes.AvecArticle(c.recette.nom) + ".";
        return true;
    }

    // Petit message d'aide affiché en bas de l'écran
    public void Indiquer(string texte) => Message = texte;

    public void Selectionner(int index)
    {
        if (index < 0 || index >= File.Count) return;
        Selection = File[index];
    }

    void PartirFache(CommandeClient c)
    {
        c.reaction = Reaction.PartiFache;
        c.gain = 0;
        c.tempsAvantDepart = DureeReaction;
        c.replique = c.client != null ? c.client.repliqueImpatient : "J'en ai assez d'attendre !";
        ClientsPartis++;
        Message = c.Nom + " est parti sans payer.";
    }

    void RetirerDeLaFile(CommandeClient c)
    {
        File.Remove(c);
        if (Selection == c)
        {
            Selection = null;
            foreach (var autre in File)
                if (!autre.EnTrainDePartir) { Selection = autre; break; }
        }
    }

    // ================================================================
    // Cuisine : le chaudron de Sarah (glisser-déposer) est recopié ici
    // ================================================================

    // Appelé par la cuisine à chaque changement du chaudron
    public void SynchroniserChaudron(IReadOnlyList<IngredientData> contenu)
    {
        if (EnPreparation) return;   // ce qui tombe pendant la cuisson ne compte pas
        ContenuChaudron.Clear();
        foreach (var i in contenu) if (i != null) ContenuChaudron.Add(i);

        if (ContenuChaudron.Count > 0 && EtapeActuelle == EtapeDemo.Grimoire) EtapeActuelle = EtapeDemo.Ingredients;
        if (EtapeActuelle == EtapeDemo.Ingredients && ChaudronCorrespondAUneCommande()) EtapeActuelle = EtapeDemo.Preparer;
        if (EtapeActuelle == EtapeDemo.Preparer && ContenuChaudron.Count == 0) EtapeActuelle = EtapeDemo.Ingredients;
    }

    bool ChaudronCorrespondAUneCommande()
    {
        Potion resultat = Evaluer(ContenuChaudron);
        if (resultat.empoisonnee) return false;
        foreach (var c in File)
        {
            if (c.EnTrainDePartir) continue;
            if (resultat.recette != null && c.recette == resultat.recette) return true;
            if (resultat.remede != null && c.remede == resultat.remede) return true;
        }
        return false;
    }

    public bool PeutPreparer => !EnPreparation && ContenuChaudron.Count > 0 && !PlanDeTravailPlein;

    public void LancerPreparation()
    {
        if (!PeutPreparer)
        {
            if (PlanDeTravailPlein)
                Message = PlacesPreparations > 1
                    ? "Déjà " + PlacesPreparations + " préparations prêtes : va d'abord les servir."
                    : "Une préparation attend déjà : va d'abord la servir.";
            return;
        }
        enPreparation = new List<IngredientData>(ContenuChaudron);
        PreparationRestante = DureePreparation;
        Message = "";
    }

    void FinirPreparation()
    {
        PreparationRestante = 0f;
        Potion potion = Evaluer(enPreparation);
        potionsPretes.Add(potion);
        PreparationsFinies++;
        ContenuChaudron.Clear();   // la cuisine vide le chaudron de Sarah en voyant ça

        if (potion.recette == null && potion.remede == null) Message = "Oups, c'est raté... Jette-la et recommence.";
        else if (potion.empoisonnee) Message = potion.Nom + " est prête... avec une touche de poison.";
        else if (!PlanDeTravailPlein) Message = potion.Nom + " est prête ! Tu peux en préparer une autre, ou aller servir.";
        else Message = potion.Nom + " est prête ! Retourne au comptoir pour servir.";

        if (EtapeActuelle >= EtapeDemo.Grimoire && EtapeActuelle <= EtapeDemo.Preparer)
        {
            bool bonne = potion.recette != null && !potion.empoisonnee;
            EtapeActuelle = bonne ? EtapeDemo.RetourComptoir : EtapeDemo.Ingredients;
        }
    }

    // Jette une préparation prête (par défaut la première)
    public void JeterPreparation(int index = 0)
    {
        if (index < 0 || index >= potionsPretes.Count) return;
        potionsPretes.RemoveAt(index);
        Message = "Préparation jetée.";
        if (EtapeActuelle == EtapeDemo.RetourComptoir || EtapeActuelle == EtapeDemo.Servir)
            EtapeActuelle = EtapeDemo.Ingredients;
    }

    // Remède : exactement ses ingrédients (RemedeData.EstBienPrepare).
    // Recette : exactement ses ingrédients (RecetteData.EstBienPreparee), ou empoisonnée si au moins
    // un ingrédient est remplacé par un toxique (règle de l'Excel).
    public Potion Evaluer(List<IngredientData> contenu)
    {
        var potion = new Potion { contenu = new List<IngredientData>(contenu) };

        // KAN-51/52 (Sarah) : philtre d'oubli, fait uniquement d'ingrédients verts
        if (Endormissement.EstLePhiltre(contenu))
        {
            potion.recette = Endormissement.Philtre;
            potion.philtreOubli = true;
            return potion;
        }

        foreach (var remede in Remedes)
            if (remede != null && remede.EstBienPrepare(contenu)) { potion.remede = remede; return potion; }

        if (Liste != null && Liste.potionAntiFantome != null && Liste.potionAntiFantome.EstBienPreparee(contenu))
        {
            potion.recette = Liste.potionAntiFantome;
            return potion;
        }

        foreach (var recette in Niveau.recettes)
        {
            if (recette.EstBienPreparee(contenu)) { potion.recette = recette; return potion; }
            if (contenu.Count != recette.ingredients.Count) continue;

            var attendus = new List<IngredientData>(recette.ingredients);
            IngredientData poison = null;
            int toxiques = 0;
            bool correspond = true;
            foreach (var ingredient in contenu)
            {
                if (attendus.Remove(ingredient)) continue;
                if (ingredient.EstToxique) { toxiques++; poison = ingredient; continue; }
                correspond = false;
                break;
            }
            if (correspond && toxiques > 0 && toxiques < recette.ingredients.Count)
            {
                potion.recette = recette;
                potion.empoisonnee = true;
                potion.poison = poison;
                return potion;
            }
        }
        return potion;
    }

    // ================================================================
    // Service, réactions et paiement (KAN-40)
    // ================================================================

    public bool PeutServir => potionsPretes.Count > 0 && Selection != null && !Selection.EnTrainDePartir;

    // Sert au client choisi la préparation n° index (le plat glissé sur lui)
    public void Servir(int index = 0)
    {
        if (!PeutServir || index < 0 || index >= potionsPretes.Count) return;
        CommandeClient c = Selection;
        Potion potion = potionsPretes[index];

        // KAN-100 : au moment d'être servi, le relou peut changer d'avis... juste pour nous embêter.
        // Il refuse le plat : on le garde, il faudra le jeter en cuisine et refaire la bonne recette.
        if (c.estRelou && !c.aChangeDAvis && c.changeDAvis == MomentChangement.AuService &&
            !potion.philtreOubli && potion.recette == c.recette &&
            ChangerDAvis(c, "Ah non, en fait... je veux plutôt "))
            return;

        potionsPretes.RemoveAt(index);

        // KAN-51/52 (Sarah) : le philtre endort le client au lieu de le servir ; il garde sa commande
        if (potion.philtreOubli)
        {
            Endormissement.Endormir(c);
            Message = c.Nom + " boit le philtre et s'endort... Vite, prépare sa commande !";
            return;
        }

        c.tempsAvantDepart = DureeReaction;

        if (c.estFantome) ServirFantome(c, potion);
        else if (c.EstUnRemede) ServirRemede(c, potion);
        else ServirRecette(c, potion);

        if (c.gain > 0 && ArgentManager.Instance != null) ArgentManager.Instance.Gagner(c.gain);
        ArgentGagne += c.gain;
        DernierGain = c.gain;
        CompteurGains++;

        if (DemoActive && EtapeActuelle <= EtapeDemo.Servir) EtapeActuelle = EtapeDemo.Fin;
    }

    void ServirRecette(CommandeClient c, Potion potion)
    {
        if (potion.recette == null || potion.recette != c.recette)
        {
            c.reaction = Reaction.Mecontent;
            c.replique = c.client != null ? c.client.repliqueMecontent : "Ce n'est pas ce que j'ai commandé !";
            ClientsPartis++;
            Message = c.Nom + " ne paie rien.";
            return;
        }

        int prix = QualiteIngredients.PrixDeVente(PrixSelonHumeur(c), potion.contenu, Niveau.numero);
        if (c.Humeur == Humeur.Furieux) ClientsFurieux++;
        else if (c.Humeur == Humeur.Enerve) ClientsEnerves++;
        if (potion.empoisonnee)
        {
            // Le manager paie double les potions empoisonnées (Sarah, message du manager)
            prix = Mathf.RoundToInt(prix * PoisonManager.MultiplicateurPrix);
            // Il paie sans rien remarquer... et reviendra avec une anomalie (KAN-56, Sarah)
            c.reaction = Reaction.Empoisonne;
            c.replique = c.client != null ? c.client.repliqueEmpoisonne : "Mmh... drôle de goût.";
            EmpoisonnesDuNiveau++;
            if (ClientsEmpoisonnes.Instance != null) ClientsEmpoisonnes.Instance.Empoisonner(c.Id, c.Nom, potion.poison);
            else empoisonnesSansManager++;
        }
        else
        {
            AjouterPourboire(c, prix);
            c.reaction = c.pourboire > 0 ? Reaction.Content : Reaction.Satisfait;
            c.replique = c.client != null ? c.client.repliqueContent : "Merci !";
            if (c.estRelou) c.replique = "Bon... c'est parfait. Tiens, pour la peine.";
        }

        c.gain = prix + c.pourboire;
        ClientsServis++;
        Pourboires += c.pourboire;
        Message = MessagePaiement(c, prix);

        // KAN-61/62 (Sarah) : ce client était peut-être une fée déguisée
        switch (FeesManager.ApresService(c, potion.empoisonnee))
        {
            case ResultatFee.Revelee:
                Message = c.Nom + " était une fée ! Elle t'offre " + FeesManager.TexteRecompense + ".";
                break;
            case ResultatFee.Empoisonnee:
                NiveauPerdu = true;
                momentNiveauPerdu = Time.time;
                Message = "Tu as empoisonné une fée ! Furieuse, elle te maudit : le niveau est perdu.";
                break;
        }
    }

    void ServirRemede(CommandeClient c, Potion potion)
    {
        ResultatRemede resultat = ClientsEmpoisonnes.Instance != null
            ? ClientsEmpoisonnes.Instance.Soigner(c.Id, potion.contenu)
            : (c.remede.EstBienPrepare(potion.contenu) ? ResultatRemede.Gueri : ResultatRemede.PlusMalade);

        switch (resultat)
        {
            case ResultatRemede.Gueri:
                int prix = QualiteIngredients.PrixDeVente(PrixSelonHumeur(c), potion.contenu, Niveau.numero);
                AjouterPourboire(c, prix);
                c.reaction = Reaction.Content;
                c.replique = "Ça va beaucoup mieux, merci !";
                c.gain = prix + c.pourboire;
                ClientsServis++;
                Pourboires += c.pourboire;
                Message = MessagePaiement(c, prix);
                break;
            case ResultatRemede.PlusMalade:
                c.reaction = Reaction.Mecontent;
                c.replique = "Je me sens encore plus mal... Je reviendrai !";
                ClientsPartis++;
                Message = c.Nom + " repart encore plus malade.";
                break;
            default:
                c.reaction = Reaction.Mort;
                c.replique = "...";
                ClientsPartis++;
                Message = c.Nom + " ne s'en est pas remis... son fantôme rôde.";
                if (c.client != null && !clientsMorts.Contains(c.client)) clientsMorts.Add(c.client);
                break;
        }
    }

    static int PrixSelonHumeur(CommandeClient c)
    {
        int prix = c.PrixCommande;
        return c.Humeur == Humeur.Furieux ? Mathf.CeilToInt(prix * 0.5f) : prix;
    }

    // Pourboire de 25 % si le client était encore calme. Le relou bien servi en laisse toujours un (KAN-100).
    static void AjouterPourboire(CommandeClient c, int prix)
    {
        bool pourboire = c.Humeur == Humeur.Calme || c.estRelou;
        c.pourboire = pourboire ? Mathf.Max(1, Mathf.CeilToInt(prix * 0.25f)) : 0;
    }

    static string MessagePaiement(CommandeClient c, int prix) =>
        c.pourboire > 0
            ? c.Nom + " paie " + prix + " pièces et laisse " + c.pourboire + " de pourboire."
            : c.Nom + " paie " + prix + " pièces.";

    // ================================================================
    // Fin de niveau (KAN-30) : l'écran est celui de Lou-Ann (KAN-77)
    // ================================================================

    void EnregistrerFin()
    {
        finEnregistree = true;
        if (ObjectifAtteint)
        {
            NiveauMaxDebloque = Mathf.Max(NiveauMaxDebloque, Niveau.numero + 1);
            EtoilesParNiveau[Niveau.numero] = Mathf.Max(EtoilesDe(Niveau), Etoiles);
            if (Liste != null && Liste.Suivant(Niveau) == null) JeuTermine = true;   // KAN-55
        }
        if (FantomePresent) Message = "Le fantôme est resté : la journée est perdue.";
        if (EcranFinNiveau.Instance != null)
        {
            EcranFinNiveau.Instance.Afficher(ClientsServis, EmpoisonnesDuNiveau, ArgentGagne, ObjectifAtteint);
            // Les étoiles gagnées s'ajoutent à la ligne « Objectif » de l'écran de Lou-Ann
            if (ObjectifAtteint && EcranFinNiveau.Instance.texteObjectif != null)
                EcranFinNiveau.Instance.texteObjectif.text += "  ·  " + Etoiles + (Etoiles > 1 ? " étoiles" : " étoile") + " sur 3";
        }
        Sauvegarde.Sauver(this);   // KAN-47 (Sarah)
    }

    public int EtoilesTotales
    {
        get
        {
            int total = 0;
            foreach (var e in EtoilesParNiveau.Values) total += e;
            return total;
        }
    }

    // ================================================================
    // Démo (KAN-80)
    // ================================================================

    public void SuivantDemo()
    {
        if (EtapeActuelle == EtapeDemo.Bienvenue) EtapeActuelle = EtapeDemo.Patience;
        else if (EtapeActuelle == EtapeDemo.Patience) EtapeActuelle = EtapeDemo.AllerCuisine;
        else if (EtapeActuelle == EtapeDemo.Fin) TerminerDemo();
    }

    public void PasserDemo() => TerminerDemo();

    void TerminerDemo()
    {
        EtapeActuelle = EtapeDemo.Terminee;
        demoDejaFaite = true;
    }

    public void SignalerArrivee(string scene)
    {
        if (!DemoActive) return;
        if (scene == SceneCuisine && EtapeActuelle <= EtapeDemo.AllerCuisine) EtapeActuelle = EtapeDemo.Grimoire;
        if (scene == SceneComptoir && EtapeActuelle == EtapeDemo.RetourComptoir) EtapeActuelle = EtapeDemo.Servir;
    }

    public void SignalerGrimoireOuvert()
    {
        if (EtapeActuelle == EtapeDemo.Grimoire) EtapeActuelle = EtapeDemo.Ingredients;
    }

    // ================================================================
    // Navigation (KAN-29) : les commandes restent ici quand on change de scène
    // ================================================================

    public void AllerA(string scene) => SceneManager.LoadScene(scene);

    public void JouerNiveau(NiveauData niveau)
    {
        LancerNiveau(niveau);
        AllerA(SceneComptoir);
    }

    // On repart avec l'argent et le stock du début du niveau
    public void Rejouer()
    {
        if (Niveau == null) return;
        if (ArgentManager.Instance != null)
        {
            int ecart = Argent - argentDebutNiveau;
            if (ecart > 0) ArgentManager.Instance.Depenser(ecart);
            else if (ecart < 0) ArgentManager.Instance.Gagner(-ecart);
        }
        if (StockManager.Instance != null)
        {
            foreach (var paire in stockDebutNiveau)
            {
                int ecart = paire.Value - StockDe(paire.Key);
                if (ecart > 0) StockManager.Instance.Ajouter(paire.Key, ecart);
                else if (ecart < 0) StockManager.Instance.Retirer(paire.Key, -ecart);
            }
        }
        Sauvegarde.Sauver(this);   // KAN-47 (Sarah) : on sauvegarde l'argent et le stock remis à zéro
        JouerNiveau(Niveau);
    }

    public void RetourCarte()
    {
        Niveau = null;
        File.Clear();
        Selection = null;
        ContenuChaudron.Clear();
        potionsPretes.Clear();
        PreparationRestante = 0f;
        EtapeActuelle = EtapeDemo.Terminee;
        if (HUD.Instance != null)
        {
            HUD.Instance.AfficherTemps(-1f);
            HUD.Instance.AfficherObjectif("");
        }
        if (EcranFinNiveau.Instance != null) EcranFinNiveau.Instance.Cacher();

        // KAN-55 : après le dernier niveau, on montre une des deux fins (écran de Lou-Ann, KAN-59)
        if (JeuTermine && !FinVue && EcranFinJeu.Instance != null)
        {
            FinVue = true;
            EcranFinJeu.Instance.Afficher(FinEmpoisonneuse, EmpoisonnesTotal);
            if (EcranFinJeu.Instance.texteScore != null)
                EcranFinJeu.Instance.texteScore.text = "Clients empoisonnés : " + EmpoisonnesTotal +
                    "   ·   Étoiles : " + EtoilesTotales + " / " + Liste.niveaux.Count * 3;
            return;
        }
        AllerA(SceneCarte);
    }

    void RetourDeLaFin() => AllerA(SceneCarte);

    // ================================================================
    // Touches de test (conseil d'Ali sur KAN-27), seulement dans l'éditeur
    // ================================================================

    bool relouForce;   // touche R (test)

    public void TestRelou()
    {
        if (Niveau == null) return;
        relouForce = true;
        NouveauClient();
        relouForce = false;
        CommandeClient c = File[File.Count - 1];
        Debug.Log("[Test] Client relou : " + c.Nom + " veut " + c.NomCommande + " (change d'avis : " + c.changeDAvis + ")");
    }

    // Touche D : tous les niveaux ouverts sur la carte
    public void TestDebloquerTout()
    {
        if (Liste == null) return;
        NiveauMaxDebloque = Liste.niveaux.Count;
        Debug.Log("[Test] Tous les niveaux sont débloqués.");
    }

    // Touche P : une poussière de fée dans le stock (pour la potion anti-fantôme)
    public void TestPoussiereDeFee()
    {
        if (Liste == null || Liste.potionAntiFantome == null || StockManager.Instance == null) return;
        foreach (var i in Liste.potionAntiFantome.ingredients)
            if (i != null && i.id == "ING15") { StockManager.Instance.Ajouter(i, 1); Debug.Log("[Test] +1 poussière de fée"); }
    }

    public void TestNouveauClient()
    {
        if (Niveau == null) return;
        NouveauClient();
        CommandeClient c = File[File.Count - 1];
        Debug.Log("[Test] Nouveau client : " + c.Nom + " veut " + c.NomCommande);
    }

    public void TestPreparationParfaite()
    {
        if (Selection == null) return;
        if (PlanDeTravailPlein) potionsPretes.RemoveAt(potionsPretes.Count - 1);
        Potion potion = Evaluer(new List<IngredientData>(Selection.IngredientsCommande));
        potionsPretes.Add(potion);
        Debug.Log("[Test] Préparation parfaite pour " + Selection.Nom + " : " + potion.Nom);
    }

    public void TestFantome()
    {
        if (Niveau == null || Liste == null || Liste.potionAntiFantome == null) return;
        if (FantomePresent) return;
        EssayerFantome(true);
        Debug.Log("[Test] Un fantôme arrive.");
    }

    public void TestFinDuTemps()
    {
        TempsRestant = 0f;
        Debug.Log("[Test] Fin de la journée : plus aucun client n'entre.");
    }
}