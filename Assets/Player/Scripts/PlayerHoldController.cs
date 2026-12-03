using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class ControladorMaoEInteracao : MonoBehaviour
{
    [Header("Referências")]
    public Transform palma;                 // filho da câmara que simula a "palma"
    public TimerJogo timerJogo;             // referência opcional ao teu script TimerJogo
    public TMP_Text textoSlowdown;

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

    void Update()
    {
        if (mostrarDebug)
            Debug.DrawRay(transform.position, transform.forward * distanciaAlcance, Color.yellow);

        Keyboard teclado = Keyboard.current;
        if (teclado == null)
        {
            if (mostrarDebug)
                Debug.LogWarning("[Mao] Keyboard.current é null. Verifica se o Input System está ativo no projeto.");
            return;
        }

        if (teclado[teclaInteragir].wasPressedThisFrame)
        {
            if (!TemObjetoNaMao)
                TentarPegarObjeto();
            else
                TentarExecutarInteracao();
        }

        AtualizarUISlowdown();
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

    void TentarPegarObjeto()
    {
        if (TemObjetoNaMao) return;

        if (palma == null)
        {
            Debug.LogError("[Mao] Falta arrastar o Transform 'palma' no Inspector!");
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

        item.GuardarOrigem();
        itemOrigemNaMao = item;

        GameObject origemCopia = item.prefabNaMao != null ? item.prefabNaMao : item.gameObject;
        copiaNaMao = Instantiate(origemCopia, palma);
        copiaNaMao.transform.localPosition = item.offsetPosicaoMao;
        copiaNaMao.transform.localEulerAngles = item.offsetRotacaoMao;
        copiaNaMao.transform.localScale = item.escalaNaMao;

        DesativarFisicaEColisores(copiaNaMao);

        // Esconde o original enquanto está na mão
        item.gameObject.SetActive(false);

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

        // 1. Slowdown se configurado
        // 1. Slowdown e adição ao tempo de slowdown restante
        if (interacao.aplicarSlowdown || interacao.adicionarTempoSlowdown)
        {
            float tempoAAdicionar = 0f;

            if (interacao.aplicarSlowdown)
                tempoAAdicionar += interacao.duracaoSlowdown;

            if (interacao.adicionarTempoSlowdown)
                tempoAAdicionar += interacao.segundosExtraSlowdown;

            if (slowdownAtivo)
            {
                // Já existe slowdown a decorrer: soma ao tempo restante atual
                tempoSlowdownRestante += tempoAAdicionar;
                if (interacao.aplicarSlowdown)
                    timerJogo.escalaTempo = interacao.escalaSlowdown;
            }
            else
            {
                tempoSlowdownRestante = tempoAAdicionar;
                if (rotinaSlowdown != null)
                    StopCoroutine(rotinaSlowdown);

                float escalaUsada = interacao.aplicarSlowdown ? interacao.escalaSlowdown : 0.3f;
                rotinaSlowdown = StartCoroutine(ExecutarSlowdown(escalaUsada));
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

        // 5. Consumir ou manter na mão (sem deixar clones ou originais duplicados para trás)
        if (interacao.consumirDaMao)
        {
            if (copiaNaMao != null)
                Destroy(copiaNaMao);

            // Se não devolveu à origem, destrói também o original oculto para não haver re-uso/clones infinitos
            if (interacao.tipoAlvo != TipoAlvoInteracao.ProprioObjetoOrigem && itemOrigemNaMao != null)
                Destroy(itemOrigemNaMao.gameObject);

            copiaNaMao = null;
            itemOrigemNaMao = null;
        }
        else if (interacao.tipoAlvo == TipoAlvoInteracao.ProprioObjetoOrigem)
        {
            // Se manteve na mão após pousar na origem, destrói a cópia da mão para não duplicar
            if (copiaNaMao != null)
                Destroy(copiaNaMao);

            copiaNaMao = null;
            itemOrigemNaMao = null;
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

        timerJogo.escalaTempo = escalaAlvo;

        float decorrido = 0f;
        while (decorrido < duracaoReal)
        {
            decorrido += Time.unscaledDeltaTime;
            yield return null;
        }

        timerJogo.escalaTempo = escalaAnteriorAntesSlowdown;
        slowdownAtivo = false;
        rotinaSlowdown = null;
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

    IEnumerator ExecutarSlowdown(float escalaAlvo)
    {
        if (timerJogo == null) yield break;

        if (!slowdownAtivo)
        {
            escalaAnteriorAntesSlowdown = timerJogo.escalaTempo;
            slowdownAtivo = true;
        }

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
}