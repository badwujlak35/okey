using UnityEngine;
using UnityEngine.EventSystems;

public class AtmaAlani : MonoBehaviour, IDropHandler
{
    [Header("Alan Ayari")]
    public bool benimAlanim = true;
    public Vector2 atilanTasBoyutu = new Vector2(80f, 100f);
    public float atilanTasOlcegi = 0.85f;

    public void OnDrop(PointerEventData eventData)
    {
        if (eventData == null || eventData.pointerDrag == null) return;
        Tile tile = eventData.pointerDrag.GetComponent<Tile>();
        if (tile == null) return;

        TasiBirak(tile);
    }

    public bool TasiBirak(Tile tile)
    {
        if (tile == null) return false;
        if (GameRules.Instance == null) GameRules.Instance = FindObjectOfType<GameRules>();

        if (!benimAlanim)
            return false;

        if (GameRules.Instance != null && !GameRules.Instance.SiraBenimdeMi())
        {
            Debug.Log("Sira sende degil!");
            return false;
        }

        // Yandan tas alindiysa ve acmada/islemede kullanilmadiysa:
        // acilan gruplari ve yandan tasi geri al, birakilan tasi da istakaya iade et ve ortadan cekmeye gec.
        bool yandanIadeYapildi = false;
        if (YandanAlmaYoneticisi.Instance != null &&
            YandanAlmaYoneticisi.Instance.AktifYandanTasVarMi() &&
            !YandanAlmaYoneticisi.Instance.YandanTasKullanildiMi())
        {
            YandanAlmaYoneticisi.Instance.YandanTasiEskiYerineDondur();
            YandanAlmaYoneticisi.Instance.AtilanTasiIstakayaDondur(tile);
            yandanIadeYapildi = true;
        }

        if (yandanIadeYapildi)
        {
            if (YandanAlmaYoneticisi.Instance != null)
            {
                YandanAlmaYoneticisi.Instance.TurBittiDurumuTemizle();
            }

            if (GameRules.Instance != null)
            {
                GameRules.Instance.YandanCekmeyiIptalEt();
            }

            int kalanSayi = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.EldekiTaslariAl().Count : 21;
            Debug.Log($"Yandan alinan tas kullanilmadi; perler ve yan tas geri dondu, atilan tas istakaya iade edildi. Elinde {kalanSayi} tas var, ortadan tas cekmelisin!");
            return true;
        }

        if (GameRules.Instance != null && !GameRules.Instance.oyuncuTasCekti)
        {
            Debug.Log("Once tas cekmelisin!");
            return false;
        }

        RectTransform rt = tile.GetComponent<RectTransform>();
        tile.transform.SetParent(transform, false);
        tile.slotParent = transform;
        tile.atildi = true;
        tile.RengiGuncelle();

        if (rt != null)
        {
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one * atilanTasOlcegi;
            rt.sizeDelta = atilanTasBoyutu;
        }

        CanvasGroup cg = tile.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.blocksRaycasts = true;
            cg.alpha = 1f;
        }

        if (YandanAlmaYoneticisi.Instance != null)
        {
            YandanAlmaYoneticisi.Instance.TurBittiDurumuTemizle();
        }

        if (GameRules.Instance != null)
        {
            GameRules.Instance.OyuncuAtti();
            if (ElBitmeYoneticisi.Instance != null)
                ElBitmeYoneticisi.Instance.OyuncuTasAttiKontrol(0, MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.benimAlan : null);
            GameRules.Instance.SiraGecti();
        }

        return true;
    }

    public void BotTasiBirak(Tile tile)
    {
        if (tile == null) return;

        if (YandanAlmaYoneticisi.Instance != null &&
            YandanAlmaYoneticisi.Instance.AcilmadanTasAtilamazKontrolVeGeriDonus())
        {
            return;
        }

        RectTransform rt = tile.GetComponent<RectTransform>();
        tile.transform.SetParent(transform, false);
        tile.slotParent = transform;
        tile.atildi = true;
        tile.RengiGuncelle();

        if (rt != null)
        {
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one * atilanTasOlcegi;
            rt.sizeDelta = atilanTasBoyutu;
        }

        CanvasGroup cg = tile.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.blocksRaycasts = true;
            cg.alpha = 1f;
        }

        if (YandanAlmaYoneticisi.Instance != null)
        {
            YandanAlmaYoneticisi.Instance.TurBittiDurumuTemizle();
        }
    }
}