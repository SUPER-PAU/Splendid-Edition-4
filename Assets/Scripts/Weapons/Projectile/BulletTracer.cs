using System.Collections;
using UnityEngine;

public class BulletTracer : MonoBehaviour
{
    private Vector3 target;
    private float speed;

    [SerializeField] private float lifeTime = 1f;
    [SerializeField] private TrailRenderer tracerLine;

    private static readonly int DissolveID =
        Shader.PropertyToID("_Dissolve");

    private MaterialPropertyBlock propertyBlock;

    private void Awake()
    {
        if (tracerLine)
            propertyBlock = new MaterialPropertyBlock();
    }

    public void Init(Vector3 targetPos, float tracerSpeed)
    {
        target = targetPos;
        speed = tracerSpeed;

        if (tracerLine)
        {
            SetDissolve(0f);
            StartCoroutine(DissolveRoutine());
        }
        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        transform.position = Vector3.MoveTowards(
            transform.position,
            target,
            speed * Time.deltaTime
        );
    }

    private IEnumerator DissolveRoutine()
    {
        float timer = 0f;

        while (timer < lifeTime)
        {
            timer += Time.deltaTime;

            float progress = timer / lifeTime;

            float dissolve = Mathf.Lerp(0f, 1f, progress);

            SetDissolve(dissolve);

            yield return null;
        }

        SetDissolve(1f);
    }

    private void SetDissolve(float value)
    {
        tracerLine.GetPropertyBlock(propertyBlock);

        propertyBlock.SetFloat(DissolveID, value);

        tracerLine.SetPropertyBlock(propertyBlock);
    }
}