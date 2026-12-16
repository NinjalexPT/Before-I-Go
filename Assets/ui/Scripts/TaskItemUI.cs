using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TaskItemUI : MonoBehaviour
{
    public TMP_Text texto;
    public GameObject visto; // a Image do "check", desativada por defeito

    public void Configurar(TaskData data)
    {
        texto.text = data.descricao;
        visto.SetActive(data.concluida);
    }
}