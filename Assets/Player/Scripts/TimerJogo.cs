using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class TimerJogo : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text textoTimer;      // o texto "Time" (04:23)
    public TMP_Text textoLabel;      // o texto pequeno "THIS IS THE END" (opcional)
    public Image fundoTimer;         // a Image "Background" da pílula

    [Header("Sprites do Fundo")]
    public Sprite spriteNormal;      // pílula branca
    public Sprite spriteUrgente;     // pílula vermelha

    [Header("Limites (em segundos restantes)")]
    [Tooltip("Tempo restante menor ou igual a este valor: fundo vermelho e texto branco.")]
    public float limiteUrgente = 60f;
    [Tooltip("Tempo restante menor ou igual a este valor: a label muda para o texto final.")]
    public float limiteLabelFinal = 30f;
    [Tooltip("Tempo restante menor ou igual a este valor: o número fica rosado/apagado.")]
    public float limiteFinal = 10f;

    [Header("Cores do Texto")]
    public Color corTextoNormal = Color.red;
    public Color corTextoUrgente = Color.white;
    public Color corTextoFinal = new Color(1f, 0.7f, 0.7f);
    public Color corLabelNormal = Color.black;
    public Color corLabelUrgente = Color.white;

    [Header("Textos da Label")]
    public string textoLabelNormal = "THIS IS THE END";
    public string textoLabelUrgente = "NO PRESSURE";
    public string textoLabelFinal = "WELL... THIS IS IT";

    [Header("Tempo")]
    public float tempoInicial = 180f; // segundos de onde a contagem começa
    public float escalaTempo = 1f;    // 1 = normal, 2 = dobro, 0.5 = metade
    public float passo = 0.5f;        // quanto muda a cada toque
    public float escalaMin = 0f;
    public float escalaMax = 10f;
    public bool aCorrer = true;

    [Header("Efeito Fullscreen (Depth)")]
    public Material materialEfeito;
    [Tooltip("Nome de Referência (Reference) da propriedade Float no Shader Graph, ex: _DistanciaEfeito")]
    public string nomePropriedadeDistancia = "_DistanciaEfeito";
    public float distanciaInicial = 50f;
    public float distanciaFinal = 0.1f;

    [Header("Opções")]
    [Tooltip("Se ativo, acelera/abranda o jogo todo (Time.timeScale). Se desativo, só o timer muda.")]
    public bool afetarJogoTodo = false;

    private float tempoRestante;
    private bool terminou = false;
    private int propriedadeDistanciaID;

    void Start()
    {
        propriedadeDistanciaID = Shader.PropertyToID(nomePropriedadeDistancia);
        tempoRestante = tempoInicial;
        AtualizarDistanciaEfeito();
        AtualizarUI();
    }

    void Update()
    {
        LerTeclas();

        if (afetarJogoTodo)
            Time.timeScale = aCorrer ? escalaTempo : 1f;
        else
            Time.timeScale = 1f;

        if (aCorrer && !terminou)
        {
            float dt = afetarJogoTodo ? Time.deltaTime : Time.deltaTime * escalaTempo;
            tempoRestante -= dt;

            if (tempoRestante <= 0f)
            {
                tempoRestante = 0f;
                terminou = true;
                AtualizarDistanciaEfeito();
                AoTerminar();
            }
            else
            {
                AtualizarDistanciaEfeito();
            }
        }

        AtualizarUI();
    }

    void AtualizarDistanciaEfeito()
    {
        if (materialEfeito == null || string.IsNullOrEmpty(nomePropriedadeDistancia))
            return;

        float progresso = tempoInicial > 0f
            ? 1f - Mathf.Clamp01(tempoRestante / tempoInicial)
            : 1f;

        float distanciaAtual = Mathf.Lerp(distanciaInicial, distanciaFinal, progresso);
        materialEfeito.SetFloat(propriedadeDistanciaID, distanciaAtual);
    }

    // --- Chamados pelos botões da UI ---
    public void Acelerar()
    {
        escalaTempo = Mathf.Min(escalaTempo + passo, escalaMax);
    }

    public void Desacelerar()
    {
        escalaTempo = Mathf.Max(escalaTempo - passo, escalaMin);
    }

    public void VelocidadeNormal()
    {
        escalaTempo = 1f;
    }

    void AoTerminar()
    {
        Debug.Log("Tempo esgotado!");
        // Aqui podes meter game over, abrir um menu, etc.
    }

    void LerTeclas()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado == null) return;

        // Seta para cima = acelerar (desacelerar é chamado pelo FirstPersonController, tecla Q)
        if (teclado.upArrowKey.wasPressedThisFrame)
            Acelerar();

        // R = repor velocidade normal | T = pausar/continuar | Y = reiniciar o timer
        if (teclado.rKey.wasPressedThisFrame)
            VelocidadeNormal();

        // Esc = libertar/prender o cursor
        if (teclado.escapeKey.wasPressedThisFrame)
        {
            bool preso = Cursor.lockState == CursorLockMode.Locked;
            Cursor.lockState = preso ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = preso;
        }

        if (teclado.tKey.wasPressedThisFrame)
            aCorrer = !aCorrer;

        if (teclado.yKey.wasPressedThisFrame)
        {
            tempoRestante = tempoInicial;
            terminou = false;
            AtualizarDistanciaEfeito();
        }
    }

    void AtualizarUI()
    {
        // Só minutos:segundos (arredonda para cima para não mostrar 00:00 antes de acabar)
        int totalSegundos = Mathf.CeilToInt(tempoRestante);
        int minutos = totalSegundos / 60;
        int segundos = totalSegundos % 60;

        if (textoTimer != null)
            textoTimer.text = $"{minutos:00}:{segundos:00}";

        AtualizarCores();
    }

    void AtualizarCores()
    {
        bool urgente = tempoRestante <= limiteUrgente;
        bool labelFinal = tempoRestante <= limiteLabelFinal;
        bool final = tempoRestante <= limiteFinal;

        if (fundoTimer != null)
            fundoTimer.sprite = urgente ? spriteUrgente : spriteNormal;

        if (textoTimer != null)
            textoTimer.color = final ? corTextoFinal : (urgente ? corTextoUrgente : corTextoNormal);

        if (textoLabel != null)
        {
            textoLabel.color = urgente ? corLabelUrgente : corLabelNormal;

            if (labelFinal)
                textoLabel.text = textoLabelFinal;
            else if (urgente)
                textoLabel.text = textoLabelUrgente;
            else
                textoLabel.text = textoLabelNormal;
        }
    }

    void OnValidate()
    {
        if (!string.IsNullOrEmpty(nomePropriedadeDistancia))
            propriedadeDistanciaID = Shader.PropertyToID(nomePropriedadeDistancia);
    }

    void OnDisable()
    {
        Time.timeScale = 1f; // não deixar o jogo preso em câmara lenta
    }
}