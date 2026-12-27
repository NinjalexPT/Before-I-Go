using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventoryHUD : MonoBehaviour
{
    public Inventario inventario;
    public Image[] fundosSlots;
    public Image[] iconesItens;
    public Image[] bordasSelecionadas;
    public Image tracoSelecionado;
    public Image indicadorSelecionado;
    public TMP_Text numeroSelecionado;

    private bool interfacePronta;
    private Sprite spriteQuadrado;
    private Sprite spriteCircular;
    private Texture2D texturaCircular;

    void OnEnable()
    {
        if (inventario != null)
            inventario.AoMudar += Atualizar;
    }

    void Start()
    {
        if (!ValidarReferencias())
        {
            enabled = false;
            return;
        }

        spriteQuadrado = Sprite.Create(
            Texture2D.whiteTexture,
            new Rect(0f, 0f, 1f, 1f),
            new Vector2(0.5f, 0.5f),
            1f);

        CriarSpriteCircular();

        tracoSelecionado.sprite = spriteQuadrado;
        indicadorSelecionado.sprite = spriteCircular;

        for (int i = 0; i < inventario.capacidade; i++)
            bordasSelecionadas[i].sprite = spriteQuadrado;

        interfacePronta = true;
        Atualizar();
    }

    void OnDisable()
    {
        if (inventario != null)
            inventario.AoMudar -= Atualizar;
    }

    void OnDestroy()
    {
        if (spriteCircular != null)
            Destroy(spriteCircular);

        if (spriteQuadrado != null)
            Destroy(spriteQuadrado);

        if (texturaCircular != null)
            Destroy(texturaCircular);
    }

    bool ValidarReferencias()
    {
        if (inventario == null)
        {
            Debug.LogError("[InventoryHUD] Falta associar o Inventario.", this);
            return false;
        }

        if (inventario.capacidade <= 0 ||
            fundosSlots == null || fundosSlots.Length != inventario.capacidade ||
            iconesItens == null || iconesItens.Length != inventario.capacidade ||
            bordasSelecionadas == null || bordasSelecionadas.Length != inventario.capacidade ||
            tracoSelecionado == null || indicadorSelecionado == null || numeroSelecionado == null)
        {
            Debug.LogError("[InventoryHUD] Os elementos visuais não correspondem à capacidade do inventário.", this);
            return false;
        }

        for (int i = 0; i < inventario.capacidade; i++)
        {
            if (fundosSlots[i] == null || iconesItens[i] == null || bordasSelecionadas[i] == null)
            {
                Debug.LogError("[InventoryHUD] Falta associar um elemento visual do slot " + (i + 1) + ".", this);
                return false;
            }
        }

        return true;
    }

    void Atualizar()
    {
        if (!interfacePronta)
            return;

        int selecionado = inventario.indiceSelecionado;
        for (int i = 0; i < inventario.capacidade; i++)
        {
            InteractibleItem item = inventario.ObterItem(i);
            Sprite icone = item != null ? item.iconeInventario : null;
            bool slotSelecionado = i == selecionado;

            iconesItens[i].sprite = icone;
            iconesItens[i].enabled = icone != null;
            bordasSelecionadas[i].enabled = slotSelecionado;

            RectTransform fundoRect = fundosSlots[i].rectTransform;
            fundoRect.offsetMin = slotSelecionado ? new Vector2(3f, 3f) : Vector2.zero;
            fundoRect.offsetMax = slotSelecionado ? new Vector2(-3f, -3f) : Vector2.zero;
        }

        RectTransform slotRect = fundosSlots[selecionado].rectTransform.parent as RectTransform;
        indicadorSelecionado.rectTransform.anchoredPosition = new Vector2(
            slotRect.anchoredPosition.x + 3f,
            slotRect.anchoredPosition.y + slotRect.sizeDelta.y - 3f);
        tracoSelecionado.rectTransform.anchoredPosition = new Vector2(
            slotRect.anchoredPosition.x + slotRect.sizeDelta.x * 0.5f,
            slotRect.anchoredPosition.y - 10f);

        numeroSelecionado.text = (selecionado + 1).ToString();
        indicadorSelecionado.gameObject.SetActive(true);
        tracoSelecionado.gameObject.SetActive(true);
    }

    void CriarSpriteCircular()
    {
        const int tamanho = 64;
        texturaCircular = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false);
        texturaCircular.name = "InventorySlotNumberCircle";
        texturaCircular.filterMode = FilterMode.Bilinear;
        texturaCircular.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[tamanho * tamanho];
        float centro = (tamanho - 1) * 0.5f;
        float raio = tamanho * 0.5f - 1f;

        for (int y = 0; y < tamanho; y++)
        {
            for (int x = 0; x < tamanho; x++)
            {
                float distancia = Vector2.Distance(new Vector2(x, y), new Vector2(centro, centro));
                byte alpha = (byte)(Mathf.Clamp01(raio + 0.5f - distancia) * 255f);
                pixels[y * tamanho + x] = new Color32(255, 255, 255, alpha);
            }
        }

        texturaCircular.SetPixels32(pixels);
        texturaCircular.Apply();
        spriteCircular = Sprite.Create(
            texturaCircular,
            new Rect(0f, 0f, tamanho, tamanho),
            new Vector2(0.5f, 0.5f),
            100f);
    }
}
