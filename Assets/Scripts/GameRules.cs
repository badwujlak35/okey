using System.Collections.Generic;
using TMPro;
using UnityEngine;

public enum CekmeTuru
{
    Yok,
    Ortadan,
    Yandan
}

public enum PerTuru
{
    Seri,
    Cift
}

[System.Serializable]
public class MasadakiPerGrup
{
    public int acanOyuncuIndex;
    public PerTuru tur;
    public List<int> sayilar = new List<int>();
    public List<int> renkler = new List<int>();
    public List<Tile> perTaslari = new List<Tile>();
    public Transform grupContainer;
}

public class GameRules : MonoBehaviour
{
    public static GameRules Instance;
    public static bool oyunBasladi = false;
    public Transform[] istaKalar;

    [Header("El Bitiş Ekranı")]
    [SerializeField] public GameObject elBitmisPaneli;
    [SerializeField] public TMP_Text elBitmisYazi;

    [Header("İlk El / 22 Taş Kuralı")]
    public int ilkBaslayanOyuncuIndex = 0; // 0: Sen, 1: Sağ, 2: Karşı, 3: Sol
    public bool ilkTurAtmaZorunlu = false;

    public bool oyuncuTasCekti = false;
    public CekmeTuru sonCekmeTuru = CekmeTuru.Yok;

    public bool oyuncuActiMi = false;
    public bool macTamamlandiMi = false;
    public List<MasadakiPerGrup> masadakiPerler = new List<MasadakiPerGrup>();

