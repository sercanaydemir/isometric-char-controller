using UnityEngine;

namespace CharacterController.Input
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GameInputReader))]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(global::UnityEngine.CharacterController))]
    public class HeroMovementController : MonoBehaviour
    {
        [System.Serializable]
        private struct AttackMovementTuning
        {
            public int attackIndex;
            public float horizontalRootScale;
        }

        [Tooltip("Karakterin hareket yonune donus hizi.")]
        [SerializeField] private float rotationSpeed = 14f;
        [Tooltip("Dikey hiz icin uygulanan yercekimi ivmesi.")]
        [SerializeField] private float gravity = -20f;
        [Tooltip("Yerinde baslayan saldirilarda ek ileri itis hizi.")]
        [SerializeField] private float idleAttackForwardSpeed = 0f;
        [Tooltip("Ek ileri itisin uygulanacagi attack zaman penceresi (0-1).")]
        [SerializeField] private float idleAttackLungeUntilNormalizedTime = 0.35f;
        [Tooltip("Saldiri bitisinde geri kaymayi engelleyen toparlanma suresi (saniye).")]
        [SerializeField] private float postAttackSettleSeconds = 0.12f;
        [Tooltip("Attack bazli hareket ayarlari: index ve yatay root motion scale.")]
        [SerializeField] private AttackMovementTuning[] attackMovementTunings =
        {
            new AttackMovementTuning { attackIndex = 0, horizontalRootScale = 1f },
            new AttackMovementTuning { attackIndex = 1, horizontalRootScale = 0.9f },
            new AttackMovementTuning { attackIndex = 2, horizontalRootScale = 0.45f }
        };

        private global::UnityEngine.CharacterController _characterController;
        private Animator _animator;
        private GameInputReader _inputReader;
        private PlayerCombatController _combatController;
        private PlayerDodgeController _dodgeController;
        private Transform _cameraTransform;
        private float _verticalVelocity;
        private bool _wasInAttackState;
        private float _postAttackSettleUntil;

        private void Awake()
        {
            _characterController = GetComponent<global::UnityEngine.CharacterController>();
            _animator = GetComponent<Animator>();
            _inputReader = GetComponent<GameInputReader>();
            _combatController = GetComponent<PlayerCombatController>();
            _dodgeController = GetComponent<PlayerDodgeController>();
            _cameraTransform = Camera.main != null ? Camera.main.transform : null;
            _animator.applyRootMotion = true;

            if (_characterController == null || _animator == null || _inputReader == null)
            {
                enabled = false;
            }
        }

        private void Update()
        {
            var input = _inputReader.Move;
            var moveDirection = ToCameraRelative(new Vector3(input.x, 0f, input.y));
            if (moveDirection.sqrMagnitude > 0f)
            {
                moveDirection.Normalize();
            }

            if (_characterController.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }

            _verticalVelocity += gravity * Time.deltaTime;

            if (_dodgeController != null && _dodgeController.IsDodging)
            {
                return;
            }

            RotateTowards(moveDirection);
        }

        private void OnAnimatorMove()
        {
            if (_characterController == null || _animator == null)
            {
                return;
            }

            var deltaPosition = _animator.deltaPosition;
            deltaPosition = FilterHorizontalRootMotion(deltaPosition);
            deltaPosition.y = _verticalVelocity * Time.deltaTime;
            _characterController.Move(deltaPosition);
        }

        private Vector3 FilterHorizontalRootMotion(Vector3 rawDelta)
        {
            if (_dodgeController != null && _dodgeController.IsDodging)
            {
                var rawHorizontal = rawDelta;
                rawHorizontal.y = 0f;
                return _dodgeController.GetDodgeDelta(rawHorizontal, Time.deltaTime);
            }

            var localDelta = transform.InverseTransformVector(rawDelta);

            var isAttacking = _combatController != null && _combatController.IsAttacking;
            if (isAttacking)
            {
                var currentAttackTuning = GetAttackMovementTuning(_combatController.CurrentAttackIndex);
                localDelta.x *= currentAttackTuning.horizontalRootScale;
                localDelta.z *= currentAttackTuning.horizontalRootScale;

                if (idleAttackForwardSpeed > 0f &&
                    !_combatController.AttackStartedFromMovement &&
                    !_combatController.IsJumpAttackActive &&
                    _combatController.CurrentAttackNormalizedTime <= idleAttackLungeUntilNormalizedTime)
                {
                    localDelta.z += idleAttackForwardSpeed * Time.deltaTime;
                }
                _wasInAttackState = true;
            }
            else if (_wasInAttackState)
            {
                localDelta = Vector3.zero;
                _wasInAttackState = false;
                _postAttackSettleUntil = Time.time + postAttackSettleSeconds;
            }

            if (Time.time < _postAttackSettleUntil && localDelta.z < 0f)
            {
                localDelta.z = 0f;
            }

            localDelta.y = 0f;
            return transform.TransformVector(localDelta);
        }

        private Vector3 ToCameraRelative(Vector3 moveDirection)
        {
            if (_cameraTransform == null)
            {
                return moveDirection;
            }

            var cameraForward = _cameraTransform.forward;
            var cameraRight = _cameraTransform.right;
            cameraForward.y = 0f;
            cameraRight.y = 0f;
            cameraForward.Normalize();
            cameraRight.Normalize();

            return cameraForward * moveDirection.z + cameraRight * moveDirection.x;
        }

        private void RotateTowards(Vector3 moveDirection)
        {
            if (moveDirection.sqrMagnitude <= 0.001f)
            {
                return;
            }

            var targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        private AttackMovementTuning GetAttackMovementTuning(int attackIndex)
        {
            if (attackMovementTunings != null)
            {
                for (var i = 0; i < attackMovementTunings.Length; i++)
                {
                    if (attackMovementTunings[i].attackIndex == attackIndex)
                    {
                        return attackMovementTunings[i];
                    }
                }
            }

            return new AttackMovementTuning
            {
                attackIndex = attackIndex,
                horizontalRootScale = 1f
            };
        }
    }
}
