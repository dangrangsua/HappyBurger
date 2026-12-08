using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Stats")]
    public float moveSpeed = 5f;
    [HideInInspector] public float speedMultiplier = 1f;
    public float rotationSpeed = 10f;

    [Header("Animation")]
    public Animator anim; // Thêm dòng này để gọi Animator

    [Header("Điều khiển Mobile (Virtual Joystick)")]
    public FloatingJoystick joystick;

    [Header("Hiệu ứng chân (VFX)")]
    public ParticleSystem footstepVfx; // Kéo ParticleSystem khói dưới chân vào đây
    public float vfxMoveThreshold = 0.1f;

    private Rigidbody rb;
    private Vector3 movement;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        if (footstepVfx != null)
        {
            footstepVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            movement = Vector3.zero;
            if (anim != null) anim.SetFloat("Speed", 0f);
            UpdateFootstepVfx();
            return;
        }

        float moveX = Input.GetAxisRaw("Horizontal");
        float moveZ = Input.GetAxisRaw("Vertical");

        // Nếu không bấm phím PC thì lấy hướng từ Floating Joystick (Mobile / kéo chuột)
        if (Mathf.Abs(moveX) < 0.01f && Mathf.Abs(moveZ) < 0.01f && joystick != null)
        {
            moveX = joystick.Direction.x;
            moveZ = joystick.Direction.y;
        }

        Vector3 rawInput = new Vector3(moveX, 0f, moveZ);
        movement = rawInput.sqrMagnitude > 1f ? rawInput.normalized : rawInput;

        // Bơm độ lớn của lực di chuyển vào biến Speed của Animator
        if (anim != null)
        {
            anim.SetFloat("Speed", movement.magnitude);
        }

        UpdateFootstepVfx();
    }

    private void UpdateFootstepVfx()
    {
        if (footstepVfx == null) return;

        bool isMoving = movement.sqrMagnitude > vfxMoveThreshold * vfxMoveThreshold;
        if (isMoving)
        {
            if (!footstepVfx.isEmitting)
            {
                footstepVfx.Play();
            }
        }
        else
        {
            if (footstepVfx.isEmitting)
            {
                footstepVfx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    private void OnDisable()
    {
        if (footstepVfx != null && footstepVfx.isEmitting)
        {
            footstepVfx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private void FixedUpdate()
    {
        MovePlayer();
        RotatePlayer();
    }

    private void MovePlayer()
    {
        rb.MovePosition(rb.position + movement * (moveSpeed * speedMultiplier) * Time.fixedDeltaTime);
    }

    private void RotatePlayer()
    {
        if (movement != Vector3.zero)
        {
            Quaternion toRotation = Quaternion.LookRotation(movement, Vector3.up);
            rb.rotation = Quaternion.Lerp(rb.rotation, toRotation, rotationSpeed * Time.fixedDeltaTime);
        }
    }
}