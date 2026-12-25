using UnityEngine;
using System.Collections;

public class BreakablePhoneWall : MonoBehaviour
{
    [Header("Phones")]
    public Transform[] phones;

    [Header("Break Animation")]
    public float duration = 0.85f;
    public float horizontalDistance = 5f;
    public float upwardDistance = 4f;
    public float rotationAmount = 140f;

    [Header("Effects")]
    public ParticleSystem breakEffect;

    private bool broken = false;

    public void BreakWall()
    {
        if (broken)
            return;

        broken = true;

        if (breakEffect != null)
            breakEffect.Play();

        StartCoroutine(BreakRoutine());
    }

    IEnumerator BreakRoutine()
    {
        int count = phones.Length;

        Vector3[] startPositions =
            new Vector3[count];

        Quaternion[] startRotations =
            new Quaternion[count];

        Vector3[] startScales =
            new Vector3[count];

        Vector3[] directions =
            new Vector3[count];

        // 記錄每支手機原本狀態
        for (int i = 0; i < count; i++)
        {
            if (phones[i] == null)
                continue;

            Transform phone = phones[i];

            startPositions[i] = phone.localPosition;
            startRotations[i] = phone.localRotation;
            startScales[i] = phone.localScale;

            // 關閉碰撞
            Collider[] colliders =
                phone.GetComponentsInChildren<Collider>();

            foreach (Collider col in colliders)
                col.enabled = false;

            float side =
                count > 1 ?
                (float)i / (count - 1) * 2f - 1f : 0f;

            directions[i] = new Vector3(
                side * horizontalDistance,
                upwardDistance + Random.Range(0f, 1.5f),
                Random.Range(0.5f, 2f)
            );
        }

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / duration);

            // 前快後慢
            float progress =
                1f - (1f - t) * (1f - t);

            for (int i = 0; i < count; i++)
            {
                if (phones[i] == null)
                    continue;

                Transform phone = phones[i];

                // 向外飛散
                phone.localPosition =
                    startPositions[i] +
                    directions[i] * progress;

                // 旋轉
                float direction =
                    i % 2 == 0 ? 1f : -1f;

                phone.localRotation =
                    startRotations[i] *
                    Quaternion.Euler(
                        rotationAmount * t,
                        rotationAmount * t * direction,
                        rotationAmount * t * direction
                    );

                // 逐漸縮小
                float scale =
                    1f - Mathf.SmoothStep(0f, 1f, t);

                phone.localScale =
                    startScales[i] * scale;
            }

            yield return null;
        }

        // 隱藏已破壞的手機
        foreach (Transform phone in phones)
        {
            if (phone != null)
                phone.gameObject.SetActive(false);
        }
    }
}