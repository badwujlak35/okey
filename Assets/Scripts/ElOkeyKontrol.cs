using UnityEngine;

public class ElOkeyKontrol : MonoBehaviour
{
    public static ElOkeyKontrol Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        Invoke(nameof(OkeyleriTersCevir), 0.6f);
    }

    bool TasSahteOkeyMi(Tile t)
    {
        if (t == null) return false;
        if (t.sahteOkeyMi) return true;
        string ad = t.name.ToLower();
        return ad.Contains("sahte") || t.sayi == 0;
    }

    public bool OkeyKapaliDurumunuDegistir(Tile tile)
    {
        if (tile == null || TasSahteOkeyMi(tile)) return false;

        var gosterge = FindAnyObjectByType<GostergeYeri>();
        if (gosterge == null || !gosterge.BuTasOkeyMi(tile)) return false;

        var kapali = tile.GetComponent<OkeyKapali>();
        if (kapali != null)
        {
            Destroy(kapali);
            tile.tersDonmusMu = false;
            tile.okeyMi = true;
            tile.RengiGuncelle();
            Debug.Log($"[OKEY ACILDI] Renk: {tile.renk}, Sayi: {tile.sayi}");
            return true;
        }
        else
        {
            tile.gameObject.AddComponent<OkeyKapali>();
            tile.tersDonmusMu = true;
            tile.okeyMi = true;
            tile.RengiGuncelle();
            Debug.Log($"[OKEY TERS CEVRILDI] Renk: {tile.renk}, Sayi: {tile.sayi}");
            return true;
        }
    }

    public void OkeyleriTersCevir()
    {
        var gosterge = FindAnyObjectByType<GostergeYeri>();
        if (gosterge == null) return;

        foreach (Transform slot in transform)
        {
            foreach (Transform tasObj in slot)
            {
                Tile tile = tasObj.GetComponent<Tile>();
                if (tile != null && !TasSahteOkeyMi(tile) && gosterge.BuTasOkeyMi(tile))
                {
                    tile.okeyMi = true;
                    tile.tersDonmusMu = true;
                    if (tasObj.GetComponent<OkeyKapali>() == null)
                    {
                        tasObj.gameObject.AddComponent<OkeyKapali>();
                    }
                    tile.RengiGuncelle();
                }
            }
        }
    }
}