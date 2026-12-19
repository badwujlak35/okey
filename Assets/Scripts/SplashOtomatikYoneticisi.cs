using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class SplashOtomatikYoneticisi : MonoBehaviour
{
    public string oyunSahneAdi = "SampleScene";
    public float beklemeSuresi = 4f;
    public Sprite splashResmi;

    private TextMeshProUGUI yukleniyorYazisi;
    private Image loadingBarDolum;

    string[] yazilar = new string[]
    {
        "Taşlar diziliyor...",
        "Masa kuruluyor...",
        "Rakipler bekleniyor...",
        "Renkli Bankolu 101'e hoş geldin..."
    };

    void Start()
    {
        EkraniKodlaKur();
        StartCoroutine(SplashGoster());
    }

    void EkraniKodlaKur()
    {
        var canvasObj = new GameObject("SplashCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        var bgObj = new GameObject("ArkaPlan", typeof(RectTransform), typeof(Image));
        bgObj.transform.SetParent(canvasObj.transform, false);
        var bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
        bgObj.GetComponent<Image>().color = Color.black;

        if (splashResmi == null)
            splashResmi = Resources.Load<Sprite>("SplashLogo");

        var logoObj = new GameObject("Logo", typeof(RectTransform), typeof(Image));
        logoObj.transform.SetParent(canvasObj.transform, false);
        var logoRt = logoObj.GetComponent<RectTransform>();
        logoRt.anchorMin = new Vector2(0.05f, 0.25f);
        logoRt.anchorMax = new Vector2(0.95f, 0.85f);
        logoRt.offsetMin = Vector2.zero; logoRt.offsetMax = Vector2.zero;
        var logoImg = logoObj.GetComponent<Image>();
        logoImg.sprite = splashResmi;
        logoImg.preserveAspect = true;

        var yaziObj = new GameObject("YukleniyorYazisi", typeof(RectTransform), typeof(TextMeshProUGUI));
        yaziObj.transform.SetParent(canvasObj.transform, false);
        var yaziRt = yaziObj.GetComponent<RectTransform>();
        yaziRt.anchorMin = new Vector2(0.05f, 0.12f);
        yaziRt.anchorMax = new Vector2(0.95f, 0.20f);
        yaziRt.offsetMin = Vector2.zero; yaziRt.offsetMax = Vector2.zero;
        yukleniyorYazisi = yaziObj.GetComponent<TextMeshProUGUI>();
        yukleniyorYazisi.text = "Taşlar diziliyor...";
        yukleniyorYazisi.fontSize = 42;
        yukleniyorYazisi.alignment = TextAlignmentOptions.Center;
        yukleniyorYazisi.color = Color.white;
        yukleniyorYazisi.fontStyle = FontStyles.Bold;

        var barBgObj = new GameObject("BarArka", typeof(RectTransform), typeof(Image));
        barBgObj.transform.SetParent(canvasObj.transform, false);
        var barBgRt = barBgObj.GetComponent<RectTransform>();
        barBgRt.anchorMin = new Vector2(0.15f, 0.07f);
        barBgRt.anchorMax = new Vector2(0.85f, 0.10f);
        barBgRt.offsetMin = Vector2.zero; barBgRt.offsetMax = Vector2.zero;
        barBgObj.GetComponent<Image>().color = new Color32(60, 60, 60, 255);

        var barObj = new GameObject("BarDolum", typeof(RectTransform), typeof(Image));
        barObj.transform.SetParent(barBgObj.transform, false);
        var barRt = barObj.GetComponent<RectTransform>();
        barRt.anchorMin = Vector2.zero; barRt.anchorMax = new Vector2(0f, 1f);
        barRt.offsetMin = Vector2.zero; barRt.offsetMax = Vector2.zero;
        loadingBarDolum = barObj.GetComponent<Image>();
        loadingBarDolum.color = new Color32(255, 193, 7, 255);
    }

    IEnumerator SplashGoster()
    {
        float gecen = 0f;
        int index = 0;
        while (gecen < beklemeSuresi)
        {
            if (yukleniyorYazisi != null)
                yukleniyorYazisi.text = yazilar[index % yazilar.Length];
            index++;
            if (loadingBarDolum != null)
            {
                var rt = loadingBarDolum.GetComponent<RectTransform>();
                rt.anchorMax = new Vector2(Mathf.Clamp01(gecen / beklemeSuresi), 1f);
            }
            yield return new WaitForSeconds(1f);
            gecen += 1f;
        }
        SceneManager.LoadScene(oyunSahneAdi);
    }
}