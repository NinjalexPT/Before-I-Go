using UnityEngine;

public class TaskListUI : MonoBehaviour
{
    public TaskManager manager;
    public Transform contentor;       // o objeto com o Vertical Layout Group
    public TaskItemUI prefabItem;     // o prefab de uma linha

    void OnEnable()
    {
        manager.AoMudar += Atualizar;
        Atualizar();
    }

    void OnDisable()
    {
        manager.AoMudar -= Atualizar;
    }

    void Atualizar()
    {
        // Apaga as linhas antigas
        foreach (Transform filho in contentor)
            Destroy(filho.gameObject);

        // Cria só as desbloqueadas
        foreach (TaskData t in manager.tasks)
        {
            if (!t.desbloqueada) continue;

            TaskItemUI item = Instantiate(prefabItem, contentor);
            item.Configurar(t);
        }
    }
}