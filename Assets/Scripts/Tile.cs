using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class Tile : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public int sayi; public int renk; public bool okeyMi = false; public bool sahteOkeyMi = false;
    public bool tersDonmusMu = false;
    public Transform slotParent; [HideInInspector] public bool atildi = false;
    [HideInInspector] public Transform ilkKaynakAtmaAlani;
    public Vector2 istakaTasBoyutu = new Vector2(104f, 134f);
    [Header("Per Surukleme ve Acma Ayarlari")] public bool perGrubunuBeraberSurukle = true; public bool altPerUzunluguAktif = false; [Range(3, 13)] public int hedefPerUzunlugu = 3;
    [Header("Tasarim ve Cicek Deseni")] public Sprite ozelCicekSprite;
    public float cicekBoyutuOrani = 0.28f;
    [Range(0.35f, 0.72f)] public float sayiKonumYOrani = 0.64f;
    [Range(0.16f, 0.42f)] public float cicekKonumYOrani = 0.23f;
    [Header("Yazi Stili")] public float normalYaziBoyutu = 58f; public float sahteYaziBoyutu = 42f; [Range(0f, 0.25f)] public float yaziOutlineKalinligi = 0.06f;

    MasaYoneticisi masa; Canvas canvas; RectTransform rect; CanvasGroup cg; TextMeshProUGUI sayiText; Image cicekImage;
    bool surukleniyor = false;
    private readonly List<Tile> beraberSuruklenenGrup = new List<Tile>();
    private readonly Dictionary<Tile, (Transform slot, Vector2 pos, Vector2 size, Vector3 scale)> grupEskiDurumlari = new Dictionary<Tile, (Transform, Vector2, Vector2, Vector3)>();

    private static readonly Dictionary<string, Sprite> uretilenCicekSpriteCache = new Dictionary<string, Sprite>();
    private static readonly Dictionary<string, Sprite> uretilenZeminSpriteCache = new Dictionary<string, Sprite>();
    private static Sprite islekDaireSpriteCache;

    void Awake()
    {
        masa = MasaYoneticisi.Instance ?? FindAnyObjectByType<MasaYoneticisi>();
        canvas = FindAnyObjectByType<Canvas>();
        rect = GetComponent<RectTransform>();
        cg = GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        sayiText = GetComponentInChildren<TextMeshProUGUI>(true);
        CicekBileseniniHazirla();
    }

    void CicekBileseniniHazirla()
    {
        Transform mevcutCicek = transform.Find("TasCicekMotifi");
        if (mevcutCicek == null)
        {
            GameObject cicekObj = new GameObject("TasCicekMotifi", typeof(RectTransform), typeof(Image));
            cicekObj.transform.SetParent(transform, false);
            mevcutCicek = cicekObj.transform;
        }

        cicekImage = mevcutCicek.GetComponent<Image>();
        cicekImage.raycastTarget = false;
        cicekImage.preserveAspect = true;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (atildi || !enabled) return;
        if (eventData != null && eventData.clickCount >= 2 && !sahteOkeyMi)
        {
            var kontrol = ElOkeyKontrol.Instance ?? FindAnyObjectByType<ElOkeyKontrol>();
            if (kontrol != null && kontrol.OkeyKapaliDurumunuDegistir(this))
                return;
        }
        if (IslemeYoneticisi.Instance != null) IslemeYoneticisi.Instance.TasiSec(this);
    }

    bool GercekOkeyMi(Tile t)
    {
        if (t == null || t.sahteOkeyMi) return false;
        if (t.okeyMi) return true;
        var m = masa ?? MasaYoneticisi.Instance;
        if (m != null && m.okeySayi > 0 && t.sayi == m.okeySayi && t.renk == m.okeyRenk) return true;
        return false;
    }

    string SahteOkeyMetniOlustur()
    {
        int gostergeSayi = (MasaYoneticisi.Instance != null && MasaYoneticisi.Instance.okeySayi > 0)
            ? MasaYoneticisi.Instance.okeySayi
            : (sayi > 0 ? sayi : 1);
        return $"{gostergeSayi}\n<b><i><u>S</u></i></b>";
    }

    Color32 RenkKodundanAnaRenkAl(int r, bool sahteMi)
    {
        if (sahteMi) return new Color32(115, 25, 195, 255);
        switch (r)
        {
            case 0: return new Color32(12, 82, 225, 255);
            case 1: return new Color32(20, 20, 22, 255);
            case 2: return new Color32(215, 18, 26, 255);
            case 3: return new Color32(205, 132, 0, 255);
            default: return new Color32(25, 25, 25, 255);
        }
    }

    Color32 RenkKodundanZeminRengiAl(int r, bool okeyAktif, bool sahteMi)
    {
        if (okeyAktif && !sahteMi) return new Color32(255, 236, 110, 255);
        if (sahteMi) return new Color32(236, 222, 252, 255);

        switch (r)
        {
            case 3: return new Color32(250, 244, 214, 255);
            case 2: return new Color32(246, 242, 232, 255);
            default: return new Color32(246, 243, 234, 255);
        }
    }

    Sprite TasZeminSpriteAl(Color32 zeminRengi, bool kucukMu = false)
    {
        string key = $"zemin_altin3_{(kucukMu ? "kucuk" : "buyuk")}_{zeminRengi.r}_{zeminRengi.g}_{zeminRengi.b}";
        if (uretilenZeminSpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
            return cached;

        int w = 110;
        int h = 140;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color koyuAltin = new Color(0.62f, 0.42f, 0.08f, 1f);
        Color altin = new Color(0.85f, 0.65f, 0.20f, 1f);
        Color acikAltin = new Color(0.98f, 0.85f, 0.45f, 1f);
        float k = kucukMu ? 0.4f : 1f; // küçük taşta çerçeve incelir

        float cornerRadius = 15f;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x - (w - 1) * 0.5f) - (w * 0.5f - cornerRadius));
                float dy = Mathf.Max(0f, Mathf.Abs(y - (h - 1) * 0.5f) - (h * 0.5f - cornerRadius));
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                if (dist > cornerRadius + 1f)
                {
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                    continue;
                }

                float alpha = Mathf.Clamp01(cornerRadius + 1f - dist);
                float edgeDistX = Mathf.Min(x, w - 1 - x);
                float edgeDistY = Mathf.Min(y, h - 1 - y);
                float minEdge = Mathf.Min(edgeDistX, edgeDistY);
                float kenar = Mathf.Min(minEdge, cornerRadius - dist + 7f);

                Color c;
                if (kenar < 3f * k) c = koyuAltin;
                else if (kenar < 8f * k) c = altin;
                else if (kenar < 10f * k) c = acikAltin;
                else if (!kucukMu && kenar >= 14f && kenar < 16f) c = altin;
                else
                {
                    float bevel = Mathf.Clamp01(minEdge / 7f);
                    float shade = Mathf.Lerp(0.94f, 1.03f, bevel);
                    if (y < 6) shade *= 0.95f;
                    if (y > h - 6) shade *= 1.02f;
                    c = new Color(
                        Mathf.Clamp01((zeminRengi.r / 255f) * shade),
                        Mathf.Clamp01((zeminRengi.g / 255f) * shade),
                        Mathf.Clamp01((zeminRengi.b / 255f) * shade),
                        1f);
                }
                c.a = alpha;
                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();
        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(16f, 16f, 16f, 16f));
        uretilenZeminSpriteCache[key] = sprite;
        return sprite;
    }

    Sprite IslekDaireSpriteAl()
    {
        if (islekDaireSpriteCache != null) return islekDaireSpriteCache;
        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float radius = size * 0.46f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                float alpha = Mathf.Clamp01(radius + 1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        islekDaireSpriteCache = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return islekDaireSpriteCache;
    }

    Sprite CicekMotifiSpriteAl(Color32 motifRengi, Color32 zeminRengi, bool kucukTasModu)
    {
        if (ozelCicekSprite != null) return ozelCicekSprite;

        string key = $"cicek_{(kucukTasModu ? "sade" : "detay")}_{motifRengi.r}_{motifRengi.g}_{motifRengi.b}_{zeminRengi.r}_{zeminRengi.g}_{zeminRengi.b}";
        if (uretilenCicekSpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
            return cached;

        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Vector2 merkez = new Vector2(size * 0.5f, size * 0.5f);
        Color mainCol = new Color(motifRengi.r / 255f, motifRengi.g / 255f, motifRengi.b / 255f, 1f);
        Color darkEmbossed = new Color(mainCol.r * 0.74f, mainCol.g * 0.74f, mainCol.b * 0.74f, 1f);
        Color centerRingCol = new Color(zeminRengi.r / 255f, zeminRengi.g / 255f, zeminRengi.b / 255f, 1f);

        int yaprakSayisi = 6;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y) - merkez;
                float rDist = p.magnitude;
                float angle = Mathf.Atan2(p.y, p.x);

                float petalWave = Mathf.Abs(Mathf.Cos(angle * yaprakSayisi * 0.5f));
                float maxPetalR = Mathf.Lerp(24f, 52f, Mathf.Pow(petalWave, 0.75f));

                if (rDist <= maxPetalR)
                {
                    if (rDist <= 11f)
                    {
                        tex.SetPixel(x, y, mainCol);
                    }
                    else if (!kucukTasModu && rDist <= 15f)
                    {
                        tex.SetPixel(x, y, centerRingCol);
                    }
                    else
                    {
                        float rayWave = Mathf.Abs(Mathf.Cos(angle * yaprakSayisi));
                        bool damar = !kucukTasModu && (rDist > 16f && rDist < maxPetalR - 5f && rayWave > 0.965f);
                        bool kenarGolge = !kucukTasModu && (rDist > maxPetalR - 4.5f);

                        if (damar)
                            tex.SetPixel(x, y, centerRingCol);
                        else if (kenarGolge)
                            tex.SetPixel(x, y, darkEmbossed);
                        else
                            tex.SetPixel(x, y, mainCol);
                    }
                }
                else
                {
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                }
            }
        }

        tex.Apply();
        Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        uretilenCicekSpriteCache[key] = sp;
        return sp;
    }

    void CicekMotifiniGuncelle(Color32 anaRenk, Color32 zeminRengi, bool sahteMi)
    {
        CicekBileseniniHazirla();
        if (cicekImage == null) return;

        cicekImage.gameObject.SetActive(!sahteMi);
        if (sahteMi) return;

        RectTransform rtAna = GetComponent<RectTransform>();
        float kisaKenar = rtAna != null ? Mathf.Min(rtAna.rect.width, rtAna.rect.height) : istakaTasBoyutu.x;
        if (kisaKenar <= 1f) kisaKenar = Mathf.Min(istakaTasBoyutu.x, istakaTasBoyutu.y);

        bool kucukTasModu = kisaKenar < 56f;
        cicekImage.sprite = CicekMotifiSpriteAl(anaRenk, zeminRengi, kucukTasModu);
        cicekImage.color = ozelCicekSprite != null ? anaRenk : Color.white;

        float aktifOran = kucukTasModu ? Mathf.Min(cicekBoyutuOrani, 0.25f) : cicekBoyutuOrani;
        float cicekBoyut = Mathf.Clamp(kisaKenar * aktifOran, 12f, 48f);
        RectTransform cRt = cicekImage.rectTransform;
        cRt.anchorMin = new Vector2(0.5f, 0f);
        cRt.anchorMax = new Vector2(0.5f, 0f);
        cRt.pivot = new Vector2(0.5f, 0.5f);
        float yukseklik = rtAna != null ? (rtAna.rect.height > 1f ? rtAna.rect.height : istakaTasBoyutu.y) : istakaTasBoyutu.y;
        float aktifYOrani = kucukTasModu ? 0.22f : cicekKonumYOrani;
        cRt.anchoredPosition = new Vector2(0f, yukseklik * aktifYOrani);
        cRt.sizeDelta = new Vector2(cicekBoyut, cicekBoyut);
        cRt.localScale = Vector3.one;
        cRt.localRotation = Quaternion.identity;
    }

    void YaziStiliniUygula(string metin, bool sahteMi, Color yaziRengi)
    {
        if (sayiText == null) sayiText = GetComponentInChildren<TextMeshProUGUI>(true);
        if (sayiText == null) return;

        RectTransform rtAna = GetComponent<RectTransform>();
        float yukseklik = rtAna != null ? (rtAna.rect.height > 1f ? rtAna.rect.height : istakaTasBoyutu.y) : istakaTasBoyutu.y;
        bool kucukTasModu = yukseklik < 66f;

        sayiText.gameObject.SetActive(true);
        sayiText.enabled = true;
        sayiText.richText = true;
        sayiText.fontStyle = FontStyles.Bold;
        sayiText.textWrappingMode = TextWrappingModes.NoWrap;
        sayiText.overflowMode = TextOverflowModes.Overflow;
        sayiText.alignment = sahteMi ? TextAlignmentOptions.Center : TextAlignmentOptions.Midline;

        float aktifYaziBoyutu = sahteMi
            ? (kucukTasModu ? Mathf.Min(sahteYaziBoyutu, 20f) : sahteYaziBoyutu)
            : (kucukTasModu ? Mathf.Clamp(yukseklik * 0.44f, 20f, 34f) : normalYaziBoyutu);

        sayiText.fontSize = aktifYaziBoyutu;
        sayiText.lineSpacing = sahteMi ? -10f : 0f;
        sayiText.text = metin;

        RectTransform yaziRt = sayiText.rectTransform;
        if (yaziRt != null)
        {
            if (sahteMi)
            {
                yaziRt.anchorMin = Vector2.zero;
                yaziRt.anchorMax = Vector2.one;
                yaziRt.offsetMin = new Vector2(2f, 2f);
                yaziRt.offsetMax = new Vector2(-2f, -2f);
            }
            else
            {
                float aktifKonumY = kucukTasModu ? 0.65f : sayiKonumYOrani;
                yaziRt.anchorMin = new Vector2(0f, 0.5f);
                yaziRt.anchorMax = new Vector2(1f, 0.5f);
                yaziRt.pivot = new Vector2(0.5f, 0.5f);
                yaziRt.sizeDelta = new Vector2(-4f, yukseklik * 0.45f);
                yaziRt.anchoredPosition = new Vector2(0f, (aktifKonumY - 0.5f) * yukseklik);
            }
            yaziRt.localScale = Vector3.one;
        }

        if (sayiText.fontMaterial != null && sayiText.fontMaterial.HasProperty(ShaderUtilities.ID_OutlineWidth))
        {
            sayiText.fontMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, kucukTasModu ? 0f : Mathf.Clamp(yaziOutlineKalinligi, 0f, 0.25f));
            sayiText.fontMaterial.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0f, 0f, 0f, 0.25f));
        }
        sayiText.color = yaziRengi;
    }

    public void RengiGuncelle() { string metin = sahteOkeyMi ? SahteOkeyMetniOlustur() : sayi.ToString(); TasGorunumunuUygula(renk, metin, sahteOkeyMi); }
    public void RenginiKodlaAyarla() { RengiGuncelle(); }

    public void PerdekiOkeyGorunumuGoster(int gorunenSayi, int gorunenRenk)
    {
        string metin = gorunenSayi.ToString();
        TasGorunumunuUygula(gorunenRenk, metin, false);
        var img = GetComponent<Image>();
        if (img != null) img.color = new Color32(255, 232, 95, 255);
    }

    void TasGorunumunuUygula(int r, string yazi, bool sahteMi)
    {
        var img = GetComponent<Image>();
        bool okeyAktif = okeyMi && !sahteMi;
        Color32 zeminRengi = RenkKodundanZeminRengiAl(r, okeyAktif, sahteMi);
        Color32 anaRenk = RenkKodundanAnaRenkAl(r, sahteMi);

        if (img != null)
        {
            img.enabled = true;
            var rtKontrol = GetComponent<RectTransform>();
            bool kucukTas = rtKontrol != null && rtKontrol.rect.height > 1f && rtKontrol.rect.height < 85f;
            img.sprite = TasZeminSpriteAl(zeminRengi, kucukTas);
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            var shadow = GetComponent<Shadow>();
            if (shadow == null) shadow = gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.28f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            shadow.useGraphicAlpha = true;

            var outline = GetComponent<Outline>();
            if (outline == null) outline = gameObject.AddComponent<Outline>();
            outline.effectColor = r == 3 ? new Color(0.55f, 0.35f, 0f, 0.35f) : new Color(0f, 0f, 0f, 0.20f);
            outline.effectDistance = new Vector2(1f, 1f);
        }

        var rectT = GetComponent<RectTransform>();
        if (rectT != null && (rectT.sizeDelta.x < 1f || rectT.sizeDelta.y < 1f))
            rectT.sizeDelta = istakaTasBoyutu;

        YaziStiliniUygula(yazi, sahteMi, anaRenk);
        CicekMotifiniGuncelle(anaRenk, zeminRengi, sahteMi);

        if (sayiText != null)
        {
            sayiText.fontStyle = FontStyles.Bold;
            var textShadow = sayiText.GetComponent<Shadow>();
            if (textShadow == null) textShadow = sayiText.gameObject.AddComponent<Shadow>();
            textShadow.effectColor = new Color(0f, 0f, 0f, 0.22f);
            textShadow.effectDistance = new Vector2(1f, -1f);

            var textOutline = sayiText.GetComponent<Outline>();
            if (textOutline != null) textOutline.enabled = false;

            sayiText.color = anaRenk;
        }
    }

    public void TasiAyarla(int s, int r) { if (s == 0 || gameObject.name.ToLower().Contains("sahte")) { sahteOkeyMi = true; okeyMi = false; } sayi = s; renk = r; string metin = sahteOkeyMi ? SahteOkeyMetniOlustur() : s.ToString(); TasGorunumunuUygula(r, metin, sahteOkeyMi); if (!sahteOkeyMi && MasaYoneticisi.Instance != null) MasaYoneticisi.Instance.TasiOkeyKontrolEt(this); }
    public void OkeyOlarakIsaretle(bool durum) { if (sahteOkeyMi) { okeyMi = false; return; } okeyMi = durum; if (durum) { gameObject.name = $"Okey_{renk}_{sayi}"; tersDonmusMu = true; } RengiGuncelle(); }
    public void SahteOkeyDegeriAta(int okeySayi, int okeyRenk) { sahteOkeyMi = true; okeyMi = false; gameObject.name = "SahteOkey"; sayi = okeySayi; renk = okeyRenk; TasGorunumunuUygula(okeyRenk, SahteOkeyMetniOlustur(), true); }
    bool YandanAlmaEngelliMi() { if (!atildi) return false; if (transform.parent != null && transform.parent.name.ToLower().Contains("benimatilan")) return true; if (GameRules.Instance == null) GameRules.Instance = FindAnyObjectByType<GameRules>(); if (GameRules.Instance != null) { if (!GameRules.Instance.SiraBenimdeMi()) return true; if (GameRules.Instance.oyuncuTasCekti || GameRules.Instance.sonCekmeTuru != CekmeTuru.Yok) { return true; } if (!GameRules.Instance.YandanAlabilirMi()) return true; } return false; }

    List<Tile> SuruklenecekPerGrubunuBul()
    {
        var sonuc = new List<Tile>();
        if (!perGrubunuBeraberSurukle || atildi || masa == null || masa.slotlar == null) return sonuc;
        int myIndex = -1;
        for (int i = 0; i < masa.slotlar.Count; i++) { var slot = masa.slotlar[i]; if (slot != null && slot.childCount > 0 && slot.GetChild(0).GetComponent<Tile>() == this) { myIndex = i; break; } }
        if (myIndex < 0) return sonuc;

        int satir = myIndex / 15;
        int satirBas = satir * 15;
        int satirSon = Mathf.Min(masa.slotlar.Count - 1, satirBas + 14);

        var grup = new List<Tile> { this };
        for (int i = myIndex - 1; i >= satirBas; i--) { var slot = masa.slotlar[i]; if (slot == null || slot.childCount == 0) break; var t = slot.GetChild(0).GetComponent<Tile>(); if (t == null || t.atildi) break; grup.Insert(0, t); if (grup.Count >= 13) break; }
        for (int i = myIndex + 1; i <= satirSon; i++) { var slot = masa.slotlar[i]; if (slot == null || slot.childCount == 0) break; var t = slot.GetChild(0).GetComponent<Tile>(); if (t == null || t.atildi) break; grup.Add(t); if (grup.Count >= 13) break; }
        if (grup.Count >= 3) { int okeySayi = masa.okeySayi; int okeyRenk = masa.okeyRenk; int puan; if (PerDogrulayici.SeriMi(grup, okeySayi, okeyRenk, out puan)) { sonuc.AddRange(grup); return sonuc; } }
        return new List<Tile>();
    }

    bool IkiTasCiftMi(Tile t1, Tile t2)
    {
        if (t1 == null || t2 == null || t1.atildi || t2.atildi) return false;
        bool okey1 = GercekOkeyMi(t1);
        bool okey2 = GercekOkeyMi(t2);
        if (okey1 || okey2) return true;
        return t1.sayi == t2.sayi && t1.renk == t2.renk;
    }

    List<Tile> SuruklenecekCiftGrubunuBul()
    {
        var sonuc = new List<Tile>();
        if (!perGrubunuBeraberSurukle || atildi || masa == null || masa.slotlar == null) return sonuc;
        int myIndex = -1;
        for (int i = 0; i < masa.slotlar.Count; i++)
        {
            var slot = masa.slotlar[i];
            if (slot != null && slot.childCount > 0 && slot.GetChild(0).GetComponent<Tile>() == this)
            { myIndex = i; break; }
        }
        if (myIndex < 0) return sonuc;

        int satir = myIndex / 15;
        int satirBas = satir * 15;
        int satirSon = Mathf.Min(masa.slotlar.Count - 1, satirBas + 14);

        int solSinir = myIndex;
        while (solSinir > satirBas && masa.slotlar[solSinir - 1] != null && masa.slotlar[solSinir - 1].childCount > 0)
            solSinir--;

        int sagSinir = myIndex;
        while (sagSinir < satirSon && masa.slotlar[sagSinir + 1] != null && masa.slotlar[sagSinir + 1].childCount > 0)
            sagSinir++;

        if (sagSinir - solSinir == 1)
        {
            bool solBos = (solSinir == satirBas) || (masa.slotlar[solSinir - 1] == null || masa.slotlar[solSinir - 1].childCount == 0);
            bool sagBos = (sagSinir == satirSon) || (masa.slotlar[sagSinir + 1] == null || masa.slotlar[sagSinir + 1].childCount == 0);
            if (!solBos || !sagBos) return sonuc;

            var t1 = masa.slotlar[solSinir].GetChild(0).GetComponent<Tile>();
            var t2 = masa.slotlar[sagSinir].GetChild(0).GetComponent<Tile>();
            if (IkiTasCiftMi(t1, t2))
            {
                sonuc.Add(t1);
                sonuc.Add(t2);
                return sonuc;
            }
        }
        return sonuc;
    }

    bool PerAcmaAlanindaMi(PointerEventData eventData)
    {
        Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : eventData.pressEventCamera;
        if (SeriAcici.Instance != null && SeriAcici.Instance.acilanAlan != null) { RectTransform seriRect = SeriAcici.Instance.acilanAlan.GetComponent<RectTransform>(); if (seriRect != null && RectTransformUtility.RectangleContainsScreenPoint(seriRect, eventData.position, cam)) return true; }
        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftAlani != null) { RectTransform ciftRect = CiftAcici.Instance.acilanCiftAlani.GetComponent<RectTransform>(); if (ciftRect != null && RectTransformUtility.RectangleContainsScreenPoint(ciftRect, eventData.position, cam)) return true; }
        if (masa != null && masa.ortaAlan != null) { RectTransform ortaRect = masa.ortaAlan.GetComponent<RectTransform>(); if (ortaRect != null && RectTransformUtility.RectangleContainsScreenPoint(ortaRect, eventData.position, cam)) return true; }
        return false;
    }

    bool PerGrubunuMasadaAc()
    {
        if (beraberSuruklenenGrup.Count < 3 || masa == null) return false;
        int okeySayi = masa.okeySayi; int okeyRenk = masa.okeyRenk; int puan;
        if (!PerDogrulayici.SeriMi(beraberSuruklenenGrup, okeySayi, okeyRenk, out puan)) return false;
        if (SeriAcici.Instance == null) return false;

        var acilacakPer = new List<Tile>(beraberSuruklenenGrup);
        if (!SeriAcici.Instance.ElleSeriAcmaIzniVarMi(acilacakPer, logYaz: true))
        {
            GrubuEskiYerineDondur();
            return true;
        }

        foreach (var t in acilacakPer) { if (t == null) continue; Transform vurgu = t.transform.Find("IslekVurgusu"); if (vurgu != null) Destroy(vurgu.gameObject); t.slotParent = null; t.atildi = false; }
        SeriAcici.Instance.acilanPerler.Add(acilacakPer);
        if (YandanAlmaYoneticisi.Instance != null) YandanAlmaYoneticisi.Instance.GrupAcmaVeyaIslemedeKullanildi(acilacakPer);
        if (GameRules.Instance != null) { GameRules.Instance.PerGrubuKaydet(0, PerTuru.Seri, acilacakPer, SeriAcici.Instance.acilanAlan); GameRules.Instance.oyuncuActiMi = true; }
        masa.elAcildiMi = true;
        if (!SeriAcici.Instance.ElAcilmisMi() && KatlamaliAcmaKurali.Instance != null)
            KatlamaliAcmaKurali.Instance.SeriAcilisKaydet(puan);
        SeriAcici.Instance.TumAcilanPerleriHizala();
        IslemeYoneticisi.Instance?.DisaridanIslekYenile();
        if (AcmaEkraniYoneticisi.Instance != null) { AcmaEkraniYoneticisi.Instance.acilanSeriAlani = SeriAcici.Instance.acilanAlan; AcmaEkraniYoneticisi.Instance.AcmaAnimasyonunuBaslat(SeriAcici.Instance.acilanAlan, new Vector2(-590f, 115f)); }
        beraberSuruklenenGrup.Clear(); grupEskiDurumlari.Clear();
        return true;
    }

    bool CiftGrubunuMasadaAcVeyaIsle()
    {
        if (beraberSuruklenenGrup.Count != 2 || masa == null) return false;
        var t1 = beraberSuruklenenGrup[0];
        var t2 = beraberSuruklenenGrup[1];
        if (!IkiTasCiftMi(t1, t2)) return false;

        if (IslemeYoneticisi.Instance != null && IslemeYoneticisi.Instance.CiftIkiTasiMasayaIsle(t1, t2, 0))
        {
            beraberSuruklenenGrup.Clear();
            grupEskiDurumlari.Clear();
            return true;
        }
        return false;
    }

    void GrubuEskiYerineDondur() { foreach (var kvp in grupEskiDurumlari) { Tile t = kvp.Key; if (t == null) continue; var (eskiSlot, eskiPos, eskiBoyut, eskiOlcek) = kvp.Value; t.transform.SetParent(eskiSlot != null ? eskiSlot : t.slotParent, false); t.slotParent = eskiSlot; RectTransform tRt = t.GetComponent<RectTransform>(); if (tRt != null) { tRt.anchoredPosition = eskiSlot != null ? Vector2.zero : eskiPos; tRt.sizeDelta = eskiBoyut; tRt.localScale = eskiOlcek; } var tCg = t.GetComponent<CanvasGroup>(); if (tCg != null) { tCg.blocksRaycasts = true; tCg.interactable = true; tCg.alpha = 1f; } } beraberSuruklenenGrup.Clear(); grupEskiDurumlari.Clear(); }
    void GrubuIstakadaSlotlaraYerlestir() { if (beraberSuruklenenGrup.Count == 0 || masa == null || masa.slotlar == null) { GrubuEskiYerineDondur(); return; } Transform hedefSlot = EnYakinSlotuBul() ?? EnYakinBosSlotuBul(); if (hedefSlot == null) { GrubuEskiYerineDondur(); return; } int baslangicIdx = masa.slotlar.IndexOf(hedefSlot); if (baslangicIdx < 0) baslangicIdx = 0; int anaIdx = beraberSuruklenenGrup.IndexOf(this); if (anaIdx < 0) anaIdx = 0; int ilkSlotIdx = Mathf.Clamp(baslangicIdx - anaIdx, 0, Mathf.Max(0, masa.slotlar.Count - beraberSuruklenenGrup.Count)); foreach (var t in beraberSuruklenenGrup) { if (t == null) continue; t.transform.SetParent(masa.benimAlan != null ? masa.benimAlan : canvas.transform, false); } int yerlestirilen = 0; for (int i = 0; i < beraberSuruklenenGrup.Count; i++) { Tile t = beraberSuruklenenGrup[i]; if (t == null) continue; Transform uygunSlot = null; for (int sIdx = ilkSlotIdx + i; sIdx < masa.slotlar.Count; sIdx++) { var aday = masa.slotlar[sIdx]; if (aday != null && aday.childCount == 0) { uygunSlot = aday; break; } } if (uygunSlot == null) uygunSlot = EnYakinBosSlotuBul(); if (uygunSlot == null) { GrubuEskiYerineDondur(); return; } t.transform.SetParent(uygunSlot, false); t.slotParent = uygunSlot; t.atildi = false; RectTransform tRt = t.GetComponent<RectTransform>(); if (tRt != null) { tRt.anchoredPosition = Vector2.zero; tRt.sizeDelta = istakaTasBoyutu; tRt.localScale = Vector3.one; tRt.localRotation = Quaternion.identity; } var tCg = t.GetComponent<CanvasGroup>(); if (tCg != null) { tCg.blocksRaycasts = true; tCg.interactable = true; tCg.alpha = 1f; } yerlestirilen++; } if (yerlestirilen == 0) { GrubuEskiYerineDondur(); return; } beraberSuruklenenGrup.Clear(); grupEskiDurumlari.Clear(); }
    bool ArayaKaydirarakYerlestir(int hedefIndex) { if (masa == null || masa.slotlar == null) return false; if (hedefIndex < 0 || hedefIndex >= masa.slotlar.Count) return false; if (masa.slotlar[hedefIndex].childCount == 0) { SlotaYerlestir(masa.slotlar[hedefIndex], istakaTasBoyutu, Vector3.one); return true; } int bosIndex = -1; for (int i = hedefIndex; i < masa.slotlar.Count; i++) { if (masa.slotlar[i].childCount == 0) { bosIndex = i; break; } } if (bosIndex != -1) { for (int i = bosIndex; i > hedefIndex; i--) { var onceki = masa.slotlar[i - 1]; var simdiki = masa.slotlar[i]; if (onceki.childCount > 0) { Transform t = onceki.GetChild(0); t.SetParent(simdiki, false); var tc = t.GetComponent<Tile>(); if (tc != null) tc.slotParent = simdiki; RectTransform rt = t.GetComponent<RectTransform>(); if (rt != null) { rt.anchoredPosition = Vector2.zero; rt.localScale = Vector3.one; rt.sizeDelta = istakaTasBoyutu; } } } SlotaYerlestir(masa.slotlar[hedefIndex], istakaTasBoyutu, Vector3.one); return true; } bosIndex = -1; for (int i = hedefIndex; i >= 0; i--) { if (masa.slotlar[i].childCount == 0) { bosIndex = i; break; } } if (bosIndex != -1) { for (int i = bosIndex; i < hedefIndex; i++) { var sonraki = masa.slotlar[i + 1]; var simdiki = masa.slotlar[i]; if (sonraki.childCount > 0) { Transform t = sonraki.GetChild(0); t.SetParent(simdiki, false); var tc = t.GetComponent<Tile>(); if (tc != null) tc.slotParent = simdiki; RectTransform rt = t.GetComponent<RectTransform>(); if (rt != null) { rt.anchoredPosition = Vector2.zero; rt.localScale = Vector3.one; rt.sizeDelta = istakaTasBoyutu; } } } SlotaYerlestir(masa.slotlar[hedefIndex], istakaTasBoyutu, Vector3.one); return true; } Transform hedefSlot = masa.slotlar[hedefIndex]; if (hedefSlot.childCount > 0 && slotParent != null) { Transform digerTas = hedefSlot.GetChild(0); digerTas.SetParent(slotParent, false); Tile digerTile = digerTas.GetComponent<Tile>(); if (digerTile != null) digerTile.slotParent = slotParent; RectTransform digerRect = digerTas.GetComponent<RectTransform>(); if (digerRect != null) { digerRect.anchoredPosition = Vector2.zero; digerRect.localScale = Vector3.one; digerRect.sizeDelta = istakaTasBoyutu; } SlotaYerlestir(hedefSlot, istakaTasBoyutu, Vector3.one); return true; } return false; }

    bool MasadaAcikPerTasiMi()
    {
        if (transform.parent == null) return false;
        if (SeriAcici.Instance != null && SeriAcici.Instance.acilanAlan != null)
            if (transform.IsChildOf(SeriAcici.Instance.acilanAlan)) return true;
        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftAlani != null)
            if (transform.IsChildOf(CiftAcici.Instance.acilanCiftAlani)) return true;
        if (MasaYoneticisi.Instance != null && MasaYoneticisi.Instance.ortaAlan != null)
            if (transform.IsChildOf(MasaYoneticisi.Instance.ortaAlan)) return true;
        if (IslemeYoneticisi.Instance != null && IslemeYoneticisi.Instance.islemeAlani != null)
            if (transform.IsChildOf(IslemeYoneticisi.Instance.islemeAlani)) return true;
        if (GameRules.Instance != null && GameRules.Instance.masadakiPerler != null)
        {
            foreach (var g in GameRules.Instance.masadakiPerler)
                if (g != null && g.perTaslari != null && g.perTaslari.Contains(this)) return true;
        }
        return false;
    }

    public void EtkilesimiAc()
    {
        enabled = true;
        gameObject.SetActive(true);
        if (cg == null) cg = GetComponent<CanvasGroup>();
        if (cg != null) { cg.blocksRaycasts = true; cg.interactable = true; cg.alpha = 1f; }
        var img = GetComponent<Image>(); if (img != null) { img.enabled = true; img.raycastTarget = true; }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (MasadaAcikPerTasiMi()) { surukleniyor = false; return; }
        surukleniyor = false; beraberSuruklenenGrup.Clear(); grupEskiDurumlari.Clear();
        if (masa == null) masa = MasaYoneticisi.Instance ?? FindAnyObjectByType<MasaYoneticisi>(); if (canvas == null) canvas = FindAnyObjectByType<Canvas>(); if (rect == null) rect = GetComponent<RectTransform>();
        if (YandanAlmaEngelliMi()) return;
        if (atildi && transform.parent != null && (transform.parent.GetComponent<AtmaAlani>() != null || transform.parent.name.ToLower().Contains("atilan"))) ilkKaynakAtmaAlani = transform.parent;
        if (IslemeYoneticisi.Instance != null && !atildi) IslemeYoneticisi.Instance.TasiSec(this);
        surukleniyor = true; slotParent = transform.parent;

        if (PerAlanBuyutucu.Instance != null && !atildi)
            PerAlanBuyutucu.Instance.SuruklemeBasladi(this);

        bool sonTekGrup = SeriAcici.Instance != null && SeriAcici.Instance.SonTekGrupMu();
        if (!sonTekGrup)
        {
            var perGrubu = SuruklenecekPerGrubunuBul();
            if (perGrubu.Count >= 3)
            {
                beraberSuruklenenGrup.AddRange(perGrubu); Vector2 anaEkranPoz = rect.position; int anaIdx = beraberSuruklenenGrup.IndexOf(this);
                for (int i = 0; i < beraberSuruklenenGrup.Count; i++) { Tile t = beraberSuruklenenGrup[i]; if (t == null) continue; RectTransform tRt = t.GetComponent<RectTransform>(); if (tRt != null) { grupEskiDurumlari[t] = (t.transform.parent, tRt.anchoredPosition, tRt.sizeDelta, tRt.localScale); t.transform.SetParent(canvas.transform, true); t.transform.SetAsLastSibling(); if (t != this) { float offsetX = (i - anaIdx) * 58f * canvas.scaleFactor; tRt.position = anaEkranPoz + new Vector2(offsetX, 0f); } } var tCg = t.GetComponent<CanvasGroup>(); if (tCg != null) { tCg.blocksRaycasts = false; tCg.alpha = 0.8f; } }
                return;
            }

            var ciftGrubu = SuruklenecekCiftGrubunuBul();
            if (ciftGrubu.Count == 2)
            {
                beraberSuruklenenGrup.AddRange(ciftGrubu); Vector2 anaEkranPoz = rect.position; int anaIdx = beraberSuruklenenGrup.IndexOf(this);
                for (int i = 0; i < beraberSuruklenenGrup.Count; i++) { Tile t = beraberSuruklenenGrup[i]; if (t == null) continue; RectTransform tRt = t.GetComponent<RectTransform>(); if (tRt != null) { grupEskiDurumlari[t] = (t.transform.parent, tRt.anchoredPosition, tRt.sizeDelta, tRt.localScale); t.transform.SetParent(canvas.transform, true); t.transform.SetAsLastSibling(); if (t != this) { float offsetX = (i - anaIdx) * 58f * canvas.scaleFactor; tRt.position = anaEkranPoz + new Vector2(offsetX, 0f); } } var tCg = t.GetComponent<CanvasGroup>(); if (tCg != null) { tCg.blocksRaycasts = false; tCg.alpha = 0.8f; } }
                return;
            }
        }

        transform.SetParent(canvas.transform, true); transform.SetAsLastSibling(); if (cg != null) { cg.blocksRaycasts = false; cg.alpha = 0.75f; }
    }

    public void OnDrag(PointerEventData eventData) { if (!surukleniyor || rect == null || canvas == null) return; Vector2 delta = eventData.delta / canvas.scaleFactor; if (beraberSuruklenenGrup.Count > 0) { foreach (var t in beraberSuruklenenGrup) { if (t == null) continue; RectTransform tRt = t.GetComponent<RectTransform>(); if (tRt != null) tRt.anchoredPosition += delta; } return; } rect.anchoredPosition += delta; }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!surukleniyor)
        {
            if (PerAlanBuyutucu.Instance != null) PerAlanBuyutucu.Instance.SuruklemeBitti();
            return;
        }
        surukleniyor = false;
        if (PerAlanBuyutucu.Instance != null) PerAlanBuyutucu.Instance.SuruklemeBitti();

        if (rect == null) rect = GetComponent<RectTransform>(); if (masa == null) masa = MasaYoneticisi.Instance ?? FindAnyObjectByType<MasaYoneticisi>();
        if (beraberSuruklenenGrup.Count > 0)
        {
            if (PerAcmaAlanindaMi(eventData))
            {
                if (beraberSuruklenenGrup.Count >= 3 && PerGrubunuMasadaAc()) return;
                if (beraberSuruklenenGrup.Count == 2 && CiftGrubunuMasadaAcVeyaIsle()) return;
            }

            AtmaAlani grupAtmaAlani = AtmaAlaniUzerindeMi(eventData);
            if (grupAtmaAlani != null)
            {
                Transform yedekSlot = slotParent;
                GrubuEskiYerineDondur();
                slotParent = yedekSlot;
                EtkilesimiAc();

                if (YandanAlmaYoneticisi.Instance != null && YandanAlmaYoneticisi.Instance.AcilmadanTasAtilamazKontrolVeGeriDonus())
                {
                    if (GameRules.Instance != null) GameRules.Instance.YandanCekmeyiIptalEt();
                    EskiYerineDon();
                    return;
                }
                if (!grupAtmaAlani.TasiBirak(this)) EskiYerineDon();
                return;
            }

            GrubuIstakadaSlotlaraYerlestir();
            return;
        }
        EtkilesimiAc();
        if (atildi)
        {
            if (YandanAlmaEngelliMi()) { EskiYerineDon(); return; }
            Transform hedefSlot = EnYakinSlotuBul() ?? EnYakinBosSlotuBul();
            if (hedefSlot != null)
            {
                if (YandanAlmaYoneticisi.Instance != null) YandanAlmaYoneticisi.Instance.YandanTasAlindi(this, botMu: false);
                SlotaYerlestir(hedefSlot, istakaTasBoyutu, Vector3.one); atildi = false;
                if (GameRules.Instance != null) GameRules.Instance.OyuncuYandanAldi();
                if (masa != null) masa.TasCekildi();
            }
            else EskiYerineDon(); return;
        }
        AtmaAlani atmaAlani = AtmaAlaniUzerindeMi(eventData);
        if (atmaAlani != null && atmaAlani.name.ToLower().Contains("sol") &&
            YandanGeriButonuYoneticisi.Instance != null &&
            YandanGeriButonuYoneticisi.Instance.TasinSolAtmaAlaninaGeriBirakilmasiniDene(this))
        {
            return;
        }
        if (atmaAlani != null)
        {
            if (YandanAlmaYoneticisi.Instance != null && YandanAlmaYoneticisi.Instance.AcilmadanTasAtilamazKontrolVeGeriDonus())
            {
                if (GameRules.Instance != null) GameRules.Instance.YandanCekmeyiIptalEt();
                return;
            }
            if (!atmaAlani.TasiBirak(this)) EskiYerineDon();
            return;
        }
        if (IslemeYoneticisi.Instance != null) { Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : eventData.pressEventCamera; if (IslemeYoneticisi.Instance.MasayaBirakildigindaIsle(this, eventData.position, cam)) { return; } }
        Transform enYakinSlot = EnYakinSlotuBul();
        if (enYakinSlot != null) { int hedefIdx = masa.slotlar.IndexOf(enYakinSlot); if (hedefIdx >= 0) { if (!ArayaKaydirarakYerlestir(hedefIdx)) EskiYerineDon(); } else SlotaYerlestir(enYakinSlot, istakaTasBoyutu, Vector3.one); }
        else EskiYerineDon();
    }

    void OnDisable()
    {
        if (PerAlanBuyutucu.Instance != null) PerAlanBuyutucu.Instance.SuruklemeBitti();
    }

    Transform EnYakinSlotuBul() { if (masa == null || masa.slotlar == null) return null; Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : null; foreach (var slot in masa.slotlar) { if (slot == null) continue; RectTransform slotRt = slot.GetComponent<RectTransform>(); if (slotRt != null && RectTransformUtility.RectangleContainsScreenPoint(slotRt, rect.position, cam)) return slot; } Transform enYakin = null; float enKisaMesafe = float.MaxValue; foreach (var slot in masa.slotlar) { if (slot == null) continue; float mesafe = Vector2.Distance(rect.position, slot.position); if (mesafe < enKisaMesafe) { enKisaMesafe = mesafe; enYakin = slot; } } float maxMesafe = 140f * (canvas != null ? canvas.scaleFactor : 1f); if (enKisaMesafe > maxMesafe) return null; return enYakin; }
    Transform EnYakinBosSlotuBul() { if (masa == null || masa.slotlar == null) return null; foreach (var slot in masa.slotlar) { if (slot != null && slot.childCount == 0) return slot; } return null; }
    AtmaAlani AtmaAlaniUzerindeMi(PointerEventData eventData)
    {
        if (eventData.pointerEnter != null) { AtmaAlani alan = eventData.pointerEnter.GetComponentInParent<AtmaAlani>(); if (alan != null) return alan; }
        Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : eventData.pressEventCamera;
        AtmaAlani[] tumAlanlar = FindObjectsByType<AtmaAlani>(); foreach (var alan in tumAlanlar) { if (alan == null) continue; RectTransform alanRect = alan.GetComponent<RectTransform>(); if (alanRect != null && RectTransformUtility.RectangleContainsScreenPoint(alanRect, eventData.position, cam)) return alan; }
        return null;
    }
    void SlotaYerlestir(Transform hedefSlot, Vector2 boyut, Vector3 olcek) { transform.SetParent(hedefSlot, false); slotParent = hedefSlot; rect.anchoredPosition = Vector2.zero; rect.localScale = olcek; rect.sizeDelta = boyut; }
    void EskiYerineDon() { EtkilesimiAc(); if (slotParent != null) transform.SetParent(slotParent, false); rect.anchoredPosition = Vector2.zero; rect.localScale = Vector3.one; rect.sizeDelta = istakaTasBoyutu; }

    bool MasadaAcikCiftTasiMi()
    {
        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftler != null)
        {
            foreach (var cift in CiftAcici.Instance.acilanCiftler)
            {
                if (cift != null && cift.Contains(this)) return true;
            }
        }
        if (GameRules.Instance != null && GameRules.Instance.masadakiPerler != null)
        {
            foreach (var grup in GameRules.Instance.masadakiPerler)
            {
                if (grup != null && grup.tur == PerTuru.Cift && grup.perTaslari != null && grup.perTaslari.Contains(this))
                    return true;
            }
        }
        return false;
    }

    public void IslekIsaretiniGoster(bool goster)
    {
        Transform isaret = transform.Find("IslekIsareti");
        if (goster && !MasadaAcikCiftTasiMi())
        {
            float yukariKayma = IslemeYoneticisi.Instance != null ? IslemeYoneticisi.Instance.islekYukariKayma : 0f;

            if (isaret == null)
            {
                GameObject isaretObj = new GameObject("IslekIsareti", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                isaretObj.transform.SetParent(transform, false);
                var rt = isaretObj.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0, 14 + yukariKayma);
                rt.sizeDelta = new Vector2(28, 28);

                var img = isaretObj.GetComponent<UnityEngine.UI.Image>();
                img.sprite = IslekDaireSpriteAl();
                img.color = new Color32(255, 210, 0, 255);
                img.raycastTarget = false;

                GameObject yaziObj = new GameObject("IslekYazi", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
                yaziObj.transform.SetParent(isaretObj.transform, false);
                var yaziRt = yaziObj.GetComponent<RectTransform>();
                yaziRt.anchorMin = Vector2.zero;
                yaziRt.anchorMax = Vector2.one;
                yaziRt.offsetMin = Vector2.zero;
                yaziRt.offsetMax = Vector2.zero;
                var yazi = yaziObj.GetComponent<TMPro.TextMeshProUGUI>();
                yazi.text = "!";
                yazi.fontSize = 22;
                yazi.fontStyle = TMPro.FontStyles.Bold;
                yazi.alignment = TMPro.TextAlignmentOptions.Center;
                yazi.color = Color.black;
                yazi.raycastTarget = false;

                isaret = isaretObj.transform;
            }
            if (isaret != null)
            {
                var rt = isaret.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = new Vector2(0, 14 + yukariKayma);
                isaret.gameObject.SetActive(true);
                isaret.SetAsLastSibling();
            }
        }
        else
        {
            if (isaret != null) isaret.gameObject.SetActive(false);
        }
    }
}