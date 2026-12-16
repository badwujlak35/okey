using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class OkeyKapali : MonoBehaviour, IPointerClickHandler
{
    public bool isKapali = true;
    Image tileImage;
    TextMeshProUGUI sayiText;
    Tile tileScript;

    void Awake()
    {
        tileImage = GetComponent<Image>();
        sayiText = GetComponentInChildren<TextMeshProUGUI>(true);
        tileScript = GetComponent<Tile>();
    }

    void Start()
    {
        if (isKapali)
            KapaliYap();
        else
            Ac();
    }

    void LateUpdate()
    {
        if (!isKapali) return;

        if (sayiText != null && sayiText.gameObject.activeSelf)
            sayiText.gameObject.SetActive(false);

        if (tileImage != null)
        {
            Color maviArka = new Color(0.15f, 0.4f, 1f, 1f);
            if (tileImage.color != maviArka)
                tileImage.color = maviArka;
        }
    }

    public void KapaliYap()
    {
        isKapali = true;
        if (tileScript != null) tileScript.tersDonmusMu = true;
        if (sayiText != null) sayiText.gameObject.SetActive(false);
        if (tileImage != null) tileImage.color = new Color(0.15f, 0.4f, 1f, 1f);
    }

    public void Ac()
    {
        isKapali = false;
        if (tileScript != null)
        {
            tileScript.tersDonmusMu = false;
            tileScript.RengiGuncelle();
        }
        else if (sayiText != null)
        {
            sayiText.gameObject.SetActive(true);
        }

        if (tileImage != null && (tileScript == null || !tileScript.sahteOkeyMi))
            tileImage.color = Color.white;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // Tile.cs içinde ElOkeyKontrol varsa çift tıklamayı o yönetir; yoksa burası devreye girer
        if (ElOkeyKontrol.Instance != null) return;

        if (eventData != null && eventData.clickCount >= 2)
        {
            if (isKapali) Ac();
            else KapaliYap();
        }
    }
}