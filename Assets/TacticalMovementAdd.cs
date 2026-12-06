using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class TacticalMovementAdd : MonoBehaviour
{
    [Header("References")]
    public Transform cameraContainer; // Drag CameraContainer here

    [Header("Crouch Settings")]
    public float standingHeight = 2.0f;
    public float crouchHeight = 1.0f;
    public float standingCamY = 0.75f;
    public float crouchCamY = 0.25f;
    public float crouchTransitionSpeed = 10f;

    [Header("Slide Settings")]
    public float slideSpeed = 8.5f;
    public float slideDuration = 0.65f;
    public float slideCooldown = 1.0f;

    [Header("Stealth Noise Radii (Meters)")]
    public float crouchNoiseRadius = 1.5f;
    public float walkNoiseRadius = 5.0f;
    public float sprintNoiseRadius = 11.0f;
    public float slideNoiseRadius = 8.0f;
    public float noiseInterval = 0.35f;

    private CharacterController controller;
    private bool isCrouching;
    private bool isSliding;
    private float slideTimer;
    private float nextSlideTime;
    private float nextNoiseTime;
    private Vector3 slideDirection;

    void Start()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        bool sprinting = Input.GetKey(KeyCode.LeftShift);
        bool ctrlPressed = Input.GetKeyDown(KeyCode.LeftControl);
        bool ctrlHeld = Input.GetKey(KeyCode.LeftControl);
        bool isMoving = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).sqrMagnitude > 0.01f;

        // 1. Trigger Slide when pressing Left Ctrl while sprinting
        if (ctrlPressed && sprinting && isMoving && controller.isGrounded && !isSliding && Time.time >= nextSlideTime)
        {
            StartSlide();
        }

        // 2. Handle Slide Movement or Standard Crouch
        if (isSliding)
        {
            slideTimer -= Time.deltaTime;
            controller.Move(slideDirection * slideSpeed * Time.deltaTime);

            if (slideTimer <= 0f || !ctrlHeld)
            {
                isSliding = false;
                nextSlideTime = Time.time + slideCooldown;
            }
        }
        else
        {
            isCrouching = ctrlHeld;
        }

        // 3. Smoothly adjust CharacterController height & camera height
        float targetHeight = (isCrouching || isSliding) ? crouchHeight : standingHeight;
        float targetCamY = (isCrouching || isSliding) ? crouchCamY : standingCamY;

        controller.height = Mathf.Lerp(controller.height, targetHeight, Time.deltaTime * crouchTransitionSpeed);
        if (cameraContainer != null)
        {
            Vector3 camPos = cameraContainer.localPosition;
            camPos.y = Mathf.Lerp(camPos.y, targetCamY, Time.deltaTime * crouchTransitionSpeed);
            cameraContainer.localPosition = camPos;
        }

        // 4. Emit Footstep / Slide Noise to nearby Guards
        if (controller.isGrounded && isMoving && Time.time >= nextNoiseTime)
        {
            nextNoiseTime = Time.time + noiseInterval;
            float radius = isSliding ? slideNoiseRadius :
                           isCrouching ? crouchNoiseRadius :
                           sprinting ? sprintNoiseRadius : walkNoiseRadius;
            EmitFootstepNoise(radius);
        }
    }

    void StartSlide()
    {
        isSliding = true;
        isCrouching = true;
        slideTimer = slideDuration;
        slideDirection = (transform.forward * Input.GetAxisRaw("Vertical") + transform.right * Input.GetAxisRaw("Horizontal")).normalized;
    }

    void EmitFootstepNoise(float radius)
    {
        Collider[] listeners = Physics.OverlapSphere(transform.position, radius);
        foreach (Collider col in listeners)
        {
            col.GetComponentInParent<GuardAI>()?.HearNoise(transform.position);
        }
    }
}
