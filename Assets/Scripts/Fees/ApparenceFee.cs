using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// KAN-61 : au comptoir, la fée qui vient d'être servie (bien ou empoisonnée) se révèle :
// le client s'efface puis la fée (sprite fee_revelee) apparaît en fondu.
// Comme l'habillage des clients de Lou-Ann, ce script s'ajoute tout seul sur le ComptoirController :
// aucune scène à modifier.
public class ApparenceFee : MonoBehaviour
{
    ComptoirController comptoir;
    bool modifie;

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
            if (c.GetComponent<ApparenceFee>() == null) c.gameObject.AddComponent<ApparenceFee>();
    }

    void Awake() { comptoir = GetComponent<ComptoirController>(); }

    void LateUpdate()
    {
        if (comptoir == null || comptoir.spriteClient == null || GameManager.Instance == null) return;
        Image image = comptoir.spriteClient;
        CommandeClient c = GameManager.Instance.Selection;
        FeesManager fees = FeesManager.Instance;

        if (fees == null || fees.spriteRevelee == null || !FeesManager.EstRevelee(c, out float depuis))
        {
            // Client normal : on remet l'image comme avant
            if (modifie) { image.color = Color.white; modifie = false; }
            return;
        }

        modifie = true;
        image.gameObject.SetActive(true);
        if (comptoir.cape != null) comptoir.cape.gameObject.SetActive(false);

        float moitie = Mathf.Max(0.1f, fees.dureeFondu / 2f);
        if (depuis < moitie)
        {
            // 1re moitié : le client s'efface
            image.color = new Color(1f, 1f, 1f, 1f - depuis / moitie);
        }
        else
        {
            // 2e moitié : la fée apparaît
            image.sprite = fees.spriteRevelee;
            image.color = new Color(1f, 1f, 1f, Mathf.Clamp01((depuis - moitie) / moitie));
        }
    }
}
