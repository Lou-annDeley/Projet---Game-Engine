using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Habillage du client au comptoir (sprites de Lou-Ann).
// Quand un client a son image, cache entièrement le personnage provisoire en formes simples
// (capuche + tête) et affiche l'image plus grande. Aucune scène ni code de Syrine à modifier :
// s'ajoute tout seul sur le ComptoirController au chargement de la scène.
// Les autres commandes en cours sont aussi montrées : leurs clients attendent derrière, plus petits
// (le code de Syrine n'affiche que le client du ticket choisi).
public class HabillageClient : MonoBehaviour
{
    [Tooltip("Agrandissement de l'image du client (1 = taille d'origine du prototype).")]
    public float echelle = 1.2f;
    [Tooltip("Décalage vertical en plus (unités du canvas, positif = plus haut).")]
    public float decalageY = 40f;

    [Header("Clients qui attendent (les autres commandes)")]
    [Tooltip("Positions X (unités du canvas) des clients qui attendent derrière celui qu'on sert.")]
    public float[] positionsAttente = { 90f, 340f, 590f };
    [Tooltip("Taille des clients qui attendent par rapport au client servi (plus petits = plus loin).")]
    public float echelleAttente = 0.75f;
    [Tooltip("Assombrissement des clients qui attendent (1 = aucun).")]
    public float lumiereAttente = 0.7f;

    readonly List<Image> attente = new List<Image>();

    ComptoirController comptoir;
    Vector2 tailleOrigine, positionOrigine;
    bool init;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Installer()
    {
        SceneManager.sceneLoaded -= SurScene;
        SceneManager.sceneLoaded += SurScene;
        SurScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void SurScene(Scene scene, LoadSceneMode mode)
    {
        foreach (var c in Object.FindObjectsByType<ComptoirController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.GetComponent<HabillageClient>() == null) c.gameObject.AddComponent<HabillageClient>();
    }

    void Awake() { comptoir = GetComponent<ComptoirController>(); }

    void LateUpdate()
    {
        if (comptoir == null || comptoir.spriteClient == null) return;
        var rt = comptoir.spriteClient.rectTransform;
        if (!init)
        {
            tailleOrigine = rt.sizeDelta;
            positionOrigine = rt.anchoredPosition;
            init = true;
        }

        bool aUneImage = comptoir.spriteClient.gameObject.activeSelf;

        // Personnage provisoire caché dès qu'une vraie image existe
        if (comptoir.capuche != null) comptoir.capuche.gameObject.SetActive(!aUneImage);
        if (comptoir.tete != null) comptoir.tete.gameObject.SetActive(!aUneImage);

        // Image plus grande, agrandie vers le haut (le bas reste caché par le comptoir)
        rt.sizeDelta = tailleOrigine * echelle;
        float bas = positionOrigine.y - tailleOrigine.y / 2f;
        rt.anchoredPosition = new Vector2(positionOrigine.x, bas + rt.sizeDelta.y / 2f + decalageY);

        AfficherAttente(bas);
    }

    void AfficherAttente(float bas)
    {
        var gm = GameManager.Instance;
        var parent = comptoir.client != null ? comptoir.client.parent : null;
        if (gm == null || parent == null) return;

        // Clients des autres commandes, dans l'ordre des tickets
        var enAttente = new List<CommandeClient>();
        foreach (var c in gm.File)
            if (c != null && c != gm.Selection && !c.EnTrainDePartir && c.client != null && c.client.spriteCalme != null)
                enAttente.Add(c);

        // Le bas de l'image (caché par le comptoir) est au même niveau que celui du client servi
        float yBas = comptoir.client.anchoredPosition.y + bas;
        Vector2 taille = tailleOrigine * echelle * echelleAttente;
        for (int i = 0; i < positionsAttente.Length; i++)
        {
            if (attente.Count <= i) attente.Add(CreerImage(parent, i));
            Image img = attente[i];
            bool visible = i < enAttente.Count;
            img.gameObject.SetActive(visible);
            if (!visible) continue;
            img.sprite = enAttente[i].client.SpritePour(enAttente[i].Humeur);
            img.rectTransform.sizeDelta = taille;
            img.rectTransform.anchoredPosition = new Vector2(positionsAttente[i], yBas + taille.y / 2f + decalageY);
        }
    }

    Image CreerImage(Transform parent, int i)
    {
        var go = new GameObject("Client_En_Attente_" + (i + 1), typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.SetSiblingIndex(0);                        // derrière le client servi et le comptoir
        var img = go.GetComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.color = new Color(lumiereAttente, lumiereAttente, lumiereAttente, 1f);
        return img;
    }
}
