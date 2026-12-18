using System.Collections.Generic;
using UnityEngine;

public class MasadakiOkeyAlmaKontrolu : MonoBehaviour
{
    public static MasadakiOkeyAlmaKontrolu Instance { get; private set; }

    [Header("Okey Alma Kurali")]
    [Tooltip("Ayni sayidan en az kac tas ayni hamlede islenirse masadaki okey alinabilsin (Seri perler icin 2 onerilir)")]
    public int gerekliAyniSayiTasAdedi = 2;

    private int takipEdilenSira = -1;
    private readonly Dictionary<int, List<Tile>> buHamledeIslenenSayiTaslari = new Dictionary<int, List<Tile>>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (gerekliAyniSayiTasAdedi < 2)
        {
            gerekliAyniSayiTasAdedi = 2;
        }
    }

    public void HamleKayitlariniSifirla(int aktifSira)
    {
        takipEdilenSira = aktifSira;
        buHamledeIslenenSayiTaslari.Clear();
    }

    public void TasiHamleyeKaydet(Tile tas, int aktifSira)
    {
        if (tas == null || tas.sahteOkeyMi || tas.okeyMi) return;

        if (takipEdilenSira != aktifSira)
        {
            HamleKayitlariniSifirla(aktifSira);
        }

        if (!buHamledeIslenenSayiTaslari.TryGetValue(tas.sayi, out var liste))
        {
            liste = new List<Tile>();
            buHamledeIslenenSayiTaslari[tas.sayi] = liste;
        }

        if (!liste.Contains(tas))
        {
            liste.Add(tas);
        }
    }

    /// <summary>
    /// Hedef gruptan okey alinabilmesi icin grupta okey bulunmali ve
    /// islenen tasin sayisindan bu hamlede en az gerekliAyniSayiTasAdedi tas islenmis olmalidir.
    /// </summary>
    public bool OkeyAlimiSerbestMi(Tile islenenTas, MasadakiPerGrup hedefGrup, int aktifSira, bool gruptaOkeyVar)
    {
        if (islenenTas == null || hedefGrup == null || !gruptaOkeyVar) return false;
        if (islenenTas.sahteOkeyMi || islenenTas.okeyMi) return false;

        if (takipEdilenSira != aktifSira)
        {
            HamleKayitlariniSifirla(aktifSira);
        }

        int ayniSayiAdedi = 0;
        if (buHamledeIslenenSayiTaslari.TryGetValue(islenenTas.sayi, out var liste))
        {
            foreach (var t in liste)
            {
                if (t != null) ayniSayiAdedi++;
            }
        }

        bool mevcutListede = liste != null && liste.Contains(islenenTas);
        int toplamSayiAdedi = mevcutListede ? ayniSayiAdedi : (ayniSayiAdedi + 1);

        int gerekenAdet = hedefGrup.tur == PerTuru.Seri
            ? Mathf.Max(2, gerekliAyniSayiTasAdedi)
            : 1;

        if (toplamSayiAdedi < gerekenAdet)
        {
            Debug.Log($"[OKEY BEKLEMEDE] {islenenTas.sayi} sayisindan bu hamlede {toplamSayiAdedi}/{gerekenAdet} tas islendi; tek tas ile okey verilmez.");
            return false;
        }

        return true;
    }
}