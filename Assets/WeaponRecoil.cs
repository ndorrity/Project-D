using UnityEngine;

public class WeaponRecoil : MonoBehaviour
{
    [Header("Trigger Settings")]
    public float fireCooldown = 0.12f;
    public bool automaticFire = true;

    [Header("Gun Kick & Rotation")]
    public float kickBackDistance = 0.06f;
    public float kickUpAngle = 4.5f;
    public float sideRecoilAngle = 1.5f;

    [Header("Camera Kick")]
    public Transform playerCamera;
    public float camKickUp = 1.6f;          // Degrees the camera climbs per shot
    public float camSideJitter = 0.6f;      // Subtle horizontal camera shake

    [Header("Recovery Speeds")]
    public float snapSpeed = 18f;
    public float returnSpeed = 10f;

    private Vector3 initialLocalPos;
    private Quaternion initialLocalRot;

    private Vector3 currentPosOffset;
    private Vector3 targetPosOffset;
    private Vector3 currentRotOffset;
    private Vector3 targetRotOffset;

    private Vector3 currentCamOffset;
    private Vector3 targetCamOffset;
    private Vector3 appliedCamOffset;

    private float nextFireTime = 0f;

    void Start()
    {
        initialLocalPos = transform.localPosition;
        initialLocalRot = transform.localRotation;

        if (playerCamera == null && transform.parent != null)
            playerCamera = transform.parent;
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        bool triggerPulled = automaticFire ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);

        if (triggerPulled && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireCooldown;
            ApplyRecoilImpulse();
        }

        // Recover gun offsets
        targetPosOffset = Vector3.Lerp(targetPosOffset, Vector3.zero, returnSpeed * Time.deltaTime);
        targetRotOffset = Vector3.Lerp(targetRotOffset, Vector3.zero, returnSpeed * Time.deltaTime);
        currentPosOffset = Vector3.Lerp(currentPosOffset, targetPosOffset, snapSpeed * Time.deltaTime);
        currentRotOffset = Vector3.Lerp(currentRotOffset, targetRotOffset, snapSpeed * Time.deltaTime);

        transform.localPosition = initialLocalPos + currentPosOffset;
        transform.localRotation = initialLocalRot * Quaternion.Euler(currentRotOffset);

        // Recover camera offsets
        targetCamOffset = Vector3.Lerp(targetCamOffset, Vector3.zero, returnSpeed * Time.deltaTime);
        currentCamOffset = Vector3.Lerp(currentCamOffset, targetCamOffset, snapSpeed * Time.deltaTime);
    }

    void LateUpdate()
    {
        if (playerCamera == null) return;

        // Remove previous frame's recoil offset before applying the new one so mouse look stays intact
        playerCamera.localRotation *= Quaternion.Inverse(Quaternion.Euler(appliedCamOffset));
        playerCamera.localRotation *= Quaternion.Euler(currentCamOffset);
        appliedCamOffset = currentCamOffset;
    }

    public void ApplyRecoilImpulse()
    {
        targetPosOffset += new Vector3(0f, 0f, -kickBackDistance);
        targetRotOffset += new Vector3(
            -kickUpAngle,
            Random.Range(-sideRecoilAngle, sideRecoilAngle),
            Random.Range(-sideRecoilAngle * 0.5f, sideRecoilAngle * 0.5f)
        );

        targetCamOffset += new Vector3(
            -camKickUp,
            Random.Range(-camSideJitter, camSideJitter),
            0f
        );
    }
}
