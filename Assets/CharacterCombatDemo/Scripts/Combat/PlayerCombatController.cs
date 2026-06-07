using UnityEngine;

namespace CharacterController.Input
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(GameInputReader))]
    public class PlayerCombatController : MonoBehaviour
    {
        [System.Serializable]
        private struct AttackTimingTuning
        {
            public float crossfadeDuration;
            public float exitNormalizedTime;
            public float acquireTimeout;
        }

        [Tooltip("Combo zincirindeki toplam vurus sayisi.")]
        [SerializeField] private int comboLength = 3;
        [Tooltip("Attack1/2/3 icin timing degerleri: crossfade, cikis esigi, acquire timeout.")]
        [SerializeField] private AttackTimingTuning[] attackTimings =
        {
            new AttackTimingTuning { crossfadeDuration = 0.10f, exitNormalizedTime = 0.86f, acquireTimeout = 0.08f },
            new AttackTimingTuning { crossfadeDuration = 0.14f, exitNormalizedTime = 0.90f, acquireTimeout = 0.08f },
            new AttackTimingTuning { crossfadeDuration = 0.16f, exitNormalizedTime = 0.95f, acquireTimeout = 0.10f }
        };
        [Tooltip("Block/idle gibi genel ust katman gecislerinde kullanilan blend suresi (saniye).")]
        [SerializeField] private float upperLayerGeneralCrossfadeDuration = 0.12f;
        [Tooltip("Basili saldiri girdisinin kuyrukta gecerli kalacagi sure (saniye).")]
        [SerializeField] private float inputBufferSeconds = 0.25f;
        [Tooltip("Saldirinin 'hareketten basladi' sayilmasi icin minimum hareket buyuklugu.")]
        [SerializeField] private float movingAttackThreshold = 0.1f;
        [Tooltip("Ayni anda kuyrukta tutulabilecek maksimum saldiri girdisi.")]
        [SerializeField] [Range(1, 8)] private int maxBufferedInputs = 3;

        public bool IsAttacking { get; private set; }
        public bool IsBlocking { get; private set; }
        public bool AttackStartedFromMovement { get; private set; }
        public float CurrentAttackNormalizedTime { get; private set; }
        public int CurrentAttackIndex => _activeAttackIndex;
        public bool IsJumpAttackActive => IsAttacking && _activeAttackIndex == 2;

        private const int BaseLayerIndex = 0;
        private const int AttackLayerIndex = 1;

        private static readonly int[] AttackStateHashes =
        {
            Animator.StringToHash("UpperBody.LightAttack1"),
            Animator.StringToHash("UpperBody.LightAttack2")
        };

        private static readonly int BaseAttack3JumpHash = Animator.StringToHash("Base Layer.LightAttack3Jump");
        private static readonly int BaseLocomotionHash = Animator.StringToHash("Base Layer.Locomotion");
        private static readonly int UpperIdleHash = Animator.StringToHash("UpperBody.UpperIdle");
        private static readonly int BlockIdleHash = Animator.StringToHash("UpperBody.BlockIdle");
        private const int BufferCapacity = 8;

        private Animator _animator;
        private GameInputReader _inputReader;
        private PlayerDodgeController _dodgeController;
        private readonly float[] _bufferedAttackExpiries = new float[BufferCapacity];
        private int _bufferHead;
        private int _bufferTail;
        private int _bufferCount;
        private int _activeAttackIndex = -1;
        private float _attackAcquireUntil;
        private float _cachedUpperBodyLayerWeight = 1f;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _inputReader = GetComponent<GameInputReader>();
            _dodgeController = GetComponent<PlayerDodgeController>();

            if (_animator == null || _inputReader == null)
            {
                enabled = false;
            }
        }

        private void OnEnable()
        {
            _inputReader.AttackPressed += OnAttackPressed;
            _inputReader.BlockStarted += OnBlockStarted;
            _inputReader.BlockCanceled += OnBlockCanceled;
        }

        private void OnDisable()
        {
            if (_inputReader != null)
            {
                _inputReader.AttackPressed -= OnAttackPressed;
                _inputReader.BlockStarted -= OnBlockStarted;
                _inputReader.BlockCanceled -= OnBlockCanceled;
            }
        }

        private void Update()
        {
            PruneExpiredBufferedAttacks();

            if (_dodgeController != null && _dodgeController.IsDodging)
            {
                if (IsBlocking)
                {
                    IsBlocking = false;
                    ReturnToUpperIdle();
                }

                IsAttacking = false;
                CurrentAttackNormalizedTime = 0f;
                _activeAttackIndex = -1;
                _attackAcquireUntil = 0f;
                ClearBufferedAttacks();
                RestoreUpperBodyLayerWeight();
                return;
            }

            if (IsBlocking)
            {
                IsAttacking = false;
                CurrentAttackNormalizedTime = 0f;
                _activeAttackIndex = -1;
                ClearBufferedAttacks();
                RestoreUpperBodyLayerWeight();
                return;
            }

            if (_activeAttackIndex < 0)
            {
                IsAttacking = false;
                CurrentAttackNormalizedTime = 0f;

                if (TryConsumeBufferedAttack())
                {
                    AttackStartedFromMovement = _inputReader.Move.sqrMagnitude >= movingAttackThreshold * movingAttackThreshold;
                    StartAttack(0);
                    return;
                }

                AttackStartedFromMovement = false;
                return;
            }

            if (!TryGetAttackStateInfo(_activeAttackIndex, out var stateInfo))
            {
                if (Time.time <= _attackAcquireUntil)
                {
                    return;
                }

                ReturnToUpperIdle();
                return;
            }

            IsAttacking = true;
            var normalizedTime = stateInfo.normalizedTime % 1f;
            CurrentAttackNormalizedTime = normalizedTime;
            var activeTiming = GetAttackTiming(_activeAttackIndex);

            if (normalizedTime >= activeTiming.exitNormalizedTime)
            {
                if (_activeAttackIndex < comboLength - 1 && TryConsumeBufferedAttack())
                {
                    StartAttack(_activeAttackIndex + 1);
                    return;
                }

                ReturnToUpperIdle();
            }
        }

        private void OnAttackPressed()
        {
            if (IsBlocking)
            {
                return;
            }

            if (_dodgeController != null && _dodgeController.IsDodging)
            {
                return;
            }

            EnqueueBufferedAttack(Time.time + inputBufferSeconds);
        }

        private void OnBlockStarted()
        {
            if (_dodgeController != null && _dodgeController.IsDodging)
            {
                return;
            }

            IsBlocking = true;
            IsAttacking = false;
            _activeAttackIndex = -1;
            CurrentAttackNormalizedTime = 0f;
            _attackAcquireUntil = 0f;
            ClearBufferedAttacks();
            RestoreUpperBodyLayerWeight();
            _animator.CrossFadeInFixedTime(BlockIdleHash, upperLayerGeneralCrossfadeDuration, AttackLayerIndex, 0f);
        }

        private void OnBlockCanceled()
        {
            if (!IsBlocking)
            {
                return;
            }

            IsBlocking = false;
            ReturnToUpperIdle();
        }

        public void CancelBlockForExternal()
        {
            if (!IsBlocking)
            {
                return;
            }

            IsBlocking = false;
            ReturnToUpperIdle();
        }

        private void StartAttack(int attackIndex)
        {
            if (attackIndex < 0 || attackIndex >= comboLength)
            {
                return;
            }

            var tuning = GetAttackTiming(attackIndex);

            if (attackIndex < AttackStateHashes.Length)
            {
                _activeAttackIndex = attackIndex;
                IsAttacking = true;
                _attackAcquireUntil = Time.time + tuning.acquireTimeout;
                RestoreUpperBodyLayerWeight();
                _animator.CrossFadeInFixedTime($"UpperBody.LightAttack{attackIndex + 1}", tuning.crossfadeDuration, AttackLayerIndex, 0f);
                return;
            }

            if (attackIndex != 2)
            {
                return;
            }

            _activeAttackIndex = attackIndex;
            IsAttacking = true;
            _attackAcquireUntil = Time.time + tuning.acquireTimeout;

            _cachedUpperBodyLayerWeight = _animator.GetLayerWeight(AttackLayerIndex);
            _animator.SetLayerWeight(AttackLayerIndex, 0f);
            _animator.CrossFadeInFixedTime(BaseAttack3JumpHash, tuning.crossfadeDuration, BaseLayerIndex, 0f);
        }

        private void ReturnToUpperIdle()
        {
            _animator.CrossFadeInFixedTime(UpperIdleHash, upperLayerGeneralCrossfadeDuration, AttackLayerIndex, 0f);
            _animator.CrossFadeInFixedTime(BaseLocomotionHash, upperLayerGeneralCrossfadeDuration, BaseLayerIndex, 0f);
            _activeAttackIndex = -1;
            IsAttacking = false;
            CurrentAttackNormalizedTime = 0f;
            _attackAcquireUntil = 0f;
            RestoreUpperBodyLayerWeight();
        }

        private AttackTimingTuning GetAttackTiming(int attackIndex)
        {
            if (attackTimings != null && attackIndex >= 0 && attackIndex < attackTimings.Length)
            {
                return attackTimings[attackIndex];
            }

            return new AttackTimingTuning
            {
                crossfadeDuration = 0.12f,
                exitNormalizedTime = 0.92f,
                acquireTimeout = 0.10f
            };
        }

        private bool TryGetAttackStateInfo(int expectedAttackIndex, out AnimatorStateInfo stateInfo)
        {
            var isJumpAttack = expectedAttackIndex == 2;
            if (!isJumpAttack && (expectedAttackIndex < 0 || expectedAttackIndex >= AttackStateHashes.Length))
            {
                stateInfo = default;
                return false;
            }

            var expectedHash = isJumpAttack ? BaseAttack3JumpHash : AttackStateHashes[expectedAttackIndex];
            var layerIndex = isJumpAttack ? BaseLayerIndex : AttackLayerIndex;
            var currentState = _animator.GetCurrentAnimatorStateInfo(layerIndex);
            if (currentState.fullPathHash == expectedHash)
            {
                stateInfo = currentState;
                return true;
            }

            if (_animator.IsInTransition(layerIndex))
            {
                var nextState = _animator.GetNextAnimatorStateInfo(layerIndex);
                if (nextState.fullPathHash == expectedHash)
                {
                    stateInfo = nextState;
                    return true;
                }
            }

            stateInfo = default;
            return false;
        }

        private void EnqueueBufferedAttack(float expiryTime)
        {
            var allowed = Mathf.Clamp(maxBufferedInputs, 1, BufferCapacity);
            if (_bufferCount >= allowed)
            {
                _bufferHead = (_bufferHead + 1) % BufferCapacity;
                _bufferCount--;
            }

            _bufferedAttackExpiries[_bufferTail] = expiryTime;
            _bufferTail = (_bufferTail + 1) % BufferCapacity;
            _bufferCount++;
        }

        private bool TryConsumeBufferedAttack()
        {
            if (_bufferCount == 0)
            {
                return false;
            }

            _bufferHead = (_bufferHead + 1) % BufferCapacity;
            _bufferCount--;
            return true;
        }

        private void PruneExpiredBufferedAttacks()
        {
            while (_bufferCount > 0)
            {
                var expiry = _bufferedAttackExpiries[_bufferHead];
                if (expiry >= Time.time)
                {
                    break;
                }

                _bufferHead = (_bufferHead + 1) % BufferCapacity;
                _bufferCount--;
            }
        }

        private void ClearBufferedAttacks()
        {
            _bufferHead = 0;
            _bufferTail = 0;
            _bufferCount = 0;
        }

        private void RestoreUpperBodyLayerWeight()
        {
            _animator.SetLayerWeight(AttackLayerIndex, _cachedUpperBodyLayerWeight);
        }

    }
}
