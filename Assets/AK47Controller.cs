using System.Collections;
using UnityEngine;
using TMPro;

public class AK47Controller : MonoBehaviour
{
    [Header("References")]
    public Camera playerCamera;
    public Transform muzzlePoint;
    public LineRenderer tracerLine;
    public TMP_Text ammoText;

    [Header("Weapon Stats")]
    public float damage = 35f;
    public float range = 100f;
    public float fireRate = 0.12f;
    public int magSize = 30;
    public int reserveAmmo = 120;
    public float reloadTime = 1.5f;
    public float gunshotNoiseRadius = 25f;

    private int currentAmmo;
    private float nextFireTime;
    private bool isReloading;

    void Start()
    {
        currentAmmo = magSize;
        if (playerCamera == null) playerCamera = Camera.main;
        UpdateAmmoUI();
    }

    void Update()
    {
        if (isReloading || Time.timeScale == 0f) return;

        if (Input.GetKeyDown(KeyCode.R) && currentAmmo < magSize && reserveAmmo > 0)
        {
            StartCoroutine(Reload());
            return;
        }

        if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
        {
            if (currentAmmo > 0)
            {
                nextFireTime = Time.time + fireRate;
                Shoot();
            }
            else if (reserveAmmo > 0)
            {
                StartCoroutine(Reload());
            }
        }
    }

    void Shoot()
    {
        currentAmmo--;
        UpdateAmmoUI();
        EmitGunshotNoise();

        Vector3 targetPoint = playerCamera.transform.position + playerCamera.transform.forward * range;

        if (Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward, out RaycastHit hit, range))
        {
            targetPoint = hit.point;
            // Hits GuardAI if present on the target or its parent
            hit.collider.GetComponentInParent<GuardAI>()?.TakeDamage(damage);
        }

        if (tracerLine != null && muzzlePoint != null)
            StartCoroutine(ShowTracer(targetPoint));
    }

    IEnumerator ShowTracer(Vector3 endPoint)
    {
        tracerLine.SetPosition(0, muzzlePoint.position);
        tracerLine.SetPosition(1, endPoint);
        tracerLine.enabled = true;
        yield return new WaitForSeconds(0.04f);
        tracerLine.enabled = false;
    }

    IEnumerator Reload()
    {
        isReloading = true;
        if (ammoText != null) ammoText.text = "RELOADING...";
        yield return new WaitForSeconds(reloadTime);

        int needed = magSize - currentAmmo;
        int toLoad = Mathf.Min(needed, reserveAmmo);
        currentAmmo += toLoad;
        reserveAmmo -= toLoad;

        isReloading = false;
        UpdateAmmoUI();
    }

    void EmitGunshotNoise()
    {
        Collider[] listeners = Physics.OverlapSphere(transform.position, gunshotNoiseRadius);
        foreach (Collider col in listeners)
        {
            col.GetComponentInParent<GuardAI>()?.HearNoise(transform.position);
        }
    }

    void UpdateAmmoUI()
    {
        if (ammoText != null)
            ammoText.text = $"{currentAmmo} / {reserveAmmo}";
    }
}
