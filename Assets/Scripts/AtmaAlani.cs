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

        // Yandan tas alindiysa ve acmada/islemede kullanilmadiysa atmaya izin verme, ilk aldigi alana (SolAtilanAlani) geri dondur
        if (YandanAlmaYoneticisi.Instance != null &&
            YandanAlmaYoneticisi.Instance.AcilmadanTasAtilamazKontrolVeGeriDonus())
        {
            return false;
        }

        if (!benimAlanim)
            return false;

        if (GameRules.Instance != null)
        {
            if (!GameRules.Instance.SiraBenimdeMi())
            {
                Debug.Log("Sira sende degil!");
                return false;
            }

            if (!GameRules.Instance.oyuncuTasCekti)
            {
                Debug.Log("Once tas cekmelisin!");
                return false;
            }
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