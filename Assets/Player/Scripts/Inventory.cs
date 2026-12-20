using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class Inventario : MonoBehaviour
{
    [Header("Configuração")]
    public int capacidade = 4;

    [Header("Estado (só para ver, não mexas)")]
    public InteractibleItem[] slots;     // um item por slot, null = vazio
    public int indiceSelecionado = 0;    // slot atualmente escolhido (pode estar vazio)

    // A UI e a mão "ouvem" estes eventos
    public event Action AoMudar;
    public event Action<InteractibleItem> AoSelecionar; // item pode ser null (slot vazio)

    public InteractibleItem ItemSelecionado => ObterItem(indiceSelecionado);

    public bool EstaCheio
    {
        get
        {
            foreach (InteractibleItem s in slots)
                if (s == null) return false;
            return true;
        }
    }

    void Awake()
    {
        slots = new InteractibleItem[capacidade];
        indiceSelecionado = Mathf.Clamp(indiceSelecionado, 0, capacidade - 1);
    }

    void Start()
    {
        AoMudar?.Invoke(); // desenha o estado inicial na UI
    }

    public InteractibleItem ObterItem(int indice)
    {
        if (indice < 0 || indice >= slots.Length) return null;
        return slots[indice];
    }

    // Mete o item no slot selecionado se estiver vazio; senão no primeiro slot livre
    public bool Adicionar(InteractibleItem item)
    {
        if (item == null) return false;

        int destino = -1;

        if (slots[indiceSelecionado] == null)
            destino = indiceSelecionado;
        else
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) { destino = i; break; }
            }
        }

        if (destino < 0) return false; // cheio

        slots[destino] = item;
        indiceSelecionado = destino;

        AoMudar?.Invoke();
        AoSelecionar?.Invoke(item);
        return true;
    }

    // Esvazia o slot do item, mas mantém a seleção nesse slot (fica vazio)
    public void Remover(InteractibleItem item)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != item) continue;

            slots[i] = null;
            AoMudar?.Invoke();

            if (i == indiceSelecionado)
                AoSelecionar?.Invoke(null);
            return;
        }
    }

    // Aceita qualquer slot, vazio ou não
    public void Selecionar(int indice)
    {
        if (indice < 0 || indice >= slots.Length) return;
        if (indice == indiceSelecionado) return;

        indiceSelecionado = indice;
        AoMudar?.Invoke();
        AoSelecionar?.Invoke(slots[indice]); // null se estiver vazio
    }

    void Update()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado == null) return;

        // Teclas 1, 2, 3, 4... (até ao número de slots)
        for (int i = 0; i < slots.Length && i < 9; i++)
        {
            Key tecla = (Key)((int)Key.Digit1 + i);
            if (teclado[tecla].wasPressedThisFrame)
                Selecionar(i);
        }
    }
}