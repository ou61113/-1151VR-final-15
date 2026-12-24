using UnityEngine;
using System.Collections;

public class GiantAttack : MonoBehaviour
{
    public float attackAngle = 18f;
    public float attackDuration = 0.45f;

    private Quaternion originalRotation;
    private Coroutine attackCoroutine;

    void Awake()
    {
        originalRotation = transform.localRotation;
    }

    public void Attack()
    {
        if (attackCoroutine != null)
            StopCoroutine(attackCoroutine);

        transform.localRotation = originalRotation;

        attackCoroutine = StartCoroutine(
            AttackRoutine());
    }

    IEnumerator AttackRoutine()
    {
        float timer = 0f;

        while (timer < attackDuration)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(
                timer / attackDuration);

            float angle =
                Mathf.Sin(t * Mathf.PI)
                * attackAngle;

            transform.localRotation =
                originalRotation *
                Quaternion.Euler(angle, 0f, 0f);

            yield return null;
        }

        transform.localRotation = originalRotation;

        attackCoroutine = null;
    }
}