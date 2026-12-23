using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Controller.FinalCharacterController
{
    [DefaultExecutionOrder(-1)]
    public class PlayerMovementManager : MonoBehaviour
    {
        [Header("Game Object Refs")]
        [SerializeField] private CharacterController characterController;
        [SerializeField] private Camera playerCamera;

        [Header("Movement")]
        public float maxSpeed = 4f;
        public float acceleration = 20f;
        public float deceleration = 25f;
        public float gravity = -9.81f;

        [Header("Stop When Control Is Taken")]
        // Share of the walking speed left over the glide, from 1 when a UI or monologue takes control to 0.
        // Drops fast at first and eases into the stop.
        public AnimationCurve stopCurve = new AnimationCurve(new Keyframe(0f, 1f, 0f, -2f), new Keyframe(1f, 0f, 0f, 0f));
        public float stopDuration = 0.4f;

        [Header("Look")]
        public float lookSensitivity = 0.15f;
        public float lookLimit = 85f;

        [Header("State")]
        [SerializeField] private bool allowControl = true;


        private bool allowMovement = true;
        private Vector3 playerFinalVelocity;
        private Vector3 stopStartVelocity;
        private float stopElapsed;
        private float yaw;
        private float pitch;
        // Tangent of half the field of view the game starts with, which lookSensitivity is tuned for.
        private float baseLookTangent;

        private PlayerInputProvider inputProvider;
        private InputAction movementAction;
        private InputAction lookAction;
        private Vector2 movementInput;
        private Vector2 lookInput;

        public bool AllowControl
        {
            get => allowControl;
            set => SetPlayerMovementControl(value);
        }

        // Locks walking but leaves looking around, for riding a cableway bucket. The CharacterController is off
        // meanwhile, so whatever carries the player can move the Transform.
        public bool AllowMovement
        {
            get => allowMovement;
            set
            {
                allowMovement = value;
                characterController.enabled = value;
            }
        }

        public bool IsGrounded => characterController.isGrounded;
        public bool IsMoving => new Vector3(playerFinalVelocity.x, 0f, playerFinalVelocity.z).sqrMagnitude > 0.01f;

        private void Awake()
        {
            inputProvider = GetComponent<PlayerInputProvider>();

            yaw = transform.eulerAngles.y;
            stopElapsed = stopDuration;
            baseLookTangent = Mathf.Tan(playerCamera.fieldOfView * .5f * Mathf.Deg2Rad);
        }

        private void OnEnable()
        {
            movementAction = inputProvider.Controls.Gameplay.Movement;
            lookAction = inputProvider.Controls.Gameplay.Look;

            movementAction.performed += OnMovement;
            movementAction.canceled += OnMovement;
            lookAction.performed += OnLook;
            lookAction.canceled += OnLook;
        }

        private void OnDisable()
        {
            movementAction.performed -= OnMovement;
            movementAction.canceled -= OnMovement;
            lookAction.performed -= OnLook;
            lookAction.canceled -= OnLook;
        }

        private void OnMovement(InputAction.CallbackContext context)
        {
            movementInput = context.ReadValue<Vector2>();
        }

        private void OnLook(InputAction.CallbackContext context)
        {
            lookInput = context.ReadValue<Vector2>();
        }

        private void Update()
        {
            if (!allowMovement) return;

            if (allowControl) HandleMovement();
            else GlideToStop();
        }

        private void LateUpdate()
        {
            if (!allowControl) return;

            HandleLook();
        }

        private void HandleMovement()
        {
            // Project camera forward/right to ground plane
            Vector3 forward = Vector3.ProjectOnPlane(playerCamera.transform.forward, Vector3.up).normalized;
            Vector3 right   = Vector3.ProjectOnPlane(playerCamera.transform.right,   Vector3.up).normalized;

            // Get direction by input and camera orientation
            Vector3 wishDir = right * movementInput.x + forward * movementInput.y;
            wishDir = wishDir.sqrMagnitude > 1f ? wishDir.normalized : wishDir;

            Vector3 targetVelocity = wishDir * maxSpeed;

            float accel = (wishDir.sqrMagnitude > 0.01f) ? acceleration : deceleration;

            
            Vector3 horizontalVelocity = new Vector3(playerFinalVelocity.x, 0f, playerFinalVelocity.z);
            // Smoothly move from current velocity towards target velocity
            horizontalVelocity = Vector3.MoveTowards(
                horizontalVelocity,
                targetVelocity,
                accel * Time.deltaTime
            );

            MoveWithGravity(horizontalVelocity);
        }

        // Without control the player doesn't freeze mid-stride but slows along stopCurve, then stands still.
        private void GlideToStop()
        {
            if (stopElapsed >= stopDuration) return;

            stopElapsed += Time.deltaTime;
            float speedShare = stopCurve.Evaluate(Mathf.Clamp01(stopElapsed / stopDuration));
            MoveWithGravity(stopStartVelocity * speedShare);
        }

        private void MoveWithGravity(Vector3 horizontalVelocity)
        {
            // Gravity
            if (characterController.isGrounded && playerFinalVelocity.y < 0f)
                playerFinalVelocity.y = -2f; // Stick to ground

            playerFinalVelocity.y += gravity * Time.deltaTime;

            // Combine horizontal and vertical velocity
            playerFinalVelocity.x = horizontalVelocity.x;
            playerFinalVelocity.z = horizontalVelocity.z;

            // Use playerFinalVelocity to move character
            characterController.Move(playerFinalVelocity * Time.deltaTime);
        }

        private void HandleLook()
        {
            // The Camera's Focal Length slider narrows this view, and the same turn then sweeps more of the
            // picture. Turning slows in step with the focal length, so a mouse movement always moves the picture
            // as far across the screen as it does at the starting field of view.
            float sensitivity = lookSensitivity
                * Mathf.Tan(playerCamera.fieldOfView * .5f * Mathf.Deg2Rad) / baseLookTangent;
            yaw   += lookInput.x * sensitivity;
            pitch -= lookInput.y * sensitivity;
            pitch = Mathf.Clamp(pitch, -lookLimit, lookLimit);

            // Apply rotations to player, whole body turns Y (left/right)
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Apply rotations to camera, only X (up/down)
            playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        // Taking control starts the glide from the speed the player has now. stopImmediately skips it, for a
        // caller that places something right in front of the camera, which the glide would walk into.
        public void SetPlayerMovementControl(bool value, bool stopImmediately = false)
        {
            if (allowControl && !value)
            {
                stopStartVelocity = new Vector3(playerFinalVelocity.x, 0f, playerFinalVelocity.z);
                stopElapsed = 0f;
            }

            if (!value && stopImmediately)
            {
                stopElapsed = stopDuration;
                playerFinalVelocity.x = 0f;
                playerFinalVelocity.z = 0f;
            }

            allowControl = value;
        }

        public float Pitch => pitch;

        // Tilts the view up or down without turning the body, for a cutscene that looks at the sky while control is
        // off. The pitch kept here moves with it, so looking around picks up from wherever the tween leaves the view.
        public Tween TweenPitch(float target, float duration) =>
            DOTween.To(() => pitch, value =>
            {
                pitch = value;
                playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }, target, duration);

        // Puts the player's feet on the target, facing its forward and looking level.
        // Yaw and pitch are kept here and the CharacterController pushes back a moved Transform,
        // so the controller is off while the position changes, and stays off while walking is locked.
        public void TeleportTo(Transform target) => TeleportTo(target.position, target.eulerAngles.y);

        public void TeleportTo(Vector3 position, float facingYaw)
        {
            characterController.enabled = false;
            transform.position = position;
            yaw = facingYaw;
            pitch = 0f;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            playerCamera.transform.localRotation = Quaternion.identity;
            playerFinalVelocity = Vector3.zero;
            stopElapsed = stopDuration;
            characterController.enabled = allowMovement;
        }
    }
}
