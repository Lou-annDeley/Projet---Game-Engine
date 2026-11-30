using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// KAN-51 : au comptoir, le client endormi par le philtre est un peu assombri
// et des « Z z z » flottent au-dessus de lui.
// Comme ApparenceFee, ce script s'ajoute tout seul sur le ComptoirController : aucune scène à modifier.
public class ApparenceSommeil : MonoBehaviour
{
    static readonly Color Lavande = new Color32(0x9B, 0x7D, 0xA0, 0xFF);

    ComptoirController comptoir;
    Text zzz;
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
            if (c.GetComponent<ApparenceSommeil>() == null) c.gameObject.AddComponent<ApparenceSommeil>();
    }

    void Awake() { comptoir = GetComponent<ComptoirController>(); }

    void LateUpdate()
    {
        if (comptoir == null || comptoir.spriteClient == null || GameManager.Instance == null) return;
        Image image = comptoir.spriteClient;
        CommandeClient c = GameManager.Instance.Selection;
        bool dort = c != null && !c.EnTrainDePartir && Endormissement.SommeilRestant(c) > 0f;

        if (!dort)
        {
            if (modifie) { image.color = Color.white; modifie = false; }
            if (zzz != null) zzz.gameObject.SetActive(false);
            return;
        }

        modifie = true;
        image.color = new Color(0.72f, 0.72f, 0.88f, 1f);   // un peu bleuté : il dort

        if (zzz == null) CreerZzz(image.transform);
        zzz.gameObject.SetActive(true);
        float t = Time.time;
        zzz.rectTransform.anchoredPosition = new Vector2(-40f, -20f + Mathf.Sin(t * 2f) * 12f);
        zzz.color = new Color(Lavande.r, Lavande.g, Lavande.b, 0.6f + 0.4f * Mathf.Sin(t * 3f));
    }

    void CreerZzz(Transform parent)
    {
        var go = new GameObject("Zzz", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        zzz = go.GetComponent<Text>();
        zzz.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        zzz.text = "Z z z";
        zzz.fontSize = 64;
        zzz.fontStyle = FontStyle.BoldAndItalic;
        zzz.alignment = TextAnchor.MiddleRight;
        zzz.horizontalOverflow = HorizontalWrapMode.Overflow;
        zzz.verticalOverflow = VerticalWrapMode.Overflow;
        zzz.raycastTarget = false;
        var r = zzz.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(1f, 1f);
        r.sizeDelta = new Vector2(260f, 80f);
    }
}
