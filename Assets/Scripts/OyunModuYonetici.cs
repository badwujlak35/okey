using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Renkli101.DuzOkey;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum OyunModuTipi
{
    Katlamali101,
    Katlamasiz101,
    DuzOkey
}

public class OyunModuYonetici : MonoBehaviour
{
    public static OyunModuYonetici Instance { get; private set; }

    public static readonly int[] Okey101ElSecenekleri = { 3, 7, 11 };
    public static readonly int[] DuzOkeyElSecenekleri = { 5, 10, 15, 20 };

    public const string PrefKeyMod = "OyunModuTipi";
    public const string PrefKeyElSayisi = "SeciliElSayisi";
    public const string PrefKeyRenkli = "RenkliMod";
    public const string PrefKeyKatlamali = "Katlamali";
    private const string PrefKeyOynananEl = "Renkli101_OynananEl";

    [Header("Mod ve El Ayarlari")]
    public OyunModuTipi aktifMod = OyunModuTipi.Katlamali101;
    public bool renkliAktif = true;
    public int seciliElSayisi = 7;
    public int oynananEl = 0;

    [Header("Otomatik UI Tarama (Kodla Kurulan Panel)")]
    public Transform ayarlarPanelKok;
    public bool otomatikBul = true;
    public bool logYaz = true;

    [Header("Ayarlar UI - Renkli / Renksiz")]
    public Button renkliButon;
    public Button renksizButon;

    [Header("Ayarlar UI - Duz Okey El Butonlari (5, 10, 15, 20)")]
    public Button[] duzOkeyElButonlari;
    public int[] duzOkeyElDegerleri = { 5, 10, 15, 20 };

    [Header("Ayarlar UI - 101 El Butonlari (3, 7, 11)")]
    public Button[] okey101ElButonlari;
    public int[] okey101ElDegerleri = { 3, 7, 11 };

    [Header("Ayarlar UI - Katlamali / Katlamasiz")]
    public Button katlamaliButon;
    public Button katlamasizButon;
    public CanvasGroup katlamaliSatirGrubu;

    [Header("Ayarlar UI - Ozet Yazisi")]
    public TMP_Text ozetYazisi;

    [Header("Buton Renkleri")]
    public Color seciliRenk = new Color(0.96f, 0.76f, 0.08f, 1f);
    public Color aktifYesilRenk = new Color(0.18f, 0.72f, 0.28f, 1f);
    public Color pasifRenk = new Color(0.22f, 0.28f, 0.48f, 1f);
    public Color kilitliRenk = new Color(0.35f, 0.35f, 0.38f, 0.55f);

    public event Action<OyunModuTipi> OnModDegisti;

    private Coroutine gecikmeliGuncelleRoutine;
    private bool manuelBaglandi;
    private static bool yeniMacSifirlaniyor;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        bool kaliciModAktif = PlayerPrefs.GetInt("OyunModuKalici", 0) == 1;
        if (kaliciModAktif)
            DontDestroyOnLoad(gameObject);

        AyarlardanYukle();
        ModIcinElSayisiniDogrula();
        if (!manuelBaglandi)
            OtomatikButonlariBul();
        ButonOlaylariniBagla();
        UIGuncelle();
        KuraliSenkronla(sifirla: oynananEl == 0);

        if (aktifMod == OyunModuTipi.DuzOkey && oynananEl == 0)
            DuzOkeyOturumunuSenkronla(yeniMac: true);

