using System.Collections.Generic;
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

    public bool oyuncuTasCekti = false;
    public CekmeTuru sonCekmeTuru = CekmeTuru.Yok;

    public bool oyuncuActiMi = false;
    public List<MasadakiPerGrup> masadakiPerler = new List<MasadakiPerGrup>();

    private int sira = 0;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        oyunBasladi = false;
        AlanlariOtomatikTamamla();
    }

    void Start()
    {
        sira = 0;
        oyuncuActiMi = false;
        masadakiPerler.Clear();
        TurBaslangiciniSifirla();
        AlanlariOtomatikTamamla();
        oyunBasladi = true;
        Debug.Log("Oyun basladi, sira sende! (0)");
    }

    void AlanlariOtomatikTamamla()
    {
        var masa = FindObjectOfType<MasaYoneticisi>();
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
        if (oyuncuTasCekti || sonCekmeTuru != CekmeTuru.Yok) return false;
        return true;
    }

    public bool YandanAlabilirMi()
    {
        if (!SiraBenimdeMi()) return false;
        if (oyuncuTasCekti || sonCekmeTuru != CekmeTuru.Yok) return false;
        return true;
    }

    public bool TasAtabilirMi()
    {
        return SiraBenimdeMi() && oyuncuTasCekti;
    }

    public bool TasIsleyebilirMi()
    {
        if (!SiraBenimdeMi() || !oyuncuTasCekti) return false;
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
        oyuncuTasCekti = true;
        sonCekmeTuru = CekmeTuru.Ortadan;
        if (MasaYoneticisi.Instance != null)
            MasaYoneticisi.Instance.oyuncuTasCektiMi = true;
    }

    public void OyuncuYandanAldi()
    {
        oyuncuTasCekti = true;
        sonCekmeTuru = CekmeTuru.Yandan;
        if (MasaYoneticisi.Instance != null)
            MasaYoneticisi.Instance.oyuncuTasCektiMi = true;
    }

    public void OyuncuCekti()
    {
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
        oyuncuTasCekti = false;
        sonCekmeTuru = CekmeTuru.Yok;
        if (MasaYoneticisi.Instance != null)
            MasaYoneticisi.Instance.oyuncuTasCektiMi = false;
    }

    public void YandanCekmeyiIptalEt()
    {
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

    public void SiraGecti()
    {
        if (!oyunBasladi) return;

        var botlar = FindObjectsOfType<BotAI>();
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
            bot.SiraylaOyna();
        }
    }

    public static int CezaHesapla(params object[] args) => 0;
    public static int GetAcmaBaraji() => 101;
    public static bool BirisiActi() => Instance != null && Instance.masadakiPerler.Count > 0;
}