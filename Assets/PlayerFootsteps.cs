using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerFootsteps : MonoBehaviour
{
    public AudioClip[] footstepClips;
    public float walkStepInterval = 0.5f;
    public float sprintStepInterval = 0.33f;
    [Range(0f, 1f)] public float volume = 0.4f;

    private CharacterController controller;
    private AudioSource audioSource;
    private float stepTimer = 0f;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f; // 2D sound for local player
        }
    }

    void Update()
    {
        if (!controller.isGrounded || footstepClips == null || footstepClips.Length == 0)
        {
            stepTimer = 0f;
            return;
        }

        Vector3 horizontalVel = new Vector3(controller.velocity.x, 0f, controller.velocity.z);
        float speed = horizontalVel.magnitude;

        if (speed > 0.5f)
        {
            float interval = speed > 5.5f ? sprintStepInterval : walkStepInterval;
            stepTimer += Time.deltaTime;

            if (stepTimer >= interval)
            {
                stepTimer = 0f;
                AudioClip clip = footstepClips[Random.Range(0, footstepClips.Length)];
                audioSource.pitch = Random.Range(0.92f, 1.08f);
                audioSource.PlayOneShot(clip, volume);
            }
        }
        else
        {
            stepTimer = 0f;
        }
    }
}
