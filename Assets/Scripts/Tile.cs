using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class Tile : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public int sayi; public int renk; public bool okeyMi = false; public bool sahteOkeyMi = false;
    public Transform slotParent; [HideInInspector] public bool atildi = false;
    [HideInInspector] public Transform ilkKaynakAtmaAlani;
    [Header("Ayarlar")] public float slotYakalamaMesafesi = 140f; public Vector2 istakaTasBoyutu = new Vector2(80f, 100f);
    [Header("Per Surukleme ve Acma Ayarlari")] public bool perGrubunuBeraberSurukle = true; public bool altPerUzunluguAktif = false; [Range(3, 13)] public int hedefPerUzunlugu = 3;
    [Header("Yazi Stili")] public float normalYaziBoyutu = 42f; public float sahteYaziBoyutu = 32f; [Range(0f, 0.25f)] public float yaziOutlineKalinligi = 0.18f;
    MasaYoneticisi masa; Canvas canvas; RectTransform rect; CanvasGroup cg; TextMeshProUGUI sayiText;
    bool surukleniyor = false;
    private readonly List<Tile> beraberSuruklenenGrup = new List<Tile>();
    private readonly Dictionary<Tile, (Transform slot, Vector2 pos, Vector2 size, Vector3 scale)> grupEskiDurumlari = new Dictionary<Tile, (Transform, Vector2, Vector2, Vector3)>();

    void Awake() { masa = FindObjectOfType<MasaYoneticisi>(); canvas = FindObjectOfType<Canvas>(); rect = GetComponent<RectTransform>(); cg = GetComponent<CanvasGroup>(); if (cg == null) cg = gameObject.AddComponent<CanvasGroup>(); sayiText = GetComponentInChildren<TextMeshProUGUI>(true); }
    public void OnPointerClick(PointerEventData eventData) { if (atildi || !enabled) return; if (IslemeYoneticisi.Instance != null) IslemeYoneticisi.Instance.TasiSec(this); }
    string SahteOkeyMetniOlustur() { int gostergeSayi = (MasaYoneticisi.Instance != null && MasaYoneticisi.Instance.okeySayi > 0) ? MasaYoneticisi.Instance.okeySayi : (sayi > 0 ? sayi : 1); return $"{gostergeSayi}\n<b><i><u>S</u></i></b>"; }
    void YaziStiliniUygula(string metin, bool sahteMi, Color yaziRengi) { if (sayiText == null) sayiText = GetComponentInChildren<TextMeshProUGUI>(true); if (sayiText == null) return; sayiText.gameObject.SetActive(true); sayiText.enabled = true; sayiText.richText = true; sayiText.fontStyle = FontStyles.Bold; sayiText.enableWordWrapping = false; sayiText.overflowMode = TextOverflowModes.Overflow; sayiText.fontSize = sahteMi ? sahteYaziBoyutu : normalYaziBoyutu; sayiText.lineSpacing = sahteMi ? -14f : 0f; sayiText.text = metin; sayiText.color = yaziRengi; RectTransform yaziRt = sayiText.rectTransform; if (yaziRt != null) { yaziRt.anchorMin = Vector2.zero; yaziRt.anchorMax = Vector2.one; yaziRt.offsetMin = new Vector2(4f, 4f); yaziRt.offsetMax = new Vector2(-4f, -4f); yaziRt.localScale = Vector3.one; } if (sayiText.fontMaterial != null && sayiText.fontMaterial.HasProperty(ShaderUtilities.ID_OutlineWidth)) { sayiText.fontMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, Mathf.Clamp(yaziOutlineKalinligi, 0f, 0.25f)); sayiText.fontMaterial.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0f, 0f, 0f, 0.35f)); } }
    public void RengiGuncelle() { string metin = sahteOkeyMi ? SahteOkeyMetniOlustur() : sayi.ToString(); TasGorunumunuUygula(renk, metin, sahteOkeyMi); }
    void TasGorunumunuUygula(int r, string yazi, bool sahteMi) { var img = GetComponent<Image>(); Color[] tasZeminRenkleri = { new Color(0.22f, 0.58f, 1.00f, 1f), new Color(0.95f, 0.26f, 0.26f, 1f), new Color(1.00f, 0.85f, 0.18f, 1f), new Color(0.18f, 0.20f, 0.24f, 1f) }; Color[] sabitSayiRenkleri = { new Color(0.06f, 0.08f, 0.12f, 1f), new Color(0.06f, 0.08f, 0.12f, 1f), new Color(0.06f, 0.08f, 0.12f, 1f), new Color(0.96f, 0.96f, 0.96f, 1f) }; if (img != null) { img.enabled = true; if (sahteMi) img.color = new Color(0.72f, 0.45f, 0.92f, 1f); else if (r >= 0 && r < tasZeminRenkleri.Length) img.color = tasZeminRenkleri[r]; else img.color = Color.white; } transform.localRotation = Quaternion.identity; Color hedefYaziRengi; if (sahteMi) hedefYaziRengi = Color.white; else if (r >= 0 && r < sabitSayiRenkleri.Length) hedefYaziRengi = sabitSayiRenkleri[r]; else hedefYaziRengi = new Color(0.06f, 0.08f, 0.12f, 1f); YaziStiliniUygula(yazi, sahteMi, hedefYaziRengi); }
    public void TasiAyarla(int s, int r) { if (s == 0 || gameObject.name.ToLower().Contains("sahte")) { sahteOkeyMi = true; okeyMi = false; } sayi = s; renk = r; string metin = sahteOkeyMi ? SahteOkeyMetniOlustur() : s.ToString(); TasGorunumunuUygula(r, metin, sahteOkeyMi); if (!sahteOkeyMi && MasaYoneticisi.Instance != null) MasaYoneticisi.Instance.TasiOkeyKontrolEt(this); }
    public void OkeyOlarakIsaretle(bool durum) { if (sahteOkeyMi) { okeyMi = false; return; } okeyMi = durum; if (durum) gameObject.name = $"Okey_{renk}_{sayi}"; }
    public void SahteOkeyDegeriAta(int okeySayi, int okeyRenk) { sahteOkeyMi = true; okeyMi = false; gameObject.name = "SahteOkey"; sayi = okeySayi; renk = okeyRenk; TasGorunumunuUygula(okeyRenk, SahteOkeyMetniOlustur(), true); }
    bool YandanAlmaEngelliMi() { if (!atildi) return false; if (transform.parent != null && transform.parent.name.ToLower().Contains("benimatilan")) return true; if (GameRules.Instance == null) GameRules.Instance = FindObjectOfType<GameRules>(); if (GameRules.Instance != null) { if (!GameRules.Instance.SiraBenimdeMi()) return true; if (GameRules.Instance.oyuncuTasCekti || GameRules.Instance.sonCekmeTuru != CekmeTuru.Yok) { return true; } if (!GameRules.Instance.YandanAlabilirMi()) return true; } return false; }

    List<Tile> SuruklenecekPerGrubunuBul()
    {
        var sonuc = new List<Tile>();
        if (!perGrubunuBeraberSurukle || atildi || sahteOkeyMi || masa == null || masa.slotlar == null) return sonuc;
        int myIndex = -1;
        for (int i = 0; i < masa.slotlar.Count; i++) { var slot = masa.slotlar[i]; if (slot != null && slot.childCount > 0 && slot.GetChild(0).GetComponent<Tile>() == this) { myIndex = i; break; } }
        if (myIndex < 0) return sonuc;
        var grup = new List<Tile>(); grup.Add(this);
        for (int i = myIndex - 1; i >= 0; i--) { var slot = masa.slotlar[i]; if (slot == null || slot.childCount == 0) break; var t = slot.GetChild(0).GetComponent<Tile>(); if (t == null || t.atildi) break; grup.Insert(0, t); if (grup.Count >= 13) break; }
        for (int i = myIndex + 1; i < masa.slotlar.Count; i++) { var slot = masa.slotlar[i]; if (slot == null || slot.childCount == 0) break; var t = slot.GetChild(0).GetComponent<Tile>(); if (t == null || t.atildi) break; grup.Add(t); if (grup.Count >= 13) break; }
        if (grup.Count >= 3) { int okeySayi = masa.okeySayi; int okeyRenk = masa.okeyRenk; int puan; if (PerDogrulayici.SeriMi(grup, okeySayi, okeyRenk, out puan)) { sonuc.AddRange(grup); return sonuc; } }
        return new List<Tile>();
    }

    List<Tile> SuruklenecekCiftGrubunuBul()
    {
        var sonuc = new List<Tile>();
        if (masa == null || masa.slotlar == null) return sonuc;
        int myIndex = -1;
        for (int i = 0; i < masa.slotlar.Count; i++)
        {
            var slot = masa.slotlar[i];
            if (slot != null && slot.childCount > 0 && slot.GetChild(0).GetComponent<Tile>() == this)
            { myIndex = i; break; }
        }
        if (myIndex < 0) return sonuc;
        if (myIndex > 0)
        {
            var solSlot = masa.slotlar[myIndex - 1];
            if (solSlot != null && solSlot.childCount > 0)
            {
                var t = solSlot.GetChild(0).GetComponent<Tile>();
                if (t != null && t.sayi == this.sayi && t.renk == this.renk)
                {
                    sonuc.Add(t); sonuc.Add(this); return sonuc;
                }
            }
        }
        return new List<Tile>();
    }

    bool PerAcmaAlanindaMi(PointerEventData eventData) { Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : eventData.pressEventCamera; if (SeriAcici.Instance != null && SeriAcici.Instance.acilanAlan != null) { RectTransform seriRect = SeriAcici.Instance.acilanAlan.GetComponent<RectTransform>(); if (seriRect != null && RectTransformUtility.RectangleContainsScreenPoint(seriRect, eventData.position, cam)) return true; } if (masa != null && masa.ortaAlan != null) { RectTransform ortaRect = masa.ortaAlan.GetComponent<RectTransform>(); if (ortaRect != null && RectTransformUtility.RectangleContainsScreenPoint(ortaRect, eventData.position, cam)) return true; } return false; }
    bool PerGrubunuMasadaAc() { if (beraberSuruklenenGrup.Count < 3 || masa == null) return false; int okeySayi = masa.okeySayi; int okeyRenk = masa.okeyRenk; int puan; if (!PerDogrulayici.SeriMi(beraberSuruklenenGrup, okeySayi, okeyRenk, out puan)) return false; if (SeriAcici.Instance == null) return false; var acilacakPer = new List<Tile>(beraberSuruklenenGrup); foreach (var t in acilacakPer) { if (t == null) continue; Transform vurgu = t.transform.Find("IslekVurgusu"); if (vurgu != null) Destroy(vurgu.gameObject); t.slotParent = null; t.atildi = false; } SeriAcici.Instance.acilanPerler.Add(acilacakPer); if (YandanAlmaYoneticisi.Instance != null) YandanAlmaYoneticisi.Instance.GrupAcmaVeyaIslemedeKullanildi(acilacakPer); if (GameRules.Instance != null) { GameRules.Instance.PerGrubuKaydet(0, PerTuru.Seri, acilacakPer, SeriAcici.Instance.acilanAlan); GameRules.Instance.oyuncuActiMi = true; } masa.elAcildiMi = true; SeriAcici.Instance.TumAcilanPerleriHizala(); if (AcmaEkraniYoneticisi.Instance != null) { AcmaEkraniYoneticisi.Instance.acilanSeriAlani = SeriAcici.Instance.acilanAlan; AcmaEkraniYoneticisi.Instance.AcmaAnimasyonunuBaslat(SeriAcici.Instance.acilanAlan, new Vector2(-590f, 115f)); } beraberSuruklenenGrup.Clear(); grupEskiDurumlari.Clear(); return true; }
    void GrubuEskiYerineDondur() { foreach (var kvp in grupEskiDurumlari) { Tile t = kvp.Key; if (t == null) continue; var (eskiSlot, eskiPos, eskiBoyut, eskiOlcek) = kvp.Value; t.transform.SetParent(eskiSlot != null ? eskiSlot : t.slotParent, false); t.slotParent = eskiSlot; RectTransform tRt = t.GetComponent<RectTransform>(); if (tRt != null) { tRt.anchoredPosition = eskiSlot != null ? Vector2.zero : eskiPos; tRt.sizeDelta = eskiBoyut; tRt.localScale = eskiOlcek; } var tCg = t.GetComponent<CanvasGroup>(); if (tCg != null) { tCg.blocksRaycasts = true; tCg.interactable = true; tCg.alpha = 1f; } } beraberSuruklenenGrup.Clear(); grupEskiDurumlari.Clear(); }
    void GrubuIstakadaSlotlaraYerlestir() { if (beraberSuruklenenGrup.Count == 0 || masa == null || masa.slotlar == null) { GrubuEskiYerineDondur(); return; } Transform hedefSlot = EnYakinSlotuBul() ?? EnYakinBosSlotuBul(); if (hedefSlot == null) { GrubuEskiYerineDondur(); return; } int baslangicIdx = masa.slotlar.IndexOf(hedefSlot); if (baslangicIdx < 0) baslangicIdx = 0; int anaIdx = beraberSuruklenenGrup.IndexOf(this); if (anaIdx < 0) anaIdx = 0; int ilkSlotIdx = Mathf.Clamp(baslangicIdx - anaIdx, 0, Mathf.Max(0, masa.slotlar.Count - beraberSuruklenenGrup.Count)); foreach (var t in beraberSuruklenenGrup) { if (t == null) continue; t.transform.SetParent(masa.benimAlan != null ? masa.benimAlan : canvas.transform, false); } int yerlestirilen = 0; for (int i = 0; i < beraberSuruklenenGrup.Count; i++) { Tile t = beraberSuruklenenGrup[i]; if (t == null) continue; Transform uygunSlot = null; for (int sIdx = ilkSlotIdx + i; sIdx < masa.slotlar.Count; sIdx++) { var aday = masa.slotlar[sIdx]; if (aday != null && aday.childCount == 0) { uygunSlot = aday; break; } } if (uygunSlot == null) uygunSlot = EnYakinBosSlotuBul(); if (uygunSlot == null) { GrubuEskiYerineDondur(); return; } t.transform.SetParent(uygunSlot, false); t.slotParent = uygunSlot; t.atildi = false; RectTransform tRt = t.GetComponent<RectTransform>(); if (tRt != null) { tRt.anchoredPosition = Vector2.zero; tRt.sizeDelta = istakaTasBoyutu; tRt.localScale = Vector3.one; tRt.localRotation = Quaternion.identity; } var tCg = t.GetComponent<CanvasGroup>(); if (tCg != null) { tCg.blocksRaycasts = true; tCg.interactable = true; tCg.alpha = 1f; } yerlestirilen++; } if (yerlestirilen == 0) { GrubuEskiYerineDondur(); return; } beraberSuruklenenGrup.Clear(); grupEskiDurumlari.Clear(); }
    bool ArayaKaydirarakYerlestir(int hedefIndex) { if (masa == null || masa.slotlar == null) return false; if (hedefIndex < 0 || hedefIndex >= masa.slotlar.Count) return false; if (masa.slotlar[hedefIndex].childCount == 0) { SlotaYerlestir(masa.slotlar[hedefIndex], istakaTasBoyutu, Vector3.one); return true; } int bosIndex = -1; for (int i = hedefIndex; i < masa.slotlar.Count; i++) { if (masa.slotlar[i].childCount == 0) { bosIndex = i; break; } } if (bosIndex != -1) { for (int i = bosIndex; i > hedefIndex; i--) { var onceki = masa.slotlar[i - 1]; var simdiki = masa.slotlar[i]; if (onceki.childCount > 0) { Transform t = onceki.GetChild(0); t.SetParent(simdiki, false); var tc = t.GetComponent<Tile>(); if (tc != null) tc.slotParent = simdiki; RectTransform rt = t.GetComponent<RectTransform>(); if (rt != null) { rt.anchoredPosition = Vector2.zero; rt.localScale = Vector3.one; rt.sizeDelta = istakaTasBoyutu; } } } SlotaYerlestir(masa.slotlar[hedefIndex], istakaTasBoyutu, Vector3.one); return true; } bosIndex = -1; for (int i = hedefIndex; i >= 0; i--) { if (masa.slotlar[i].childCount == 0) { bosIndex = i; break; } } if (bosIndex != -1) { for (int i = bosIndex; i < hedefIndex; i++) { var sonraki = masa.slotlar[i + 1]; var simdiki = masa.slotlar[i]; if (sonraki.childCount > 0) { Transform t = sonraki.GetChild(0); t.SetParent(simdiki, false); var tc = t.GetComponent<Tile>(); if (tc != null) tc.slotParent = simdiki; RectTransform rt = t.GetComponent<RectTransform>(); if (rt != null) { rt.anchoredPosition = Vector2.zero; rt.localScale = Vector3.one; rt.sizeDelta = istakaTasBoyutu; } } } SlotaYerlestir(masa.slotlar[hedefIndex], istakaTasBoyutu, Vector3.one); return true; } Transform hedefSlot = masa.slotlar[hedefIndex]; if (hedefSlot.childCount > 0 && slotParent != null) { Transform digerTas = hedefSlot.GetChild(0); digerTas.SetParent(slotParent, false); Tile digerTile = digerTas.GetComponent<Tile>(); if (digerTile != null) digerTile.slotParent = slotParent; RectTransform digerRect = digerTas.GetComponent<RectTransform>(); if (digerRect != null) { digerRect.anchoredPosition = Vector2.zero; digerRect.localScale = Vector3.one; digerRect.sizeDelta = istakaTasBoyutu; } SlotaYerlestir(hedefSlot, istakaTasBoyutu, Vector3.one); return true; } return false; }

    bool MasadaAcikPerTasiMi()
    {
        if (transform.parent == null) return false;
        if (SeriAcici.Instance != null && SeriAcici.Instance.acilanAlan != null)
            if (transform.IsChildOf(SeriAcici.Instance.acilanAlan)) return true;
        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftAlani != null)
            if (transform.IsChildOf(CiftAcici.Instance.acilanCiftAlani)) return true;
        if (MasaYoneticisi.Instance != null && MasaYoneticisi.Instance.ortaAlan != null)
            if (transform.IsChildOf(MasaYoneticisi.Instance.ortaAlan)) return true;
        if (IslemeYoneticisi.Instance != null && IslemeYoneticisi.Instance.islemeAlani != null)
            if (transform.IsChildOf(IslemeYoneticisi.Instance.islemeAlani)) return true;
        if (GameRules.Instance != null && GameRules.Instance.masadakiPerler != null)
        {
            foreach (var g in GameRules.Instance.masadakiPerler)
                if (g != null && g.perTaslari != null && g.perTaslari.Contains(this)) return true;
        }
        return false;
    }

    public void EtkilesimiAc()
    {
        enabled = true;
        gameObject.SetActive(true);
        if (cg == null) cg = GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.blocksRaycasts = true;
            cg.interactable = true;
            cg.alpha = 1f;
        }
        var img = GetComponent<Image>();
        if (img != null)
        {
            img.enabled = true;
            img.raycastTarget = true;
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (MasadaAcikPerTasiMi())
        {
            surukleniyor = false;
            return;
        }

        surukleniyor = false; beraberSuruklenenGrup.Clear(); grupEskiDurumlari.Clear();
        if (masa == null) masa = FindObjectOfType<MasaYoneticisi>(); if (canvas == null) canvas = FindObjectOfType<Canvas>(); if (rect == null) rect = GetComponent<RectTransform>();
        if (YandanAlmaEngelliMi()) return;

        if (atildi && transform.parent != null &&
            (transform.parent.GetComponent<AtmaAlani>() != null || transform.parent.name.ToLower().Contains("atilan")))
        {
            ilkKaynakAtmaAlani = transform.parent;
        }

        if (IslemeYoneticisi.Instance != null && !atildi) IslemeYoneticisi.Instance.TasiSec(this);
        surukleniyor = true; slotParent = transform.parent;

        var perGrubu = SuruklenecekPerGrubunuBul();
        if (perGrubu.Count >= 3)
        {
            beraberSuruklenenGrup.AddRange(perGrubu); Vector2 anaEkranPoz = rect.position; int anaIdx = beraberSuruklenenGrup.IndexOf(this);
            for (int i = 0; i < beraberSuruklenenGrup.Count; i++) { Tile t = beraberSuruklenenGrup[i]; if (t == null) continue; RectTransform tRt = t.GetComponent<RectTransform>(); if (tRt != null) { grupEskiDurumlari[t] = (t.transform.parent, tRt.anchoredPosition, tRt.sizeDelta, tRt.localScale); t.transform.SetParent(canvas.transform, true); t.transform.SetAsLastSibling(); if (t != this) { float offsetX = (i - anaIdx) * 46f * canvas.scaleFactor; tRt.position = anaEkranPoz + new Vector2(offsetX, 0f); } } var tCg = t.GetComponent<CanvasGroup>(); if (tCg != null) { tCg.blocksRaycasts = false; tCg.alpha = 0.8f; } }
            return;
        }

        var ciftGrubu = SuruklenecekCiftGrubunuBul();
        if (ciftGrubu.Count == 2)
        {
            beraberSuruklenenGrup.AddRange(ciftGrubu); Vector2 anaEkranPoz = rect.position; int anaIdx = beraberSuruklenenGrup.IndexOf(this);
            for (int i = 0; i < beraberSuruklenenGrup.Count; i++) { Tile t = beraberSuruklenenGrup[i]; if (t == null) continue; RectTransform tRt = t.GetComponent<RectTransform>(); if (tRt != null) { grupEskiDurumlari[t] = (t.transform.parent, tRt.anchoredPosition, tRt.sizeDelta, tRt.localScale); t.transform.SetParent(canvas.transform, true); t.transform.SetAsLastSibling(); if (t != this) { float offsetX = (i - anaIdx) * 46f * canvas.scaleFactor; tRt.position = anaEkranPoz + new Vector2(offsetX, 0f); } } var tCg = t.GetComponent<CanvasGroup>(); if (tCg != null) { tCg.blocksRaycasts = false; tCg.alpha = 0.8f; } }
            return;
        }

        transform.SetParent(canvas.transform, true); transform.SetAsLastSibling(); if (cg != null) { cg.blocksRaycasts = false; cg.alpha = 0.75f; }
    }

    public void OnDrag(PointerEventData eventData) { if (!surukleniyor || rect == null || canvas == null) return; Vector2 delta = eventData.delta / canvas.scaleFactor; if (beraberSuruklenenGrup.Count > 0) { foreach (var t in beraberSuruklenenGrup) { if (t == null) continue; RectTransform tRt = t.GetComponent<RectTransform>(); if (tRt != null) tRt.anchoredPosition += delta; } return; } rect.anchoredPosition += delta; }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!surukleniyor) return;
        surukleniyor = false;
        if (rect == null) rect = GetComponent<RectTransform>();
        if (masa == null) masa = FindObjectOfType<MasaYoneticisi>();
        if (beraberSuruklenenGrup.Count > 0) { if (PerAcmaAlanindaMi(eventData) && PerGrubunuMasadaAc()) return; GrubuIstakadaSlotlaraYerlestir(); return; }
        EtkilesimiAc();

        if (atildi)
        {
            if (YandanAlmaEngelliMi()) { EskiYerineDon(); return; }
            Transform hedefSlot = EnYakinBosSlotuBul();
            if (hedefSlot != null)
            {
                if (YandanAlmaYoneticisi.Instance != null)
                    YandanAlmaYoneticisi.Instance.YandanTasAlindi(this, botMu: false);
                SlotaYerlestir(hedefSlot, istakaTasBoyutu, Vector3.one);
                atildi = false;
                if (GameRules.Instance != null) GameRules.Instance.OyuncuYandanAldi();
                if (masa != null) masa.TasCekildi();
            }
            else EskiYerineDon();
            return;
        }

        AtmaAlani atmaAlani = AtmaAlaniUzerindeMi(eventData);
        if (atmaAlani != null)
        {
            if (YandanAlmaYoneticisi.Instance != null &&
                YandanAlmaYoneticisi.Instance.AcilmadanTasAtilamazKontrolVeGeriDonus())
            {
                return;
            }

            if (!atmaAlani.TasiBirak(this)) EskiYerineDon();
            return;
        }

        if (IslemeYoneticisi.Instance != null) { Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : eventData.pressEventCamera; if (IslemeYoneticisi.Instance.MasayaBirakildigindaIsle(this, eventData.position, cam)) { return; } }
        Transform enYakinSlot = EnYakinSlotuBul();
        if (enYakinSlot != null) { int hedefIdx = masa.slotlar.IndexOf(enYakinSlot); if (hedefIdx >= 0) { if (!ArayaKaydirarakYerlestir(hedefIdx)) EskiYerineDon(); } else SlotaYerlestir(enYakinSlot, istakaTasBoyutu, Vector3.one); }
        else EskiYerineDon();
    }

    Transform EnYakinSlotuBul() { if (masa == null || masa.slotlar == null) return null; Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : null; foreach (var slot in masa.slotlar) { if (slot == null) continue; RectTransform slotRt = slot.GetComponent<RectTransform>(); if (slotRt != null && RectTransformUtility.RectangleContainsScreenPoint(slotRt, rect.position, cam)) return slot; } Transform enYakin = null; float enKisaMesafe = float.MaxValue; foreach (var slot in masa.slotlar) { if (slot == null) continue; float mesafe = Vector2.Distance(rect.position, slot.position); if (mesafe < enKisaMesafe) { enKisaMesafe = mesafe; enYakin = slot; } } float maxMesafe = 120f * (canvas != null ? canvas.scaleFactor : 1f); if (enKisaMesafe > maxMesafe) return null; return enYakin; }
    Transform EnYakinBosSlotuBul() { if (masa == null || masa.slotlar == null) return null; foreach (var slot in masa.slotlar) { if (slot != null && slot.childCount == 0) return slot; } return null; }

    AtmaAlani AtmaAlaniUzerindeMi(PointerEventData eventData)
    {
        if (eventData.pointerEnter != null)
        {
            AtmaAlani alan = eventData.pointerEnter.GetComponentInParent<AtmaAlani>();
            if (alan != null) return alan;
        }

        Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? canvas.worldCamera
            : eventData.pressEventCamera;

        AtmaAlani[] tumAlanlar = FindObjectsOfType<AtmaAlani>();
        foreach (var alan in tumAlanlar)
        {
            if (alan == null) continue;
            RectTransform alanRect = alan.GetComponent<RectTransform>();
            if (alanRect != null && RectTransformUtility.RectangleContainsScreenPoint(alanRect, eventData.position, cam))
                return alan;
        }

        return null;
    }

    void SlotaYerlestir(Transform hedefSlot, Vector2 boyut, Vector3 olcek) { transform.SetParent(hedefSlot, false); slotParent = hedefSlot; rect.anchoredPosition = Vector2.zero; rect.localScale = olcek; rect.sizeDelta = boyut; }
    void EskiYerineDon() { EtkilesimiAc(); if (slotParent != null) transform.SetParent(slotParent, false); rect.anchoredPosition = Vector2.zero; rect.localScale = Vector3.one; rect.sizeDelta = istakaTasBoyutu; }
}