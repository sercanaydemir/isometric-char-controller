using UnityEngine;

namespace CharacterController.Input
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(GameInputReader))]
    public class PlayerDodgeController : MonoBehaviour
    {
        [Tooltip("Dodge state'ine gecis blend suresi (saniye).")]
        [SerializeField] private float dodgeCrossfadeDuration = 0.08f;
        [Tooltip("Iki dodge arasindaki minimum bekleme suresi (saniye).")]
        [SerializeField] private float dodgeCooldownSeconds = 0.45f;
        [Tooltip("Dodge state'inden cikis icin normalized time esigi (0-1).")]
        [SerializeField] private float dodgeExitNormalizedTime = 0.95f;
        [Tooltip("Crossfade sonrasi dodge state'ini yakalamak icin bekleme suresi (saniye).")]
        [SerializeField] private float dodgeAcquireTimeout = 0.12f;
        [Tooltip("Root motion yetersizse koddan uygulanacak dodge mesafesi.")]
        [SerializeField] private float scriptedDodgeDistance = 2.1f;
        [Tooltip("Scripted dodge hareket suresi (saniye).")]
        [SerializeField] private float scriptedDodgeDuration = 0.42f;
        [Tooltip("Root motion kullanmak icin gereken minimum yatay hiz.")]
        [SerializeField] private float minRootMotionSpeedForClip = 0.35f;
        [Tooltip("Girdi bu esigin altindaysa dodge mevcut ileri yone atilir.")]
        [SerializeField] private float dodgeDirectionDeadzone = 0.1f;

        public bool IsDodging { get; private set; }
        public Vector3 DodgeDirectionWorld { get; private set; }

        private const int LocomotionLayerIndex = 0;
        private const int UpperBodyLayerIndex = 1;
        private static readonly int DodgeRollStateHash = Animator.StringToHash("Base Layer.DodgeRoll");
        private static readonly int UpperBodyDodgeRollStateHash = Animator.StringToHash("UpperBody.DodgeRoll");
        private static readonly int BaseLocomotionStateHash = Animator.StringToHash("Base Layer.Locomotion");
        private static readonly int UpperIdleStateHash = Animator.StringToHash("UpperBody.UpperIdle");

        private Animator _animator;
        private GameInputReader _inputReader;
        private PlayerCombatController _combatController;
        private Transform _cameraTransform;
        private float _nextAllowedDodgeTime;
        private float _dodgeAcquireUntil;
        private float _scriptedMotionUntil;
        private float _cachedUpperBodyWeight = 1f;
        private bool _dodgeMotionModeResolved;
        private bool _useRootMotionForCurrentDodge;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _inputReader = GetComponent<GameInputReader>();
            _combatController = GetComponent<PlayerCombatController>();
            _cameraTransform = Camera.main != null ? Camera.main.transform : null;

            if (_animator == null || _inputReader == null)
            {
                enabled = false;
            }
        }

        private void Update()
        {
            if (IsDodging)
            {
                if (!TryGetDodgeStateInfo(out var stateInfo))
                {
                    if (Time.time <= _dodgeAcquireUntil)
                    {
                        return;
                    }

                    EndDodge();
                    return;
                }

                var normalizedTime = stateInfo.normalizedTime % 1f;
                if (normalizedTime >= dodgeExitNormalizedTime)
                {
                    EndDodge();
                }

                return;
            }

            if (_inputReader.DodgePressedThisFrame)
            {
                TryStartDodge();
            }
        }

        private void OnDisable()
        {
            if (_animator != null)
            {
                _animator.SetLayerWeight(UpperBodyLayerIndex, _cachedUpperBodyWeight);
            }

            IsDodging = false;
            _dodgeMotionModeResolved = false;
            _useRootMotionForCurrentDodge = false;
        }

        private void TryStartDodge()
        {
            if (Time.time < _nextAllowedDodgeTime)
            {
                return;
            }

            if (_combatController != null)
            {
                if (_combatController.IsAttacking)
                {
                    return;
                }

                _combatController.CancelBlockForExternal();
            }

            DodgeDirectionWorld = GetDodgeDirection();
            if (DodgeDirectionWorld.sqrMagnitude > 0f)
            {
                transform.rotation = Quaternion.LookRotation(DodgeDirectionWorld, Vector3.up);
            }

            IsDodging = true;
            _nextAllowedDodgeTime = Time.time + dodgeCooldownSeconds;
            _dodgeAcquireUntil = Time.time + dodgeAcquireTimeout;
            _scriptedMotionUntil = Time.time + Mathf.Max(0.01f, scriptedDodgeDuration);
            _dodgeMotionModeResolved = false;
            _useRootMotionForCurrentDodge = false;
            _cachedUpperBodyWeight = _animator.GetLayerWeight(UpperBodyLayerIndex);
            _animator.SetLayerWeight(UpperBodyLayerIndex, 0f);
            _animator.CrossFadeInFixedTime(DodgeRollStateHash, dodgeCrossfadeDuration, LocomotionLayerIndex, 0f);
            _animator.CrossFadeInFixedTime(UpperBodyDodgeRollStateHash, dodgeCrossfadeDuration, UpperBodyLayerIndex, 0f);
        }

        private void EndDodge()
        {
            IsDodging = false;
            _dodgeAcquireUntil = 0f;
            _scriptedMotionUntil = 0f;
            _dodgeMotionModeResolved = false;
            _useRootMotionForCurrentDodge = false;
            _animator.CrossFadeInFixedTime(BaseLocomotionStateHash, dodgeCrossfadeDuration, LocomotionLayerIndex, 0f);
            _animator.CrossFadeInFixedTime(UpperIdleStateHash, dodgeCrossfadeDuration, UpperBodyLayerIndex, 0f);
            _animator.SetLayerWeight(UpperBodyLayerIndex, _cachedUpperBodyWeight);
        }

        public Vector3 GetDodgeDelta(Vector3 rawHorizontalDelta, float deltaTime)
        {
            if (!IsDodging)
            {
                return rawHorizontalDelta;
            }

            var rawDistance = rawHorizontalDelta.magnitude;
            var rootMotionSpeed = rawDistance / Mathf.Max(deltaTime, 0.0001f);

            if (!_dodgeMotionModeResolved)
            {
                if (rootMotionSpeed >= minRootMotionSpeedForClip)
                {
                    _useRootMotionForCurrentDodge = true;
                    _dodgeMotionModeResolved = true;
                }
                else if (Time.time >= _dodgeAcquireUntil)
                {
                    _useRootMotionForCurrentDodge = false;
                    _dodgeMotionModeResolved = true;
                }
            }

            if (_dodgeMotionModeResolved && _useRootMotionForCurrentDodge)
            {
                return DodgeDirectionWorld * rawDistance;
            }

            var speed = scriptedDodgeDistance / Mathf.Max(0.01f, scriptedDodgeDuration);
            if (Time.time <= _scriptedMotionUntil)
            {
                return DodgeDirectionWorld * (speed * deltaTime);
            }

            return Vector3.zero;
        }

        private Vector3 GetDodgeDirection()
        {
            var input = _inputReader.Move;
            var desired = new Vector3(input.x, 0f, input.y);
            if (desired.sqrMagnitude < dodgeDirectionDeadzone * dodgeDirectionDeadzone)
            {
                var forward = transform.forward;
                forward.y = 0f;
                return forward.sqrMagnitude > 0f ? forward.normalized : Vector3.forward;
            }

            desired = ToCameraRelative(desired);
            desired.y = 0f;
            return desired.normalized;
        }

        private Vector3 ToCameraRelative(Vector3 moveDirection)
        {
            if (_cameraTransform == null && Camera.main != null)
            {
                _cameraTransform = Camera.main.transform;
            }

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

        private bool TryGetDodgeStateInfo(out AnimatorStateInfo stateInfo)
        {
            var currentState = _animator.GetCurrentAnimatorStateInfo(LocomotionLayerIndex);
            if (currentState.fullPathHash == DodgeRollStateHash)
            {
                stateInfo = currentState;
                return true;
            }

            if (_animator.IsInTransition(LocomotionLayerIndex))
            {
                var nextState = _animator.GetNextAnimatorStateInfo(LocomotionLayerIndex);
                if (nextState.fullPathHash == DodgeRollStateHash)
                {
                    stateInfo = nextState;
                    return true;
                }
            }

            stateInfo = default;
            return false;
        }
    }
}
