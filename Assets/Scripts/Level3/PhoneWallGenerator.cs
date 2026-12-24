using UnityEngine;

public class PhoneWallGenerator : MonoBehaviour
{
    [Header("Phone Prefab")]
    public PhoneScreen phonePrefab;

    [Header("Wall Settings")]
    [Min(1)]
    public int phoneCount = 5;

    [Min(0.1f)]
    public float spacing = 2f;

    [Header("Screen Materials")]
    public Material[] screenMaterials;

    [Header("Random Settings")]
    public int randomSeed = 123;

    private bool generated = false;

    void Start()
    {
        GenerateWall();
    }

    public void GenerateWall()
    {
        if (generated)
            return;

        if (phonePrefab == null)
        {
            Debug.LogError(
                "Phone Prefab is missing!", this);
            return;
        }

        generated = true;

        System.Random random =
            new System.Random(randomSeed);

        // 讓整排手機以根物件為中心
        float startX =
            -(phoneCount - 1) * spacing / 2f;

        for (int i = 0; i < phoneCount; i++)
        {
            PhoneScreen phone =
                Instantiate(phonePrefab, transform);

            phone.name = "Phone_" + (i + 1);

            phone.transform.localPosition =
                new Vector3(
                    startX + i * spacing,
                    0f,
                    0f
                );

            phone.transform.localRotation =
                Quaternion.identity;

            // 隨機指定螢幕圖片
            if (screenMaterials != null &&
                screenMaterials.Length > 0)
            {
                int index =
                    random.Next(screenMaterials.Length);

                phone.SetScreen(
                    screenMaterials[index]);
            }
        }
    }
}
