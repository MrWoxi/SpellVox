using UnityEngine;

public class CameraOrbit : MonoBehaviour
{
    [Header("Центр облёта")]
    public Transform center;                 // если пусто, используется Center Point
    public Vector3 centerPoint = Vector3.zero;

    [Header("Параметры")]
    public float radius = 30f;               // радиус круга
    public float height = 10f;               // высота камеры относительно центра
    public float speed = 10f;                // скорость, градусов в секунду
    public bool clockwise = true;            // направление
    [Range(0f, 360f)] public float startAngle = 0f;

    [Header("Точка, на которую смотрит камера")]
    public bool useSeparateLookTarget = false;  // false = смотреть в центр облёта
    public Transform lookTarget;                // объект, на который смотрим
    public Vector3 lookPoint = Vector3.zero;    // или просто координаты точки
    public Vector3 lookOffset = Vector3.zero;   // смещение точки (например, поднять взгляд выше)

    [Header("Информация")]
    [SerializeField] private float loopDurationSeconds; // время одного полного круга

    private float angle;

    private Vector3 Center => center != null ? center.position : centerPoint;

    private Vector3 LookPosition
    {
        get
        {
            Vector3 p;
            if (useSeparateLookTarget)
                p = lookTarget != null ? lookTarget.position : lookPoint;
            else
                p = Center;
            return p + lookOffset;
        }
    }

    private void OnValidate()
    {
        loopDurationSeconds = speed > 0.0001f ? 360f / speed : 0f;
    }

    private void Start()
    {
        angle = startAngle;
        Apply();
    }

    private void LateUpdate()
    {
        float dir = clockwise ? 1f : -1f;
        angle += speed * dir * Time.deltaTime;
        Apply();
    }

    private void Apply()
    {
        float rad = angle * Mathf.Deg2Rad;
        Vector3 c = Center;

        transform.position = c + new Vector3(Mathf.Sin(rad) * radius, height, Mathf.Cos(rad) * radius);
        transform.LookAt(LookPosition);
    }

    // Траектория и точка взгляда в Scene view
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 c = Center + Vector3.up * height;
        Vector3 prev = c + new Vector3(0, 0, radius);
        for (int i = 1; i <= 64; i++)
        {
            float a = i / 64f * Mathf.PI * 2f;
            Vector3 next = c + new Vector3(Mathf.Sin(a) * radius, 0, Mathf.Cos(a) * radius);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(LookPosition, 1f);
    }
}