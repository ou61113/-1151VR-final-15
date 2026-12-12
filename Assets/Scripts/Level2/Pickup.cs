using UnityEngine;

// 掛在地上的可拾取物（需要 Collider，勾 Is Trigger）
public class Pickup : MonoBehaviour
{
    public enum PickupType { Stone, Heal, Fragment }
    public PickupType type;
    public int amount = 3; // 石頭數量；碎片通常設 1

    public void Collect(CombatController player)
    {
        bool ok = false;

        switch (type)
        {
            case PickupType.Stone:
                ok = player.AddStones(amount);
                break;
            case PickupType.Heal:
                ok = player.GetComponent<PlayerHealth>().Heal(); // 滿血時不會被撿走
                break;
            case PickupType.Fragment:
                if (FragmentCounter.Instance != null)
                {
                    FragmentCounter.Instance.Add(amount);
                    ok = true;
                }
                break;
        }

        if (ok) Destroy(gameObject);
    }
}