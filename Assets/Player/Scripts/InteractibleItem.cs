using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public enum TipoAlvoInteracao
{
    QualquerAlvo,
    ProprioObjetoOrigem, // voltar a pousar no sítio onde foi pego
    ObjetoEspecifico     // ex.: o cubo maior, tigela ou máquina de café
}

[Serializable]
public class InteracaoPosPegar
{
    public string nomeInteracao = "Interagir";

    [Header("Onde pode acontecer esta interação")]
    public TipoAlvoInteracao tipoAlvo = TipoAlvoInteracao.ObjetoEspecifico;
    [Tooltip("Usado quando Tipo Alvo = Objeto Especifico")]
    public Transform alvoEspecifico;
    [Tooltip("Ponto exato onde o objeto será colocado (se vazio, usa a posição do alvo + offset)")]
    public Transform pontoColocacao;
    public Vector3 offsetColocacao = new Vector3(0f, 0.6f, 0f);
    public bool alinharRotacaoAoPonto = false;

    [Tooltip("Distância máxima (em metros) até à posição original para aceitar pousar de volta quando o original está oculto")]
    public float toleranciaOrigem = 1.5f;

    [Header("Colocar cópia do objeto na mão")]
    public bool colocarCopiaNoDestino = true;

    [Header("Troca de modelos no alvo (opcional)")]
    public GameObject modeloAntigoParaDesativar;
    public GameObject novoModeloParaAtivar;

    [Header("Animação e bloqueio temporário (opcional)")]
    public Animator animatorAlvo;
    public string triggerAnimacao = "";
    public float duracaoBloqueio = 0f;
    public bool bloquearPegarAteTerminar = false;

    [Header("Comportamento do objeto na mão")]
    public bool consumirDaMao = true;

    [Header("Slowdown no Timer")]
    public bool aplicarSlowdown = false;
    public float escalaSlowdown = 0.3f;
    public float duracaoSlowdown = 1.5f;

    [Header("Adicionar ao Tempo de Slowdown Restante")]
    [Tooltip("Se ativo, soma 'segundosExtraSlowdown' ao tempo restante do slowdown atual.")]
    public bool adicionarTempoSlowdown = false;
    public float segundosExtraSlowdown = 1.5f;

    [Header("Eventos extra (opcional)")]
    public UnityEvent aoExecutar;
}

public class InteractibleItem : MonoBehaviour
{
    [Header("Identificação")]
    public string nomeItem = "Objeto";

    [Header("Inventário")]
    public Sprite iconeInventario;

    [Header("Origem / Local de referência")]
    [Tooltip("Empty ou marcador que define o local de origem. Se vazio, usa a posição inicial deste objeto.")]
    public Transform pontoOrigem;
    [Tooltip("Se ativo, cria automaticamente uma hitbox no pontoOrigem caso este não tenha Collider.")]
    public bool gerarHitboxEmPontoOrigem = true;
    [Tooltip("Raio da hitbox gerada automaticamente no pontoOrigem (em metros).")]
    public float raioHitboxOrigem = 0.4f;

    [Header("Pegar")]
    public GameObject prefabNaMao;
    public Vector3 offsetPosicaoMao = Vector3.zero;
    public Vector3 offsetRotacaoMao = Vector3.zero;
    public Vector3 escalaNaMao = Vector3.one;

    [Header("Lista de interações depois de pegar")]
    public List<InteracaoPosPegar> interacoesDepoisDePegar = new List<InteracaoPosPegar>();

    [HideInInspector] public Vector3 posicaoOrigem;
    [HideInInspector] public Quaternion rotacaoOrigem;
    [HideInInspector] public bool bloqueadoParaPegar = false;

    private GameObject hitboxGeradaOrigem;

    void Awake()
    {
        GuardarOrigem();
        CriarHitboxOrigemSeNecessario();
    }

    void CriarHitboxOrigemSeNecessario()
    {
        if (!gerarHitboxEmPontoOrigem || pontoOrigem == null) return;

        // Só cria se ainda não existir collider no pontoOrigem ou nos filhos diretos
        if (pontoOrigem.GetComponentInChildren<Collider>() != null) return;

        hitboxGeradaOrigem = new GameObject("Hitbox_Origem_Gerada");
        hitboxGeradaOrigem.transform.SetParent(pontoOrigem, false);
        hitboxGeradaOrigem.transform.localPosition = Vector3.zero;
        hitboxGeradaOrigem.transform.localRotation = Quaternion.identity;

        SphereCollider col = hitboxGeradaOrigem.AddComponent<SphereCollider>();
        col.radius = raioHitboxOrigem;
        col.isTrigger = true;
    }

    public void GuardarOrigem()
    {
        if (pontoOrigem != null)
        {
            posicaoOrigem = pontoOrigem.position;
            rotacaoOrigem = pontoOrigem.rotation;
        }
        else
        {
            posicaoOrigem = transform.position;
            rotacaoOrigem = transform.rotation;
        }
    }

    public InteracaoPosPegar ObterInteracaoValida(Transform alvoApontado, Vector3 pontoMira)
    {
        foreach (InteracaoPosPegar interacao in interacoesDepoisDePegar)
        {
            if (interacao == null) continue;

            switch (interacao.tipoAlvo)
            {
                case TipoAlvoInteracao.ProprioObjetoOrigem:
                    bool acertouOrigemDirecta = alvoApontado == transform
                        || (pontoOrigem != null && (alvoApontado == pontoOrigem || alvoApontado.IsChildOf(pontoOrigem)));

                    if (acertouOrigemDirecta)
                        return interacao;

                    float distanciaAoPonto = Vector3.Distance(pontoMira, posicaoOrigem);
                    if (distanciaAoPonto <= interacao.toleranciaOrigem)
                        return interacao;
                    break;

                case TipoAlvoInteracao.ObjetoEspecifico:
                    if (interacao.alvoEspecifico != null &&
                        (alvoApontado == interacao.alvoEspecifico ||
                         (alvoApontado != null && alvoApontado.IsChildOf(interacao.alvoEspecifico))))
                        return interacao;
                    break;

                case TipoAlvoInteracao.QualquerAlvo:
                    return interacao;
            }
        }

        return null;
    }

    void OnDrawGizmosSelected()
    {
        if (!gerarHitboxEmPontoOrigem) return;

        Vector3 centro = pontoOrigem != null ? pontoOrigem.position : transform.position;

        Gizmos.color = new Color(0.2f, 0.9f, 0.4f, 0.25f);
        Gizmos.DrawSphere(centro, raioHitboxOrigem);

        Gizmos.color = new Color(0.2f, 0.9f, 0.4f, 0.9f);
        Gizmos.DrawWireSphere(centro, raioHitboxOrigem);
    }
}