        GecikmeliUIGuncelleBaslat();
    }

    void OnEnable()
    {
        AyarlardanYukle();
        ModIcinElSayisiniDogrula();
        if (!manuelBaglandi)
            OtomatikButonlariBul();
        ButonOlaylariniBagla();
        UIGuncelle();
        GecikmeliUIGuncelleBaslat();
    }

    public void AyarlarPaneliniBagla(Transform panelKok)
    {
        if (panelKok == null) return;

        manuelBaglandi = false;
        ayarlarPanelKok = panelKok;
        renkliButon = null;
        renksizButon = null;
        katlamaliButon = null;
        katlamasizButon = null;
        katlamaliSatirGrubu = null;
        duzOkeyElButonlari = null;
        okey101ElButonlari = null;

        AyarlardanYukle();
        ModIcinElSayisiniDogrula();
        OtomatikButonlariBul();
        ButonOlaylariniBagla();
        UIGuncelle();
        KuraliSenkronla(sifirla: false);
        GecikmeliUIGuncelleBaslat();
    }

    public void AyarlarPaneliniBagla(
        Transform panelKok,
        Button[] duzButonlar,
        int[] duzDegerler,
        Button[] okey101Butonlar,
        int[] okey101Degerler,
        Button renkli = null,
        Button renksiz = null,
        Button katlamali = null,
        Button katlamasiz = null,
        CanvasGroup katlamaliGrup = null,
        TMP_Text ozet = null)
    {
        manuelBaglandi = true;

        if (panelKok != null)
            ayarlarPanelKok = panelKok;

        if (renkli != null) renkliButon = renkli;
        if (renksiz != null) renksizButon = renksiz;
        if (katlamali != null) katlamaliButon = katlamali;
        if (katlamasiz != null) katlamasizButon = katlamasiz;
        if (katlamaliGrup != null) katlamaliSatirGrubu = katlamaliGrup;
        if (ozet != null) ozetYazisi = ozet;

        duzOkeyElButonlari = duzButonlar;
        duzOkeyElDegerleri = (duzDegerler != null && duzDegerler.Length > 0)
            ? duzDegerler
            : DuzOkeyElSecenekleri;

        okey101ElButonlari = okey101Butonlar;
        okey101ElDegerleri = (okey101Degerler != null && okey101Degerler.Length > 0)
            ? okey101Degerler
            : Okey101ElSecenekleri;

        if (katlamaliSatirGrubu == null && katlamaliButon != null && katlamaliButon.transform.parent != null)
            katlamaliSatirGrubu = katlamaliButon.transform.parent.GetComponent<CanvasGroup>();

        AyarlardanYukle();
        ModIcinElSayisiniDogrula();
        ButonOlaylariniBagla();
        UIGuncelle();
        KuraliSenkronla(sifirla: false);

        if (logYaz)
        {
            int dCount = duzOkeyElButonlari?.Length ?? 0;
            int oCount = okey101ElButonlari?.Length ?? 0;
            Debug.Log($"[OyunModuYonetici] Manuel baglandi -> Kok={ayarlarPanelKok?.name}, Duz={dCount}, 101={oCount}");
        }
    }

    private void DuzOkeyOturumunuSenkronla(bool yeniMac)
    {
        try
        {
            if (DuzOkeyYoneticisi.Instance != null && yeniMac)
                DuzOkeyYoneticisi.Instance.MaciSifirla();

            var oturum = DuzOkeyOturumu.Aktif ??
                         FindAnyObjectByType<DuzOkeyOturumu>(FindObjectsInactive.Include);
            if (oturum != null && yeniMac)
                oturum.YeniMacBaslat(4, seciliElSayisi);
        }
        catch (Exception ex)
        {
            if (logYaz)
                Debug.LogWarning($"[OyunModuYonetici] DuzOkey senkron uyarisi: {ex.Message}");
        }
    }

    private void GecikmeliUIGuncelleBaslat()
    {
        if (!isActiveAndEnabled) return;
        if (gecikmeliGuncelleRoutine != null)
            StopCoroutine(gecikmeliGuncelleRoutine);
        gecikmeliGuncelleRoutine = StartCoroutine(GecikmeliUIGuncelle());
    }

    private IEnumerator GecikmeliUIGuncelle()
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        if (!manuelBaglandi)
            OtomatikButonlariBul();
        ButonOlaylariniBagla();
        UIGuncelle();
        gecikmeliGuncelleRoutine = null;
    }

    public bool Okey101Mi()
    {
        return aktifMod == OyunModuTipi.Katlamali101 || aktifMod == OyunModuTipi.Katlamasiz101;
    }

    public bool KatlamaliMi()
    {
        return aktifMod == OyunModuTipi.Katlamali101;
    }

    public bool RenkliKatlamasiz101Mi()
    {
        return renkliAktif && aktifMod == OyunModuTipi.Katlamasiz101;
    }

    public int[] AktifElSecenekleriniAl()
    {
        return Okey101Mi() ? Okey101ElSecenekleri : DuzOkeyElSecenekleri;
    }

    public void AyarlardanYukle()
    {
        if (PlayerPrefs.HasKey(PrefKeyRenkli))
            renkliAktif = PlayerPrefs.GetInt(PrefKeyRenkli, 1) == 1;

        if (PlayerPrefs.HasKey(PrefKeyMod))
        {
            string kayitliMod = PlayerPrefs.GetString(PrefKeyMod, OyunModuTipi.Katlamali101.ToString());
            if (Enum.TryParse(kayitliMod, out OyunModuTipi parsed))
                aktifMod = parsed;
        }
        else if (PlayerPrefs.HasKey(PrefKeyKatlamali))
        {
            aktifMod = PlayerPrefs.GetInt(PrefKeyKatlamali, 1) == 1
                ? OyunModuTipi.Katlamali101
                : OyunModuTipi.Katlamasiz101;
        }

        if (PlayerPrefs.HasKey(PrefKeyElSayisi))
            seciliElSayisi = PlayerPrefs.GetInt(PrefKeyElSayisi, seciliElSayisi);

        oynananEl = Mathf.Max(0, PlayerPrefs.GetInt(PrefKeyOynananEl, oynananEl));
    }

    public void RenkliSec(bool renkli)
    {
        bool degisti = renkliAktif != renkli;
        renkliAktif = renkli;
        PlayerPrefs.SetInt(PrefKeyRenkli, renkliAktif ? 1 : 0);

        if (degisti)
            YeniMaciSifirla();

        Kaydet();
        UIGuncelle();
        KuraliSenkronla(sifirla: degisti);

        if (degisti && aktifMod == OyunModuTipi.DuzOkey)
            DuzOkeyOturumunuSenkronla(yeniMac: true);
    }

    public void DuzOkeyElSec(int elSayisi)
    {
        ModuAyarla(OyunModuTipi.DuzOkey, elSayisi);
    }

    public void DuzOkeyModuSec(int varsayilanEl = 10)
    {
        int hedefEl = Array.IndexOf(DuzOkeyElSecenekleri, varsayilanEl) >= 0
            ? varsayilanEl
            : DuzOkeyElSecenekleri[1];

        ModuAyarla(OyunModuTipi.DuzOkey, hedefEl);
        MasayiModaGoreYenile();
    }

    public void Okey101ModuSec(bool katlamali, int varsayilanEl = 7)
    {
        int hedefEl = Array.IndexOf(Okey101ElSecenekleri, varsayilanEl) >= 0
            ? varsayilanEl
            : Okey101ElSecenekleri[1];

        OyunModuTipi hedefMod = katlamali ? OyunModuTipi.Katlamali101 : OyunModuTipi.Katlamasiz101;
        ModuAyarla(hedefMod, hedefEl);
        MasayiModaGoreYenile();
    }

    public void Okey101ElSec(int elSayisi)
    {
        OyunModuTipi hedefMod = PlayerPrefs.GetInt(PrefKeyKatlamali, 1) == 1
            ? OyunModuTipi.Katlamali101
            : OyunModuTipi.Katlamasiz101;

        ModuAyarla(hedefMod, elSayisi);
    }

    public void KatlamaliSec(bool katlamali)
    {
        int varsayilan101El = Array.IndexOf(Okey101ElSecenekleri, seciliElSayisi) >= 0
            ? seciliElSayisi
            : Okey101ElSecenekleri[1];

        OyunModuTipi hedefMod = katlamali ? OyunModuTipi.Katlamali101 : OyunModuTipi.Katlamasiz101;
        ModuAyarla(hedefMod, varsayilan101El);
    }

    public void ModuAyarla(OyunModuTipi yeniMod, int? elSayisi = null)
    {
        aktifMod = yeniMod;

        if (elSayisi.HasValue)
            seciliElSayisi = elSayisi.Value;

        ModIcinElSayisiniDogrula();
        YeniMaciSifirla();
        Kaydet();
        UIGuncelle();
        KuraliSenkronla(sifirla: true);

        if (aktifMod == OyunModuTipi.DuzOkey)
            DuzOkeyOturumunuSenkronla(yeniMac: true);

        OnModDegisti?.Invoke(aktifMod);
    }

    public void MasayiModaGoreYenile()
    {
        if (aktifMod == OyunModuTipi.DuzOkey)
            DuzOkeyOturumunuSenkronla(yeniMac: true);

        var elBitme = ElBitmeYoneticisi.Instance ?? FindAnyObjectByType<ElBitmeYoneticisi>(FindObjectsInactive.Include);
        if (elBitme != null)
            elBitme.YeniElBaslat();

        var masa = MasaYoneticisi.Instance ?? FindAnyObjectByType<MasaYoneticisi>(FindObjectsInactive.Include);
        if (masa != null && masa.isActiveAndEnabled)
            masa.TaslariDagit106();

        foreach (var bot in FindObjectsByType<BotAI>(FindObjectsInactive.Include))
            bot.YeniElSifirla();
    }

    public void Kaydet()
    {
        PlayerPrefs.SetString(PrefKeyMod, aktifMod.ToString());
        PlayerPrefs.SetInt(PrefKeyElSayisi, seciliElSayisi);
        PlayerPrefs.SetInt(PrefKeyRenkli, renkliAktif ? 1 : 0);
        PlayerPrefs.SetInt(PrefKeyKatlamali, KatlamaliMi() ? 1 : 0);
        PlayerPrefs.SetInt(PrefKeyOynananEl, Mathf.Max(0, oynananEl));
        PlayerPrefs.Save();
    }

    public void KuraliSenkronla(bool sifirla)
    {
        var kural = KatlamaliAcmaKurali.Instance ?? FindAnyObjectByType<KatlamaliAcmaKurali>(FindObjectsInactive.Include);
        if (kural == null) return;

        if (sifirla)
            kural.Sifirla();
        else
            kural.AyarModunuYukle();
    }

    public void YeniMaciSifirla()
    {
        if (yeniMacSifirlaniyor) return;
        yeniMacSifirlaniyor = true;

        try
        {
            oynananEl = 0;
            PlayerPrefs.SetInt(PrefKeyOynananEl, 0);
            PlayerPrefs.SetInt(ElBittiPaneli.PanelOynananElKey, 1);

            int eskiMacId = PlayerPrefs.GetInt("PanelMacId", 1);
            PlayerPrefs.DeleteKey($"PanelSonIslenenEl_{eskiMacId}");
            PlayerPrefs.DeleteKey("PanelSonIslenenEl");
            PlayerPrefs.DeleteKey(ElBittiPaneli.IlkBaslayanPrefsKey);
            PlayerPrefs.SetInt("PanelMacId", 1);

            string katlamaKod = Okey101Mi() ? (KatlamaliMi() ? "K" : "KS") : "D";
            string modEk = $"{aktifMod}_{(renkliAktif ? "R" : "S")}_{katlamaKod}_{seciliElSayisi}";
            PlayerPrefs.DeleteKey($"Renkli101_MacToplam_{modEk}_El");
            PlayerPrefs.DeleteKey("Renkli101_MacToplam_El");

            for (int i = 0; i < 4; i++)
            {
                PlayerPrefs.SetInt(ElBittiPaneli.PanelSkorPrefix + i, 0);
                PlayerPrefs.DeleteKey($"Renkli101_MacToplam_{modEk}_{i}");
                PlayerPrefs.DeleteKey($"Renkli101_MacToplam_{i}");
                PlayerPrefs.DeleteKey($"MacToplamSkor_{i}");
            }

            PlayerPrefs.Save();
            SkorTablosuButonu.KaliciSkorlariSifirla();

            if (SkorPaneli101.Instance != null)
                SkorPaneli101.Instance.ToplamPuanlariSifirla(macIdSifirla: false);

            if (ElBittiPaneli.Instance != null)
            {
                ElBittiPaneli.Instance.DisaridanMacSifirla();
                ElBittiPaneli.Instance.Yenile();
            }
        }
        finally
        {
            yeniMacSifirlaniyor = false;
        }
    }

    public void ModIcinElSayisiniDogrula()
    {
        int[] gecerli = AktifElSecenekleriniAl();
        if (Array.IndexOf(gecerli, seciliElSayisi) < 0)
            seciliElSayisi = gecerli[0];
    }

    public bool ElBittiVeMacTamamlandiMi()
    {
        if (SkorPaneli101.Instance != null)
        {
            int panelEli = SkorPaneli101.Instance.OynananElSayisi;
            oynananEl = panelEli > oynananEl ? panelEli : oynananEl + 1;
        }
        else
        {
            oynananEl++;
        }

        oynananEl = Mathf.Clamp(oynananEl, 1, Mathf.Max(1, seciliElSayisi));
        PlayerPrefs.SetInt(PrefKeyOynananEl, oynananEl);
        PlayerPrefs.SetInt(ElBittiPaneli.PanelOynananElKey, oynananEl);
        PlayerPrefs.Save();
        return oynananEl >= seciliElSayisi;
    }

    public Renkli101ElSonuSonucu RenkliKatlamasiz101ElSonuHesapla(Renkli101ElSonuGirdisi girdi)
    {
        if (girdi == null) return null;
        return RenkliKatlamasiz101Kurallari.ElSonuHesapla(girdi);
    }

    public string OzetMetniAl()
    {
        string renk = renkliAktif ? "Renkli" : "Renksiz";
        if (!Okey101Mi())
            return $"Secili: {renk} Duz Okey • {seciliElSayisi} El";

        string katlama = KatlamaliMi() ? "Katlamali" : "Katlamasiz";
        return $"Secili: {renk} 101 Okey • {seciliElSayisi} El • {katlama}";
    }

    private Transform KokPaneliBul()
    {
        if (ayarlarPanelKok != null)
            return ayarlarPanelKok;

        var go = GameObject.Find("AyarlarPanel") ?? GameObject.Find("Ayarlar");
        if (go != null)
            return go.transform;

        Canvas[] kanvaslar = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        foreach (var cv in kanvaslar)
        {
            Transform[] cocuklar = cv.GetComponentsInChildren<Transform>(true);
            foreach (var tr in cocuklar)
            {
                string n = tr.name.ToUpperInvariant();
                if (n.Contains("AYAR") && tr.GetComponentsInChildren<Button>(true).Length >= 4)
                    return tr;
            }
        }

        return null;
    }

    private void OtomatikButonlariBul()
    {
        if (!otomatikBul || manuelBaglandi) return;

        Transform kok = KokPaneliBul();
        if (kok == null)
            return;
        ayarlarPanelKok = kok;

        duzOkeyElButonlari = null;
        okey101ElButonlari = null;

        Button[] tumButonlar = kok.GetComponentsInChildren<Button>(true);
        var tumMetinler = kok.GetComponentsInChildren<TMP_Text>(true);

        float? duzSatirY = null;
        float? okey101SatirY = null;

        foreach (var t in tumMetinler)
        {
            if (t == null) continue;
            string norm = t.text.ToUpper(CultureInfo.InvariantCulture).Replace("Ü", "U").Replace("İ", "I");
            float y = SatirYAl(t.transform, kok);

            if (!duzSatirY.HasValue && norm.Contains("DUZ") && norm.Contains("OKEY"))
                duzSatirY = y;
            else if (!okey101SatirY.HasValue && norm.Contains("101"))
                okey101SatirY = y;
        }

        var duzAdaylar = new List<(Button btn, float mesafe)>();
        var okey101Adaylar = new List<(Button btn, float mesafe)>();

        foreach (var btn in tumButonlar)
        {
            if (btn == null) continue;
            string etiket = ButonEtiketiAl(btn).ToUpper(CultureInfo.InvariantCulture);
            string norm = etiket.Replace("İ", "I").Replace("Ş", "S");

            if (renkliButon == null && norm.Contains("RENKLI")) renkliButon = btn;
            else if (renksizButon == null && norm.Contains("RENKSIZ")) renksizButon = btn;
            else if (katlamaliButon == null && norm.Contains("KATLAMALI") && !norm.Contains("KATLAMASIZ")) katlamaliButon = btn;
            else if (katlamasizButon == null && norm.Contains("KATLAMASIZ")) katlamasizButon = btn;

            int sayi = SayiCikar(btn);
            if (sayi < 0) continue;

            bool duzDeger = Array.IndexOf(DuzOkeyElSecenekleri, sayi) >= 0;
            bool okey101Deger = Array.IndexOf(Okey101ElSecenekleri, sayi) >= 0;
            if (!duzDeger && !okey101Deger) continue;

            float btnY = SatirYAl(btn.transform, kok);
            float duzMesafe = duzSatirY.HasValue ? Mathf.Abs(btnY - duzSatirY.Value) : float.MaxValue;
            float okeyMesafe = okey101SatirY.HasValue ? Mathf.Abs(btnY - okey101SatirY.Value) : float.MaxValue;

            if (duzDeger && (!duzSatirY.HasValue || !okey101SatirY.HasValue || duzMesafe <= okeyMesafe))
                duzAdaylar.Add((btn, duzMesafe));

            if (okey101Deger && (!duzSatirY.HasValue || !okey101SatirY.HasValue || okeyMesafe < duzMesafe))
                okey101Adaylar.Add((btn, okeyMesafe));
        }

        TekillestirVeDoldur(duzAdaylar, DuzOkeyElSecenekleri, out duzOkeyElButonlari, out duzOkeyElDegerleri);
        TekillestirVeDoldur(okey101Adaylar, Okey101ElSecenekleri, out okey101ElButonlari, out okey101ElDegerleri);

        if (katlamaliSatirGrubu == null && katlamaliButon != null && katlamaliButon.transform.parent != null)
            katlamaliSatirGrubu = katlamaliButon.transform.parent.GetComponent<CanvasGroup>();

        if (logYaz)
        {
            Debug.Log($"[OyunModuYonetici] Kok={kok.name}, Duz={duzOkeyElButonlari.Length}, 101={okey101ElButonlari.Length}, Kat={(katlamaliButon != null)}");
            Debug.Log("DUZ: " + string.Join(", ", Array.ConvertAll(duzOkeyElButonlari, b => $"{b.name}[{ButonEtiketiAl(b)}]")));
            Debug.Log("101: " + string.Join(", ", Array.ConvertAll(okey101ElButonlari, b => $"{b.name}[{ButonEtiketiAl(b)}]")));
        }
    }

    private static void TekillestirVeDoldur(
        List<(Button btn, float mesafe)> adaylar,
        int[] izinliDegerler,
        out Button[] butonDizisi,
        out int[] degerDizisi)
    {
        var secilenButonlar = new List<Button>();
        var secilenDegerler = new List<int>();

        foreach (int hedef in izinliDegerler)
        {
            Button enIyi = null;
            float enKucukMesafe = float.MaxValue;

            foreach (var item in adaylar)
            {
                if (item.btn == null || secilenButonlar.Contains(item.btn)) continue;
                int val = SayiCikar(item.btn);
                if (val != hedef) continue;

                if (item.mesafe < enKucukMesafe)
                {
                    enKucukMesafe = item.mesafe;
                    enIyi = item.btn;
                }
            }

            if (enIyi != null)
            {
                secilenButonlar.Add(enIyi);
                secilenDegerler.Add(hedef);
            }
        }

        butonDizisi = secilenButonlar.ToArray();
        degerDizisi = secilenDegerler.ToArray();
    }

    private static int SayiCikar(Button btn)
    {
        string etiket = ButonEtiketiAl(btn);
        Match m = Regex.Match(etiket, @"\d+");
        if (m.Success && int.TryParse(m.Value, out int val))
            return val;

        m = Regex.Match(btn.name, @"\d+");
        if (m.Success && int.TryParse(m.Value, out val))
            return val;

        return -1;
    }

    private static float SatirYAl(Transform hedef, Transform kok)
    {
        Vector3 yerel = kok.InverseTransformPoint(hedef.position);
        return yerel.y;
    }

    private static string ButonEtiketiAl(Button btn)
    {
        var tmp = btn.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null && !string.IsNullOrWhiteSpace(tmp.text))
            return tmp.text;

        var legacy = btn.GetComponentInChildren<Text>(true);
        if (legacy != null && !string.IsNullOrWhiteSpace(legacy.text))
            return legacy.text;

        return btn.name;
    }

    private void ButonOlaylariniBagla()
    {
        if (renkliButon != null)
        {
            renkliButon.onClick.RemoveAllListeners();
            renkliButon.onClick.AddListener(() => RenkliSec(true));
        }

        if (renksizButon != null)
        {
            renksizButon.onClick.RemoveAllListeners();
            renksizButon.onClick.AddListener(() => RenkliSec(false));
        }

        if (katlamaliButon != null)
        {
            katlamaliButon.onClick.RemoveAllListeners();
            katlamaliButon.onClick.AddListener(() => KatlamaliSec(true));
        }

        if (katlamasizButon != null)
        {
            katlamasizButon.onClick.RemoveAllListeners();
            katlamasizButon.onClick.AddListener(() => KatlamaliSec(false));
        }

        DiziButonlariniBagla(duzOkeyElButonlari, duzOkeyElDegerleri, DuzOkeyElSec);
        DiziButonlariniBagla(okey101ElButonlari, okey101ElDegerleri, Okey101ElSec);
    }

    private void DiziButonlariniBagla(Button[] butonlar, int[] degerler, Action<int> callback)
    {
        if (butonlar == null || degerler == null) return;

        int adet = Mathf.Min(butonlar.Length, degerler.Length);
        for (int i = 0; i < adet; i++)
        {
            Button btn = butonlar[i];
            int val = degerler[i];
            if (btn == null) continue;

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => callback(val));
        }
    }

    public void UIGuncelle()
    {
        bool is101 = Okey101Mi();
        bool isKatlamali = KatlamaliMi();

        ButonRengiAyarla(renkliButon, renkliAktif ? aktifYesilRenk : pasifRenk, true);
        ButonRengiAyarla(renksizButon, !renkliAktif ? aktifYesilRenk : pasifRenk, true);

        DiziButonlariniGuncelle(duzOkeyElButonlari, duzOkeyElDegerleri, !is101, seciliElSayisi);
        DiziButonlariniGuncelle(okey101ElButonlari, okey101ElDegerleri, is101, seciliElSayisi);

        if (katlamaliSatirGrubu != null)
        {
            katlamaliSatirGrubu.interactable = is101;
            katlamaliSatirGrubu.alpha = is101 ? 1f : 0.45f;
        }

        ButonRengiAyarla(
            katlamaliButon,
            !is101 ? kilitliRenk : (isKatlamali ? aktifYesilRenk : pasifRenk),
            is101
        );

        ButonRengiAyarla(
            katlamasizButon,
            !is101 ? kilitliRenk : (!isKatlamali ? aktifYesilRenk : pasifRenk),
            is101
        );

        if (ozetYazisi != null)
            ozetYazisi.text = OzetMetniAl();
    }

    private void DiziButonlariniGuncelle(Button[] butonlar, int[] degerler, bool grupAktif, int seciliDeger)
    {
        if (butonlar == null || degerler == null || butonlar.Length == 0) return;

        int adet = Mathf.Min(butonlar.Length, degerler.Length);
        for (int i = 0; i < adet; i++)
        {
            Button btn = butonlar[i];
            if (btn == null) continue;

            bool secili = grupAktif && degerler[i] == seciliDeger;
            Color renk = secili ? seciliRenk : pasifRenk;
            ButonRengiAyarla(btn, renk, true);
        }
    }

    private void ButonRengiAyarla(Button btn, Color renk, bool interactable)
    {
        if (btn == null) return;
        btn.interactable = interactable;

        if (btn.targetGraphic != null)
            btn.targetGraphic.color = renk;

        var img = btn.GetComponent<Image>();
        if (img != null)
            img.color = renk;

        var cb = btn.colors;
        cb.normalColor = renk;
        cb.highlightedColor = renk;
        cb.pressedColor = renk;
        cb.selectedColor = renk;
        cb.disabledColor = kilitliRenk;
        btn.colors = cb;
    }
}