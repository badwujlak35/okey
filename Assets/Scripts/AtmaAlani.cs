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

        Transform hedefSlot = HedefSlotuBul(eventData);
        if (hedefSlot != null)
        {
            tile.slotParent = hedefSlot;
            tile.transform.SetParent(hedefSlot, false);
            var rt = tile.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = Vector2.zero;
                rt.localScale = Vector3.one;
                rt.localRotation = Quaternion.identity;
            }
        }

        TasiBirak(tile);
    }

    private Transform HedefSlotuBul(PointerEventData eventData)
    {
        var go = eventData.pointerCurrentRaycast.gameObject;
        if (go == null) return null;

        // Bırakılan obje doğrudan bir slot ise onu al, taş/alt obje ise parent'ına bak
        if (go.GetComponent<Tile>() != null && go.transform.parent != null)
            return go.transform.parent;

        return go.transform;
    }

    public bool TasiBirak(Tile tile)
    {
        if (tile == null) return false;
        if (GameRules.Instance == null) GameRules.Instance = FindAnyObjectByType<GameRules>();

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

        bool elBitti = false;
        if (ElBitmeYoneticisi.Instance != null)
        {
            Transform alanRef = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance.benimAlan : null;
            int kalanEldeki = KalanAtilmamisTasSayisi(tile, alanRef);
            bool duzAktif = DuzOkeyYoneticisi.Instance != null && DuzOkeyYoneticisi.Instance.DuzOkeyAktifMi();

            Debug.Log($"[DUZ_BITIS_DEBUG] aktif={duzAktif} kalan={kalanEldeki} elBitti={ElBitmeYoneticisi.Instance.elBittiMi} basladi={GameRules.oyunBasladi}");

            ElBitmeYoneticisi.Instance.OyuncuTasAttiKontrol(0, alanRef);

            if (!ElBitmeYoneticisi.Instance.elBittiMi && duzAktif && kalanEldeki <= 0)
            {
                bool ciftBitis = CiftAcici.Instance != null && CiftAcici.Instance.ciftAcildiMi;
                ElBitmeYoneticisi.Instance.DuzOkeyBitisiniTetikle(0, ciftBitis, false, tile);
            }

            elBitti = ElBitmeYoneticisi.Instance.elBittiMi;
        }

        if (GameRules.Instance != null)
        {
            GameRules.Instance.OyuncuAtti();
            if (!elBitti)
                GameRules.Instance.SiraGecti();
        }

        return true;
    }

    int KalanAtilmamisTasSayisi(Tile sonAtilan, Transform alanRef)
    {
        if (MasaYoneticisi.Instance == null) return 1;

        int kalan = 0;
        var taslar = MasaYoneticisi.Instance.EldekiTaslariAl();
        if (taslar != null)
        {
            for (int i = 0; i < taslar.Count; i++)
            {
                var t = taslar[i];
                if (t == null || t == sonAtilan || !t.enabled || !t.gameObject.activeInHierarchy || t.atildi) continue;
                kalan++;
            }
        }

        if (kalan == 0 && alanRef != null)
        {
            var cocukTaslar = alanRef.GetComponentsInChildren<Tile>(false);
            for (int i = 0; i < cocukTaslar.Length; i++)
            {
                var t = cocukTaslar[i];
                if (t == null || t == sonAtilan || t.atildi) continue;
                kalan++;
            }
        }

        return kalan;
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