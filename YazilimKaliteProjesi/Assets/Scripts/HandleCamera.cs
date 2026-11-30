using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Basit 3. şahıs kamera. Main Camera'ya eklenir.
/// Mouse sağa/sola gidince kamera ve karakter aynı yöne döner.
/// </summary>
public class HandleCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float height = 1.6f;
    [SerializeField] private float distance = 3f;
    [Tooltip("Kamerayı karakterin sağına kaydırır (crosshair için). Eksi değer sola kaydırır.")]
    [SerializeField] private float shoulderOffset = 0.6f;
    [SerializeField] private float sensitivity = 0.1f;
    [SerializeField] private float minPitch = -20f;
    [SerializeField] private float maxPitch = 50f;

    private float yaw;
    private float pitch = 20f;

    public Vector3 PlanarForward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
    public Vector3 PlanarRight => Quaternion.Euler(0f, yaw, 0f) * Vector3.right;

    private void Start()
    {
        if (target == null)
            target = GameObject.FindGameObjectWithTag("Player").transform;

        yaw = target.eulerAngles.y;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void LateUpdate()
    {
        // Mouse ile bakış
        Vector2 delta = Mouse.current.delta.ReadValue() * sensitivity;
        yaw += delta.x;
        pitch = Mathf.Clamp(pitch - delta.y, minPitch, maxPitch);

        // Karakter kameranın baktığı yöne döner
        target.rotation = Quaternion.Euler(0f, yaw, 0f);

        // Kamerayı karakterin arkasına (biraz sağına) yerleştir
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
        Vector3 pivot = target.position + Vector3.up * height + right * shoulderOffset;
        transform.position = pivot - rotation * Vector3.forward * distance;
        transform.rotation = rotation;
    }
}