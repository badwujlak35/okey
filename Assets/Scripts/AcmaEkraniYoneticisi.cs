using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AcmaEkraniYoneticisi : MonoBehaviour
{
    public static AcmaEkraniYoneticisi Instance { get; private set; }

    [Header("Gizlenecek Normal Oyun Elemanları")]
    public GameObject[] gizlenecekObjeler; // BenimAlan, OrtaAlan, Deste, AltButonlar vb.

    [Header("Açma Ekranı Ayarları")]
    public Transform acilanSeriAlani;
    public Vector2 tamEkranKonum = Vector2.zero;
    public Vector2 tamEkranBoyut = new Vector2(1400f, 750f);

    [Header("Normal Masa Küçük Görünüm Ayarları")]
    public Vector2 normalMasaKonum = new Vector2(-480f, 60f);
    public Vector2 normalMasaBoyut = new Vector2(720f, 440f);
    public float normalMasaOlcek = 0.65f;

    [Header("Süre ve Buton")]
    public float otomatikDonusSuresi = 2.5f; // 0 yaparsan sadece butona basınca döner
    public GameObject masayaDonButonu;

    Transform aktifGosterilenAlan;
    Vector2 aktifHedefKonum;
    bool acmaModundaMi = false;
    Coroutine donusCoroutine;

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
        // Eğer Inspector'dan atanmadıysa sahnedeki ana alanları otomatik bul
        if (gizlenecekObjeler == null || gizlenecekObjeler.Length == 0)
        {
            var liste = new List<GameObject>();
            string[] isimler = {
                "BenimAlan", "KarsiAlan", "GostergeYeri", "SolAlan", "SagAlan", "OrtaAlan", "AltButonlar",
                "BenimAtilanAlani", "SagAtilanAlani", "SolAtilanAlani", "KarsiAtilanAlani"
            };
            foreach (var ad in isimler)
            {
                var obj = GameObject.Find(ad);
                if (obj != null) liste.Add(obj);
            }
            gizlenecekObjeler = liste.ToArray();
        }

        if (acilanSeriAlani == null)
        {
            var alan = GameObject.Find("AcilanSeriAlani");
            if (alan != null) acilanSeriAlani = alan.transform;
        }

        if (masayaDonButonu != null)
            masayaDonButonu.SetActive(false);
    }

    // Eski tek parametresiz çağrılarla uyumluluk için
    public void AcmaAnimasyonunuBaslat()
    {
        AcmaAnimasyonunuBaslat(acilanSeriAlani, normalMasaKonum);
    }

    // Hem SeriAcici (-480) hem CiftAcici (+480) kendi alanını ve hedef konumunu buraya gönderir
    public void AcmaAnimasyonunuBaslat(Transform hedefAlan, Vector2 kucukMasaKonumu)
    {
        if (hedefAlan == null) return;

        aktifGosterilenAlan = hedefAlan;
        aktifHedefKonum = kucukMasaKonumu;
        acmaModundaMi = true;

        // 1. Istakayı, desteyi ve diğer alanları geçici gizle
        foreach (var obj in gizlenecekObjeler)
        {
            if (obj != null) obj.SetActive(false);
        }

        // Eğer diğer açılan alan (örneğin sağdaki çift alanı) açıksa, ortadaki büyütülen alanla karışmaması için geçici gizle
        if (SeriAcici.Instance != null && SeriAcici.Instance.acilanAlan != null && SeriAcici.Instance.acilanAlan != hedefAlan)
            SeriAcici.Instance.acilanAlan.gameObject.SetActive(false);

        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftAlani != null && CiftAcici.Instance.acilanCiftAlani != hedefAlan)
            CiftAcici.Instance.acilanCiftAlani.gameObject.SetActive(false);

        // 2. Açılan per/çift alanını ekranın tam ortasına büyük boyutta getir
        hedefAlan.gameObject.SetActive(true);
        RectTransform rt = hedefAlan.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchoredPosition = tamEkranKonum;
            rt.sizeDelta = tamEkranBoyut;
            rt.localScale = Vector3.one;
        }

        if (masayaDonButonu != null)
            masayaDonButonu.SetActive(true);

        if (donusCoroutine != null)
            StopCoroutine(donusCoroutine);

        if (otomatikDonusSuresi > 0f)
            donusCoroutine = StartCoroutine(OtomatikMasayaDon());
    }

    IEnumerator OtomatikMasayaDon()
    {
        yield return new WaitForSeconds(otomatikDonusSuresi);
        NormalEkranaDon();
    }

    // Hem süre dolunca hem de "Masaya Dön" butonuna basınca çalışır
    public void NormalEkranaDon()
    {
        if (!acmaModundaMi) return;
        acmaModundaMi = false;

        if (donusCoroutine != null)
        {
            StopCoroutine(donusCoroutine);
            donusCoroutine = null;
        }

        // 1. Gizlenen ıstaka, deste ve butonları geri getir
        foreach (var obj in gizlenecekObjeler)
        {
            if (obj != null) obj.SetActive(true);
        }

        // 2. Büyütülen alanı küçültüp kendi tarafına (seri ise -480 sol, çift ise +480 sağ) çek
        if (aktifGosterilenAlan != null)
        {
            RectTransform rt = aktifGosterilenAlan.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = aktifHedefKonum;
                rt.sizeDelta = normalMasaBoyut;
                rt.localScale = Vector3.one * normalMasaOlcek;
            }
        }

        // 3. Diğer açılan alan varsa onu da görünür yap (ikisi aynı anda kendi taraflarında dursun)
        if (SeriAcici.Instance != null && SeriAcici.Instance.acilanAlan != null)
            SeriAcici.Instance.acilanAlan.gameObject.SetActive(true);

        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftAlani != null)
            CiftAcici.Instance.acilanCiftAlani.gameObject.SetActive(true);

        if (masayaDonButonu != null)
            masayaDonButonu.SetActive(false);
    }
}