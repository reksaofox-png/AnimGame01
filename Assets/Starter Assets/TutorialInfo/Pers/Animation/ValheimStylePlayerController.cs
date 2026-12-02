using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController), typeof(PlayerInput))]
public class ValheimStylePlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float runSpeed = 8f;
    [SerializeField] private float crouchSpeed = 2.5f;
    [SerializeField] private float rotationSmoothTime = 0.1f;
    [SerializeField] private float gravityMultiplier = 2f;

    [Header("Jump Settings")]
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float airControl = 0.5f;
    [SerializeField] private float groundCheckDistance = 0.2f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Camera Settings")]
    [SerializeField] private Transform cameraFollowTarget;
    [SerializeField] private float cameraDistance = 5f;
    [SerializeField] private float cameraMinVerticalAngle = -30f;
    [SerializeField] private float cameraMaxVerticalAngle = 70f;
    [SerializeField] private float cameraSensitivity = 2f;
    [SerializeField] private float cameraCollisionOffset = 0.2f;
    [SerializeField] private LayerMask cameraCollisionLayers;

    // Компоненты
    private CharacterController _characterController;
    private PlayerInput _playerInput;
    private Camera _mainCamera;
    private Transform _cameraTransform;

    // Ввод
    private InputAction _moveAction;
    private InputAction _lookAction;
    private InputAction _jumpAction;
    private InputAction _runAction;
    private InputAction _crouchAction;

    // Переменные состояния
    private float _currentSpeed;
    private float _targetRotation;
    private float _rotationVelocity;
    private float _verticalVelocity;
    private float _terminalVelocity = 53f;
    private bool _isGrounded = true;
    private bool _isRunning;
    private bool _isCrouching;

    // Камера
    private Vector2 _cameraRotation;
    private float _currentCameraDistance;
    private Vector3 _cameraFollowVelocity;

    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();
        _playerInput = GetComponent<PlayerInput>();
        _mainCamera = Camera.main;

        if (_mainCamera != null)
        {
            _cameraTransform = _mainCamera.transform;
            _currentCameraDistance = cameraDistance;
        }

        SetupInputActions();
    }

    private void SetupInputActions()
    {
        _moveAction = _playerInput.actions["Move"];
        _lookAction = _playerInput.actions["Look"];
        _jumpAction = _playerInput.actions["Jump"];
        _runAction = _playerInput.actions["Run"];
        _crouchAction = _playerInput.actions["Crouch"];

        // Оптимизация: кэшируем колбэки
        _jumpAction.started += OnJump;
        _runAction.started += OnRunStart;
        _runAction.canceled += OnRunStop;
        _crouchAction.started += OnCrouchToggle;
    }

    private void OnDestroy()
    {
        // Отписываемся от событий для избежания утечек памяти
        _jumpAction.started -= OnJump;
        _runAction.started -= OnRunStart;
        _runAction.canceled -= OnRunStop;
        _crouchAction.started -= OnCrouchToggle;
    }

    private void Update()
    {
        HandleGroundCheck();
        HandleMovement();
        HandleGravity();
        HandleCameraRotation();
        HandleCameraCollision();
    }

    private void LateUpdate()
    {
        UpdateCameraPosition();
    }

    private void HandleGroundCheck()
    {
        bool wasGrounded = _isGrounded;
        _isGrounded = Physics.CheckSphere(transform.position, groundCheckDistance, groundLayer);

        // Сброс вертикальной скорости при приземлении
        if (!wasGrounded && _isGrounded)
        {
            _verticalVelocity = 0f;
        }
    }

    private void HandleMovement()
    {
        Vector2 input = _moveAction.ReadValue<Vector2>();
        Vector3 inputDirection = new Vector3(input.x, 0f, input.y).normalized;

        // Определяем текущую скорость
        _currentSpeed = _isCrouching ? crouchSpeed : (_isRunning ? runSpeed : walkSpeed);

        if (inputDirection != Vector3.zero)
        {
            // Поворот персонажа в направлении движения
            _targetRotation = Mathf.Atan2(inputDirection.x, inputDirection.z) * Mathf.Rad2Deg + _cameraTransform.eulerAngles.y;
            float rotation = Mathf.SmoothDampAngle(transform.eulerAngles.y, _targetRotation, ref _rotationVelocity, rotationSmoothTime);
            transform.rotation = Quaternion.Euler(0f, rotation, 0f);

            // Вектор направления движения
            Vector3 targetDirection = Quaternion.Euler(0f, _targetRotation, 0f) * Vector3.forward;

            // Применяем воздушный контроль, если персонаж в воздухе
            float airControlFactor = _isGrounded ? 1f : airControl;
            _characterController.Move(targetDirection.normalized * (_currentSpeed * airControlFactor * Time.deltaTime));
        }
    }

    private void HandleGravity()
    {
        if (_isGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = -2f;
        }
        else
        {
            // Применяем гравитацию
            if (_verticalVelocity < _terminalVelocity)
            {
                _verticalVelocity += Physics.gravity.y * gravityMultiplier * Time.deltaTime;
            }

            _characterController.Move(Vector3.up * (_verticalVelocity * Time.deltaTime));
        }
    }

    private void HandleCameraRotation()
    {
        Vector2 lookInput = _lookAction.ReadValue<Vector2>();

        if (lookInput != Vector2.zero)
        {
            _cameraRotation.x += lookInput.x * cameraSensitivity;
            _cameraRotation.y = Mathf.Clamp(
                _cameraRotation.y - lookInput.y * cameraSensitivity,
                cameraMinVerticalAngle,
                cameraMaxVerticalAngle
            );

            // Применяем вращение к цели камеры
            cameraFollowTarget.rotation = Quaternion.Euler(_cameraRotation.y, _cameraRotation.x, 0f);
        }
    }

    private void HandleCameraCollision()
    {
        RaycastHit hit;
        Vector3 cameraDirection = -cameraFollowTarget.forward;
        float targetDistance = cameraDistance;

        if (Physics.SphereCast(
            cameraFollowTarget.position,
            0.2f,
            cameraDirection,
            out hit,
            cameraDistance,
            cameraCollisionLayers))
        {
            targetDistance = hit.distance - cameraCollisionOffset;
        }

        _currentCameraDistance = Mathf.Lerp(_currentCameraDistance, targetDistance, Time.deltaTime * 10f);
    }

    private void UpdateCameraPosition()
    {
        if (_cameraTransform == null) return;

        Vector3 targetPosition = cameraFollowTarget.position + (-cameraFollowTarget.forward * _currentCameraDistance);
        _cameraTransform.position = Vector3.SmoothDamp(
            _cameraTransform.position,
            targetPosition,
            ref _cameraFollowVelocity,
            0.1f
        );

        _cameraTransform.LookAt(cameraFollowTarget.position);
    }

    #region Input Callbacks
    private void OnJump(InputAction.CallbackContext context)
    {
        if (_isGrounded && !_isCrouching)
        {
            _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * Physics.gravity.y);
        }
    }

    private void OnRunStart(InputAction.CallbackContext context)
    {
        if (!_isCrouching)
        {
            _isRunning = true;
        }
    }

    private void OnRunStop(InputAction.CallbackContext context)
    {
        _isRunning = false;
    }

    private void OnCrouchToggle(InputAction.CallbackContext context)
    {
        _isCrouching = !_isCrouching;

        // Изменяем высоту контроллера при приседании
        _characterController.height = _isCrouching ? 1f : 2f;
        _characterController.center = _isCrouching ? new Vector3(0f, 0.5f, 0f) : new Vector3(0f, 1f, 0f);
    }
    #endregion

    #region Gizmos
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, groundCheckDistance);

        if (cameraFollowTarget != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawLine(cameraFollowTarget.position, cameraFollowTarget.position + (-cameraFollowTarget.forward * cameraDistance));
        }
    }
    #endregion
}