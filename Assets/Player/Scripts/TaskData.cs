using UnityEngine;

[System.Serializable]
public class TaskData
{
    public string id;                 // identificador único, ex: "regar_planta"
    public string descricao;          // texto que aparece na UI, ex: "WATER PLANT"
    public bool desbloqueada = false; // só aparece na UI se for true
    public bool concluida = false;
}