    private int sira = 0;
    private bool elBitisiIslendi = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        oyunBasladi = false;
        ilkBaslayanOyuncuIndex = Mathf.Clamp(
            PlayerPrefs.GetInt(ElBittiPaneli.IlkBaslayanPrefsKey, ilkBaslayanOyuncuIndex), 0, 3);
        AlanlariOtomatikTamamla();
    }

    void Start()
    {
        masadakiPerler.Clear();
        oyuncuActiMi = false;
        macTamamlandiMi = false;
        elBitisiIslendi = false;
        AlanlariOtomatikTamamla();

        if (ElBitmeYoneticisi.Instance != null)
            ElBitmeYoneticisi.Instance.YeniElBaslat();
        else if (SkorPaneli101.Instance != null)
            SkorPaneli101.Instance.YeniElIslekSayaclariniSifirla();

        if (elBitmisPaneli != null)
            elBitmisPaneli.SetActive(false);

        ilkBaslayanOyuncuIndex = Mathf.Clamp(
            PlayerPrefs.GetInt(ElBittiPaneli.IlkBaslayanPrefsKey, ilkBaslayanOyuncuIndex), 0, 3);

        int maxIndex = (istaKalar != null && istaKalar.Length > 0) ? istaKalar.Length : 4;
        sira = Mathf.Clamp(ilkBaslayanOyuncuIndex, 0, maxIndex - 1);

        ilkTurAtmaZorunlu = true;
        sonCekmeTuru = CekmeTuru.Yok;

        if (sira == 0)
        {
            oyuncuTasCekti = true;
            if (MasaYoneticisi.Instance != null)
                MasaYoneticisi.Instance.oyuncuTasCektiMi = true;
        }
        else
        {
            oyuncuTasCekti = false;
            if (MasaYoneticisi.Instance != null)
                MasaYoneticisi.Instance.oyuncuTasCektiMi = false;
        }

        oyunBasladi = true;
        Debug.Log($"Oyun basladi! 22 tasla baslayan: {sira} {(sira == 0 ? "(SEN - once 1 tas at)" : "(BOT - cekmeden atacak)")}");

        if (sira != 0 && istaKalar != null && sira < istaKalar.Length && istaKalar[sira] != null)
        {
            var bot = istaKalar[sira].GetComponent<BotAI>();
            if (bot == null) bot = istaKalar[sira].gameObject.AddComponent<BotAI>();
            bot.botAlan = istaKalar[sira];
            bot.SiraylaOyna();
        }
    }

    void AlanlariOtomatikTamamla()
    {
        var masa = FindAnyObjectByType<MasaYoneticisi>();
        Transform benim = masa != null && masa.benimAlan != null ? masa.benimAlan : GameObject.Find("BenimAlan")?.transform;
        Transform karsi = masa != null && masa.karsiAlan != null ? masa.karsiAlan : GameObject.Find("KarsiAlan")?.transform;
        Transform sol = masa != null && masa.solAlan != null ? masa.solAlan : GameObject.Find("SolAlan")?.transform;
        Transform sag = masa != null && masa.sagAlan != null ? masa.sagAlan : (GameObject.Find("SagAlan") ?? GameObject.Find("SağAlan"))?.transform;
        istaKalar = new Transform[] { benim, sag, karsi, sol };
    }

    public int GetSira() => sira;
    public bool SiraBenimdeMi() => oyunBasladi && sira == 0;

    public bool OrtadanCekebilirMi()
    {
        if (!SiraBenimdeMi()) return false;
        if (ilkTurAtmaZorunlu) return false;
        if (oyuncuTasCekti || sonCekmeTuru != CekmeTuru.Yok) return false;
        return true;
    }

    public bool YandanAlabilirMi()
    {
        if (!SiraBenimdeMi()) return false;
        if (ilkTurAtmaZorunlu) return false;
        if (oyuncuTasCekti || sonCekmeTuru != CekmeTuru.Yok) return false;
        return true;
    }

    public bool TasAtabilirMi()
    {
        return SiraBenimdeMi() && (oyuncuTasCekti || ilkTurAtmaZorunlu);
    }

    public bool TasIsleyebilirMi()
    {
        if (!SiraBenimdeMi() || !(oyuncuTasCekti || ilkTurAtmaZorunlu)) return false;
        if (!oyuncuActiMi) return false;
        return masadakiPerler.Count > 0;
    }

    public void PerGrubuKaydet(int oyuncuIndex, PerTuru tur, List<Tile> taslar, Transform container)
    {
        if (taslar == null || taslar.Count == 0) return;

        var grup = new MasadakiPerGrup
        {
            acanOyuncuIndex = oyuncuIndex,
            tur = tur,
            perTaslari = taslar,
            grupContainer = container
        };

        foreach (var t in taslar)
        {
            if (t == null) continue;
            grup.sayilar.Add(t.sayi);
            grup.renkler.Add(t.renk);
        }

        masadakiPerler.Add(grup);

        if (oyuncuIndex == 0)
            oyuncuActiMi = true;
    }

    public void MasadakiCiftGrubunuGuncelle(List<Tile> ciftTaslari)
    {
        if (ciftTaslari == null) return;
        foreach (var grup in masadakiPerler)
        {
            if (grup != null && grup.tur == PerTuru.Cift && grup.perTaslari == ciftTaslari)
            {
                grup.sayilar.Clear();
                grup.renkler.Clear();
                foreach (var t in ciftTaslari)
                {
                    if (t == null) continue;
                    grup.sayilar.Add(t.sayi);
                    grup.renkler.Add(t.renk);
                }
                break;
            }
        }
    }

    public void OyuncuOrtadanCekti()
    {
        if (ilkTurAtmaZorunlu) return;
        oyuncuTasCekti = true;
        sonCekmeTuru = CekmeTuru.Ortadan;
        if (MasaYoneticisi.Instance != null)
            MasaYoneticisi.Instance.oyuncuTasCektiMi = true;
    }

    public void OyuncuYandanAldi()
    {
        if (ilkTurAtmaZorunlu) return;
        oyuncuTasCekti = true;
        sonCekmeTuru = CekmeTuru.Yandan;
        if (MasaYoneticisi.Instance != null)
            MasaYoneticisi.Instance.oyuncuTasCektiMi = true;
    }

    public void OyuncuCekti()
    {
        if (ilkTurAtmaZorunlu) return;
        if (sonCekmeTuru == CekmeTuru.Yok)
            OyuncuOrtadanCekti();
        else
        {
            oyuncuTasCekti = true;
            if (MasaYoneticisi.Instance != null)
                MasaYoneticisi.Instance.oyuncuTasCektiMi = true;
        }
    }

    public void OyuncuAtti()
    {
        int atanOyuncu = sira;
        ilkTurAtmaZorunlu = false;
        oyuncuTasCekti = false;
        sonCekmeTuru = CekmeTuru.Yok;
        if (MasaYoneticisi.Instance != null)
            MasaYoneticisi.Instance.oyuncuTasCektiMi = false;

        if (ElBitmeYoneticisi.Instance != null)
        {
            Transform alan = (istaKalar != null && atanOyuncu >= 0 && atanOyuncu < istaKalar.Length)
                ? istaKalar[atanOyuncu]
                : null;
            Tile sonAtilan = SonAtilanTasiBul(alan);
            if (sonAtilan == null)
            {
                foreach (var atma in FindObjectsByType<AtmaAlani>(FindObjectsInactive.Include))
                {
                    if (atma != null && atma.transform.childCount > 0)
                    {
                        var candidate = atma.transform.GetChild(atma.transform.childCount - 1).GetComponent<Tile>();
                        if (candidate != null) sonAtilan = candidate;
                    }
                }
            }

            Debug.Log($"[IslekDebug] atan={atanOyuncu} alan={(alan != null ? alan.name : "null")} tas={(sonAtilan != null ? sonAtilan.name : "null")} isleme={(IslemeYoneticisi.Instance != null)} skor={(SkorPaneli101.Instance != null)}");
            ElBitmeYoneticisi.Instance.AtilanTasiKontrolEt(atanOyuncu, sonAtilan);
        }
    }

    Tile SonAtilanTasiBul(Transform alan)
    {
        if (alan == null) return null;
        string ad = alan.name.ToLower()
            .Replace("ı", "i").Replace("ş", "s").Replace("ğ", "g")
            .Replace("ç", "c").Replace("ü", "u").Replace("ö", "o");

        string aranan = ad.Contains("sag") ? "sag"
            : ad.Contains("karsi") ? "karsi"
            : ad.Contains("sol") ? "sol"
            : "benim";

        foreach (var t in FindObjectsByType<Transform>())
        {
            string n = t.name.ToLower();
            if (n.Contains(aranan) && n.Contains("atilan") && t.childCount > 0)
                return t.GetChild(t.childCount - 1).GetComponent<Tile>();
        }
        return null;
    }

    public void YandanCekmeyiIptalEt()
    {
        if (ilkTurAtmaZorunlu) return;
        oyuncuTasCekti = false;
        sonCekmeTuru = CekmeTuru.Yok;
        if (MasaYoneticisi.Instance != null)
            MasaYoneticisi.Instance.oyuncuTasCektiMi = false;
    }

    void TurBaslangiciniSifirla()
    {
        oyuncuTasCekti = false;
        sonCekmeTuru = CekmeTuru.Yok;
        if (MasaYoneticisi.Instance != null)
            MasaYoneticisi.Instance.oyuncuTasCektiMi = false;
    }

    public void EliBitir(string sebep = "Ortadaki deste bitti")
    {
        if (!oyunBasladi || elBitisiIslendi) return;

        elBitisiIslendi = true;
        oyunBasladi = false;
        ilkTurAtmaZorunlu = false;
        TurBaslangiciniSifirla();

        var botlar = FindObjectsByType<BotAI>(FindObjectsInactive.Include);
        foreach (var b in botlar)
        {
            if (b == null) continue;
            b.CancelInvoke();
            b.StopAllCoroutines();
            b.hamleYapiliyor = false;
        }

        var eskiYonetici = FindAnyObjectByType<ElBitmeYoneticisi>(FindObjectsInactive.Include);
        if (eskiYonetici != null && eskiYonetici.bitisPaneli != null)
            eskiYonetici.bitisPaneli.SetActive(false);

        if (OyunModuYonetici.Instance != null)
            macTamamlandiMi = OyunModuYonetici.Instance.ElBittiVeMacTamamlandiMi();

        string panelMetni = sebep;
        bool renkliKatlamasizHazir =
            OyunModuYonetici.Instance != null &&
            OyunModuYonetici.Instance.RenkliKatlamasiz101Mi() &&
            eskiYonetici != null &&
            eskiYonetici.elBittiMi &&
            eskiYonetici.bitmeTuru != BitmeTuru.DesteBitti &&
            SkorPaneli101.Instance != null &&
            SkorPaneli101.Instance.SonElPuanlari != null &&
            SkorPaneli101.Instance.SonElPuanlari.Length == 4;

        bool skorTablosuHazir = renkliKatlamasizHazir ||
    (!string.IsNullOrEmpty(sebep) &&
    (sebep.Contains("SKOR") || sebep.Contains("Bitiş:") || sebep.Contains("Deste bitti")));

        if (!skorTablosuHazir && SkorPaneli101.Instance != null)
        {
            int kazanan = eskiYonetici != null ? eskiYonetici.bitenOyuncuIndex : -1;
            BitmeTuru tur = eskiYonetici != null ? eskiYonetici.bitmeTuru : BitmeTuru.DesteBitti;
            int[] netElPuanlari;
            panelMetni = SkorPaneli101.Instance.HesaplaVeMetinOlustur(sebep, kazanan, tur, out netElPuanlari);
        }
        else if (OyunModuYonetici.Instance != null)
        {
            int hedefEl = OyunModuYonetici.Instance.seciliElSayisi;
            int oynanan = OyunModuYonetici.Instance.oynananEl;
            if (!string.IsNullOrEmpty(panelMetni) && !panelMetni.Contains("El:"))
            {
                panelMetni += macTamamlandiMi
                    ? $"\n\n<b>MAÇ BİTTİ ({oynanan}/{hedefEl} El)</b>"
                    : $"\n\n<size=85%>El: {oynanan} / {hedefEl}</size>";
            }
        }

        if (ElBittiPaneli.Instance != null)
        {
            if (!renkliKatlamasizHazir)
                ElBittiPaneli.Instance.Goster(panelMetni);
        }
        else
        {
            if (elBitmisPaneli == null)
            {
                var go = GameObject.Find("ElBitmisPaneli");
                if (go != null) elBitmisPaneli = go;
            }

            if (elBitmisPaneli != null)
                elBitmisPaneli.SetActive(true);

            if (elBitmisYazi != null)
                elBitmisYazi.text = panelMetni;
        }

        Debug.Log($"[EL BİTTİ] {sebep} | Maç Bitti: {macTamamlandiMi}");
    }

    public void SiraGecti()
    {
        if (!oyunBasladi) return;

        ilkTurAtmaZorunlu = false;

        var botlar = FindObjectsByType<BotAI>(FindObjectsInactive.Include);
        foreach (var b in botlar)
        {
            if (b != null && b.hamleYapiliyor) return;
        }

        if (istaKalar == null || istaKalar.Length == 0)
            AlanlariOtomatikTamamla();

        sira = (sira + 1) % istaKalar.Length;
        Debug.Log("Sira: " + sira + (sira == 0 ? " SENDE" : ""));

        if (sira == 0)
        {
            TurBaslangiciniSifirla();
            return;
        }

        if (istaKalar[sira] != null)
        {
            var bot = istaKalar[sira].GetComponent<BotAI>();
            if (bot == null) bot = istaKalar[sira].gameObject.AddComponent<BotAI>();
            bot.botAlan = istaKalar[sira];
            if (oyunBasladi)
                bot.SiraylaOyna();
        }
    }

    public static int CezaHesapla(params object[] args) => 0;
    public static int GetAcmaBaraji() => 101;
    public static bool BirisiActi() => Instance != null && Instance.masadakiPerler.Count > 0;
}