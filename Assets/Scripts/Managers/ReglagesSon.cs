using UnityEngine;
using UnityEngine.SceneManagement;

// KAN-85 : réglage du volume.
// Le gestionnaire unique des sons est le SonManager de Sarah (KAN-83/84, sur le prefab StockManager,
// gardé entre les scènes). Ici on garde les trois volumes choisis par le joueur et on les applique
// à chaque scène. Rien à poser dans une scène.
//
// Pour le menu Options (Lou-Ann, KAN-81), avec trois sliders de 0 à 1 :
//   slider.value = ReglagesSon.VolumeGeneral;            // à l'ouverture
//   slider.onValueChanged.AddListener(v => ReglagesSon.VolumeGeneral = v);
//   (idem avec VolumeMusique et VolumeEffets)
// Les valeurs sont sauvegardées tout de suite (PlayerPrefs).
public static class ReglagesSon
{
    const string CleGeneral = "3W_volumeGeneral";
    const string CleMusique = "3W_volumeMusique";
    const string CleEffets = "3W_volumeEffets";

    public static float VolumeGeneral
    {
        get => PlayerPrefs.GetFloat(CleGeneral, 1f);
        set { PlayerPrefs.SetFloat(CleGeneral, Mathf.Clamp01(value)); PlayerPrefs.Save(); Appliquer(); }
    }

    // Par défaut : les volumes réglés par Sarah dans l'Inspector du SonManager
    public static float VolumeMusique
    {
        get => PlayerPrefs.GetFloat(CleMusique, SonManager.Instance != null ? SonManager.Instance.volumeMusique : 0.35f);
        set { PlayerPrefs.SetFloat(CleMusique, Mathf.Clamp01(value)); PlayerPrefs.Save(); Appliquer(); }
    }

    public static float VolumeEffets
    {
        get => PlayerPrefs.GetFloat(CleEffets, SonManager.Instance != null ? SonManager.Instance.volumeEffets : 0.8f);
        set { PlayerPrefs.SetFloat(CleEffets, Mathf.Clamp01(value)); PlayerPrefs.Save(); Appliquer(); }
    }

    // Couper / remettre le son d'un coup (bouton muet)
    public static bool Muet
    {
        get => VolumeGeneral <= 0f;
        set => VolumeGeneral = value ? 0f : 1f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Installer()
    {
        SceneManager.sceneLoaded -= SurScene;
        SceneManager.sceneLoaded += SurScene;
        Appliquer();
    }

    static void SurScene(Scene scene, LoadSceneMode mode) => Appliquer();

    public static void Appliquer()
    {
        AudioListener.volume = VolumeGeneral;
        SonManager son = SonManager.Instance;
        if (son == null) return;
        // Seuls les réglages déjà choisis par le joueur remplacent ceux de l'Inspector
        if (PlayerPrefs.HasKey(CleMusique)) son.volumeMusique = PlayerPrefs.GetFloat(CleMusique);
        if (PlayerPrefs.HasKey(CleEffets)) son.volumeEffets = PlayerPrefs.GetFloat(CleEffets);
    }
}
