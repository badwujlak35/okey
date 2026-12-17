using System.Collections.Generic;
using UnityEngine;

public class PerAlanBuyutucu : MonoBehaviour
{
    public static PerAlanBuyutucu Instance { get; private set; }

    [Header("Buyutme Oranlari")]
    public float alanBuyumeOlcegi = 1.12f;
    public float uygunGrupBuyumeOlcegi = 1.22f;
    public float digerGrupBuyumeOlcegi = 1.08f;

    private readonly Dictionary<Transform, Vector3> orijinalOlcekler = new Dictionary<Transform, Vector3>();
    private bool aktifBuyutulmus = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void SuruklemeBasladi(Tile suruklenenTas)
    {
        AlanlariKucult();
        aktifBuyutulmus = true;

        HashSet<Transform> uygunContainerlar = new HashSet<Transform>();
        if (suruklenenTas != null && IslemeYoneticisi.Instance != null)
        {
            IslemeYoneticisi.Instance.MasadakiPerleriSenkronizeEt();
            var uygunGruplar = IslemeYoneticisi.Instance.UygunGruplariBul(suruklenenTas);
            foreach (var g in uygunGruplar)
            {
                if (g != null && g.grupContainer != null)
                    uygunContainerlar.Add(g.grupContainer);
            }
        }

        if (SeriAcici.Instance != null && SeriAcici.Instance.acilanAlan != null)
            OlcegiUygula(SeriAcici.Instance.acilanAlan, alanBuyumeOlcegi);

        if (CiftAcici.Instance != null && CiftAcici.Instance.acilanCiftAlani != null)
            OlcegiUygula(CiftAcici.Instance.acilanCiftAlani, alanBuyumeOlcegi);

        if (IslemeYoneticisi.Instance != null && IslemeYoneticisi.Instance.islemeAlani != null)
            OlcegiUygula(IslemeYoneticisi.Instance.islemeAlani, alanBuyumeOlcegi);

        if (GameRules.Instance != null && GameRules.Instance.masadakiPerler != null)
        {
            foreach (var grup in GameRules.Instance.masadakiPerler)
            {
                if (grup == null || grup.grupContainer == null) continue;
                float carpan = uygunContainerlar.Contains(grup.grupContainer)
                    ? uygunGrupBuyumeOlcegi
                    : digerGrupBuyumeOlcegi;
                OlcegiUygula(grup.grupContainer, carpan);
            }
        }
    }

    public void SuruklemeBitti()
    {
        AlanlariKucult();
    }

    void OlcegiUygula(Transform hedef, float carpan)
    {
        if (hedef == null) return;
        if (!orijinalOlcekler.ContainsKey(hedef))
            orijinalOlcekler[hedef] = hedef.localScale;

        Vector3 baz = orijinalOlcekler[hedef];
        hedef.localScale = baz * carpan;
    }

    public void AlanlariKucult()
    {
        if (!aktifBuyutulmus && orijinalOlcekler.Count == 0) return;

        foreach (var kvp in orijinalOlcekler)
        {
            if (kvp.Key != null)
                kvp.Key.localScale = kvp.Value;
        }

        orijinalOlcekler.Clear();
        aktifBuyutulmus = false;
    }

    void OnDisable()
    {
        AlanlariKucult();
    }
}