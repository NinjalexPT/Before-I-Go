using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class ControladorMaoEInteracao : MonoBehaviour
{
    [Header("Referências")]
    public Transform palma;                 // filho da câmara que simula a "palma"
    public Inventario inventario;           // arrasta aqui o objeto Inventario
    public TimerJogo timerJogo;             // referência opcional ao teu script TimerJogo
    public TMP_Text textoSlowdown;          // texto UI opcional para mostrar o slowdown restante
    public TMP_Text textoInteracao;         // texto UI opcional para mostrar a interação disponível

    [Header("Raycast / Alcance")]
    public float distanciaAlcance = 6f;
    public LayerMask mascaraInteracao = ~0;
    public bool mostrarDebug = true;

    [Header("Input (New Input System)")]
    public Key teclaInteragir = Key.E;

    private InteractibleItem itemOrigemNaMao;
    private GameObject copiaNaMao;
    private Coroutine rotinaSlowdown;
    private float escalaAnteriorAntesSlowdown = 1f;
    private bool slowdownAtivo = false;
    private float tempoSlowdownRestante = 0f;

    public bool TemObjetoNaMao => copiaNaMao != null && itemOrigemNaMao != null;

    void OnEnable()
    {
        if (inventario != null)
            inventario.AoSelecionar += MostrarNaMao;
    }

    void OnDisable()
    {
        if (inventario != null)
            inventario.AoSelecionar -= MostrarNaMao;
    }

    void Update()
    {
        if (mostrarDebug)
            Debug.DrawRay(transform.position, transform.forward * distanciaAlcance, Color.yellow);

        Keyboard teclado = Keyboard.current;
        if (teclado == null)
        {
            if (mostrarDebug)
                Debug.LogWarning("[Mao] Keyboard.current é null. Verifica se o Input System está ativo no projeto.");

            AtualizarUISlowdown();
            AtualizarUIInteracao();
            return;
        }

        if (teclado[teclaInteragir].wasPressedThisFrame)
        {
            if (mostrarDebug)
                Debug.Log($"[Mao] Tecla {teclaInteragir} carregada. TemObjetoNaMao = {TemObjetoNaMao}");

            // Se há interação válida com o que está na mão, executa; senão tenta apanhar
            if (TemObjetoNaMao && ExisteInteracaoValida())
                TentarExecutarInteracao();
            else
                TentarPegarObjeto();
        }

        AtualizarUISlowdown();
        AtualizarUIInteracao();
    }

    // Chamado sempre que o item selecionado no inventário muda (ou fica vazio)
    void MostrarNaMao(InteractibleItem item)
    {
        if (copiaNaMao != null)
            Destroy(copiaNaMao);

        copiaNaMao = null;
        itemOrigemNaMao = item;

        if (item == null || palma == null) return;

        GameObject origemCopia = item.prefabNaMao != null ? item.prefabNaMao : item.gameObject;
        copiaNaMao = Instantiate(origemCopia, palma);
        copiaNaMao.SetActive(true); // o original está desativado, por isso a cópia nasceria desativada
        copiaNaMao.transform.localPosition = item.offsetPosicaoMao;
        copiaNaMao.transform.localEulerAngles = item.offsetRotacaoMao;
        copiaNaMao.transform.localScale = item.escalaNaMao;

        DesativarFisicaEColisores(copiaNaMao);
    }

    bool ExisteInteracaoValida()
    {
        if (!TemObjetoNaMao) return false;
        if (!RaycastFrente(out RaycastHit hit)) return false;

        return itemOrigemNaMao.ObterInteracaoValida(hit.collider.transform, hit.point) != null;
    }

    void TentarPegarObjeto()
    {
        if (palma == null)
        {
            Debug.LogError("[Mao] Falta arrastar o Transform 'palma' no Inspector!");
            return;
        }

        if (inventario == null)
        {
            Debug.LogError("[Mao] Falta arrastar o 'Inventario' no Inspector!");
            return;
        }

        if (!RaycastFrente(out RaycastHit hit))
        {
            if (mostrarDebug)
                Debug.Log("[Mao] Raycast não acertou em nada dentro do alcance.");
            return;
        }

        InteractibleItem item = hit.collider.GetComponentInParent<InteractibleItem>();
        if (item == null)
        {
            if (mostrarDebug)
                Debug.Log($"[Mao] Acertou em '{hit.collider.name}', mas não tem componente InteractibleItem.");
            return;
        }

        if (item.bloqueadoParaPegar)
        {
            if (mostrarDebug)
                Debug.Log($"[Mao] '{item.nomeItem}' está bloqueado neste momento.");
            return;
        }

        if (inventario.EstaCheio)
        {
            if (mostrarDebug)
                Debug.Log("[Mao] Inventário cheio.");
            return;
        }

        item.GuardarOrigem();

        // Esconde o original enquanto está no inventário
        item.gameObject.SetActive(false);

        inventario.Adicionar(item);

        if (mostrarDebug)
            Debug.Log($"[Mao] Pegou em '{item.nomeItem}'.");
    }

    void TentarExecutarInteracao()
    {
        if (!TemObjetoNaMao) return;

        Transform alvoApontado = null;
        Vector3 pontoMira = transform.position + transform.forward * distanciaAlcance;
        RaycastHit hit = default;
        bool acertou = RaycastFrente(out hit);
        if (acertou)
        {
            alvoApontado = hit.collider.transform;
            pontoMira = hit.point;
        }

        InteracaoPosPegar interacao = itemOrigemNaMao.ObterInteracaoValida(alvoApontado, pontoMira);
        if (interacao == null)
        {
            if (mostrarDebug)
                Debug.Log($"[Mao] Sem interação válida com '{(alvoApontado != null ? alvoApontado.name : "nada")}'.");
            return;
        }

        // 1. Slowdown e adição ao tempo de slowdown restante
        if (interacao.aplicarSlowdown || interacao.adicionarTempoSlowdown)
        {
            float tempoAUsar = 0f;

            if (interacao.aplicarSlowdown)
                tempoAUsar += interacao.duracaoSlowdown;

            if (interacao.adicionarTempoSlowdown)
                tempoAUsar += interacao.segundosExtraSlowdown;

            if (slowdownAtivo)
            {
                tempoSlowdownRestante += tempoAUsar;
                if (interacao.aplicarSlowdown && timerJogo != null)
                    timerJogo.escalaTempo = interacao.escalaSlowdown;
            }
            else
            {
                if (rotinaSlowdown != null)
                    StopCoroutine(rotinaSlowdown);

                float escalaUsada = interacao.aplicarSlowdown ? interacao.escalaSlowdown : 0.3f;
                rotinaSlowdown = StartCoroutine(ExecutarSlowdown(escalaUsada, tempoAUsar));
            }
        }

        GameObject objetoColocado = null;

        // 2. Devolver à origem OU executar interação no alvo
        if (interacao.tipoAlvo == TipoAlvoInteracao.ProprioObjetoOrigem)
        {
            itemOrigemNaMao.transform.position = itemOrigemNaMao.posicaoOrigem;
            itemOrigemNaMao.transform.rotation = itemOrigemNaMao.rotacaoOrigem;
            itemOrigemNaMao.gameObject.SetActive(true);
            objetoColocado = itemOrigemNaMao.gameObject;
        }
        else
        {
            // Troca de modelos no alvo (ex.: tigela vazia -> tigela cheia)
            if (interacao.modeloAntigoParaDesativar != null)
                interacao.modeloAntigoParaDesativar.SetActive(false);

            if (interacao.novoModeloParaAtivar != null)
                interacao.novoModeloParaAtivar.SetActive(true);

            // Colocar cópia apenas se pedido
            if (interacao.colocarCopiaNoDestino)
            {
                Vector3 posDestino;
                Quaternion rotDestino;

                if (interacao.pontoColocacao != null)
                {
                    posDestino = interacao.pontoColocacao.position + interacao.offsetColocacao;
                    rotDestino = interacao.alinharRotacaoAoPonto
                        ? interacao.pontoColocacao.rotation
                        : itemOrigemNaMao.rotacaoOrigem;
                }
                else if (interacao.alvoEspecifico != null)
                {
                    posDestino = interacao.alvoEspecifico.position + interacao.offsetColocacao;
                    rotDestino = itemOrigemNaMao.rotacaoOrigem;
                }
                else
                {
                    posDestino = hit.point + interacao.offsetColocacao;
                    rotDestino = itemOrigemNaMao.rotacaoOrigem;
                }

                GameObject origemVisual = itemOrigemNaMao.prefabNaMao != null
                    ? itemOrigemNaMao.prefabNaMao
                    : itemOrigemNaMao.gameObject;

                objetoColocado = Instantiate(origemVisual, posDestino, rotDestino);
                objetoColocado.SetActive(true);
            }
        }

        // 3. Animação e bloqueio temporário
        if (interacao.animatorAlvo != null && !string.IsNullOrEmpty(interacao.triggerAnimacao))
            interacao.animatorAlvo.SetTrigger(interacao.triggerAnimacao);

        if (interacao.duracaoBloqueio > 0f && interacao.bloquearPegarAteTerminar)
        {
            InteractibleItem itemParaBloquear = objetoColocado != null
                ? objetoColocado.GetComponentInParent<InteractibleItem>()
                : null;

            if (itemParaBloquear == null && interacao.alvoEspecifico != null)
                itemParaBloquear = interacao.alvoEspecifico.GetComponentInParent<InteractibleItem>();

            StartCoroutine(BloquearTemporariamente(itemParaBloquear, interacao.duracaoBloqueio));
        }

        // 4. Eventos extra
        interacao.aoExecutar?.Invoke();

        // 5. Consumir ou manter na mão
        InteractibleItem itemUsado = itemOrigemNaMao;
        bool sairDaMao = false;

        if (interacao.consumirDaMao)
        {
            if (copiaNaMao != null)
                Destroy(copiaNaMao);

            if (interacao.tipoAlvo != TipoAlvoInteracao.ProprioObjetoOrigem && itemUsado != null)
                Destroy(itemUsado.gameObject);

            sairDaMao = true;
        }
        else if (interacao.tipoAlvo == TipoAlvoInteracao.ProprioObjetoOrigem)
        {
            if (copiaNaMao != null)
                Destroy(copiaNaMao);

            sairDaMao = true;
        }

        if (sairDaMao)
        {
            copiaNaMao = null;
            itemOrigemNaMao = null;

            // Por último: o inventário avisa e a mão passa para o item seguinte (se existir)
            if (inventario != null)
                inventario.Remover(itemUsado);
        }
    }

    IEnumerator BloquearTemporariamente(InteractibleItem alvoItem, float duracao)
    {
        if (alvoItem != null)
            alvoItem.bloqueadoParaPegar = true;

        yield return new WaitForSeconds(duracao);

        if (alvoItem != null)
            alvoItem.bloqueadoParaPegar = false;
    }

    IEnumerator ExecutarSlowdown(float escalaAlvo, float duracaoReal)
    {
        if (timerJogo == null) yield break;

        if (!slowdownAtivo)
        {
            escalaAnteriorAntesSlowdown = timerJogo.escalaTempo;
            slowdownAtivo = true;
        }

        tempoSlowdownRestante = Mathf.Max(0f, duracaoReal);
        timerJogo.escalaTempo = escalaAlvo;

        while (tempoSlowdownRestante > 0f)
        {
            tempoSlowdownRestante -= Time.unscaledDeltaTime;
            yield return null;
        }

        tempoSlowdownRestante = 0f;
        timerJogo.escalaTempo = escalaAnteriorAntesSlowdown;
        slowdownAtivo = false;
        rotinaSlowdown = null;
    }

    void AtualizarUISlowdown()
    {
        if (textoSlowdown == null) return;

        if (slowdownAtivo && tempoSlowdownRestante > 0f)
        {
            if (!textoSlowdown.gameObject.activeSelf)
                textoSlowdown.gameObject.SetActive(true);

            textoSlowdown.text = $"Slowdown: {tempoSlowdownRestante:0.0}s";
        }
        else
        {
            textoSlowdown.text = "";
            if (textoSlowdown.gameObject.activeSelf)
                textoSlowdown.gameObject.SetActive(false);
        }
    }

    void AtualizarUIInteracao()
    {
        if (textoInteracao == null) return;

        string mensagem = ObterMensagemInteracaoDisponivel();

        if (!string.IsNullOrEmpty(mensagem))
        {
            if (!textoInteracao.gameObject.activeSelf)
                textoInteracao.gameObject.SetActive(true);

            textoInteracao.text = mensagem;
        }
        else
        {
            textoInteracao.text = "";
            if (textoInteracao.gameObject.activeSelf)
                textoInteracao.gameObject.SetActive(false);
        }
    }

    string ObterMensagemInteracaoDisponivel()
    {
        string teclaLabel = ObterTextoTecla();

        if (!RaycastFrente(out RaycastHit hit))
            return null;

        if (TemObjetoNaMao)
        {
            InteracaoPosPegar interacao = itemOrigemNaMao.ObterInteracaoValida(hit.collider.transform, hit.point);
            if (interacao != null)
            {
                string acao = string.IsNullOrWhiteSpace(interacao.nomeInteracao)
                    ? "Interact"
                    : interacao.nomeInteracao;

                return $"[{teclaLabel}] {acao}";
            }
        }

        InteractibleItem item = hit.collider.GetComponentInParent<InteractibleItem>();
        if (item == null || item.bloqueadoParaPegar)
            return null;

        if (inventario != null && inventario.EstaCheio)
            return "Inventory full";

        return $"[{teclaLabel}] Grab {item.nomeItem}";
    }

    string ObterTextoTecla()
    {
        switch (teclaInteragir)
        {
            case Key.E: return "E";
            case Key.F: return "F";
            case Key.Q: return "Q";
            default: return teclaInteragir.ToString().ToUpper();
        }
    }

    bool RaycastFrente(out RaycastHit hit)
    {
        Camera cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;

        Ray raio = cam != null
            ? cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
            : new Ray(transform.position, transform.forward);

        return Physics.Raycast(raio, out hit, distanciaAlcance, mascaraInteracao, QueryTriggerInteraction.Collide);
    }

    void DesativarFisicaEColisores(GameObject obj)
    {
        foreach (Collider col in obj.GetComponentsInChildren<Collider>(true))
            col.enabled = false;

        foreach (Rigidbody rb in obj.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.isKinematic = true;
            rb.detectCollisions = false;
        }
    }
}