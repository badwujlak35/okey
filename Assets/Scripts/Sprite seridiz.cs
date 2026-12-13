using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class YuvarlakButonYap : MonoBehaviour
{
    public int boyut = 128;
    public Color renk = Color.white;

    void Awake()
    {
        var img = GetComponent<Image>();
        img.sprite = DaireSpriteOlustur(boyut);
        img.color = renk;
        img.type = Image.Type.Simple;
    }

    Sprite DaireSpriteOlustur(int cap)
    {
        Texture2D tex = new Texture2D(cap, cap, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        float yaricap = cap * 0.5f;
        Vector2 merkez = new Vector2(yaricap, yaricap);

        for (int y = 0; y < cap; y++)
        {
            for (int x = 0; x < cap; x++)
            {
                float mesafe = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), merkez);
                float alfa = Mathf.Clamp01(yaricap - mesafe);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alfa));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, cap, cap), new Vector2(0.5f, 0.5f), 100f);
    }
}