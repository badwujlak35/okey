using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class ProfilAvatarlari : MonoBehaviour
{
    [Header("4 Avatar")]
    public string[] avatarIsimleri = new string[] { "Img_Ben", "Img_Bot1", "Img_Bot2", "Img_Bot3" };
    public string[] oyuncuIsimleri = new string[] { "YAHYA", "1.BOT", "2.BOT", "3.BOT" };
    public TMP_InputField isimGirmeKutusu;

    [Header("Renkler")]
    public Color altinRengi = new Color32(212, 175, 55, 255);
    public Color avatarArkaPlan = new Color32(45, 110, 70, 255);

    void Start()
    {
        string kayitliIsim = PlayerPrefs.GetString("OyuncuIsmi", "YAHYA");
        oyuncuIsimleri[0] = kayitliIsim.ToUpper();
        if (isimGirmeKutusu != null)
        {
            isimGirmeKutusu.text = kayitliIsim;
            isimGirmeKutusu.onEndEdit.AddListener(IsimKaydet);
        }
        AvatarlariYap();
    }

    public void IsimKaydet(string yeniIsim)
    {
        if (string.IsNullOrWhiteSpace(yeniIsim)) return;
        yeniIsim = yeniIsim.Trim().ToUpper();
        if (yeniIsim.Length > 10) yeniIsim = yeniIsim.Substring(0, 10);
        PlayerPrefs.SetString("OyuncuIsmi", yeniIsim);
        PlayerPrefs.Save();
        oyuncuIsimleri[0] = yeniIsim;
        var txtObj = GameObject.Find("Txt_Ben");
        if (txtObj != null)
        {
            var tmp = txtObj.GetComponent<TextMeshProUGUI>();
            if (tmp != null) tmp.text = yeniIsim;
        }
    }

    void AvatarlariYap()
    {
        for (int i = 0; i < avatarIsimleri.Length; i++)
        {
            var avatarObj = GameObject.Find(avatarIsimleri[i]);
            if (avatarObj == null) continue;
            var img = avatarObj.GetComponent<Image>();
            if (img == null) continue;

            // FOTOĞRAF VARSA KORU, YOKSA YEŞİL DAİRE YAP
            if (img.sprite != null && img.sprite.name != "DaireSprite")
            {
                // Fotoğrafı yuvarlak kırp
                img.sprite = FotografıYuvarlakYap(img.sprite);
            }
            else
            {
                img.sprite = DaireSpriteOlustur(128);
                img.color = avatarArkaPlan;
            }
            img.type = Image.Type.Simple;
            img.preserveAspect = true;

            var outline = avatarObj.GetComponent<Outline>();
            if (outline == null) outline = avatarObj.AddComponent<Outline>();
            outline.effectColor = altinRengi;
            outline.effectDistance = new Vector2(4f, 4f);
            outline.useGraphicAlpha = false;

            var shadow = avatarObj.GetComponent<Shadow>();
            if (shadow == null) shadow = avatarObj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
            shadow.effectDistance = new Vector2(3f, -3f);

            var rt = avatarObj.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(140f, 140f);

            string txtIsim = "Txt_" + avatarIsimleri[i].Replace("Img_", "");
            var txtObj = GameObject.Find(txtIsim);
            if (txtObj != null)
            {
                var tmp = txtObj.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.text = oyuncuIsimleri[i];
                    tmp.color = Color.white;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.fontSize = 24;
                    tmp.alignment = TextAlignmentOptions.Center;
                }
            }

            var btn = avatarObj.GetComponent<Button>();
            if (btn == null) btn = avatarObj.AddComponent<Button>();
            btn.onClick.RemoveListener(() => Zipla(avatarObj.transform));
            btn.onClick.AddListener(() => Zipla(avatarObj.transform));
        }
    }

    public void SiraZiplat(string avatarIsmi)
    {
        var obj = GameObject.Find(avatarIsmi);
        if (obj != null) Zipla(obj.transform);
    }

    void Zipla(Transform t) { StartCoroutine(ZiplaAnimasyonu(t)); }
    IEnumerator ZiplaAnimasyonu(Transform t)
    {
        Vector3 baslangic = Vector3.one;
        float sure = 0f;
        while (sure < 0.08f) { sure += Time.deltaTime; t.localScale = Vector3.Lerp(baslangic, new Vector3(0.88f, 0.88f, 1f), sure / 0.08f); yield return null; }
        sure = 0f;
        while (sure < 0.12f) { sure += Time.deltaTime; t.localScale = Vector3.Lerp(new Vector3(0.88f, 0.88f, 1f), new Vector3(1.15f, 1.15f, 1f), sure / 0.12f); yield return null; }
        sure = 0f;
        while (sure < 0.15f) { sure += Time.deltaTime; t.localScale = Vector3.Lerp(new Vector3(1.15f, 1.15f, 1f), baslangic, sure / 0.15f); yield return null; }
        t.localScale = baslangic;
    }

    Sprite DaireSpriteOlustur(int cap)
    {
        Texture2D tex = new Texture2D(cap, cap, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float yaricap = cap * 0.5f;
        Vector2 merkez = new Vector2(yaricap, yaricap);
        for (int y = 0; y < cap; y++)
            for (int x = 0; x < cap; x++)
            {
                float mesafe = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), merkez);
                float alfa = Mathf.Clamp01(yaricap - mesafe);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alfa));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, cap, cap), new Vector2(0.5f, 0.5f), 100f);
    }

    Sprite FotografıYuvarlakYap(Sprite orjinal)
    {
        var tex = orjinal.texture;
        int w = tex.width, h = tex.height;
        int cap = Mathf.Min(w, h);
        Texture2D yeniTex = new Texture2D(cap, cap, TextureFormat.RGBA32, false);
        int basX = (w - cap) / 2, basY = (h - cap) / 2;
        float yaricap = cap * 0.5f;
        Vector2 merkez = new Vector2(yaricap, yaricap);
        for (int y = 0; y < cap; y++)
            for (int x = 0; x < cap; x++)
            {
                float mesafe = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), merkez);
                if (mesafe > yaricap) { yeniTex.SetPixel(x, y, new Color(0, 0, 0, 0)); }
                else { yeniTex.SetPixel(x, y, tex.GetPixel(basX + x, basY + y)); }
            }
        yeniTex.Apply();
        return Sprite.Create(yeniTex, new Rect(0, 0, cap, cap), new Vector2(0.5f, 0.5f), 100f);
    }
}