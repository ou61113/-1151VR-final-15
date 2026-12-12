
using UnityEngine;

public class LevelCompleteTrigger : MonoBehaviour
{
    private bool completed = false;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Complete();
        }
    }

    public void Complete()
    {
        if (completed) return;

        completed = true;

        GameFlowManager.Instance.CompleteLevel();
    }
}
