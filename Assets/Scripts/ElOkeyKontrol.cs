using UnityEngine;

public class ElOkeyKontrol : MonoBehaviour
{
    void Start()
    {
        Invoke(nameof(OkeyleriTersCevir), 0.6f);
    }

    public void OkeyleriTersCevir()
    {
        var gosterge = FindObjectOfType<GostergeYeri>();
        if (gosterge == null) return;

        int okeyBulundu = 0;

        foreach (Transform slot in transform)
        {
            foreach (Transform tasObj in slot)
            {
                Tile tile = tasObj.GetComponent<Tile>();
                if (tile != null && gosterge.BuTasOkeyMi(tile))
                {
                    if (tasObj.GetComponent<OkeyKapali>() == null)
                    {
                        tasObj.gameObject.AddComponent<OkeyKapali>();
                        okeyBulundu++;
                    }
                }
            }
        }

        // EĞER HİÇ OKEY YOKSA, İLK TAŞI OKEY YAP (TEST İÇİN)
        if (okeyBulundu == 0)
        {
            foreach (Transform slot in transform)
            {
                foreach (Transform tasObj in slot)
                {
                    Tile tile = tasObj.GetComponent<Tile>();
                    if (tile != null)
                    {
                        tile.TasiAyarla(gosterge.okeyNumara, gosterge.okeyRenk);
                        tasObj.gameObject.AddComponent<OkeyKapali>();
                        Debug.Log("TEST İÇİN ZORLA OKEY VERİLDİ!");
                        return;
                    }
                }
            }
        }
    }
}