using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CharacterController.Input
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInput))]
    public class GameInputReader : MonoBehaviour
    {
        public event Action AttackPressed;
        public event Action BlockStarted;
        public event Action BlockCanceled;
        public event Action InteractPressed;
        public event Action PausePressed;

        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool DodgePressedThisFrame { get; private set; }

        private PlayerInput _playerInput;
        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _dodgeAction;
        private InputAction _sprintAction;
        private InputAction _attackAction;
        private InputAction _blockAction;
        private InputAction _interactAction;
        private InputAction _pauseAction;

        private void Awake()
        {
            _playerInput = GetComponent<PlayerInput>();
        }

        private void OnEnable()
        {
            if (_playerInput.actions == null)
            {
                Debug.LogError("PlayerInput has no InputActionAsset assigned.", this);
                return;
            }

            _moveAction = FindAction("Gameplay/Move");
            _lookAction = FindAction("Gameplay/Look");
            _dodgeAction = FindAction("Gameplay/Jump");
            _sprintAction = FindAction("Gameplay/Sprint");
            _attackAction = FindAction("Gameplay/Attack");
            _blockAction = FindAction("Gameplay/Block");
            _interactAction = FindAction("Gameplay/Interact");
            _pauseAction = FindAction("Gameplay/Pause");

            _moveAction.performed += OnMovePerformed;
            _moveAction.canceled += OnMoveCanceled;

            _lookAction.performed += OnLookPerformed;
            _lookAction.canceled += OnLookCanceled;

            _dodgeAction.performed += OnDodgePerformed;

            _sprintAction.performed += OnSprintPerformed;
            _sprintAction.canceled += OnSprintCanceled;

            _attackAction.performed += OnAttackPerformed;

            _blockAction.performed += OnBlockPerformed;
            _blockAction.canceled += OnBlockCanceled;

            _interactAction.performed += OnInteractPerformed;
            _pauseAction.performed += OnPausePerformed;
        }

        private void OnDisable()
        {
            if (_moveAction != null)
            {
                _moveAction.performed -= OnMovePerformed;
                _moveAction.canceled -= OnMoveCanceled;
            }

            if (_lookAction != null)
            {
                _lookAction.performed -= OnLookPerformed;
                _lookAction.canceled -= OnLookCanceled;
            }

            if (_dodgeAction != null)
            {
                _dodgeAction.performed -= OnDodgePerformed;
            }

            if (_sprintAction != null)
            {
                _sprintAction.performed -= OnSprintPerformed;
                _sprintAction.canceled -= OnSprintCanceled;
            }

            if (_attackAction != null)
            {
                _attackAction.performed -= OnAttackPerformed;
            }

            if (_blockAction != null)
            {
                _blockAction.performed -= OnBlockPerformed;
                _blockAction.canceled -= OnBlockCanceled;
            }

            if (_interactAction != null)
            {
                _interactAction.performed -= OnInteractPerformed;
            }

            if (_pauseAction != null)
            {
                _pauseAction.performed -= OnPausePerformed;
            }
        }

        private void LateUpdate()
        {
            DodgePressedThisFrame = false;
        }

        public void SetGameplayMapActive(bool isActive)
        {
            if (_playerInput.actions == null)
            {
                return;
            }

            var gameplayMap = _playerInput.actions.FindActionMap("Gameplay", false);
            if (gameplayMap == null)
            {
                return;
            }

            if (isActive)
            {
                _playerInput.SwitchCurrentActionMap("Gameplay");
            }
            else
            {
                var uiMap = _playerInput.actions.FindActionMap("UI", false);
                if (uiMap != null)
                {
                    _playerInput.SwitchCurrentActionMap("UI");
                }
            }
        }

        private InputAction FindAction(string actionName)
        {
            var action = _playerInput.actions.FindAction(actionName, false);
            if (action == null)
            {
                Debug.LogError($"Missing input action: {actionName}", this);
            }

            return action;
        }

        private void OnMovePerformed(InputAction.CallbackContext context)
        {
            Move = context.ReadValue<Vector2>();
        }

        private void OnMoveCanceled(InputAction.CallbackContext context)
        {
            Move = Vector2.zero;
        }

        private void OnLookPerformed(InputAction.CallbackContext context)
        {
            Look = context.ReadValue<Vector2>();
        }

        private void OnLookCanceled(InputAction.CallbackContext context)
        {
            Look = Vector2.zero;
        }

        private void OnDodgePerformed(InputAction.CallbackContext context)
        {
            DodgePressedThisFrame = true;
        }

        private void OnSprintPerformed(InputAction.CallbackContext context)
        {
            SprintHeld = true;
        }

        private void OnSprintCanceled(InputAction.CallbackContext context)
        {
            SprintHeld = false;
        }

        private void OnAttackPerformed(InputAction.CallbackContext context)
        {
            AttackPressed?.Invoke();
        }

        private void OnBlockPerformed(InputAction.CallbackContext context)
        {
            BlockStarted?.Invoke();
        }

        private void OnBlockCanceled(InputAction.CallbackContext context)
        {
            BlockCanceled?.Invoke();
        }

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            InteractPressed?.Invoke();
        }

        private void OnPausePerformed(InputAction.CallbackContext context)
        {
            PausePressed?.Invoke();
        }
    }
}
