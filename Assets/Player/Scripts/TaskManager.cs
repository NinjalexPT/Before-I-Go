using UnityEngine;
using System;
using System.Collections.Generic;

public class TaskManager : MonoBehaviour
{
    [Header("Lista de Tasks (editável no Inspector)")]
    public List<TaskData> tasks = new List<TaskData>();

    // A UI "ouve" este evento para se atualizar sozinha
    public event Action AoMudar;

    void Start()
    {
        AoMudar?.Invoke(); // mostra o estado inicial
    }

    public void Desbloquear(string id)
    {
        TaskData t = Procurar(id);
        if (t == null || t.desbloqueada) return;

        t.desbloqueada = true;
        AoMudar?.Invoke();
    }

    public void Concluir(string id)
    {
        TaskData t = Procurar(id);
        if (t == null || !t.desbloqueada || t.concluida) return;

        t.concluida = true;
        AoMudar?.Invoke();
    }

    public bool EstaConcluida(string id)
    {
        TaskData t = Procurar(id);
        return t != null && t.concluida;
    }

    TaskData Procurar(string id)
    {
        foreach (TaskData t in tasks)
            if (t.id == id) return t;

        Debug.LogWarning("Task não encontrada: " + id);
        return null;
    }

    void OnValidate()
    {
        // Se alterares a lista no Inspector durante o Play, a UI atualiza
        AoMudar?.Invoke();
    }
}