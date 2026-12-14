using UnityEngine;

public class ElOkeyKontrol : MonoBehaviour
{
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

    public void OkeyleriTersCevir()
    {
        var gosterge = FindObjectOfType<GostergeYeri>();
        if (gosterge == null) return;

        foreach (Transform slot in transform)
        {
            foreach (Transform tasObj in slot)
            {
                Tile tile = tasObj.GetComponent<Tile>();
                if (tile != null && !TasSahteOkeyMi(tile) && gosterge.BuTasOkeyMi(tile))
                {
                    if (tasObj.GetComponent<OkeyKapali>() == null)
                    {
                        tasObj.gameObject.AddComponent<OkeyKapali>();
                    }
                }
            }
        }
    }
}