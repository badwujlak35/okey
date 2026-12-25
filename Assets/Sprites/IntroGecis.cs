using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.UI;

public class IntroGecis : MonoBehaviour
{
    public Image logoImage;
    public float belirmeSuresi = 2.8f;

    void Awake()
    {
        belirmeSuresi = 2.8f; // Inspector'daki eski 4'ü ezsin diye
        if (Camera.main != null)
        {
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = Color.black;
        }
    }

    void Start()
    {
        StartCoroutine(BelirerekGec());
    }

    IEnumerator BelirerekGec()
    {
        // Siyahın içinde, derinde ve görünmez başla
        logoImage.color = new Color(1, 1, 1, 0);
        logoImage.transform.localScale = new Vector3(0.65f, 0.65f, 1f);

        float gecenSure = 0;
        while (gecenSure < belirmeSuresi)
        {
            gecenSure += Time.deltaTime;
            float oran = Mathf.Clamp01(gecenSure / belirmeSuresi);
            float yumusak = oran * oran * (3f - 2f * oran); // yavaş başlayıp yavaş bitir

            logoImage.color = new Color(1, 1, 1, yumusak);
            float scale = Mathf.Lerp(0.65f, 1f, yumusak);
            logoImage.transform.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }

        yield return new WaitForSeconds(0.8f); // tam görünürken kısa bekle

        // Siyahın içine geri kaybol
        float kaybolma = 0.4f;
        float t = 0;
        while (t < kaybolma)
        {
            t += Time.deltaTime;
            float oran = 1f - Mathf.Clamp01(t / kaybolma);
            logoImage.color = new Color(1, 1, 1, oran);
            yield return null;
        }

        SceneManager.LoadScene("Splash");
    }
}