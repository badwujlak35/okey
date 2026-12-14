using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class IslemeYoneticisi : MonoBehaviour
{
    public static IslemeYoneticisi Instance { get; private set; }

    [Header("Yerlesim Ayarlari")]
    public Transform islemeAlani;
    public float tasGenislik = 80f;
    public float tasYukseklik = 100f;
    public float tasAraligi = 86f;
    public float grupSatirAraligi = 120f;

    [Header("Islek Tas Gostergesi (Rakam Alti Turuncu)")]
    public bool islekTaslariIsaretle = true;
    public float islekYukariKayma = 0f;
    public Color seriIslekVurguRengi = new Color(1.00f, 0.52f, 0.05f, 0.85f);
    public Color ciftIslekVurguRengi = new Color(1.00f, 0.65f, 0.10f, 0.85f);
    public Color hemIslekVurguRengi = new Color(1.00f, 0.42f, 0.00f, 0.92f);

    [Header("Oyuncu Isleme Durumu")]
    public Tile seciliOyuncuTasi;
    public bool testIcinAcilmisSay = true;

    private readonly List<GameObject> aktifVurgular = new List<GameObject>();
    private readonly Dictionary<Tile, float> kaldirilanTaslar = new Dictionary<Tile, float>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        AlanlariTamamla();
        ButonlariBagla();
    }

    void Start()
    {
        AlanlariTamamla();
        ButonlariBagla();
        BaslangictaAcikElAyarla();
        MasadakiPerleriSenkronizeEt();
        IslekTaslariGuncelle();
    }

    void ButonlariBagla()
    {
        var seriBtnObj = GameObject.Find("Btn_SeriIsle");
        if (seriBtnObj != null)
        {
            var sBtn = seriBtnObj.GetComponent<Button>();
            if (sBtn != null)
            {
                sBtn.onClick.RemoveAllListeners();
                sBtn.onClick.AddListener(SeriIsleButonuTiklandi);
            }
        }

        var ciftBtnObj = GameObject.Find("Btn_CiftIsle");
        if (ciftBtnObj != null)
        {
            var cBtn = ciftBtnObj.GetComponent<Button>();
            if (cBtn != null)
            {
                cBtn.onClick.RemoveAllListeners();
                cBtn.onClick.AddListener(CiftIsleButonuTiklandi);
            }
        }
    }

    void Update()
    {
        BaslangictaAcikElAyarla();

        if (islekTaslariIsaretle)
            IslekTaslariGuncelle();
        else
            IsaretleriTemizle();
    }

    void BaslangictaAcikElAyarla()
    {
        if (!testIcinAcilmisSay) return;

        if (GameRules.Instance != null)
            GameRules.Instance.oyuncuActiMi = true;

        if (MasaYoneticisi.Instance != null)
            MasaYoneticisi.Instance.elAcildiMi = true;
    }

    void AlanlariTamamla()
    {
        if (islemeAlani == null)
        {
            if (MasaYoneticisi.Instance != null && MasaYoneticisi.Instance.ortaAlan != null)
                islemeAlani = MasaYoneticisi.Instance.ortaAlan;
            else
                islemeAlani = GameObject.Find("OrtaAlan")?.transform;
        }
    }

    public void MasadakiPerleriSenkronizeEt()
    {
        if (GameRules.Instance == null || GameRules.Instance.masadakiPerler == null)
            return;

        if (SeriAcici.Instance != null && SeriAcici.Instance.acilanPerler != null)
        {
            foreach (var per in SeriAcici.Instance.acilanPerler)
            {
                if (per == null || per.Count < 3) continue;
                bool zatenVar = GameRules.Instance.masadakiPerler.Exists(g => g != null && g.perTaslari == per);
                if (!zatenVar)
                    GameRules.Instance.PerGrubuKaydet(1, PerTuru.Seri, per, SeriAcici.Instance.acilanAlan);
            }
        }

        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftler != null)
        {
            foreach (var cift in CiftAcici.Instance.acilanCiftler)
            {
                if (cift == null || cift.Count < 2) continue;
                bool zatenVar = GameRules.Instance.masadakiPerler.Exists(g => g != null && g.perTaslari == cift);
                if (!zatenVar)
                    GameRules.Instance.PerGrubuKaydet(1, PerTuru.Cift, cift, CiftAcici.Instance.acilanCiftAlani);
            }
        }
    }

    public void IslekTaslariGuncelle()
    {
        IsaretleriTemizle();

        if (!islekTaslariIsaretle || MasaYoneticisi.Instance == null || GameRules.Instance == null)
            return;

        if (!GameRules.Instance.SiraBenimdeMi())
            return;

        bool tasCekildi = GameRules.Instance.oyuncuTasCekti || MasaYoneticisi.Instance.oyuncuTasCektiMi;
        if (!tasCekildi)
            return;

        MasadakiPerleriSenkronizeEt();

        bool acikMi = testIcinAcilmisSay || GameRules.Instance.oyuncuActiMi || MasaYoneticisi.Instance.elAcildiMi;
        if (!acikMi || GameRules.Instance.masadakiPerler.Count == 0)
            return;

        var eldekiTaslar = MasaYoneticisi.Instance.EldekiTaslariAl();
        foreach (var tas in eldekiTaslar)
        {
            if (tas == null || !tas.enabled || tas.atildi) continue;

            bool seriUygun = UygunGruplariBul(tas, PerTuru.Seri).Count > 0;
            bool ciftUygun = UygunGruplariBul(tas, PerTuru.Cift).Count > 0;

            if (seriUygun || ciftUygun)
                TasaIslekVurgusuKoy(tas, seriUygun, ciftUygun);
        }
    }

    void TasaIslekVurgusuKoy(Tile tas, bool seriUygun, bool ciftUygun)
    {
        if (tas == null) return;

        Color vurguRengi = (seriUygun && ciftUygun)
            ? hemIslekVurguRengi
            : (seriUygun ? seriIslekVurguRengi : ciftIslekVurguRengi);

        // Tasin pozisyonunu degistirmiyoruz ki titremesin
        Transform mevcut = tas.transform.Find("IslekVurgusu");
        GameObject vurguObj;

        if (mevcut != null)
        {
            vurguObj = mevcut.gameObject;
            vurguObj.SetActive(true);
            var img = vurguObj.GetComponent<Image>();
            if (img != null) img.color = vurguRengi;
        }
        else
        {
            vurguObj = new GameObject("IslekVurgusu", typeof(RectTransform), typeof(Image));
            vurguObj.transform.SetParent(tas.transform, false);

            var rt = vurguObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.14f, 0.14f);
            rt.anchorMax = new Vector2(0.86f, 0.28f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = vurguObj.GetComponent<Image>();
            img.color = vurguRengi;
            img.raycastTarget = false;
        }

        var txt = tas.GetComponentInChildren<TextMeshProUGUI>(true);
        if (txt != null)
        {
            vurguObj.transform.SetSiblingIndex(Mathf.Max(0, txt.transform.GetSiblingIndex()));
        }
        else
        {
            vurguObj.transform.SetAsFirstSibling();
        }

        if (!aktifVurgular.Contains(vurguObj))
            aktifVurgular.Add(vurguObj);
    }

    public void IsaretleriTemizle()
    {
        for (int i = aktifVurgular.Count - 1; i >= 0; i--)
        {
            if (aktifVurgular[i] != null)
                Destroy(aktifVurgular[i]);
        }
        aktifVurgular.Clear();
        kaldirilanTaslar.Clear();
    }

    Tile IlkUygunIslekTasiBul(PerTuru tur)
    {
        if (MasaYoneticisi.Instance == null || GameRules.Instance == null)
            return null;

        if (!OyuncuIslemiKontrolEt(null, null, islekAramaModu: true))
            return null;

        var eldekiTaslar = MasaYoneticisi.Instance.EldekiTaslariAl();
        foreach (var tas in eldekiTaslar)
        {
            if (tas == null || !tas.enabled || tas.atildi) continue;
            if (UygunGruplariBul(tas, tur).Count > 0)
                return tas;
        }

        return null;
    }

    public void TasiSec(Tile tas)
    {
        seciliOyuncuTasi = tas;
        if (tas != null)
            Debug.Log($"[SECILI TAS] Renk: {tas.renk}, Sayi: {tas.sayi}");
    }

    public void SeciliIsle()
    {
        Tile hedefTas = seciliOyuncuTasi;
        if (hedefTas == null || !OyuncuIslemiKontrolEt(hedefTas, null, islekAramaModu: true))
        {
            hedefTas = IlkUygunIslekTasiBul(PerTuru.Seri) ?? IlkUygunIslekTasiBul(PerTuru.Cift);
        }

        if (hedefTas == null)
        {
            Debug.LogWarning("Elinde islenebilecek uygun bir tas bulunamadi.");
            return;
        }

        OyuncuHerhangiTureIsle(hedefTas);
    }

    public void SeriIsleButonuTiklandi()
    {
        Tile hedefTas = seciliOyuncuTasi;
        if (hedefTas == null || !hedefTas.enabled || hedefTas.atildi || UygunGruplariBul(hedefTas, PerTuru.Seri).Count == 0)
        {
            hedefTas = IlkUygunIslekTasiBul(PerTuru.Seri);
        }

        if (hedefTas == null)
        {
            Debug.LogWarning("Elinde seri grubuna islenebilecek uygun bir tas yok!");
            return;
        }

        if (!OyuncuIslemiKontrolEt(hedefTas, PerTuru.Seri))
            return;

        bool islendi = TasiTureGoreIsle(hedefTas, PerTuru.Seri, 0);
        if (islendi)
        {
            if (seciliOyuncuTasi == hedefTas)
                seciliOyuncuTasi = null;
            IslekTaslariGuncelle();
        }
    }

    public void CiftIsleButonuTiklandi()
    {
        Tile hedefTas = seciliOyuncuTasi;
        if (hedefTas == null || !hedefTas.enabled || hedefTas.atildi || UygunGruplariBul(hedefTas, PerTuru.Cift).Count == 0)
        {
            hedefTas = IlkUygunIslekTasiBul(PerTuru.Cift);
        }

        if (hedefTas == null)
        {
            Debug.LogWarning("Elinde cift grubuna islenebilecek uygun bir tas yok!");
            return;
        }

        if (!OyuncuIslemiKontrolEt(hedefTas, PerTuru.Cift))
            return;

        bool islendi = CiftGrubunuMasayaIsle(hedefTas, 0);
        if (islendi)
        {
            if (seciliOyuncuTasi == hedefTas)
                seciliOyuncuTasi = null;
            IslekTaslariGuncelle();
        }
    }

    public bool CiftGrubunuMasayaIsle(Tile anaTas, int oyuncuIndex)
    {
        if (anaTas == null || MasaYoneticisi.Instance == null || GameRules.Instance == null)
            return false;

        int okeySayi = MasaYoneticisi.Instance.okeySayi;
        int okeyRenk = MasaYoneticisi.Instance.okeyRenk;

        Tile eslenik = null;
        foreach (var t in MasaYoneticisi.Instance.EldekiTaslariAl())
        {
            if (t == null || t == anaTas || !t.enabled || t.atildi) continue;
            if (t.sayi == anaTas.sayi && t.renk == anaTas.renk)
            {
                eslenik = t;
                break;
            }
        }

        List<Tile> ciftTaslari = new List<Tile> { anaTas };
        if (eslenik != null)
            ciftTaslari.Add(eslenik);

        int puan;
        if (ciftTaslari.Count < 2 && !PerDogrulayici.JokerMi(anaTas, okeySayi, okeyRenk))
        {
            Debug.LogWarning("Cift islemek icin elinde ayni sayi ve renkte 2 tas (veya okey) olmali!");
            return false;
        }

        if (ciftTaslari.Count == 2 && !PerDogrulayici.CiftMi(ciftTaslari, okeySayi, okeyRenk, out puan))
            return false;

        foreach (var t in ciftTaslari)
        {
            Transform vurgu = t.transform.Find("IslekVurgusu");
            if (vurgu != null) Destroy(vurgu.gameObject);
            kaldirilanTaslar.Remove(t);

            t.slotParent = null;
            t.atildi = false;
        }

        Transform hedefAlan = CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftAlani != null
            ? CiftAcici.Instance.acilanCiftAlani
            : islemeAlani;

        if (CiftAcici.Instance != null)
        {
            CiftAcici.Instance.acilanCiftler.Add(ciftTaslari);
            CiftAcici.Instance.TumAcilanCiftleriHizala();
        }

        GameRules.Instance.PerGrubuKaydet(oyuncuIndex, PerTuru.Cift, ciftTaslari, hedefAlan);

        if (oyuncuIndex == 0)
            GameRules.Instance.oyuncuActiMi = true;

        Debug.Log($"[CIFT ISLENDI] Oyuncu {oyuncuIndex} -> {ciftTaslari.Count} taslik cift grubu isledi: Renk {anaTas.renk}, Sayi {anaTas.sayi}");
        return true;
    }

    public bool MasayaBirakildigindaIsle(Tile tas, Vector2 ekranPozisyonu, Camera kam = null)
    {
        if (tas == null) return false;
        AlanlariTamamla();

        bool seriAlaninda = false;
        bool ciftAlaninda = false;
        bool ortaAlaninda = false;

        if (SeriAcici.Instance != null && SeriAcici.Instance.acilanAlan != null)
        {
            RectTransform seriRect = SeriAcici.Instance.acilanAlan.GetComponent<RectTransform>();
            if (seriRect != null && RectTransformUtility.RectangleContainsScreenPoint(seriRect, ekranPozisyonu, kam))
                seriAlaninda = true;
        }

        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftAlani != null)
        {
            RectTransform ciftRect = CiftAcici.Instance.acilanCiftAlani.GetComponent<RectTransform>();
            if (ciftRect != null && RectTransformUtility.RectangleContainsScreenPoint(ciftRect, ekranPozisyonu, kam))
                ciftAlaninda = true;
        }

        if (islemeAlani != null)
        {
            RectTransform alanRect = islemeAlani.GetComponent<RectTransform>();
            if (alanRect != null && RectTransformUtility.RectangleContainsScreenPoint(alanRect, ekranPozisyonu, kam))
                ortaAlaninda = true;
        }

        if (!seriAlaninda && !ciftAlaninda && !ortaAlaninda)
            return false;

        if (ciftAlaninda && !seriAlaninda)
        {
            if (!OyuncuIslemiKontrolEt(tas, PerTuru.Cift)) return false;
            bool sonuc = CiftGrubunuMasayaIsle(tas, 0);
            if (sonuc) { if (seciliOyuncuTasi == tas) seciliOyuncuTasi = null; IslekTaslariGuncelle(); }
            return sonuc;
        }

        if (seriAlaninda && !ciftAlaninda)
        {
            if (!OyuncuIslemiKontrolEt(tas, PerTuru.Seri)) return false;
            bool sonuc = TasiTureGoreIsle(tas, PerTuru.Seri, 0);
            if (sonuc) { if (seciliOyuncuTasi == tas) seciliOyuncuTasi = null; IslekTaslariGuncelle(); }
            return sonuc;
        }

        return OyuncuHerhangiTureIsle(tas);
    }

    bool OyuncuIslemiKontrolEt(Tile tas, PerTuru? beklenenTur, bool islekAramaModu = false)
    {
        if (GameRules.Instance == null || MasaYoneticisi.Instance == null)
            return false;

        if (!islekAramaModu && tas == null)
            return false;

        if (!GameRules.Instance.SiraBenimdeMi())
        {
            if (!islekAramaModu)
                Debug.LogWarning("Sira sende degil, isleme yapamazsin.");
            return false;
        }

        if (!GameRules.Instance.oyuncuTasCekti && !MasaYoneticisi.Instance.oyuncuTasCektiMi)
        {
            if (!islekAramaModu)
                Debug.LogWarning("Once yerden veya yandan tas cekmelisin.");
            return false;
        }

        if (testIcinAcilmisSay)
            GameRules.Instance.oyuncuActiMi = true;

        bool acikMi = GameRules.Instance.oyuncuActiMi || MasaYoneticisi.Instance.elAcildiMi;
        if (!acikMi)
        {
            if (!islekAramaModu)
                Debug.LogWarning("Isleme yapmak icin once elini (101) acmalisin!");
            return false;
        }

        MasadakiPerleriSenkronizeEt();

        bool acilanCiftListesindeVar = CiftAcici.Instance != null &&
            CiftAcici.Instance.acilanCiftler != null &&
            CiftAcici.Instance.acilanCiftler.Count > 0;

        if (GameRules.Instance.masadakiPerler.Count == 0 && !acilanCiftListesindeVar)
        {
            if (!islekAramaModu)
                Debug.LogWarning("Masada islenebilecek acik bir per yok.");
            return false;
        }

        if (!islekAramaModu && tas != null && beklenenTur.HasValue)
        {
            var uygunlar = UygunGruplariBul(tas, beklenenTur.Value);
            if (uygunlar.Count == 0)
            {
                Debug.LogWarning($"Bu tas ({tas.renk} - {tas.sayi}) masadaki hicbir {beklenenTur.Value} grubuna islenemez.");
                return false;
            }
        }

        return true;
    }

    bool OyuncuHerhangiTureIsle(Tile tas)
    {
        if (!OyuncuIslemiKontrolEt(tas, null))
            return false;

        bool islendi = TasiTureGoreIsle(tas, PerTuru.Seri, 0);
        if (!islendi)
            islendi = CiftGrubunuMasayaIsle(tas, 0);

        if (islendi)
        {
            if (seciliOyuncuTasi == tas)
                seciliOyuncuTasi = null;
            IslekTaslariGuncelle();
        }

        return islendi;
    }

    public List<MasadakiPerGrup> UygunGruplariBul(Tile tas, PerTuru? turFiltresi = null)
    {
        var sonuc = new List<MasadakiPerGrup>();
        if (tas == null || GameRules.Instance == null || MasaYoneticisi.Instance == null)
            return sonuc;

        MasadakiPerleriSenkronizeEt();

        int okeySayi = MasaYoneticisi.Instance.okeySayi;
        int okeyRenk = MasaYoneticisi.Instance.okeyRenk;

        bool acilanCiftListesindeVar = CiftAcici.Instance != null &&
            CiftAcici.Instance.acilanCiftler != null &&
            CiftAcici.Instance.acilanCiftler.Count > 0;

        foreach (var grup in GameRules.Instance.masadakiPerler)
        {
            if (grup == null) continue;
            if (turFiltresi.HasValue && grup.tur != turFiltresi.Value) continue;

            if (PerDogrulayici.GrubaIslenebilirMi(grup, tas, okeySayi, okeyRenk))
                sonuc.Add(grup);
        }

        if (sonuc.Count == 0 && (!turFiltresi.HasValue || turFiltresi.Value == PerTuru.Cift) && acilanCiftListesindeVar)
        {
            var yedekCiftGrup = new MasadakiPerGrup
            {
                tur = PerTuru.Cift,
                perTaslari = CiftAcici.Instance.acilanCiftler[0],
                grupContainer = CiftAcici.Instance.acilanCiftAlani
            };

            if (PerDogrulayici.GrubaIslenebilirMi(yedekCiftGrup, tas, okeySayi, okeyRenk))
                sonuc.Add(yedekCiftGrup);
        }

        return sonuc;
    }

    bool OkeyiYerindenAlVeTasiIsle(Tile tas, MasadakiPerGrup hedefGrup, int oyuncuIndex)
    {
        if (tas == null || hedefGrup == null || hedefGrup.perTaslari == null || MasaYoneticisi.Instance == null)
            return false;

        Tile masadakiOkey = PerDogrulayici.GruptakiOkeyiBul(hedefGrup, tas, MasaYoneticisi.Instance.okeySayi, MasaYoneticisi.Instance.okeyRenk);
        if (masadakiOkey == null) return false;

        Transform hedefSlot = tas.slotParent;
        if (hedefSlot == null && oyuncuIndex == 0 && MasaYoneticisi.Instance.slotlar != null)
        {
            foreach (var s in MasaYoneticisi.Instance.slotlar)
            {
                if (s != null && s.childCount == 0) { hedefSlot = s; break; }
            }
        }
        if (hedefSlot == null) return false;

        int okeyIndex = hedefGrup.perTaslari.IndexOf(masadakiOkey);
        if (okeyIndex < 0) return false;

        hedefGrup.perTaslari[okeyIndex] = tas;
        if (okeyIndex < hedefGrup.sayilar.Count) hedefGrup.sayilar[okeyIndex] = tas.sayi;
        if (okeyIndex < hedefGrup.renkler.Count) hedefGrup.renkler[okeyIndex] = tas.renk;

        tas.slotParent = null;
        tas.atildi = false;

        masadakiOkey.transform.SetParent(hedefSlot, false);
        masadakiOkey.slotParent = hedefSlot;
        masadakiOkey.atildi = false;

        var okeyRt = masadakiOkey.GetComponent<RectTransform>();
        if (okeyRt != null)
        {
            okeyRt.anchorMin = okeyRt.anchorMax = okeyRt.pivot = new Vector2(0.5f, 0.5f);
            okeyRt.anchoredPosition = Vector2.zero;
            okeyRt.localScale = Vector3.one;
            okeyRt.localRotation = Quaternion.identity;
            okeyRt.sizeDelta = masadakiOkey.istakaTasBoyutu;
        }

        var okeyCg = masadakiOkey.GetComponent<CanvasGroup>();
        if (okeyCg != null) { okeyCg.blocksRaycasts = true; okeyCg.interactable = true; okeyCg.alpha = 1f; }

        var okeyImg = masadakiOkey.GetComponent<Image>();
        if (okeyImg != null) { okeyImg.enabled = true; okeyImg.raycastTarget = true; }

        if (hedefGrup.tur == PerTuru.Seri && SeriAcici.Instance != null)
            SeriAcici.Instance.TumAcilanPerleriHizala();
        else if (hedefGrup.tur == PerTuru.Cift && CiftAcici.Instance != null)
            CiftAcici.Instance.TumAcilanCiftleriHizala();

        if (oyuncuIndex == 0 && GameRules.Instance != null)
            GameRules.Instance.oyuncuActiMi = true;

        Debug.Log($"[OKEY ALINDI] Oyuncu {oyuncuIndex} masadaki okeyi alip yerine {tas.renk}-{tas.sayi} isledi.");
        return true;
    }

    public bool TasiGrubaIsle(Tile tas, MasadakiPerGrup hedefGrup, int oyuncuIndex = 0)
    {
        if (tas == null || hedefGrup == null || GameRules.Instance == null || MasaYoneticisi.Instance == null)
            return false;

        int okeySayi = MasaYoneticisi.Instance.okeySayi;
        int okeyRenk = MasaYoneticisi.Instance.okeyRenk;

        if (OkeyiYerindenAlVeTasiIsle(tas, hedefGrup, oyuncuIndex))
            return true;

        if (!PerDogrulayici.GrubaIslenebilirMi(hedefGrup, tas, okeySayi, okeyRenk))
        {
            Debug.LogWarning($"Bu tas ({tas.renk} - {tas.sayi}) secilen {hedefGrup.tur} grubuna islenemez.");
            return false;
        }

        Transform vurgu = tas.transform.Find("IslekVurgusu");
        if (vurgu != null) Destroy(vurgu.gameObject);
        kaldirilanTaslar.Remove(tas);

        tas.slotParent = null;
        tas.atildi = false;

        hedefGrup.sayilar.Add(tas.sayi);
        hedefGrup.renkler.Add(tas.renk);
        if (hedefGrup.perTaslari != null)
            hedefGrup.perTaslari.Add(tas);

        if (hedefGrup.tur == PerTuru.Seri && SeriAcici.Instance != null)
        {
            if (hedefGrup.perTaslari != null && hedefGrup.perTaslari.Count > 1)
            {
                bool ayniSayiGrubu = hedefGrup.sayilar.Count > 1 &&
                    hedefGrup.sayilar.TrueForAll(s => s == hedefGrup.sayilar[0]);

                if (!ayniSayiGrubu)
                {
                    hedefGrup.perTaslari.Sort((a, b) =>
                    {
                        if (a == null && b == null) return 0;
                        if (a == null) return 1;
                        if (b == null) return -1;
                        return a.sayi.CompareTo(b.sayi);
                    });

                    hedefGrup.sayilar.Clear();
                    hedefGrup.renkler.Clear();
                    foreach (var pTas in hedefGrup.perTaslari)
                    {
                        if (pTas == null) continue;
                        hedefGrup.sayilar.Add(pTas.sayi);
                        hedefGrup.renkler.Add(pTas.renk);
                    }
                }
            }

            SeriAcici.Instance.TumAcilanPerleriHizala();
        }
        else if (hedefGrup.tur == PerTuru.Cift && CiftAcici.Instance != null)
        {
            CiftAcici.Instance.TumAcilanCiftleriHizala();
        }
        else
        {
            AlanlariTamamla();
            if (hedefGrup.grupContainer == null)
                hedefGrup.grupContainer = YeniGrupContainerOlustur(GameRules.Instance.masadakiPerler.IndexOf(hedefGrup));

            tas.transform.SetParent(hedefGrup.grupContainer, false);
            tas.transform.localScale = Vector3.one * 0.75f;
            GrupTaslariniDiz(hedefGrup.grupContainer);
        }

        if (oyuncuIndex == 0)
            GameRules.Instance.oyuncuActiMi = true;

        Debug.Log($"[ISLENDI] Oyuncu {oyuncuIndex} -> {hedefGrup.tur} grubuna tas isledi: Renk {tas.renk}, Sayi {tas.sayi}");
        return true;
    }

    public bool TasiTureGoreIsle(Tile tas, PerTuru tur, int oyuncuIndex = 0)
    {
        var uygunGruplar = UygunGruplariBul(tas, tur);
        if (uygunGruplar.Count == 0) return false;
        return TasiGrubaIsle(tas, uygunGruplar[0], oyuncuIndex);
    }

    Transform YeniGrupContainerOlustur(int grupIndex)
    {
        Transform parent = islemeAlani != null ? islemeAlani : transform;
        int index = Mathf.Max(0, grupIndex);

        var obj = new GameObject($"AcikGrup_{index}", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        var rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);

        int satir = index / 2;
        int sutun = index % 2;
        float xOffset = (sutun == 0) ? -220f : 220f;
        float yOffset = 80f - satir * grupSatirAraligi;
        rt.anchoredPosition = new Vector2(xOffset, yOffset);
        rt.sizeDelta = new Vector2(400f, tasYukseklik);

        return obj.transform;
    }

    public void GrupTaslariniDiz(Transform container)
    {
        if (container == null) return;

        int adet = container.childCount;
        float toplamGenislik = (adet - 1) * tasAraligi;
        float baslangicX = -toplamGenislik * 0.5f;

        for (int i = 0; i < adet; i++)
        {
            Transform child = container.GetChild(i);
            var rt = child.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(baslangicX + i * tasAraligi, 0f);
                rt.sizeDelta = new Vector2(tasGenislik, tasYukseklik);
            }
        }
    }
}