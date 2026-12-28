using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class YandanAlmaYoneticisi : MonoBehaviour
{
    public static YandanAlmaYoneticisi Instance { get; private set; }

    [Header("Kural Ayarlari")]
    public bool yandanAlinanTasiAcamazsaGeriDondur = true;
    public bool botlarIcinDeGecerli = true;
    public bool acilanPerleriDeGeriAl = true;

    [Header("Hedef Alan (Inspector'dan Surukle)")]
    public Transform solAtmaAlani;

    [Header("Durum (Salt Okunur Takip)")]
    [SerializeField] private Tile yandanAlinanTas;
    [SerializeField] private Transform ilkAlinanAtmaAlani;
    [SerializeField] private Transform eskiAtmaParent;
    [SerializeField] private Vector2 eskiAtmaAnchoredPos;
    [SerializeField] private Vector2 eskiAtmaBoyutu;
    [SerializeField] private Vector3 eskiAtmaOlcegi;
    [SerializeField] private bool yandanTasKullanildiMi = false;
    [SerializeField] private bool alanBotMu = false;

    private readonly List<List<Tile>> buTurAcilanSeriler = new List<List<Tile>>();
    private readonly List<List<Tile>> buTurAcilanCiftler = new List<List<Tile>>();
    private bool oncekiElAcildiMi = false;
    private bool oncekiOyuncuActiMi = false;
    private bool oncekiCiftAcildiMi = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    bool DuzOkeyAktifMi()
    {
        return DuzOkeyYoneticisi.Instance != null && DuzOkeyYoneticisi.Instance.DuzOkeyAktifMi();
    }

    public bool AktifYandanTasVarMi()
    {
        if (yandanAlinanTas == null) return false;
        if (alanBotMu && !botlarIcinDeGecerli) return false;
        return true;
    }

    public bool YandanTasKullanildiMi()
    {
        return yandanTasKullanildiMi;
    }

    Transform HedefAtmaAlaniniBul(Tile tas = null)
    {
        if (solAtmaAlani != null)
            return solAtmaAlani;

        if (ilkAlinanAtmaAlani != null)
            return ilkAlinanAtmaAlani;

        if (eskiAtmaParent != null)
            return eskiAtmaParent;

        GameObject solAlan = GameObject.Find("SolAtilanAlani");
        if (solAlan != null) return solAlan.transform;

        return null;
    }

    public void YandanTasAlindi(Tile tas, bool botMu = false)
    {
        if (tas == null)
        {
            DurumuTemizle();
            return;
        }
        if (botMu && !botlarIcinDeGecerli)
        {
            DurumuTemizle();
            return;
        }

        DurumuTemizle();

        yandanAlinanTas = tas;
        alanBotMu = botMu;
        yandanTasKullanildiMi = DuzOkeyAktifMi();

        MasaYoneticisi masa = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance : FindAnyObjectByType<MasaYoneticisi>();
        oncekiElAcildiMi = masa != null && masa.elAcildiMi;
        oncekiOyuncuActiMi = GameRules.Instance != null && GameRules.Instance.oyuncuActiMi;
        oncekiCiftAcildiMi = CiftAcici.Instance != null && CiftAcici.Instance.ciftAcildiMi;

        Transform hedef = solAtmaAlani != null ? solAtmaAlani : GameObject.Find("SolAtilanAlani")?.transform;
        ilkAlinanAtmaAlani = hedef;
        eskiAtmaParent = hedef;

        if (tas != null && hedef != null)
            tas.ilkKaynakAtmaAlani = hedef;

        eskiAtmaAnchoredPos = Vector2.zero;
        eskiAtmaBoyutu = new Vector2(80f, 100f);
        eskiAtmaOlcegi = Vector3.one * 0.85f;

        if (!botMu && YandanGeriButonuYoneticisi.Instance != null)
            YandanGeriButonuYoneticisi.Instance.YandanAlimKaydet(tas);
    }

    public void AcilanSeriGrubuKaydet(List<Tile> grup)
    {
        if (!AktifYandanTasVarMi() || grup == null || grup.Count == 0) return;
        if (!buTurAcilanSeriler.Contains(grup)) buTurAcilanSeriler.Add(grup);
        if (yandanAlinanTas != null && grup.Contains(yandanAlinanTas)) yandanTasKullanildiMi = true;
    }

    public void AcilanCiftGrubuKaydet(List<Tile> grup)
    {
        if (!AktifYandanTasVarMi() || grup == null || grup.Count == 0) return;
        if (!buTurAcilanCiftler.Contains(grup)) buTurAcilanCiftler.Add(grup);
        if (yandanAlinanTas != null && grup.Contains(yandanAlinanTas)) yandanTasKullanildiMi = true;
    }

    public void TasAcmaVeyaIslemedeKullanildi(Tile tas)
    {
        if (tas == null || yandanAlinanTas == null) return;
        if (tas == yandanAlinanTas)
        {
            yandanTasKullanildiMi = true;
        }
    }

    public void GrupAcmaVeyaIslemedeKullanildi(IEnumerable<Tile> taslar)
    {
        if (taslar == null || yandanAlinanTas == null) return;
        foreach (var t in taslar)
        {
            if (t == yandanAlinanTas)
            {
                yandanTasKullanildiMi = true;
                break;
            }
        }
    }

    public void AtilanTasiIstakayaDondur(Tile atilanTas)
    {
        if (atilanTas == null || atilanTas == yandanAlinanTas) return;

        MasaYoneticisi masa = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance : FindAnyObjectByType<MasaYoneticisi>();
        Transform hedefSlot = null;

        if (masa != null && masa.slotlar != null)
        {
            if (atilanTas.slotParent != null && atilanTas.slotParent.childCount == 0 && masa.slotlar.Contains(atilanTas.slotParent))
            {
                hedefSlot = atilanTas.slotParent;
            }
            else
            {
                foreach (var s in masa.slotlar)
                {
                    if (s != null && s.childCount == 0)
                    {
                        hedefSlot = s;
                        break;
                    }
                }
            }
        }

        if (hedefSlot != null)
        {
            atilanTas.transform.SetParent(hedefSlot, false);
            atilanTas.slotParent = hedefSlot;
        }
        else if (masa != null && masa.benimAlan != null)
        {
            atilanTas.transform.SetParent(masa.benimAlan, false);
            atilanTas.slotParent = null;
        }

        atilanTas.atildi = false;
        atilanTas.tersDonmusMu = false;
        atilanTas.EtkilesimiAc();
        atilanTas.RengiGuncelle();

        RectTransform rt = atilanTas.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = atilanTas.istakaTasBoyutu;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
        }
    }

    public bool AcilmadanTasAtilamazKontrolVeGeriDonus(Tile atilanTas = null)
    {
        if (DuzOkeyAktifMi())
        {
            DurumuTemizle();
            return false;
        }

        if (!yandanAlinanTasiAcamazsaGeriDondur) return false;
        if (!AktifYandanTasVarMi()) return false;
        if (yandanTasKullanildiMi) return false;

        AtilanTasiIstakayaDondur(atilanTas);
        YandanTasiEskiYerineDondur();
        return false;
    }

    void BuTurAcilanGruplariGeriAl(MasaYoneticisi masa)
    {
        if (!acilanPerleriDeGeriAl) return;

        List<Tile> geriAlinacakTaslar = new List<Tile>();

        if (SeriAcici.Instance != null && SeriAcici.Instance.acilanPerler != null)
        {
            foreach (var grup in buTurAcilanSeriler)
            {
                if (grup == null) continue;
                foreach (var t in grup)
                {
                    if (t != null && t != yandanAlinanTas && !geriAlinacakTaslar.Contains(t))
                        geriAlinacakTaslar.Add(t);
                }
                SeriAcici.Instance.acilanPerler.Remove(grup);
                if (GameRules.Instance != null && GameRules.Instance.masadakiPerler != null)
                    GameRules.Instance.masadakiPerler.RemoveAll(g => g != null && g.perTaslari == grup);
            }
            SeriAcici.Instance.TumAcilanPerleriHizala();
        }

        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftler != null)
        {
            foreach (var grup in buTurAcilanCiftler)
            {
                if (grup == null) continue;
                foreach (var t in grup)
                {
                    if (t != null && t != yandanAlinanTas && !geriAlinacakTaslar.Contains(t))
                        geriAlinacakTaslar.Add(t);
                }
                CiftAcici.Instance.acilanCiftler.Remove(grup);
                if (GameRules.Instance != null && GameRules.Instance.masadakiPerler != null)
                    GameRules.Instance.masadakiPerler.RemoveAll(g => g != null && g.perTaslari == grup);
            }
            CiftAcici.Instance.TumAcilanCiftleriHizala();
        }

        if (masa != null && masa.slotlar != null)
        {
            foreach (var t in geriAlinacakTaslar)
            {
                if (t == null) continue;
                Transform bosSlot = null;
                foreach (var s in masa.slotlar)
                {
                    if (s != null && s.childCount == 0) { bosSlot = s; break; }
                }

                if (bosSlot != null)
                {
                    t.transform.SetParent(bosSlot, false);
                    t.slotParent = bosSlot;
                }
                else if (masa.benimAlan != null)
                {
                    t.transform.SetParent(masa.benimAlan, false);
                }

                t.atildi = false;
                t.EtkilesimiAc();
                t.RengiGuncelle();

                RectTransform tRt = t.GetComponent<RectTransform>();
                if (tRt != null)
                {
                    tRt.anchorMin = new Vector2(0.5f, 0.5f);
                    tRt.anchorMax = new Vector2(0.5f, 0.5f);
                    tRt.pivot = new Vector2(0.5f, 0.5f);
                    tRt.anchoredPosition = Vector2.zero;
                    tRt.sizeDelta = t.istakaTasBoyutu;
                    tRt.localScale = Vector3.one;
                    tRt.localRotation = Quaternion.identity;
                }
            }
        }

        if (masa != null) masa.elAcildiMi = oncekiElAcildiMi;
        if (GameRules.Instance != null) GameRules.Instance.oyuncuActiMi = oncekiOyuncuActiMi;
        if (CiftAcici.Instance != null) CiftAcici.Instance.ciftAcildiMi = oncekiCiftAcildiMi;
    }

    public void YandanTasiEskiYerineDondur()
    {
        if (!alanBotMu)
        {
            if (GameRules.Instance != null)
                GameRules.Instance.YandanCekmeyiIptalEt();

            MasaYoneticisi m = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance : FindAnyObjectByType<MasaYoneticisi>();
            if (m != null)
                m.oyuncuTasCektiMi = false;
        }

        if (yandanAlinanTas == null)
        {
            DurumuTemizle();
            return;
        }

        MasaYoneticisi masa = MasaYoneticisi.Instance != null ? MasaYoneticisi.Instance : FindAnyObjectByType<MasaYoneticisi>();
        BuTurAcilanGruplariGeriAl(masa);

        Tile tas = yandanAlinanTas;
        Transform hedefAlan = HedefAtmaAlaniniBul(tas);
        Vector2 hedefPos = Vector2.zero;
        Vector2 hedefBoyut = new Vector2(80f, 100f);
        Vector3 hedefOlcek = Vector3.one * 0.85f;

        if (hedefAlan != null)
        {
            tas.ilkKaynakAtmaAlani = hedefAlan;
            AtmaAlani alanBileseni = hedefAlan.GetComponent<AtmaAlani>();
            if (alanBileseni != null)
            {
                hedefBoyut = alanBileseni.atilanTasBoyutu;
                hedefOlcek = Vector3.one * alanBileseni.atilanTasOlcegi;
            }
        }

        TasiAtmaAlaninaYerlestir(tas, hedefAlan, hedefPos, hedefBoyut, hedefOlcek);

        StartCoroutine(GeriDonusuBirFrameSonraSabitle(tas, hedefAlan, hedefPos, hedefBoyut, hedefOlcek));

        DurumuTemizle();
    }

    void TasiAtmaAlaninaYerlestir(Tile tas, Transform hedefAlan, Vector2 anchoredPos, Vector2 boyut, Vector3 olcek)
    {
        if (tas == null) return;

        if (hedefAlan != null)
        {
            tas.transform.SetParent(hedefAlan, false);
            tas.slotParent = hedefAlan;
            tas.ilkKaynakAtmaAlani = hedefAlan;
        }

        tas.atildi = true;
        tas.EtkilesimiAc();

        RectTransform rt = tas.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = boyut.sqrMagnitude > 1f ? boyut : new Vector2(80f, 100f);
            rt.localScale = olcek.sqrMagnitude > 0.001f ? olcek : (Vector3.one * 0.85f);
            rt.localRotation = Quaternion.identity;
        }

        tas.RengiGuncelle();
    }

    IEnumerator GeriDonusuBirFrameSonraSabitle(
        Tile tas,
        Transform hedefAlan,
        Vector2 anchoredPos,
        Vector2 boyut,
        Vector3 olcek)
    {
        for (int i = 0; i < 3; i++)
            yield return null;

        if (tas == null) yield break;

        Transform sabitAlan = solAtmaAlani != null ? solAtmaAlani : hedefAlan;
        if (sabitAlan != null)
        {
            TasiAtmaAlaninaYerlestir(tas, sabitAlan, anchoredPos, boyut, olcek);
            tas.transform.SetAsLastSibling();
        }
        else
        {
            tas.EtkilesimiAc();
        }
    }

    public void TurBittiDurumuTemizle()
    {
        DurumuTemizle();
    }

    void DurumuTemizle()
    {
        yandanAlinanTas = null;
        ilkAlinanAtmaAlani = null;
        eskiAtmaParent = null;
        eskiAtmaAnchoredPos = Vector2.zero;
        eskiAtmaBoyutu = Vector2.zero;
        eskiAtmaOlcegi = Vector3.one;
        yandanTasKullanildiMi = false;
        alanBotMu = false;
        buTurAcilanSeriler.Clear();
        buTurAcilanCiftler.Clear();
        oncekiElAcildiMi = false;
        oncekiOyuncuActiMi = false;
        oncekiCiftAcildiMi = false;
    }
}