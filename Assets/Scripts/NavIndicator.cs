using UnityEngine;

public class NavIndicator : MonoBehaviour
{
    public float lifetime = 1.5f;

    float age;
    Material material;
    static readonly int ProgressId = Shader.PropertyToID("_Progress");

    void Start()
    {
        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (mr != null)
            material = mr.material;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        if (material != null)
            material.SetFloat(ProgressId, age / lifetime);
    }

    void OnDestroy()
    {
        if (material != null)
            Destroy(material);
    }
}
