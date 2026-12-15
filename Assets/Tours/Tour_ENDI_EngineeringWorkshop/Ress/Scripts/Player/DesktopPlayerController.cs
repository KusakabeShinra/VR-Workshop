using UnityEngine;

/// <summary>
/// Простое управление от первого лица для тестирования без VR:
/// WASD — ходьба, Shift — бег, Space — прыжок, ПКМ — обзор мышью.
/// Использует CharacterController из XR Origin, поэтому работает с теми же коллизиями.
/// </summary>
[DefaultExecutionOrder(50)]
[RequireComponent(typeof(CharacterController))]
public class DesktopPlayerController : MonoBehaviour
{
    [SerializeField] private Camera _camera;
    [SerializeField] private CharacterController _controller;
    [SerializeField] private float _walkSpeed = 2.4f;
    [SerializeField] private float _runMultiplier = 1.8f;
    [SerializeField] private float _lookSensitivity = 0.12f;
    [SerializeField] private float _gravity = -20f;
    [SerializeField] private float _jumpHeight = 0.65f;
    [SerializeField] private float _minPitch = -80f;
    [SerializeField] private float _maxPitch = 80f;

    private float _yaw;
    private float _pitch;
    private float _verticalVelocity;
    private bool _looking;
    private bool _skipLookDelta;
    private bool _saved;

    private float _originalHeight;
    private float _originalRadius;
    private Vector3 _originalCenter;
    private float _originalStepOffset;

    public bool IsActive => isActiveAndEnabled;
    public bool IsLooking => _looking;

    public void Configure(Camera camera, CharacterController controller)
    {
        _camera = camera;
        _controller = controller;
    }

    private void Awake()
    {
        if (_controller == null) _controller = GetComponent<CharacterController>();
        if (_camera == null) _camera = GetComponentInChildren<Camera>(true);
        SaveController();
    }

    private void OnEnable()
    {
        SaveController();
        if (_controller != null)
        {
            _controller.height = 1.8f;
            _controller.radius = 0.25f;
            _controller.center = new Vector3(0f, 0.9f, 0f);
            _controller.stepOffset = 0.3f;
        }

        if (_camera != null)
        {
            _yaw = transform.eulerAngles.y;
            _pitch = Mathf.DeltaAngle(0f, _camera.transform.localEulerAngles.x);
        }
        else
        {
            _yaw = transform.eulerAngles.y;
            _pitch = 0f;
        }

        _verticalVelocity = -2f;
        _looking = false;
        _skipLookDelta = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnDisable()
    {
        RestoreController();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        if (_controller == null || _camera == null) return;

        HandleLook();
        HandleMove();
    }

    private void HandleLook()
    {
        bool rightHeld = RightMouseHeld();
        if (rightHeld && !_looking)
        {
            _looking = true;
            _skipLookDelta = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else if (!rightHeld && _looking)
        {
            _looking = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (EscapePressed())
        {
            _looking = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (_looking)
        {
            Vector2 delta = MouseDelta();
            if (_skipLookDelta)
            {
                _skipLookDelta = false;
            }
            else
            {
                _yaw += delta.x * _lookSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * _lookSensitivity, _minPitch, _maxPitch);
            }
        }

        transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        _camera.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
    }

    private void HandleMove()
    {
        Vector2 input = MoveInput();
        Vector3 direction = Quaternion.Euler(0f, _yaw, 0f) *
                            new Vector3(input.x, 0f, input.y);
        if (direction.sqrMagnitude > 1f) direction.Normalize();

        float speed = _walkSpeed * (RunHeld() ? _runMultiplier : 1f);
        if (_controller.isGrounded && _verticalVelocity < 0f)
            _verticalVelocity = -2f;

        if (_controller.isGrounded && JumpPressed())
            _verticalVelocity = Mathf.Sqrt(2f * -_gravity * _jumpHeight);

        _verticalVelocity += _gravity * Time.deltaTime;
        Vector3 velocity = direction * speed + Vector3.up * _verticalVelocity;
        _controller.Move(velocity * Time.deltaTime);
    }

    private void SaveController()
    {
        if (_saved || _controller == null) return;
        _originalHeight = _controller.height;
        _originalRadius = _controller.radius;
        _originalCenter = _controller.center;
        _originalStepOffset = _controller.stepOffset;
        _saved = true;
    }

    private void RestoreController()
    {
        if (!_saved || _controller == null) return;
        _controller.height = _originalHeight;
        _controller.radius = _originalRadius;
        _controller.center = _originalCenter;
        _controller.stepOffset = _originalStepOffset;
    }

#if ENABLE_INPUT_SYSTEM
    private static Vector2 MoveInput()
    {
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (keyboard == null) return Vector2.zero;

        float x = 0f;
        float y = 0f;
        if (keyboard.aKey.isPressed) x -= 1f;
        if (keyboard.dKey.isPressed) x += 1f;
        if (keyboard.sKey.isPressed) y -= 1f;
        if (keyboard.wKey.isPressed) y += 1f;
        return new Vector2(x, y);
    }

    private static bool RunHeld()
    {
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        return keyboard != null &&
               (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
    }

    private static bool JumpPressed()
    {
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        return keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
    }

    private static bool EscapePressed()
    {
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
    }

    private static bool RightMouseHeld()
    {
        var mouse = UnityEngine.InputSystem.Mouse.current;
        return mouse != null && mouse.rightButton.isPressed;
    }

    private static Vector2 MouseDelta()
    {
        var mouse = UnityEngine.InputSystem.Mouse.current;
        return mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
    }
#else
    private static Vector2 MoveInput()
    {
        float x = 0f;
        float y = 0f;
        if (Input.GetKey(KeyCode.A)) x -= 1f;
        if (Input.GetKey(KeyCode.D)) x += 1f;
        if (Input.GetKey(KeyCode.S)) y -= 1f;
        if (Input.GetKey(KeyCode.W)) y += 1f;
        return new Vector2(x, y);
    }

    private static bool RunHeld() => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
    private static bool JumpPressed() => Input.GetKeyDown(KeyCode.Space);
    private static bool EscapePressed() => Input.GetKeyDown(KeyCode.Escape);
    private static bool RightMouseHeld() => Input.GetMouseButton(1);
    private static Vector2 MouseDelta() => new(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
#endif
}
