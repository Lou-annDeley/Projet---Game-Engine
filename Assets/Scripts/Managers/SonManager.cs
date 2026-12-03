using UnityEngine;
using UnityEngine.SceneManagement;

public enum Son { Sonnette, Rire, Plouf, Couteau, Pieces, Fee, FeeFurieuse, MelangeReussi, MelangeRate }

// KAN-83 / KAN-84 : musiques et effets sonores.
// À mettre sur le prefab StockManager (il suit le joueur dans toutes les scènes).
// Glisse les sons dans les cases de l'Inspector ; une case vide = pas de son, aucune erreur.
//
// Ce qui déclenche les sons :
//  - Sonnette : un client entre (même si on est en cuisine)
//  - Rire maléfique : une potion empoisonnée est servie
//  - Pièces : on gagne de l'argent
//  - Plouf : un ingrédient tombe dans le chaudron
//  - Couteau : chaque coup sur la planche
//  - Fée / Fée furieuse : une fée se révèle
//  - Mélange réussi / raté : fin du mini-jeu de la louche
//  - Musique : change selon la scène (carte, boutique, comptoir + cuisine)
public class SonManager : MonoBehaviour
{
    public static SonManager Instance { get; private set; }

    [Header("Musiques (KAN-83)")]
    [Tooltip("Musique du comptoir et de la cuisine (elle continue quand on passe de l'un à l'autre).")]
    public AudioClip musiquePrincipale;
    [Tooltip("Musique de la scène Boutique. Vide = musique principale.")]
    public AudioClip musiqueBoutique;
    [Tooltip("Musique de la carte des niveaux. Vide = musique principale.")]
    public AudioClip musiqueCarte;
    [Range(0f, 1f)] public float volumeMusique = 0.35f;

    [Header("Effets sonores (KAN-84)")]
    public AudioClip sonnette;
    public AudioClip rireMalefique;
    public AudioClip pieces;
    public AudioClip plouf;
    public AudioClip couteau;
    public AudioClip fee;
    public AudioClip feeFurieuse;
    public AudioClip melangeReussi;
    public AudioClip melangeRate;
    [Range(0f, 1f)] public float volumeEffets = 0.8f;

    [Header("Couteau : un petit bout du son à chaque coup")]
    [Tooltip("Durée jouée à chaque coup de couteau (secondes). Le son s'arrête ensuite, même s'il est long.")]
    [Range(0.1f, 1.5f)] public float dureeCoupCouteau = 0.4f;
    [Tooltip("Commencer le son un peu plus loin (secondes), si le fichier commence par un silence.")]
    [Range(0f, 2f)] public float debutSonCouteau = 0f;

    AudioSource sourceMusique;
    AudioSource sourceEffets;
    AudioSource sourceCouteau;   // à part, pour pouvoir couper le son après chaque coup
    int clientsVus = -1;
    int empoisonnesVus = -1;
    int argentVu = -1;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;

        sourceMusique = gameObject.AddComponent<AudioSource>();
        sourceMusique.loop = true;
        sourceMusique.playOnAwake = false;
        sourceEffets = gameObject.AddComponent<AudioSource>();
        sourceEffets.playOnAwake = false;
        sourceCouteau = gameObject.AddComponent<AudioSource>();
        sourceCouteau.playOnAwake = false;

        SceneManager.sceneLoaded += SurScene;
    }

    void Start()
    {
        SurScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        if (ArgentManager.Instance != null)
        {
            argentVu = ArgentManager.Instance.Pieces;
            ArgentManager.Instance.ArgentChange += SurArgent;
        }
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= SurScene;
        if (ArgentManager.Instance != null) ArgentManager.Instance.ArgentChange -= SurArgent;
        Instance = null;
    }

    // Joue un effet sonore depuis n'importe quel script : SonManager.Jouer(Son.Plouf);
    public static void Jouer(Son son)
    {
        if (Instance == null) return;
        if (son == Son.Couteau) { Instance.JouerCoupDeCouteau(); return; }
        AudioClip clip = Instance.ClipDe(son);
        if (clip != null) Instance.sourceEffets.PlayOneShot(clip, Instance.volumeEffets);
    }

    // Un coup = un court extrait : on coupe le coup précédent, on joue, puis on arrête au bout de « Duree Coup Couteau »
    void JouerCoupDeCouteau()
    {
        if (couteau == null) return;
        sourceCouteau.Stop();
        sourceCouteau.clip = couteau;
        sourceCouteau.volume = volumeEffets;
        sourceCouteau.time = Mathf.Clamp(debutSonCouteau, 0f, Mathf.Max(0f, couteau.length - 0.05f));
        sourceCouteau.Play();
        if (arretCouteau != null) StopCoroutine(arretCouteau);
        arretCouteau = StartCoroutine(ArreterCouteau());
    }

    Coroutine arretCouteau;

    System.Collections.IEnumerator ArreterCouteau()
    {
        yield return new WaitForSecondsRealtime(dureeCoupCouteau);
        sourceCouteau.Stop();
        arretCouteau = null;
    }

    AudioClip ClipDe(Son son)
    {
        switch (son)
        {
            case Son.Sonnette: return sonnette;
            case Son.Rire: return rireMalefique;
            case Son.Pieces: return pieces;
            case Son.Plouf: return plouf;
            case Son.Couteau: return couteau;
            case Son.Fee: return fee;
            case Son.FeeFurieuse: return feeFurieuse != null ? feeFurieuse : rireMalefique;
            case Son.MelangeReussi: return melangeReussi;
            case Son.MelangeRate: return melangeRate;
            default: return null;
        }
    }

    // ---------- Musique selon la scène ----------
    void SurScene(Scene scene, LoadSceneMode mode)
    {
        AudioClip voulue = musiquePrincipale;
        if (scene.name.Contains("Boutique") && musiqueBoutique != null) voulue = musiqueBoutique;
        else if (scene.name.Contains("Carte") && musiqueCarte != null) voulue = musiqueCarte;

        sourceMusique.volume = volumeMusique;
        if (voulue == null) { sourceMusique.Stop(); return; }
        if (sourceMusique.clip == voulue && sourceMusique.isPlaying) return;   // même musique : elle continue
        sourceMusique.clip = voulue;
        sourceMusique.Play();
    }

    // ---------- Événements surveillés ----------
    void Update()
    {
        sourceMusique.volume = volumeMusique;

        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        // Nouveau niveau : les compteurs repartent de zéro
        if (gm.ClientsArrives < clientsVus) clientsVus = 0;
        if (gm.EmpoisonnesDuNiveau < empoisonnesVus) empoisonnesVus = 0;

        // Sonnette : un nouveau client est arrivé
        if (clientsVus >= 0 && gm.ClientsArrives > clientsVus) Jouer(Son.Sonnette);
        clientsVus = gm.ClientsArrives;

        // Rire maléfique : une potion empoisonnée vient d'être servie
        if (empoisonnesVus >= 0 && gm.EmpoisonnesDuNiveau > empoisonnesVus) Jouer(Son.Rire);
        empoisonnesVus = gm.EmpoisonnesDuNiveau;
    }

    void SurArgent(int total)
    {
        if (argentVu >= 0 && total > argentVu) Jouer(Son.Pieces);
        argentVu = total;
    }

    [ContextMenu("Test : sonnette")] void TestSonnette() { Jouer(Son.Sonnette); }
    [ContextMenu("Test : rire maléfique")] void TestRire() { Jouer(Son.Rire); }
    [ContextMenu("Test : pièces")] void TestPieces() { Jouer(Son.Pieces); }
}
