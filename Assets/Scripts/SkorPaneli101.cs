using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public class SkorPaneli101 : MonoBehaviour
{
    public static SkorPaneli101 Instance { get; private set; }

    [Header("Katlamasız 101 Sabitleri")]
    public int bitenOdulu = -101;
    public int acmamisCezasi = 202;
    public int eldeOkeyCezasi = 101;

    [Header("Panel Bağlantısı (Opsiyonel)")]
    public TMP_Text hedefSkorYazisi;

    static readonly string[] OyuncuAdlari = { "Sen", "Sağ", "Karşı", "Sol" };

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    public string HesaplaVeMetinOlustur(string sebep, int kazananIndex = 0)
    {
        return HesaplaVeMetinOlustur(sebep, kazananIndex, kazananIndex < 0 ? BitmeTuru.DesteBitti : BitmeTuru.NormalBitme);
    }

    public string HesaplaVeMetinOlustur(string sebep, int kazananIndex, BitmeTuru tur)
    {
        if (tur == BitmeTuru.DesteBitti || kazananIndex < 0)
            return HesaplaDesteBittiMetni(sebep);

        int guvenliKazanan = Mathf.Clamp(kazananIndex, 0, 3);
        int[] kalanToplam = new int[4];
        bool[] eldeOkeyVar = new bool[4];
        bool[] acmisMi = new bool[4];

        for (int i = 0; i < 4; i++)
        {
            acmisMi[i] = OyuncuActiMi(i);
            KalanTasBilgisiAl(i, out kalanToplam[i], out eldeOkeyVar[i]);
        }

        int[] elPuani = new int[4];
        for (int i = 0; i < 4; i++)
        {
            if (i == guvenliKazanan)
            {
                elPuani[i] = bitenOdulu;
                continue;
            }

            int ceza = acmisMi[i] ? kalanToplam[i] : acmamisCezasi;
            if (eldeOkeyVar[i])
                ceza += eldeOkeyCezasi;

            elPuani[i] = ceza;
        }

        var sb = new StringBuilder();
        sb.AppendLine("<b>101 OKEY — KATLAMASIZ SKOR</b>");
        sb.AppendLine($"Sebep: {sebep}");
        sb.AppendLine($"Kazanan: {OyuncuAdlari[guvenliKazanan]}");
        sb.AppendLine();

        for (int i = 0; i < 4; i++)
        {
            string durum = (i == guvenliKazanan)
                ? "Bitti"
                : (acmisMi[i] ? $"Açık (Kalan:{kalanToplam[i]})" : $"Açmadı ({acmamisCezasi})");
            string okeyNotu = eldeOkeyVar[i] ? $" +Okey({eldeOkeyCezasi})" : "";
            string isaret = elPuani[i] <= 0 ? $"{elPuani[i]}" : $"+{elPuani[i]}";
            sb.AppendLine($"{OyuncuAdlari[i]}: <b>{isaret}</b>  <size=80%>[{durum}{okeyNotu}]</size>");
        }

        if (ElBittiPaneli.Instance != null)
            ElBittiPaneli.Instance.SkorlariUygula(elPuani, $"Katlamasız 101 | Kazanan: {OyuncuAdlari[guvenliKazanan]}");

        return MetniHedefeYazVeDondur(sb.ToString());
    }

    string HesaplaDesteBittiMetni(string sebep)
    {
        int[] elPuani = new int[4];
        bool[] acmisDizisi = new bool[4];
        int[] kalanDizisi = new int[4];
        bool[] okeyDizisi = new bool[4];

        var sb = new StringBuilder();
        sb.AppendLine("<b>101 OKEY — KATLAMASIZ SKOR</b>");
        sb.AppendLine($"Sebep: {sebep}");
        sb.AppendLine($"Sonuç: Deste bitti, bitiş puanı ({bitenOdulu}) verilmedi.");
        sb.AppendLine();

        for (int i = 0; i < 4; i++)
        {
            bool acmis = OyuncuActiMi(i);
            KalanTasBilgisiAl(i, out int kalan, out bool okeyVar);
            int ceza = acmis ? kalan : acmamisCezasi;
            if (okeyVar) ceza += eldeOkeyCezasi;

            elPuani[i] = ceza;
            acmisDizisi[i] = acmis;
            kalanDizisi[i] = kalan;
            okeyDizisi[i] = okeyVar;

            string durum = acmis ? $"Açık (Kalan:{kalan})" : $"Açmadı ({acmamisCezasi})";
            string okeyNotu = okeyVar ? $" +Okey({eldeOkeyCezasi})" : "";
            sb.AppendLine($"{OyuncuAdlari[i]}: <b>+{ceza}</b>  <size=80%>[{durum}{okeyNotu}]</size>");
        }

        if (ElBittiPaneli.Instance != null)
            ElBittiPaneli.Instance.SkorlariUygula(elPuani, "Katlamasız 101 | Deste bitti");

        return MetniHedefeYazVeDondur(sb.ToString());
    }

    string MetniHedefeYazVeDondur(string sonuc)
    {
        if (hedefSkorYazisi != null)
            hedefSkorYazisi.text = sonuc;

        return sonuc;
    }

    bool OyuncuActiMi(int oyuncuIndex)
    {
        if (oyuncuIndex == 0)
        {
            if (GameRules.Instance != null && GameRules.Instance.oyuncuActiMi) return true;
            if (MasaYoneticisi.Instance != null && MasaYoneticisi.Instance.elAcildiMi) return true;
        }

        if (GameRules.Instance != null && GameRules.Instance.masadakiPerler != null)
        {
            foreach (var grup in GameRules.Instance.masadakiPerler)
            {
                if (grup != null && grup.acanOyuncuIndex == oyuncuIndex)
                    return true;
            }
        }
        return false;
    }

    void KalanTasBilgisiAl(int oyuncuIndex, out int toplamSayi, out bool okeyVar)
    {
        toplamSayi = 0;
        okeyVar = false;

        Transform alan = null;
        if (GameRules.Instance != null && GameRules.Instance.istaKalar != null && oyuncuIndex < GameRules.Instance.istaKalar.Length)
            alan = GameRules.Instance.istaKalar[oyuncuIndex];

        if (alan == null) return;

        var taslar = alan.GetComponentsInChildren<Tile>(false);
        foreach (var t in taslar)
        {
            if (t == null || t.atildi) continue;

            bool gercekOkey = !t.sahteOkeyMi && (t.okeyMi ||
                (MasaYoneticisi.Instance != null &&
                 t.sayi == MasaYoneticisi.Instance.okeySayi &&
                 t.renk == MasaYoneticisi.Instance.okeyRenk));

            if (gercekOkey)
                okeyVar = true;

            toplamSayi += Mathf.Max(0, t.sayi);
        }
    }
}