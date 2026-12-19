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

    [Header("Surukleme Per Vurgusu")]
    public float hedefPerBuyutmeCarpani = 1.12f;

    [Header("Islek Tas Gostergesi (Yuvarlak - Tam Ortada En Altta)")]
    public bool islekTaslariIsaretle = true;
    public bool islekSiraBagimsizGoster = true;
    public float islekYukariKayma = 0f;
    public Color seriIslekVurguRengi = new Color(1.00f, 0.52f, 0.05f, 0.85f);
    public Color ciftIslekVurguRengi = new Color(1.00f, 0.65f, 0.10f, 0.85f);
    public Color hemIslekVurguRengi = new Color(1.00f, 0.42f, 0.00f, 0.92f);

    [Header("Oyuncu Isleme Durumu")]
    public Tile seciliOyuncuTasi;
    public bool testIcinAcilmisSay = false;

    private readonly List<GameObject> aktifVurgular = new List<GameObject>();
    private readonly Dictionary<Tile, float> kaldirilanTaslar = new Dictionary<Tile, float>();
    private float sonKontrolZamani = 0f;
    private int sonMasadakiPerSayisi = -1;

    private int sonIslemeSirasi = -1;
    private int buTurIslenenCiftSayisi = 0;
    private readonly Dictionary<MasadakiPerGrup, int> buTurSeriPerIslenenTas = new Dictionary<MasadakiPerGrup, int>();
    private readonly Dictionary<MasadakiPerGrup, int> gruptaIslenenOkeyAdayiSayisi = new Dictionary<MasadakiPerGrup, int>();

    private MasadakiPerGrup aktifHedefSeriPer;
    private readonly List<Tile> vurgulanmisPerTaslari = new List<Tile>();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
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
        DisaridanIslekYenile();
    }

    void TurSayaclariniKontrolEt()
    {
        int aktifSira = GameRules.Instance != null ? GameRules.Instance.GetSira() : 0;
        if (aktifSira != sonIslemeSirasi)
        {
            sonIslemeSirasi = aktifSira;
            buTurIslenenCiftSayisi = 0;
            buTurSeriPerIslenenTas.Clear();
            gruptaIslenenOkeyAdayiSayisi.Clear();
            HedefSeriPerVurgusunuTemizle();
            if (MasadakiOkeyAlmaKontrolu.Instance != null)
                MasadakiOkeyAlmaKontrolu.Instance.HamleKayitlariniSifirla(aktifSira);
        }
    }

    void ButonlariBagla()
    {
        var seriBtnObj = GameObject.Find("Btn_SeriIsle");
        if (seriBtnObj != null) { var sBtn = seriBtnObj.GetComponent<Button>(); if (sBtn != null) { sBtn.onClick.RemoveAllListeners(); sBtn.onClick.AddListener(SeriIsleButonuTiklandi); } }
        var ciftBtnObj = GameObject.Find("Btn_CiftIsle");
        if (ciftBtnObj != null) { var cBtn = ciftBtnObj.GetComponent<Button>(); if (cBtn != null) { cBtn.onClick.RemoveAllListeners(); cBtn.onClick.AddListener(CiftIsleButonuTiklandi); } }
    }

    void Update()
    {
        TurSayaclariniKontrolEt();
        BaslangictaAcikElAyarla();

        int mevcutPerSayisi = (GameRules.Instance != null && GameRules.Instance.masadakiPerler != null)
            ? GameRules.Instance.masadakiPerler.Count
            : 0;

        if (mevcutPerSayisi != sonMasadakiPerSayisi)
        {
            sonMasadakiPerSayisi = mevcutPerSayisi;
            DisaridanIslekYenile();
            return;
        }

        if (Time.time - sonKontrolZamani < 0.25f) return;
        sonKontrolZamani = Time.time;
        if (islekTaslariIsaretle) IslekTaslariGuncelle(); else IsaretleriTemizle();
    }

    public void DisaridanIslekYenile()
    {
        sonKontrolZamani = Time.time;
        if (!islekTaslariIsaretle)
        {
            IsaretleriTemizle();
            return;
        }
        MasadakiPerleriSenkronizeEt();
        IslekTaslariGuncelle();
    }

    void BaslangictaAcikElAyarla()
    {
        if (!testIcinAcilmisSay) return;
        if (GameRules.Instance != null) GameRules.Instance.oyuncuActiMi = true;
        if (MasaYoneticisi.Instance != null) MasaYoneticisi.Instance.elAcildiMi = true;
    }

    void AlanlariTamamla()
    {
        if (islemeAlani == null)
        {
            if (MasaYoneticisi.Instance != null && MasaYoneticisi.Instance.ortaAlan != null) islemeAlani = MasaYoneticisi.Instance.ortaAlan;
            else islemeAlani = GameObject.Find("OrtaAlan")?.transform;
        }
    }

    public bool AyrilmisTasMi(Tile tas)
    {
        if (tas == null) return false;
        var rt = tas.GetComponent<RectTransform>();
        if (rt != null)
        {
            if (Mathf.Abs(rt.anchoredPosition.y) > 25f) return true;
            if (tas.slotParent != null && Vector2.Distance(rt.anchoredPosition, Vector2.zero) > 25f) return true;
        }
        return false;
    }

    bool GercekOkeyMi(Tile t)
    {
        if (t == null || t.sahteOkeyMi) return false;
        if (t.okeyMi) return true;
        if (MasaYoneticisi.Instance != null && MasaYoneticisi.Instance.okeySayi > 0 &&
            t.sayi == MasaYoneticisi.Instance.okeySayi && t.renk == MasaYoneticisi.Instance.okeyRenk)
            return true;
        return false;
    }

    bool OkeyAlimiIzniVarMi(Tile tas, MasadakiPerGrup grup)
    {
        if (tas == null || grup == null) return false;
        if (MasadakiOkeyAlmaKontrolu.Instance == null) return true;
        int aktifSira = GameRules.Instance != null ? GameRules.Instance.GetSira() : 0;
        return MasadakiOkeyAlmaKontrolu.Instance.OkeyAlimiSerbestMi(tas, grup, aktifSira, gruptaOkeyVar: true);
    }

    bool OkeyAlimiMumkunMu(Tile tas, MasadakiPerGrup grup)
    {
        if (tas == null || grup == null || MasaYoneticisi.Instance == null) return false;
        int okeySayi = MasaYoneticisi.Instance.okeySayi;
        int okeyRenk = MasaYoneticisi.Instance.okeyRenk;
        Tile okeyVar = PerDogrulayici.GruptakiOkeyiBul(grup, tas, okeySayi, okeyRenk);
        if (okeyVar == null || !GercekOkeyMi(okeyVar)) return false;
        if (!OkeyAlimiIzniVarMi(tas, grup)) return false;

        if (grup.perTaslari == null) return false;
        int okeyIdx = grup.perTaslari.IndexOf(okeyVar);
        if (okeyIdx < 0) return false;

        List<Tile> gecici = new List<Tile>(grup.perTaslari);
        gecici[okeyIdx] = tas;
        int puan;
        if (grup.tur == PerTuru.Seri) return PerDogrulayici.SeriMi(gecici, okeySayi, okeyRenk, out puan);
        if (grup.tur == PerTuru.Cift) return PerDogrulayici.CiftMi(gecici, okeySayi, okeyRenk, out puan);
        return false;
    }

    void TasiHamleyeKaydet(Tile tas)
    {
        if (tas == null || MasadakiOkeyAlmaKontrolu.Instance == null) return;
        int aktifSira = GameRules.Instance != null ? GameRules.Instance.GetSira() : 0;
        MasadakiOkeyAlmaKontrolu.Instance.TasiHamleyeKaydet(tas, aktifSira);
    }

    void TasiEskiGruplardanCikar(Tile tas)
    {
        if (tas == null) return;

        if (SeriAcici.Instance != null && SeriAcici.Instance.acilanPerler != null)
        {
            foreach (var per in SeriAcici.Instance.acilanPerler)
                per?.RemoveAll(t => t == tas);
            SeriAcici.Instance.acilanPerler.RemoveAll(p => p == null || p.Count == 0);
        }

        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftler != null)
        {
            foreach (var cift in CiftAcici.Instance.acilanCiftler)
                cift?.RemoveAll(t => t == tas);
            CiftAcici.Instance.acilanCiftler.RemoveAll(c => c == null || c.Count == 0);
        }

        if (GameRules.Instance != null && GameRules.Instance.masadakiPerler != null)
        {
            foreach (var grup in GameRules.Instance.masadakiPerler)
            {
                if (grup == null || grup.perTaslari == null) continue;
                for (int i = grup.perTaslari.Count - 1; i >= 0; i--)
                {
                    if (grup.perTaslari[i] == tas)
                    {
                        grup.perTaslari.RemoveAt(i);
                        if (i < grup.sayilar.Count) grup.sayilar.RemoveAt(i);
                        if (i < grup.renkler.Count) grup.renkler.RemoveAt(i);
                    }
                }
            }
            GameRules.Instance.masadakiPerler.RemoveAll(g => g == null || g.perTaslari == null || g.perTaslari.Count == 0);
        }
    }

    void OkeyGorunumunuTemizleVeAyarla(Tile okey)
    {
        if (okey == null) return;
        okey.tersDonmusMu = false;
        okey.atildi = false;
        okey.IslekIsaretiniGoster(false);

        var kapali = okey.GetComponent<OkeyKapali>();
        if (kapali != null) Destroy(kapali);

        var yazi = okey.GetComponentInChildren<TextMeshProUGUI>(true);
        if (yazi != null)
        {
            yazi.gameObject.SetActive(true);
            yazi.enabled = true;
        }

        okey.RengiGuncelle();
        var img = okey.GetComponent<Image>();
        if (img != null && !okey.sahteOkeyMi)
            img.color = Color.white;
    }

    Transform IstakadaBosSlotBul(Tile gelenTas)
    {
        if (MasaYoneticisi.Instance == null || MasaYoneticisi.Instance.slotlar == null) return null;

        if (gelenTas != null && gelenTas.slotParent != null &&
            gelenTas.slotParent.childCount == 0 &&
            MasaYoneticisi.Instance.slotlar.Contains(gelenTas.slotParent))
        {
            return gelenTas.slotParent;
        }

        foreach (var s in MasaYoneticisi.Instance.slotlar)
        {
            if (s != null && s.childCount == 0)
                return s;
        }

        return null;
    }

    public void MasadakiPerleriSenkronizeEt()
    {
        if (GameRules.Instance == null || GameRules.Instance.masadakiPerler == null) return;
        GameRules.Instance.masadakiPerler.RemoveAll(g => g == null || g.perTaslari == null || g.perTaslari.Count == 0);

        if (SeriAcici.Instance != null && SeriAcici.Instance.acilanPerler != null)
        {
            foreach (var per in SeriAcici.Instance.acilanPerler)
            {
                if (per == null || per.Count < 3) continue;
                bool zatenVar = GameRules.Instance.masadakiPerler.Exists(g => g != null && g.perTaslari == per);
                if (!zatenVar) GameRules.Instance.PerGrubuKaydet(1, PerTuru.Seri, per, SeriAcici.Instance.acilanAlan);
            }
        }
        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftler != null)
        {
            foreach (var cift in CiftAcici.Instance.acilanCiftler)
            {
                if (cift == null || cift.Count < 2) continue;
                bool zatenVar = GameRules.Instance.masadakiPerler.Exists(g => g != null && g.perTaslari == cift);
                if (!zatenVar) GameRules.Instance.PerGrubuKaydet(1, PerTuru.Cift, cift, CiftAcici.Instance.acilanCiftAlani);
            }
        }
    }

    public void HedefSeriPerVurgusunuTemizle()
    {
        foreach (var t in vurgulanmisPerTaslari)
        {
            if (t != null) t.transform.localScale = Vector3.one;
        }
        vurgulanmisPerTaslari.Clear();
        aktifHedefSeriPer = null;
    }

    public MasadakiPerGrup HedefSeriPeriniBul(Tile tas, Vector2 ekranPozisyonu, Camera kam = null)
    {
        if (GameRules.Instance == null || GameRules.Instance.masadakiPerler == null) return null;
        MasadakiPerGrup enYakinGrup = null;
        float enKucukMesafe = float.MaxValue;

        foreach (var grup in GameRules.Instance.masadakiPerler)
        {
            if (grup == null || grup.tur != PerTuru.Seri || grup.perTaslari == null || grup.perTaslari.Count == 0) continue;

            bool icinde = false;
            float merkezX = 0f, merkezY = 0f;
            int gecerliSayi = 0;

            foreach (var pTas in grup.perTaslari)
            {
                if (pTas == null) continue;
                var rt = pTas.GetComponent<RectTransform>();
                if (rt == null) continue;

                if (RectTransformUtility.RectangleContainsScreenPoint(rt, ekranPozisyonu, kam))
                    icinde = true;

                Vector2 sp = RectTransformUtility.WorldToScreenPoint(kam, rt.position);
                merkezX += sp.x;
                merkezY += sp.y;
                gecerliSayi++;
            }

            if (gecerliSayi == 0) continue;
            merkezX /= gecerliSayi;
            merkezY /= gecerliSayi;

            float dikeyFark = Mathf.Abs(ekranPozisyonu.y - merkezY);
            float yatayYarimGenislik = Mathf.Max(110f, gecerliSayi * 28f);
            float yatayFark = Mathf.Abs(ekranPozisyonu.x - merkezX);

            if (icinde || (dikeyFark <= 38f && yatayFark <= yatayYarimGenislik))
            {
                float mesafe = Vector2.Distance(ekranPozisyonu, new Vector2(merkezX, merkezY));
                if (mesafe < enKucukMesafe)
                {
                    enKucukMesafe = mesafe;
                    enYakinGrup = grup;
                }
            }
        }

        return enYakinGrup;
    }

    public void SuruklemePerVurgusunuGuncelle(Tile suruklenenTas, Vector2 ekranPozisyonu, Camera kam = null)
    {
        MasadakiPerGrup hedef = HedefSeriPeriniBul(suruklenenTas, ekranPozisyonu, kam);
        if (hedef == aktifHedefSeriPer) return;

        HedefSeriPerVurgusunuTemizle();
        aktifHedefSeriPer = hedef;
        if (aktifHedefSeriPer == null || aktifHedefSeriPer.perTaslari == null) return;

        foreach (var pTas in aktifHedefSeriPer.perTaslari)
        {
            if (pTas == null) continue;
            pTas.transform.localScale = Vector3.one * hedefPerBuyutmeCarpani;
            vurgulanmisPerTaslari.Add(pTas);
        }
    }

    bool MasadaAcikTasMi(Tile tas)
    {
        if (tas == null) return false;
        if (SeriAcici.Instance != null && SeriAcici.Instance.acilanPerler != null)
        {
            foreach (var per in SeriAcici.Instance.acilanPerler)
                if (per != null && per.Contains(tas)) return true;
        }
        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftler != null)
        {
            foreach (var cift in CiftAcici.Instance.acilanCiftler)
                if (cift != null && cift.Contains(tas)) return true;
        }
        return false;
    }

    public bool MasadaAcikCiftVarMi()
    {
        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftler != null)
        {
            foreach (var cift in CiftAcici.Instance.acilanCiftler)
            {
                if (cift != null && cift.Count > 0)
                    return true;
            }
        }

        if (GameRules.Instance != null && GameRules.Instance.masadakiPerler != null)
        {
            foreach (var g in GameRules.Instance.masadakiPerler)
            {
                if (g != null && g.tur == PerTuru.Cift && g.perTaslari != null && g.perTaslari.Count > 0)
                    return true;
            }
        }

        return false;
    }

    public void IslekTaslariGuncelle()
    {
        IsaretleriTemizle();
        if (!islekTaslariIsaretle || MasaYoneticisi.Instance == null || GameRules.Instance == null) return;
        MasadakiPerleriSenkronizeEt();

        bool masadaPerVar = GameRules.Instance.masadakiPerler != null && GameRules.Instance.masadakiPerler.Count > 0;
        bool masadaCiftVar = MasadaAcikCiftVarMi();
        if (!masadaPerVar && !masadaCiftVar) return;

        var eldekiTaslar = MasaYoneticisi.Instance.EldekiTaslariAl();
        foreach (var tas in eldekiTaslar)
        {
            if (tas == null || !tas.enabled || tas.atildi || AyrilmisTasMi(tas) || MasadaAcikTasMi(tas)) continue;
            bool seriUygun = UygunGruplariBul(tas, PerTuru.Seri).Count > 0;
            bool ciftUygun = masadaCiftVar && (UygunGruplariBul(tas, PerTuru.Cift).Count > 0 || MasadakiOkeyliCifteUygunMu(tas));
            if (seriUygun || ciftUygun) TasaIslekVurgusuKoy(tas, seriUygun, ciftUygun);
        }
    }

    bool MasadakiOkeyliCifteUygunMu(Tile tas)
    {
        if (!MasadaAcikCiftVarMi()) return false;
        if (tas == null || GercekOkeyMi(tas) || tas.sahteOkeyMi) return false;
        if (CiftAcici.Instance == null || CiftAcici.Instance.acilanCiftler == null) return false;

        foreach (var cift in CiftAcici.Instance.acilanCiftler)
        {
            if (cift == null || cift.Count < 2) continue;
            bool okeyVar = false;
            Tile normalTas = null;

            foreach (var t in cift)
            {
                if (t == null) continue;
                if (GercekOkeyMi(t)) okeyVar = true;
                else if (normalTas == null) normalTas = t;
            }

            if (okeyVar && normalTas != null &&
                normalTas.sayi == tas.sayi && normalTas.renk == tas.renk)
                return true;
        }
        return false;
    }

    void TasaIslekVurgusuKoy(Tile tas, bool seriUygun, bool ciftUygun)
    {
        if (tas == null || MasadaAcikTasMi(tas)) return;
        tas.IslekIsaretiniGoster(true);
        Transform eski = tas.transform.Find("IslekVurgusu");
        if (eski != null) Destroy(eski.gameObject);
    }

    public void IsaretleriTemizle()
    {
        for (int i = aktifVurgular.Count - 1; i >= 0; i--) if (aktifVurgular[i] != null) Destroy(aktifVurgular[i]);
        aktifVurgular.Clear(); kaldirilanTaslar.Clear();
        if (MasaYoneticisi.Instance != null)
        {
            foreach (var t in MasaYoneticisi.Instance.EldekiTaslariAl())
            {
                if (t != null) t.IslekIsaretiniGoster(false);
            }
        }
        if (SeriAcici.Instance != null && SeriAcici.Instance.acilanPerler != null)
        {
            foreach (var per in SeriAcici.Instance.acilanPerler)
            {
                if (per == null) continue;
                foreach (var t in per) if (t != null) t.IslekIsaretiniGoster(false);
            }
        }
        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftler != null)
        {
            foreach (var cift in CiftAcici.Instance.acilanCiftler)
            {
                if (cift == null) continue;
                foreach (var t in cift) if (t != null) t.IslekIsaretiniGoster(false);
            }
        }
    }

    Tile OkeyAlabilecekTasBul(PerTuru tur)
    {
        if (MasaYoneticisi.Instance == null || GameRules.Instance == null) return null;
        if (tur == PerTuru.Cift && !MasadaAcikCiftVarMi()) return null;
        if (!OyuncuIslemiKontrolEt(null, null, islekAramaModu: true)) return null;
        var eldekiTaslar = MasaYoneticisi.Instance.EldekiTaslariAl();
        foreach (var tas in eldekiTaslar)
        {
            if (tas == null || !tas.enabled || tas.atildi || AyrilmisTasMi(tas)) continue;
            var gruplar = UygunGruplariBul(tas, tur);
            foreach (var g in gruplar)
            {
                if (OkeyAlimiMumkunMu(tas, g)) return tas;
            }
        }
        return null;
    }

    Tile IlkUygunIslekTasiBul(PerTuru tur)
    {
        if (MasaYoneticisi.Instance == null || GameRules.Instance == null) return null;
        if (tur == PerTuru.Cift && !MasadaAcikCiftVarMi()) return null;
        if (!OyuncuIslemiKontrolEt(null, null, islekAramaModu: true)) return null;
        var eldekiTaslar = MasaYoneticisi.Instance.EldekiTaslariAl();
        foreach (var tas in eldekiTaslar)
        {
            if (tas == null || !tas.enabled || tas.atildi || AyrilmisTasMi(tas)) continue;
            if (UygunGruplariBul(tas, tur).Count > 0) return tas;
        }
        return null;
    }

    public void TasiSec(Tile tas)
    {
        if (tas != null && AyrilmisTasMi(tas)) return;
        seciliOyuncuTasi = tas;
        if (tas != null) Debug.Log($"[SECILI TAS] Renk: {tas.renk}, Sayi: {tas.sayi}");
    }

    public void SeciliIsle()
    {
        if (seciliOyuncuTasi != null && AyrilmisTasMi(seciliOyuncuTasi))
            seciliOyuncuTasi = null;

        Tile hedefTas = seciliOyuncuTasi;
        if (hedefTas == null || !OyuncuIslemiKontrolEt(hedefTas, null, islekAramaModu: true))
        {
            hedefTas = OkeyAlabilecekTasBul(PerTuru.Seri)
                ?? (MasadaAcikCiftVarMi() ? OkeyAlabilecekTasBul(PerTuru.Cift) : null)
                ?? IlkUygunIslekTasiBul(PerTuru.Seri)
                ?? (MasadaAcikCiftVarMi() ? IlkUygunIslekTasiBul(PerTuru.Cift) : null);
        }
        if (hedefTas == null) { Debug.LogWarning("Elinde islenebilecek uygun bir tas bulunamadi."); return; }
        OyuncuHerhangiTureIsle(hedefTas);
    }

    public void SeriIsleButonuTiklandi()
    {
        if (seciliOyuncuTasi != null && AyrilmisTasMi(seciliOyuncuTasi))
            seciliOyuncuTasi = null;

        Tile hedefTas = seciliOyuncuTasi;
        bool seciliOkeyAlirMi = hedefTas != null && hedefTas.enabled && !hedefTas.atildi && !AyrilmisTasMi(hedefTas) &&
            UygunGruplariBul(hedefTas, PerTuru.Seri).Exists(g => OkeyAlimiMumkunMu(hedefTas, g));

        if (!seciliOkeyAlirMi)
        {
            Tile okeyTasi = OkeyAlabilecekTasBul(PerTuru.Seri);
            if (okeyTasi != null)
            {
                hedefTas = okeyTasi;
            }
            else if (hedefTas == null || !hedefTas.enabled || hedefTas.atildi || AyrilmisTasMi(hedefTas) || UygunGruplariBul(hedefTas, PerTuru.Seri).Count == 0)
            {
                hedefTas = IlkUygunIslekTasiBul(PerTuru.Seri);
            }
        }

        if (hedefTas == null) { Debug.LogWarning("Elinde seri grubuna islenebilecek uygun bir tas yok!"); return; }
        if (!OyuncuIslemiKontrolEt(hedefTas, PerTuru.Seri)) return;
        bool islendi = TasiTureGoreIsle(hedefTas, PerTuru.Seri, 0);
        if (islendi) { if (seciliOyuncuTasi == hedefTas) seciliOyuncuTasi = null; IslekTaslariGuncelle(); }
    }

    public void CiftIsleButonuTiklandi()
    {
        if (!MasadaAcikCiftVarMi())
        {
            Debug.LogWarning("Masada acilmis bir cift yok; cift islenemez!");
            return;
        }

        if (seciliOyuncuTasi != null && AyrilmisTasMi(seciliOyuncuTasi))
            seciliOyuncuTasi = null;

        Tile hedefTas = seciliOyuncuTasi;
        if (hedefTas == null || !hedefTas.enabled || hedefTas.atildi || AyrilmisTasMi(hedefTas) || UygunGruplariBul(hedefTas, PerTuru.Cift).Count == 0)
        {
            hedefTas = IlkUygunIslekTasiBul(PerTuru.Cift);
        }
        if (hedefTas == null) { Debug.LogWarning("Elinde cift grubuna islenebilecek uygun bir tas yok!"); return; }
        if (!OyuncuIslemiKontrolEt(hedefTas, PerTuru.Cift)) return;
        bool islendi = CiftGrubunuMasayaIsle(hedefTas, 0);
        if (islendi) { if (seciliOyuncuTasi == hedefTas) seciliOyuncuTasi = null; IslekTaslariGuncelle(); }
    }

    bool OkeyliCiftteDegisimDene(Tile anaTas, int oyuncuIndex)
    {
        if (!MasadaAcikCiftVarMi()) return false;
        if (anaTas == null || CiftAcici.Instance == null || CiftAcici.Instance.acilanCiftler == null) return false;

        foreach (var cift in CiftAcici.Instance.acilanCiftler)
        {
            if (cift == null || cift.Count < 2) continue;
            bool okeyVar = false;
            Tile normalTas = null;
            foreach (var t in cift)
            {
                if (t == null) continue;
                if (GercekOkeyMi(t)) okeyVar = true;
                else if (normalTas == null) normalTas = t;
            }
            if (!okeyVar || normalTas == null) continue;
            if (anaTas.sayi != normalTas.sayi || anaTas.renk != normalTas.renk) continue;

            var okeyliGrup = new MasadakiPerGrup
            {
                tur = PerTuru.Cift,
                perTaslari = cift,
                grupContainer = CiftAcici.Instance.acilanCiftAlani
            };
            if (!OkeyAlimiIzniVarMi(anaTas, okeyliGrup)) continue;

            if (CiftAcici.Instance.CiftTasIsleVeOkeyAl(anaTas, cift))
            {
                if (oyuncuIndex == 0 && GameRules.Instance != null)
                {
                    GameRules.Instance.oyuncuActiMi = true;
                    MasaYoneticisi.Instance.elAcildiMi = true;
                }
                TasiHamleyeKaydet(anaTas);
                return true;
            }
        }
        return false;
    }

    public bool CiftIkiTasiMasayaIsle(Tile t1, Tile t2, int oyuncuIndex)
    {
        if (t1 == null || t2 == null || MasaYoneticisi.Instance == null || GameRules.Instance == null) return false;
        if (!MasadaAcikCiftVarMi())
        {
            Debug.LogWarning("Masada acilmis bir cift yok; cift islenemez!");
            return false;
        }
        if (oyuncuIndex == 0 && !OyuncuIslemiKontrolEt(t1, null, islekAramaModu: true)) return false;

        TurSayaclariniKontrolEt();
        if (buTurIslenenCiftSayisi >= 4)
        {
            Debug.LogWarning("Tek seferde (bir turda) en fazla 4 çift işlenebilir!");
            return false;
        }

        int okeySayi = MasaYoneticisi.Instance.okeySayi;
        int okeyRenk = MasaYoneticisi.Instance.okeyRenk;
        List<Tile> ciftTaslari = new List<Tile> { t1, t2 };
        int puan;
        if (!PerDogrulayici.CiftMi(ciftTaslari, okeySayi, okeyRenk, out puan))
        {
            Debug.LogWarning("Secilen 2 tas gecerli bir cift (veya 1 + Okey) olusturmuyor!");
            return false;
        }

        foreach (var t in ciftTaslari)
        {
            t.IslekIsaretiniGoster(false);
            TasiEskiGruplardanCikar(t);
            OkeyGorunumunuTemizleVeAyarla(t);
            Transform vurgu = t.transform.Find("IslekVurgusu");
            if (vurgu != null) Destroy(vurgu.gameObject);
            kaldirilanTaslar.Remove(t);
            t.slotParent = null;
            t.atildi = false;
        }

        if (YandanAlmaYoneticisi.Instance != null) YandanAlmaYoneticisi.Instance.GrupAcmaVeyaIslemedeKullanildi(ciftTaslari);
        Transform hedefAlan = CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftAlani != null ? CiftAcici.Instance.acilanCiftAlani : islemeAlani;
        if (CiftAcici.Instance != null)
        {
            CiftAcici.Instance.acilanCiftler.Add(ciftTaslari);
            CiftAcici.Instance.TumAcilanCiftleriHizala();
        }
        GameRules.Instance.PerGrubuKaydet(oyuncuIndex, PerTuru.Cift, ciftTaslari, hedefAlan);
        if (oyuncuIndex == 0) { GameRules.Instance.oyuncuActiMi = true; MasaYoneticisi.Instance.elAcildiMi = true; }

        TasiHamleyeKaydet(t1);
        TasiHamleyeKaydet(t2);
        buTurIslenenCiftSayisi++;
        DisaridanIslekYenile();
        Debug.Log($"[CIFT ISLENDI] Oyuncu {oyuncuIndex} -> {ciftTaslari.Count} taslik cift grubu masaya indi ({buTurIslenenCiftSayisi}/4).");
        return true;
    }

    public bool CiftGrubunuMasayaIsle(Tile anaTas, int oyuncuIndex)
    {
        if (anaTas == null || MasaYoneticisi.Instance == null || GameRules.Instance == null) return false;
        TurSayaclariniKontrolEt();

        if (!MasadaAcikCiftVarMi())
        {
            Debug.LogWarning("Masada acilmis bir cift yok; cift islenemez!");
            return false;
        }

        if (OkeyliCiftteDegisimDene(anaTas, oyuncuIndex))
            return true;

        if (buTurIslenenCiftSayisi >= 4)
        {
            Debug.LogWarning("Tek seferde (bir turda) en fazla 4 çift işlenebilir!");
            return false;
        }

        Tile eslenik = null;
        Tile eldekiOkey = null;
        foreach (var t in MasaYoneticisi.Instance.EldekiTaslariAl())
        {
            if (t == null || t == anaTas || !t.enabled || t.atildi) continue;
            if (!GercekOkeyMi(t) && t.sayi == anaTas.sayi && t.renk == anaTas.renk) { eslenik = t; break; }
            if (GercekOkeyMi(t) && eldekiOkey == null) eldekiOkey = t;
        }
        if (eslenik == null) eslenik = eldekiOkey;

        if (eslenik == null)
        {
            Debug.LogWarning("Cift islemek icin elinde ayni sayi ve renkte 2 tas (veya 1 tas + Okey) olmali!");
            return false;
        }

        return CiftIkiTasiMasayaIsle(anaTas, eslenik, oyuncuIndex);
    }

    public bool MasayaBirakildigindaIsle(Tile tas, Vector2 ekranPozisyonu, Camera kam = null)
    {
        if (tas == null) return false;
        AlanlariTamamla();
        HedefSeriPerVurgusunuTemizle();

        bool seriAlaninda = false;
        bool ciftAlaninda = false;
        bool ortaAlaninda = false;

        if (SeriAcici.Instance != null && SeriAcici.Instance.acilanAlan != null)
        {
            RectTransform seriRect = SeriAcici.Instance.acilanAlan.GetComponent<RectTransform>();
            if (seriRect != null && RectTransformUtility.RectangleContainsScreenPoint(seriRect, ekranPozisyonu, kam)) seriAlaninda = true;
        }
        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftAlani != null)
        {
            RectTransform ciftRect = CiftAcici.Instance.acilanCiftAlani.GetComponent<RectTransform>();
            if (ciftRect != null && RectTransformUtility.RectangleContainsScreenPoint(ciftRect, ekranPozisyonu, kam)) ciftAlaninda = true;
        }
        if (islemeAlani != null)
        {
            RectTransform alanRect = islemeAlani.GetComponent<RectTransform>();
            if (alanRect != null && RectTransformUtility.RectangleContainsScreenPoint(alanRect, ekranPozisyonu, kam)) ortaAlaninda = true;
        }
        if (!seriAlaninda && !ciftAlaninda && !ortaAlaninda) return false;

        if (!OyuncuIslemiKontrolEt(tas, null, islekAramaModu: false)) return false;

        if (ciftAlaninda && !seriAlaninda)
        {
            if (!MasadaAcikCiftVarMi())
            {
                Debug.LogWarning("Masada acilmis bir cift yok; cift islenemez!");
                return false;
            }

            if (CiftAcici.Instance != null && CiftAcici.Instance.ElleCiftIsle(tas, ekranPozisyonu, kam))
            {
                if (seciliOyuncuTasi == tas) seciliOyuncuTasi = null;
                DisaridanIslekYenile();
                return true;
            }

            if (OkeyliCiftteDegisimDene(tas, 0))
            {
                if (seciliOyuncuTasi == tas) seciliOyuncuTasi = null;
                DisaridanIslekYenile();
                return true;
            }

            bool sonuc = CiftGrubunuMasayaIsle(tas, 0);
            if (sonuc) { if (seciliOyuncuTasi == tas) seciliOyuncuTasi = null; DisaridanIslekYenile(); }
            return sonuc;
        }

        if (seriAlaninda && !ciftAlaninda)
        {
            if (!OyuncuIslemiKontrolEt(tas, PerTuru.Seri)) return false;
            bool sonuc = TasiTureGoreIsle(tas, PerTuru.Seri, 0);
            if (sonuc) { if (seciliOyuncuTasi == tas) seciliOyuncuTasi = null; DisaridanIslekYenile(); }
            return sonuc;
        }

        return OyuncuHerhangiTureIsle(tas);
    }

    bool OyuncuIslemiKontrolEt(Tile tas, PerTuru? beklenenTur, bool islekAramaModu = false)
    {
        if (GameRules.Instance == null || MasaYoneticisi.Instance == null) return false;
        if (!islekAramaModu && tas == null) return false;
        if (!GameRules.Instance.SiraBenimdeMi()) { if (!islekAramaModu) Debug.LogWarning("Sira sende degil, isleme yapamazsin."); return false; }
        if (!GameRules.Instance.oyuncuTasCekti && !MasaYoneticisi.Instance.oyuncuTasCektiMi) { if (!islekAramaModu) Debug.LogWarning("Once yerden veya yandan tas cekmelisin."); return false; }
        if (testIcinAcilmisSay) GameRules.Instance.oyuncuActiMi = true;
        bool acikMi = GameRules.Instance.oyuncuActiMi || MasaYoneticisi.Instance.elAcildiMi;
        if (!acikMi) { if (!islekAramaModu) Debug.LogWarning("Isleme yapmak icin once elini (101) acmalisin!"); return false; }
        MasadakiPerleriSenkronizeEt();
        bool acilanCiftListesindeVar = MasadaAcikCiftVarMi();
        if (GameRules.Instance.masadakiPerler.Count == 0 && !acilanCiftListesindeVar) { if (!islekAramaModu) Debug.LogWarning("Masada islenebilecek acik bir per yok."); return false; }
        if (beklenenTur == PerTuru.Cift && !acilanCiftListesindeVar) { if (!islekAramaModu) Debug.LogWarning("Masada acilmis bir cift yok; cift islenemez!"); return false; }
        if (!islekAramaModu && tas != null && beklenenTur.HasValue) { var uygunlar = UygunGruplariBul(tas, beklenenTur.Value); if (uygunlar.Count == 0) { Debug.LogWarning($"Bu tas ({tas.renk} - {tas.sayi}) masadaki hicbir {beklenenTur.Value} grubuna islenemez."); return false; } }
        return true;
    }

    bool OyuncuHerhangiTureIsle(Tile tas)
    {
        if (!OyuncuIslemiKontrolEt(tas, null, islekAramaModu: true)) return false;
        bool islendi = TasiTureGoreIsle(tas, PerTuru.Seri, 0);
        if (!islendi && MasadaAcikCiftVarMi()) islendi = CiftGrubunuMasayaIsle(tas, 0);
        if (islendi) { if (seciliOyuncuTasi == tas) seciliOyuncuTasi = null; DisaridanIslekYenile(); }
        return islendi;
    }

    bool SeriyeBuTurDahaFazlaIslenebilirMi(MasadakiPerGrup grup)
    {
        if (grup == null || grup.tur != PerTuru.Seri) return true;
        TurSayaclariniKontrolEt();
        buTurSeriPerIslenenTas.TryGetValue(grup, out int islenen);
        return islenen < 4;
    }

    public List<MasadakiPerGrup> UygunGruplariBul(Tile tas, PerTuru? turFiltresi = null)
    {
        var sonuc = new List<MasadakiPerGrup>();
        if (tas == null || GameRules.Instance == null || MasaYoneticisi.Instance == null) return sonuc;
        MasadakiPerleriSenkronizeEt();
        TurSayaclariniKontrolEt();
        int okeySayi = MasaYoneticisi.Instance.okeySayi; int okeyRenk = MasaYoneticisi.Instance.okeyRenk;
        bool acilanCiftListesindeVar = MasadaAcikCiftVarMi();
        foreach (var grup in GameRules.Instance.masadakiPerler)
        {
            if (grup == null) continue;
            if (turFiltresi.HasValue && grup.tur != turFiltresi.Value) continue;
            if (grup.tur == PerTuru.Cift && !acilanCiftListesindeVar) continue;
            if (!PerDogrulayici.GrubaIslenebilirMi(grup, tas, okeySayi, okeyRenk)) continue;

            bool gruptaOkeyAdayiVar = PerDogrulayici.GruptakiOkeyiBul(grup, tas, okeySayi, okeyRenk) != null;
            bool okeyAlimi = gruptaOkeyAdayiVar && OkeyAlimiIzniVarMi(tas, grup);
            if (!okeyAlimi && !SeriyeBuTurDahaFazlaIslenebilirMi(grup)) continue;

            sonuc.Add(grup);
        }
        if (sonuc.Count == 0 && (!turFiltresi.HasValue || turFiltresi.Value == PerTuru.Cift) && acilanCiftListesindeVar)
        {
            var yedekCiftGrup = new MasadakiPerGrup { tur = PerTuru.Cift, perTaslari = CiftAcici.Instance.acilanCiftler[0], grupContainer = CiftAcici.Instance.acilanCiftAlani };
            if (PerDogrulayici.GrubaIslenebilirMi(yedekCiftGrup, tas, okeySayi, okeyRenk)) sonuc.Add(yedekCiftGrup);
        }

        sonuc.Sort((a, b) =>
        {
            bool aOkey = OkeyAlimiMumkunMu(tas, a);
            bool bOkey = OkeyAlimiMumkunMu(tas, b);
            if (aOkey == bOkey) return 0;
            return aOkey ? -1 : 1;
        });

        return sonuc;
    }

    bool OkeyiYerindenAlVeTasiIsle(Tile tas, MasadakiPerGrup hedefGrup, int oyuncuIndex)
    {
        if (tas == null || hedefGrup == null || hedefGrup.perTaslari == null || MasaYoneticisi.Instance == null) return false;
        if (hedefGrup.tur == PerTuru.Cift && !MasadaAcikCiftVarMi()) return false;

        int okeySayi = MasaYoneticisi.Instance.okeySayi;
        int okeyRenk = MasaYoneticisi.Instance.okeyRenk;

        Tile masadakiOkey = PerDogrulayici.GruptakiOkeyiBul(hedefGrup, tas, okeySayi, okeyRenk);
        if (masadakiOkey == null)
        {
            foreach (var t in hedefGrup.perTaslari)
            {
                if (GercekOkeyMi(t)) { masadakiOkey = t; break; }
            }
        }
        if (masadakiOkey == null || !GercekOkeyMi(masadakiOkey)) return false;

        if (!OkeyAlimiIzniVarMi(tas, hedefGrup))
        {
            return false;
        }

        List<Tile> geciciGrup = new List<Tile>(hedefGrup.perTaslari);
        int okeyIndex = geciciGrup.IndexOf(masadakiOkey);
        if (okeyIndex < 0) return false;
        geciciGrup[okeyIndex] = tas;

        int puan;
        bool gecerli = false;
        if (hedefGrup.tur == PerTuru.Seri) gecerli = PerDogrulayici.SeriMi(geciciGrup, okeySayi, okeyRenk, out puan);
        else if (hedefGrup.tur == PerTuru.Cift) gecerli = PerDogrulayici.CiftMi(geciciGrup, okeySayi, okeyRenk, out puan);

        if (!gecerli) { Debug.LogWarning($"[OKEY ALINAMAZ] {tas.sayi}-{tas.renk} okeyin yerine uymuyor!"); return false; }

        Transform hedefSlot = IstakadaBosSlotBul(tas);
        if (hedefSlot == null)
        {
            Debug.LogWarning("[OKEY ALINAMAZ] Istakada bos slot bulunamadi!");
            return false;
        }

        tas.IslekIsaretiniGoster(false);
        TasiEskiGruplardanCikar(tas);
        TasiEskiGruplardanCikar(masadakiOkey);

        if (!hedefGrup.perTaslari.Contains(tas))
            hedefGrup.perTaslari.Insert(Mathf.Clamp(okeyIndex, 0, hedefGrup.perTaslari.Count), tas);
        hedefGrup.perTaslari.RemoveAll(t => t == null || t == masadakiOkey);

        hedefGrup.sayilar.Clear();
        hedefGrup.renkler.Clear();
        foreach (var pTas in hedefGrup.perTaslari)
        {
            if (pTas == null) continue;
            hedefGrup.sayilar.Add(pTas.sayi);
            hedefGrup.renkler.Add(pTas.renk);
        }

        tas.slotParent = null; tas.atildi = false;
        if (YandanAlmaYoneticisi.Instance != null) YandanAlmaYoneticisi.Instance.TasAcmaVeyaIslemedeKullanildi(tas);

        if (hedefGrup.tur == PerTuru.Seri && hedefGrup.perTaslari != null && hedefGrup.perTaslari.Count > 1)
        {
            bool ayniSayiGrubu = hedefGrup.sayilar.Count > 1 && hedefGrup.sayilar.TrueForAll(s => s == hedefGrup.sayilar[0]);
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

        masadakiOkey.transform.SetParent(hedefSlot, false);
        masadakiOkey.slotParent = hedefSlot;
        OkeyGorunumunuTemizleVeAyarla(masadakiOkey);

        var okeyRt = masadakiOkey.GetComponent<RectTransform>();
        if (okeyRt != null) { okeyRt.anchorMin = okeyRt.anchorMax = okeyRt.pivot = new Vector2(0.5f, 0.5f); okeyRt.anchoredPosition = Vector2.zero; okeyRt.localScale = Vector3.one; okeyRt.localRotation = Quaternion.identity; okeyRt.sizeDelta = masadakiOkey.istakaTasBoyutu; }
        var okeyCg = masadakiOkey.GetComponent<CanvasGroup>(); if (okeyCg != null) { okeyCg.blocksRaycasts = true; okeyCg.interactable = true; okeyCg.alpha = 1f; }
        var okeyImg = masadakiOkey.GetComponent<Image>(); if (okeyImg != null) { okeyImg.enabled = true; okeyImg.raycastTarget = true; }

        if (hedefGrup.tur == PerTuru.Seri && SeriAcici.Instance != null) SeriAcici.Instance.TumAcilanPerleriHizala();
        else if (hedefGrup.tur == PerTuru.Cift && CiftAcici.Instance != null) CiftAcici.Instance.TumAcilanCiftleriHizala();
        if (oyuncuIndex == 0 && GameRules.Instance != null) GameRules.Instance.oyuncuActiMi = true;
        gruptaIslenenOkeyAdayiSayisi[hedefGrup] = 0;
        TasiHamleyeKaydet(tas);
        Debug.Log($"[OKEY ALINDI] Oyuncu {oyuncuIndex} masadaki okeyi alip yerine {tas.renk}-{tas.sayi} isledi.");
        return true;
    }

    public bool TasiGrubaIsle(Tile tas, MasadakiPerGrup hedefGrup, int oyuncuIndex = 0)
    {
        if (tas == null || hedefGrup == null || GameRules.Instance == null || MasaYoneticisi.Instance == null) return false;
        if (hedefGrup.tur == PerTuru.Cift && !MasadaAcikCiftVarMi())
        {
            Debug.LogWarning("Masada acilmis bir cift yok; cift islenemez!");
            return false;
        }
        TurSayaclariniKontrolEt();

        int okeySayi = MasaYoneticisi.Instance.okeySayi; int okeyRenk = MasaYoneticisi.Instance.okeyRenk;
        bool gruptaOkeyAdayiVar = PerDogrulayici.GruptakiOkeyiBul(hedefGrup, tas, okeySayi, okeyRenk) != null;

        if (OkeyiYerindenAlVeTasiIsle(tas, hedefGrup, oyuncuIndex)) return true;

        if (!SeriyeBuTurDahaFazlaIslenebilirMi(hedefGrup))
        {
            Debug.LogWarning("Bu seri perine tek turda en fazla 4 taş işlenebilir.");
            return false;
        }

        if (!PerDogrulayici.GrubaIslenebilirMi(hedefGrup, tas, okeySayi, okeyRenk)) { Debug.LogWarning($"Bu tas ({tas.renk} - {tas.sayi}) secilen {hedefGrup.tur} grubuna islenemez."); return false; }

        tas.IslekIsaretiniGoster(false);
        TasiEskiGruplardanCikar(tas);
        OkeyGorunumunuTemizleVeAyarla(tas);

        Transform vurgu = tas.transform.Find("IslekVurgusu"); if (vurgu != null) Destroy(vurgu.gameObject); kaldirilanTaslar.Remove(tas);
        tas.slotParent = null; tas.atildi = false;
        if (YandanAlmaYoneticisi.Instance != null) YandanAlmaYoneticisi.Instance.TasAcmaVeyaIslemedeKullanildi(tas);
        hedefGrup.sayilar.Add(tas.sayi); hedefGrup.renkler.Add(tas.renk); if (hedefGrup.perTaslari != null) hedefGrup.perTaslari.Add(tas);
        TasiHamleyeKaydet(tas);

        if (hedefGrup.tur == PerTuru.Seri)
        {
            buTurSeriPerIslenenTas.TryGetValue(hedefGrup, out int mevcut);
            buTurSeriPerIslenenTas[hedefGrup] = mevcut + 1;

            if (gruptaOkeyAdayiVar)
            {
                gruptaIslenenOkeyAdayiSayisi.TryGetValue(hedefGrup, out int okeyAdaySayisi);
                gruptaIslenenOkeyAdayiSayisi[hedefGrup] = okeyAdaySayisi + 1;
            }
        }

        if (hedefGrup.tur == PerTuru.Seri && SeriAcici.Instance != null)
        {
            if (hedefGrup.perTaslari != null && hedefGrup.perTaslari.Count > 1)
            {
                bool ayniSayiGrubu = hedefGrup.sayilar.Count > 1 && hedefGrup.sayilar.TrueForAll(s => s == hedefGrup.sayilar[0]);
                if (!ayniSayiGrubu)
                {
                    hedefGrup.perTaslari.Sort((a, b) => { if (a == null && b == null) return 0; if (a == null) return 1; if (b == null) return -1; return a.sayi.CompareTo(b.sayi); });
                    hedefGrup.sayilar.Clear(); hedefGrup.renkler.Clear();
                    foreach (var pTas in hedefGrup.perTaslari) { if (pTas == null) continue; hedefGrup.sayilar.Add(pTas.sayi); hedefGrup.renkler.Add(pTas.renk); }
                }
            }
            SeriAcici.Instance.TumAcilanPerleriHizala();
        }
        else if (hedefGrup.tur == PerTuru.Cift && CiftAcici.Instance != null) { CiftAcici.Instance.TumAcilanCiftleriHizala(); }
        else
        {
            AlanlariTamamla();
            if (hedefGrup.grupContainer == null) hedefGrup.grupContainer = YeniGrupContainerOlustur(GameRules.Instance.masadakiPerler.IndexOf(hedefGrup));
            tas.transform.SetParent(hedefGrup.grupContainer, false); tas.transform.localScale = Vector3.one * 0.75f; GrupTaslariniDiz(hedefGrup.grupContainer);
        }
        if (oyuncuIndex == 0) GameRules.Instance.oyuncuActiMi = true;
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
        int satir = index / 2; int sutun = index % 2;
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
            if (rt != null) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = new Vector2(baslangicX + i * tasAraligi, 0f); rt.sizeDelta = new Vector2(tasGenislik, tasYukseklik); }
        }
    }
}